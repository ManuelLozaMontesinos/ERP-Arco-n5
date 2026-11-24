using ESD.Core;
using ESD.Core.Logging;
using ESD.Core.Service.DTO;
using ESD.Core.Web;
using ESD.ERP.Common;
using ESD.ERP.DTO;
using ESD.ERP.Web.Areas.MK.Models;
using ESD.ERP.Web.Infrastructure;
using ESD.ERP.WebApiProxy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text.Json;

namespace ESD.ERP.Web.Areas.MK.Controllers
{
   [Area("MK")]
   [Route("[controller]")]
   [CheckAndHandleFileResult]
   public class AlmacenInternoController : AuthorizedController
   {
      private readonly IAlmacenProxy almacenProxy;
      private readonly ITransaccionAlmacenProxy transaccionAlmacenProxy;
      private readonly IMovimientoAlmacenProxy movimientoAlmacenProxy;
      private readonly ITipoMovimientoAlmacenProxy tipoMovimientoAlmacenProxy;
      private readonly IMesContableProxy mesContableProxy;
      private readonly IEstadoMovimientoAlmacenProxy estadoMovimientoAlmacenProxy;
      private readonly ITipoDocumentoComercialProxy tipoDocumentoComercialProxy;
      private readonly IMovimientoAlmacenProductoProxy movimientoAlmacenProductoProxy;
      private readonly ICentroCostoProxy centroCostoProxy;
      private readonly IConfiguration configuration;

      private static readonly (int Id, string Codigo, string Grupo, string Etiqueta)[] OperacionesPermitidas =
      {
         (9, TransaccionAlmacenConstante.SALIDA_CONSUMO_INTERNO, "S", "SALIDA / ENTREGA INTERNA (S09)"),
         (4, "S04", "S", "SALIDA POR AJUSTE DE SALDOS (S04)"),
         (16, TransaccionAlmacenConstante.INGRESO_ORDEN_COMPRA, "I", "INGRESO DE COMPRA (S13)"),
         (1, TransaccionAlmacenConstante.INGRESO_ORDEN_COMPRA_MANUAL, "I", "INGRESO COMPRA MANUAL (S01)"),
         (18, "004", "I", "INGRESO POR INVENTARIO (004)"),
         (3, "S03", "I", "INGRESO POR AJUSTE DE SALDOS (S03)"),
         (11, TransaccionAlmacenConstante.TRANSFERENCIA_ENTRE_ALMACENES, "T", "TRANSFERENCIA ENTRE SEDES / ALMACENES (S11)")
      };

      public AlmacenInternoController(
         IAlmacenProxy almacenProxy,
         ITransaccionAlmacenProxy transaccionAlmacenProxy,
         IMovimientoAlmacenProxy movimientoAlmacenProxy,
         ITipoMovimientoAlmacenProxy tipoMovimientoAlmacenProxy,
         IMesContableProxy mesContableProxy,
         IEstadoMovimientoAlmacenProxy estadoMovimientoAlmacenProxy,
         ITipoDocumentoComercialProxy tipoDocumentoComercialProxy,
         IMovimientoAlmacenProductoProxy movimientoAlmacenProductoProxy,
         ICentroCostoProxy centroCostoProxy,
         IConfiguration configuration
         )
      {
         this.almacenProxy = almacenProxy;
         this.transaccionAlmacenProxy = transaccionAlmacenProxy;
         this.movimientoAlmacenProxy = movimientoAlmacenProxy;
         this.tipoMovimientoAlmacenProxy = tipoMovimientoAlmacenProxy;
         this.mesContableProxy = mesContableProxy;
         this.estadoMovimientoAlmacenProxy = estadoMovimientoAlmacenProxy;
         this.tipoDocumentoComercialProxy = tipoDocumentoComercialProxy;
         this.movimientoAlmacenProductoProxy = movimientoAlmacenProductoProxy;
         this.centroCostoProxy = centroCostoProxy;
         this.configuration = configuration;
      }

      private string ConnStr => DatabaseConnectionHelper.GetConnectionString(configuration);

      [Route("[action]")]
      public IActionResult Index()
      {
         var model = new AlmacenInternoViewModel();
         var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
         model.MovimientoAlmacenDTO.FechaDesde = DateTime.Today.AddDays(-30);
         model.MovimientoAlmacenDTO.FechaHasta = DateTime.Today;

         cargarListasBandeja(model, periodoSede);

         model.MenuItemList = new List<MenuItem>
         {
            new MenuItem() { MenuItemType = MenuItemType.New },
            new MenuItem() { MenuItemType = MenuItemType.Edit },
            new MenuItem() { MenuItemType = MenuItemType.Delete },
            new MenuItem() { Key = "cargo_pdf", Content = "Cargo PDF" }
         };

         return PartialView(model);
      }

      private void cargarListasBandeja(AlmacenInternoViewModel model, PeriodoEmpresaSedeDTO periodoSede)
      {
         int empresaId = periodoSede.EmpresaSedeDTO.EmpresaId;
         int sedeId = periodoSede.EmpresaSedeId;
         int usuarioId = ObtenerUsuarioId();
         bool esAdmin = EsAdministrador();

         var autorizadosSede = AlmacenInternoHelper.ObtenerAlmacenesInternosAutorizados(ConnStr, empresaId, sedeId, usuarioId, esAdmin);
         var autorizadosTodos = AlmacenInternoHelper.ObtenerAlmacenesInternosAutorizados(ConnStr, empresaId, null, usuarioId, esAdmin);

         model.TieneAlmacenesAutorizados = autorizadosTodos.Count > 0;
         model.AlmacenList = WebHelper.ToSelectListItem(
            autorizadosSede,
            x => x.AlmacenId.ToString(),
            x => x.Nombre,
            SelectListFirstOptionType.Select);
         model.AlmacenTodosList = WebHelper.ToSelectListItem(
            autorizadosTodos,
            x => x.AlmacenId.ToString(),
            x => $"{x.SedeNombre} - {x.Nombre}",
            SelectListFirstOptionType.Select);

         model.TransaccionOperacionList = construirOperacionesSelectList(SelectListFirstOptionType.Select);
         model.CantidadTransferenciasPendientes = contarTransferenciasPendientes(empresaId, sedeId, usuarioId, esAdmin);
      }

      private List<SelectListItem> construirOperacionesSelectList(SelectListFirstOptionType firstOption)
      {
         var items = OperacionesPermitidas.Select(op => new SelectListItem
         {
            Value = op.Id.ToString(),
            Text = op.Etiqueta
         }).ToList();

         items.Insert(0, new SelectListItem
         {
            Value = "",
            Text = firstOption == SelectListFirstOptionType.Blank ? "" : "(SELECCIONE)"
         });
         return items;
      }

      private int contarTransferenciasPendientes(int empresaId, int sedeActualId, int usuarioId, bool esAdmin)
      {
         using var conn = new SqlConnection(ConnStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            SELECT COUNT(1)
            FROM dbo.mov_almacen ma
            INNER JOIN dbo.trans_alma ta ON ma.trans_alma_id = ta.trans_alma_id
            INNER JOIN dbo.tipo_mov_alma tma ON ma.tipo_mov_alma_id = tma.tipo_mov_alma_id
            INNER JOIN dbo.estado_mov_alm ema ON ma.estado_mov_alm_id = ema.estado_mov_alm_id
            INNER JOIN dbo.almacen ad ON ma.almacen_destino_id = ad.almacen_id
            INNER JOIN dbo.empresa_sede esd ON ad.empresa_sede_id = esd.empresa_sede_id
            WHERE ma.estado = 'A'
              AND ta.trans_alma = 'S11'
              AND tma.tipo_mov_alma = 'S'
              AND ema.estado_mov_alm = 'T'
              AND ad.estado = 'A'
              AND ad.es_venta = 'I'
              AND (ad.nombre LIKE '%MARKET%' OR ad.abrev LIKE '%MK%')
              AND esd.empresa_id = @empresaId
              AND ad.empresa_sede_id = @sedeId
              AND (
                    @esAdmin = 1
                    OR EXISTS (
                        SELECT 1 FROM dbo.almacen_usuario au
                        WHERE au.almacen_id = ad.almacen_id AND au.usuario_id = @usuarioId AND au.estado = 'A'
                    )
              )";
         cmd.Parameters.AddWithValue("@empresaId", empresaId);
         cmd.Parameters.AddWithValue("@sedeId", sedeActualId);
         cmd.Parameters.AddWithValue("@esAdmin", esAdmin ? 1 : 0);
         cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
         return Convert.ToInt32(cmd.ExecuteScalar());
      }

      [HttpPost("ListarBandeja")]
      public ActionResult ListarBandeja(string jsonModel)
      {
         Logger.InfoStart();
         try
         {
            AlmacenInternoViewModel model = string.IsNullOrWhiteSpace(jsonModel)
               ? new AlmacenInternoViewModel()
               : JsonSerializer.Deserialize<AlmacenInternoViewModel>(jsonModel);

            var periodoSede = ObtenerPeriodoEmpresaSedeDTO(model.ViewModelState?.CID);
            int empresaId = periodoSede.EmpresaSedeDTO.EmpresaId;
            int sedeId = periodoSede.EmpresaSedeId;
            int usuarioId = ObtenerUsuarioId();
            bool esAdmin = EsAdministrador();

            int almacenId = model.MovimientoAlmacenDTO?.AlmacenId ?? 0;
            int transaccionId = model.MovimientoAlmacenDTO?.TransaccionAlmacenId ?? 0;
            string codigo = (model.MovimientoAlmacenDTO?.Codigo ?? string.Empty).Trim();
            string personalFiltro = (model.PersonalNombre ?? string.Empty).Trim();
            bool soloSedeActual = model.SoloSedeActual != SiNoConstante.N;
            DateTime fechaDesde = model.MovimientoAlmacenDTO?.FechaDesde ?? DateTime.Today.AddDays(-60);
            DateTime fechaHasta = model.MovimientoAlmacenDTO?.FechaHasta ?? DateTime.Today;

            var rows = new List<object>();
            using (var conn = new SqlConnection(ConnStr))
            {
               conn.Open();
               using var cmd = conn.CreateCommand();
               cmd.CommandText = @"
                  SELECT TOP (@topMax)
                         ma.mov_almacen_id,
                         ma.mov_almacen AS codigo,
                         ma.fecha,
                         es.nombre AS sede_nombre,
                         a.almacen_id,
                         a.nombre AS almacen_nombre,
                         ISNULL(ad.nombre, '') AS almacen_destino_nombre,
                         ta.trans_alma_id,
                         ta.trans_alma AS trans_codigo,
                         ta.nombre AS trans_nombre,
                         tma.tipo_mov_alma AS tipo_codigo,
                         ISNULL(ppr.razon_social, '') AS personal_nombre,
                         ISNULL(cc.nombre, '') AS centro_costo_nombre,
                         ISNULL(prv.razon_social, '') AS proveedor_nombre,
                         ISNULL(ma.observacion, '') AS observacion,
                         ISNULL(ema.estado_mov_alm, '') AS estado_mov_codigo,
                         ISNULL(ema.nombre, '') AS estado_mov_nombre,
                         ISNULL(u.usuario_logon, '') AS usuario_logon,
                         ma.estado,
                         (SELECT COUNT(1) FROM dbo.mov_alm_prod map WHERE map.mov_almacen_id = ma.mov_almacen_id AND map.estado = 'A') AS total_items
                  FROM dbo.mov_almacen ma
                  INNER JOIN dbo.almacen a ON ma.almacen_id = a.almacen_id
                  LEFT JOIN dbo.almacen ad ON ma.almacen_destino_id = ad.almacen_id
                  INNER JOIN dbo.empresa_sede es ON a.empresa_sede_id = es.empresa_sede_id
                  INNER JOIN dbo.trans_alma ta ON ma.trans_alma_id = ta.trans_alma_id
                  INNER JOIN dbo.tipo_mov_alma tma ON ma.tipo_mov_alma_id = tma.tipo_mov_alma_id
                  LEFT JOIN dbo.personal per ON ma.personal_id = per.personal_id
                  LEFT JOIN dbo.proveedor ppr ON per.proveedor_id = ppr.proveedor_id
                  LEFT JOIN dbo.centro_costo cc ON ma.centro_costo_id = cc.centro_costo_id
                  LEFT JOIN dbo.proveedor prv ON ma.proveedor_id = prv.proveedor_id
                  LEFT JOIN dbo.estado_mov_alm ema ON ma.estado_mov_alm_id = ema.estado_mov_alm_id
                  LEFT JOIN dbo.usuario u ON ma.usuario_creacion_id = u.usuario_id
                  WHERE ma.estado = 'A'
                    AND a.estado = 'A'
                    AND a.es_venta = 'I'
                    AND (a.nombre LIKE '%MARKET%' OR a.abrev LIKE '%MK%')
                    AND es.empresa_id = @empresaId
                    AND (@soloSede = 0 OR a.empresa_sede_id = @sedeId)
                    AND (@almacenId = 0 OR ma.almacen_id = @almacenId)
                    AND (@transId = 0 OR ma.trans_alma_id = @transId)
                    AND (@codigo = '' OR ma.mov_almacen LIKE '%' + @codigo + '%')
                    AND ma.fecha >= @fechaDesde AND ma.fecha < DATEADD(DAY, 1, @fechaHasta)
                    AND (
                          @esAdmin = 1
                          OR EXISTS (
                              SELECT 1 FROM dbo.almacen_usuario au
                              WHERE au.almacen_id = a.almacen_id AND au.usuario_id = @usuarioId AND au.estado = 'A'
                          )
                    )
                    AND (
                          @personalFiltro = ''
                          OR ppr.razon_social LIKE '%' + @personalFiltro + '%'
                          OR ppr.num_doc_iden LIKE '%' + @personalFiltro + '%'
                          OR prv.razon_social LIKE '%' + @personalFiltro + '%'
                    )
                  ORDER BY ma.fecha DESC, ma.mov_almacen_id DESC";

               cmd.Parameters.AddWithValue("@topMax", ObtenerMaximoRegistrosBusqueda());
               cmd.Parameters.AddWithValue("@empresaId", empresaId);
               cmd.Parameters.AddWithValue("@soloSede", soloSedeActual ? 1 : 0);
               cmd.Parameters.AddWithValue("@sedeId", sedeId);
               cmd.Parameters.AddWithValue("@almacenId", almacenId);
               cmd.Parameters.AddWithValue("@transId", transaccionId);
               cmd.Parameters.AddWithValue("@codigo", codigo);
               cmd.Parameters.AddWithValue("@fechaDesde", fechaDesde.Date);
               cmd.Parameters.AddWithValue("@fechaHasta", fechaHasta.Date);
               cmd.Parameters.AddWithValue("@esAdmin", esAdmin ? 1 : 0);
               cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
               cmd.Parameters.AddWithValue("@personalFiltro", personalFiltro);

               using var r = cmd.ExecuteReader();
               int idx = 1;
               while (r.Read())
               {
                  string transCod = r["trans_codigo"].ToString().Trim();
                  string tipoMov = transCod == TransaccionAlmacenConstante.TRANSFERENCIA_ENTRE_ALMACENES
                     ? "T"
                     : r["tipo_codigo"].ToString().Trim();

                  rows.Add(new
                  {
                     id = idx++,
                     cell = new
                     {
                        MovimientoAlmacenId = Convert.ToInt32(r["mov_almacen_id"]),
                        Codigo = r["codigo"].ToString().Trim(),
                        Fecha = Convert.ToDateTime(r["fecha"]).ToString("dd/MM/yyyy"),
                        SedeNombre = r["sede_nombre"].ToString(),
                        AlmacenNombre = r["almacen_nombre"].ToString(),
                        AlmacenDestinoNombre = r["almacen_destino_nombre"].ToString(),
                        TipoCodigo = tipoMov,
                        TransaccionAlmacenNombre = r["trans_nombre"].ToString(),
                        Receptor = !string.IsNullOrWhiteSpace(r["personal_nombre"].ToString())
                           ? r["personal_nombre"].ToString()
                           : r["proveedor_nombre"].ToString(),
                        CentroCostoNombre = r["centro_costo_nombre"].ToString(),
                        TotalItems = Convert.ToInt32(r["total_items"]),
                        Observacion = r["observacion"].ToString(),
                        EstadoMovimientoAlmacenNombre = r["estado_mov_nombre"].ToString(),
                        Usuario = r["usuario_logon"].ToString(),
                        Estado = r["estado"].ToString()
                     }
                  });
               }
            }

            var jsonData = new { total = 1, page = 1, records = rows.Count, rows };
            Logger.InfoFinish();
            return Json(jsonData, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
         }
         catch (Exception e)
         {
            Logger.Error(e);
            throw;
         }
      }

      [HttpPost("ListarTransferenciasPendientes")]
      public ActionResult ListarTransferenciasPendientes(string jsonModel)
      {
         Logger.InfoStart();
         try
         {
            var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
            int empresaId = periodoSede.EmpresaSedeDTO.EmpresaId;
            int sedeActualId = periodoSede.EmpresaSedeId;
            int usuarioId = ObtenerUsuarioId();
            bool esAdmin = EsAdministrador();

            var rows = new List<object>();
            using (var conn = new SqlConnection(ConnStr))
            {
               conn.Open();
               using var cmd = conn.CreateCommand();
               cmd.CommandText = @"
                  SELECT ma.mov_almacen_id,
                         ma.mov_almacen AS codigo,
                         ma.fecha,
                         eso.nombre AS sede_origen,
                         ao.nombre AS almacen_origen,
                         ad.almacen_id AS almacen_destino_id,
                         ad.nombre AS almacen_destino,
                         ISNULL(ma.nro_guia_rem, '') AS nro_guia_rem,
                         ISNULL(ma.observacion, '') AS observacion,
                         ISNULL(u.usuario_logon, '') AS usuario_logon,
                         (SELECT COUNT(1) FROM dbo.mov_alm_prod map WHERE map.mov_almacen_id = ma.mov_almacen_id AND map.estado = 'A') AS total_items
                  FROM dbo.mov_almacen ma
                  INNER JOIN dbo.trans_alma ta ON ma.trans_alma_id = ta.trans_alma_id
                  INNER JOIN dbo.tipo_mov_alma tma ON ma.tipo_mov_alma_id = tma.tipo_mov_alma_id
                  INNER JOIN dbo.estado_mov_alm ema ON ma.estado_mov_alm_id = ema.estado_mov_alm_id
                  INNER JOIN dbo.almacen ao ON ma.almacen_id = ao.almacen_id
                  INNER JOIN dbo.empresa_sede eso ON ao.empresa_sede_id = eso.empresa_sede_id
                  INNER JOIN dbo.almacen ad ON ma.almacen_destino_id = ad.almacen_id
                  INNER JOIN dbo.empresa_sede esd ON ad.empresa_sede_id = esd.empresa_sede_id
                  LEFT JOIN dbo.usuario u ON ma.usuario_creacion_id = u.usuario_id
                  WHERE ma.estado = 'A'
                    AND ta.trans_alma = 'S11'
                    AND tma.tipo_mov_alma = 'S'
                    AND ema.estado_mov_alm = 'T'
                    AND ad.estado = 'A'
                    AND ad.es_venta = 'I'
                    AND esd.empresa_id = @empresaId
                    AND ad.empresa_sede_id = @sedeId
                    AND (
                          @esAdmin = 1
                          OR EXISTS (
                              SELECT 1 FROM dbo.almacen_usuario au
                              WHERE au.almacen_id = ad.almacen_id AND au.usuario_id = @usuarioId AND au.estado = 'A'
                          )
                    )
                  ORDER BY ma.fecha DESC, ma.mov_almacen_id DESC";

               cmd.Parameters.AddWithValue("@empresaId", empresaId);
               cmd.Parameters.AddWithValue("@sedeId", sedeActualId);
               cmd.Parameters.AddWithValue("@esAdmin", esAdmin ? 1 : 0);
               cmd.Parameters.AddWithValue("@usuarioId", usuarioId);

               using var r = cmd.ExecuteReader();
               int idx = 1;
               while (r.Read())
               {
                  rows.Add(new
                  {
                     id = idx++,
                     cell = new
                     {
                        MovimientoAlmacenId = Convert.ToInt32(r["mov_almacen_id"]),
                        Codigo = r["codigo"].ToString().Trim(),
                        Fecha = Convert.ToDateTime(r["fecha"]).ToString("dd/MM/yyyy"),
                        SedeOrigen = r["sede_origen"].ToString(),
                        AlmacenOrigen = r["almacen_origen"].ToString(),
                        AlmacenDestinoId = Convert.ToInt32(r["almacen_destino_id"]),
                        AlmacenDestino = r["almacen_destino"].ToString(),
                        NumeroGuiaRemision = r["nro_guia_rem"].ToString(),
                        TotalItems = Convert.ToInt32(r["total_items"]),
                        Observacion = r["observacion"].ToString(),
                        Usuario = r["usuario_logon"].ToString()
                     }
                  });
               }
            }

            var jsonData = new { total = 1, page = 1, records = rows.Count, rows };
            Logger.InfoFinish();
            return Json(jsonData, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
         }
         catch (Exception e)
         {
            Logger.Error(e);
            throw;
         }
      }

      [HttpPost("Crear")]
      public ActionResult Crear([FromBody] AlmacenInternoViewModel model)
      {
         Logger.InfoStart();
         var viewModel = new AlmacenInternoViewModel
         {
            EditAction = ViewModelEditAction.New,
            IsNew = true
         };

         try
         {
            cargarDataParaEditar(viewModel, 0);
         }
         catch (Exception e)
         {
            Logger.Error(e);
            throw;
         }

         Logger.InfoFinish();
         return PartialView(PartialViewNameConstant.CRUD, viewModel);
      }

      [HttpPost("Editar")]
      public ActionResult Editar([FromBody] AlmacenInternoViewModel model)
      {
         Logger.InfoStart();
         var viewModel = new AlmacenInternoViewModel
         {
            EditAction = ViewModelEditAction.Edit,
            IsNew = false
         };

         try
         {
            cargarDataParaEditar(viewModel, model.MovimientoAlmacenDTO.Id);
         }
         catch (Exception e)
         {
            Logger.Error(e);
            throw;
         }

         Logger.InfoFinish();
         return PartialView(PartialViewNameConstant.CRUD, viewModel);
      }

      private void cargarDataParaEditar(AlmacenInternoViewModel model, int id)
      {
         var periodoSede = ObtenerPeriodoEmpresaSedeDTO(model.ViewModelState?.CID);
         int empresaId = periodoSede.EmpresaSedeDTO.EmpresaId;
         int sedeId = periodoSede.EmpresaSedeId;
         int usuarioId = ObtenerUsuarioId();
         bool esAdmin = EsAdministrador();

         MovimientoAlmacenDTO dto;
         if (model.EditAction == ViewModelEditAction.New)
         {
            dto = new MovimientoAlmacenDTO
            {
               Fecha = DateTime.Today,
               TransaccionAlmacenId = 9, // Default: Salida / Entrega Interna
               TipoMovimientoAlmacenDTO = new TipoMovimientoAlmacenDTO { Codigo = TipoMovimientoAlmacenConstante.SALIDA },
               TransaccionAlmacenDTO = new TransaccionAlmacenDTO { Codigo = TransaccionAlmacenConstante.SALIDA_CONSUMO_INTERNO },
               UsuarioDTO = new UsuarioDTO { UsuarioLogon = ObtenerUsuarioDTO().UsuarioLogon }
            };
            model.TipoOperacionGrupo = "S";
            model.OperacionCodigo = TransaccionAlmacenConstante.SALIDA_CONSUMO_INTERNO;
         }
         else
         {
            dto = movimientoAlmacenProxy.GetById(new MovimientoAlmacenDTO { MovimientoAlmacenId = id });
            if (dto == null || dto.Id <= 0)
               throw new Exception("No se encontró el movimiento solicitado.");

            if (!AlmacenInternoHelper.UsuarioTieneAccesoAlmacen(ConnStr, dto.AlmacenId, usuarioId, esAdmin))
               throw new Exception("No tiene autorización para acceder a este almacén interno.");

            var op = OperacionesPermitidas.FirstOrDefault(x => x.Id == dto.TransaccionAlmacenId);
            model.TipoOperacionGrupo = op.Id > 0
               ? op.Grupo
               : (dto.TipoMovimientoAlmacenDTO?.Codigo == TipoMovimientoAlmacenConstante.INGRESO ? "I" : "S");
            model.OperacionCodigo = dto.TransaccionAlmacenDTO?.Codigo ?? string.Empty;

            if (dto.PersonalDTO?.ProveedorDTO != null)
            {
               model.PersonalNombre = dto.PersonalDTO.ProveedorDTO.RazonSocial;
               model.PersonalDocumento = dto.PersonalDTO.ProveedorDTO.NumeroDocumentoIdentidad;
            }
            var estMov = dto.EstadoMovimientoAlmacenId > 0
               ? estadoMovimientoAlmacenProxy.GetById(new EstadoMovimientoAlmacenDTO { EstadoMovimientoAlmacenId = dto.EstadoMovimientoAlmacenId })
               : null;
            bool transferYaRecepcionada = dto.TransaccionAlmacenDTO?.Codigo == TransaccionAlmacenConstante.TRANSFERENCIA_ENTRE_ALMACENES
               && dto.TipoMovimientoAlmacenDTO?.Codigo == TipoMovimientoAlmacenConstante.SALIDA
               && estMov?.Codigo == EstadoMovimientoAlmacenConstante.MOVIMIENTO;

            if (dto.Estado == EstadoConstante.INACTIVO
                || estMov?.Codigo == EstadoMovimientoAlmacenConstante.ANULADO
                || transferYaRecepcionada)
               model.RegRestringido = SiNoConstante.S;
            else
               model.RegRestringido = SiNoConstante.N;
         }

         model.MovimientoAlmacenDTO = dto;

         // Almacenes autorizados en la sede actual para nuevo; o todos los autorizados si se edita de otra sede
         var almacenesSede = AlmacenInternoHelper.ObtenerAlmacenesInternosAutorizados(
            ConnStr, empresaId, model.EditAction == ViewModelEditAction.New ? sedeId : (int?)null, usuarioId, esAdmin);

         model.TieneAlmacenesAutorizados = almacenesSede.Count > 0;
         model.AlmacenList = WebHelper.ToSelectListItem(
            almacenesSede,
            x => x.AlmacenId.ToString(),
            x => model.EditAction == ViewModelEditAction.New ? x.Nombre : $"{x.SedeNombre} - {x.Nombre}",
            SelectListFirstOptionType.Select);

         // Si solo tiene 1 almacén autorizado en creación, preseleccionarlo para agilizar
         if (model.EditAction == ViewModelEditAction.New && almacenesSede.Count == 1)
         {
            dto.AlmacenId = almacenesSede[0].AlmacenId;
         }
         WebHelper.SelectedListItemSetValue(model.AlmacenList, dto.AlmacenId);

         // Almacenes destino para transferencias: TODOS los activos con es_venta='I' de ambas sedes (Central e Ilo)
         var almacenesDestino = obtenerAlmacenesInternosEmpresa(empresaId);
         model.AlmacenDestinoList = WebHelper.ToSelectListItem(
            almacenesDestino,
            x => x.AlmacenId.ToString(),
            x => $"{x.SedeNombre} - {x.Nombre}",
            SelectListFirstOptionType.Select);
         WebHelper.SelectedListItemSetValue(model.AlmacenDestinoList, dto.AlmacenDestinoId);

         model.TransaccionOperacionList = construirOperacionesSelectList(SelectListFirstOptionType.Select);
         WebHelper.SelectedListItemSetValue(model.TransaccionOperacionList, dto.TransaccionAlmacenId);

         List<CentroCostoDTO> ccList = centroCostoProxy.Search(new CentroCostoDTO
         {
            EmpresaId = empresaId,
            Estado = EstadoConstante.ACTIVO
         });
         model.CentroCostoList = WebHelper.ToSelectListItem(ccList, x => x.Id.ToString(), x => x.Nombre, SelectListFirstOptionType.Blank);
         WebHelper.SelectedListItemSetValue(model.CentroCostoList, dto.CentroCostoId);

         List<TipoDocumentoComercialDTO> docList = tipoDocumentoComercialProxy.Search(new TipoDocumentoComercialDTO { Estado = EstadoConstante.ACTIVO });
         model.TipoDocumentoComercialList = WebHelper.ToSelectListItem(docList, x => x.Id.ToString(), x => x.Nombre, SelectListFirstOptionType.Blank);
         WebHelper.SelectedListItemSetValue(model.TipoDocumentoComercialList, dto.TipoDocumentoComercialId);

         model.MenuItemList = new List<MenuItem>
         {
            new MenuItem() { MenuItemType = MenuItemType.Save, Disabled = model.RegRestringido == SiNoConstante.S },
            new MenuItem() { Key = "cargo_pdf", Content = "Cargo PDF", Disabled = model.EditAction == ViewModelEditAction.New },
            new MenuItem() { MenuItemType = MenuItemType.Exit }
         };
      }

      private List<AlmacenInternoHelper.AlmacenInternoItem> obtenerAlmacenesInternosEmpresa(int empresaId)
      {
         var list = new List<AlmacenInternoHelper.AlmacenInternoItem>();
         using var conn = new SqlConnection(ConnStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            SELECT a.almacen_id, a.empresa_sede_id, es.nombre AS sede_nombre, a.nombre, a.abrev, a.es_venta
            FROM dbo.almacen a
            INNER JOIN dbo.empresa_sede es ON a.empresa_sede_id = es.empresa_sede_id
            WHERE a.estado = 'A' AND a.es_venta = 'I' AND (a.nombre LIKE '%MARKET%' OR a.abrev LIKE '%MK%') AND es.empresa_id = @empresaId
            ORDER BY es.empresa_sede_id ASC, a.nombre ASC";
         cmd.Parameters.AddWithValue("@empresaId", empresaId);
         using var r = cmd.ExecuteReader();
         while (r.Read())
         {
            list.Add(new AlmacenInternoHelper.AlmacenInternoItem
            {
               AlmacenId = Convert.ToInt32(r["almacen_id"]),
               EmpresaSedeId = Convert.ToInt32(r["empresa_sede_id"]),
               SedeNombre = r["sede_nombre"].ToString(),
               Nombre = r["nombre"].ToString(),
               Abreviatura = r["abrev"].ToString(),
               EsVenta = r["es_venta"].ToString().Trim()
            });
         }
         return list;
      }

      [HttpPost("Grabar")]
      public ActionResult Grabar([FromBody] AlmacenInternoViewModel model)
      {
         Logger.InfoStart();
         ResultResponse resultResponse = new();

         try
         {
            int usuarioId = ObtenerUsuarioId();
            bool esAdmin = EsAdministrador();

            if (!AlmacenInternoHelper.UsuarioTieneAccesoAlmacen(ConnStr, model.MovimientoAlmacenDTO.AlmacenId, usuarioId, esAdmin))
               throw new Exception("No tiene autorización para operar sobre el almacén interno seleccionado.");

            // Garantizar transacciones habilitadas antes de insertar
            AlmacenInternoHelper.AsegurarTransaccionesEstandarInterno(ConnStr, model.MovimientoAlmacenDTO.AlmacenId, usuarioId);

            MovimientoAlmacenDTO dto = cargarMovimientoAlmacenDTO(model);
            int newId = model.MovimientoAlmacenDTO.Id;
            string messageResourceKey = string.Empty;

            switch (model.EditAction)
            {
               case ViewModelEditAction.New:
                  newId = movimientoAlmacenProxy.Insert(dto);
                  messageResourceKey = "IV_movimiento_almacen_agregado";
                  break;

               case ViewModelEditAction.Edit:
                  movimientoAlmacenProxy.Update(dto);
                  messageResourceKey = "IV_movimiento_almacen_actualizado";
                  break;
            }

            dto = movimientoAlmacenProxy.GetById(new MovimientoAlmacenDTO { MovimientoAlmacenId = newId });
            resultResponse.Message = SR.GetString(messageResourceKey, dto.Codigo);
            resultResponse.Data = new
            {
               dto.Id,
               dto.Codigo,
               dto.MesContableId,
               dto.TransaccionAlmacenId,
               TipoOperacionGrupo = OperacionesPermitidas.FirstOrDefault(x => x.Id == dto.TransaccionAlmacenId).Grupo ?? "S"
            };
         }
         catch (Exception e)
         {
            Logger.Error(e);
            resultResponse.Message = e.Message;
            resultResponse.Success = false;
         }

         Logger.InfoFinish();
         return Json(resultResponse, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
      }

      private MovimientoAlmacenDTO cargarMovimientoAlmacenDTO(AlmacenInternoViewModel model)
      {
         MovimientoAlmacenDTO dto = model.MovimientoAlmacenDTO;
         var op = OperacionesPermitidas.FirstOrDefault(x => x.Id == dto.TransaccionAlmacenId);
         if (op.Id == 0)
            throw new Exception("Operación no permitida en almacenes internos.");

         if (model.EditAction == ViewModelEditAction.New)
         {
            PeriodoEmpresaSedeDTO periodoSede = ObtenerPeriodoEmpresaSedeDTO(model.ViewModelState?.CID);
            dto.PeriodoEmpresaSedeId = periodoSede.PeriodoEmpresaSedeId;

            string mesContable = string.Format(StringFormatConstant.DATE_MONTH, dto.Fecha);
            MesContableDTO mesDto = mesContableProxy.ObtenerPorCodigo(new MesContableDTO { Codigo = mesContable });
            dto.MesContableId = mesDto.Id;

            if (op.Grupo == "I")
            {
               TipoMovimientoAlmacenDTO tipoDto = tipoMovimientoAlmacenProxy.ObtenerPorCodigo(
                  new TipoMovimientoAlmacenDTO { Codigo = TipoMovimientoAlmacenConstante.INGRESO });
               dto.TipoMovimientoAlmacenId = tipoDto.Id;
               dto.AlmacenDestinoId = null;
               dto.AfectaSaldo = SiNoConstante.S;
               EstadoMovimientoAlmacenDTO estDto = estadoMovimientoAlmacenProxy.ObtenerPorCodigo(
                  new EstadoMovimientoAlmacenDTO { Codigo = EstadoMovimientoAlmacenConstante.MOVIMIENTO });
               dto.EstadoMovimientoAlmacenId = estDto.Id;
            }
            else if (op.Grupo == "S")
            {
               TipoMovimientoAlmacenDTO tipoDto = tipoMovimientoAlmacenProxy.ObtenerPorCodigo(
                  new TipoMovimientoAlmacenDTO { Codigo = TipoMovimientoAlmacenConstante.SALIDA });
               dto.TipoMovimientoAlmacenId = tipoDto.Id;
               dto.AlmacenDestinoId = null;
               dto.AfectaSaldo = SiNoConstante.S;
               EstadoMovimientoAlmacenDTO estDto = estadoMovimientoAlmacenProxy.ObtenerPorCodigo(
                  new EstadoMovimientoAlmacenDTO { Codigo = EstadoMovimientoAlmacenConstante.MOVIMIENTO });
               dto.EstadoMovimientoAlmacenId = estDto.Id;
            }
            else // "T" Transferencia S11
            {
               if (!dto.AlmacenDestinoId.HasValue || dto.AlmacenDestinoId.Value <= 0)
                  throw new Exception("Seleccione el almacén interno destino para la transferencia.");
               if (dto.AlmacenDestinoId.Value == dto.AlmacenId)
                  throw new Exception("El almacén origen y destino no pueden ser el mismo.");

               AlmacenDTO almacenDestino = almacenProxy.GetById(new AlmacenDTO { AlmacenId = dto.AlmacenDestinoId.Value });
               if (almacenDestino == null || !string.Equals(almacenDestino.EsVenta, AlmacenEsVentaConstante.INTERNO, StringComparison.OrdinalIgnoreCase))
                  throw new Exception("El almacén destino debe ser un almacén interno activo ('I').");

               TipoMovimientoAlmacenDTO tipoDto = tipoMovimientoAlmacenProxy.ObtenerPorCodigo(
                  new TipoMovimientoAlmacenDTO { Codigo = TipoMovimientoAlmacenConstante.SALIDA });
               dto.TipoMovimientoAlmacenId = tipoDto.Id;
               dto.AfectaSaldo = almacenDestino.EmpresaSedeId != periodoSede.EmpresaSedeId ? SiNoConstante.S : SiNoConstante.N;

               EstadoMovimientoAlmacenDTO estDto = estadoMovimientoAlmacenProxy.ObtenerPorCodigo(
                  new EstadoMovimientoAlmacenDTO { Codigo = EstadoMovimientoAlmacenConstante.TRANSITO });
               dto.EstadoMovimientoAlmacenId = estDto.Id;
            }
         }
         else
         {
            MovimientoAlmacenDTO existing = movimientoAlmacenProxy.GetById(new MovimientoAlmacenDTO { MovimientoAlmacenId = dto.Id });
            if (existing == null || existing.Id <= 0)
               throw new Exception("Movimiento no encontrado.");

            if (!AlmacenInternoHelper.UsuarioTieneAccesoAlmacen(ConnStr, existing.AlmacenId, ObtenerUsuarioId(), EsAdministrador()))
               throw new Exception("No tiene autorización sobre este movimiento.");

            dto.PeriodoEmpresaSedeId = existing.PeriodoEmpresaSedeId;
            dto.AlmacenId = existing.AlmacenId;
            dto.TransaccionAlmacenId = existing.TransaccionAlmacenId;
            dto.TipoMovimientoAlmacenId = existing.TipoMovimientoAlmacenId;
            dto.AlmacenDestinoId = existing.AlmacenDestinoId;
            dto.MesContableId = existing.MesContableId;
            dto.ComprobanteId = existing.ComprobanteId;
            dto.TieneGuiaRemision = existing.TieneGuiaRemision;
            dto.GuiaRemisionEnModificacion = existing.GuiaRemisionEnModificacion;
            dto.PersonalAutorizaId = existing.PersonalAutorizaId;
            dto.AfectaSaldo = existing.AfectaSaldo;
            dto.EstadoMovimientoAlmacenId = existing.EstadoMovimientoAlmacenId;
         }

         if (op.Grupo == "I")
         {
            dto.PersonalId = null;
            dto.CentroCostoId = null;
         }
         else if (op.Grupo == "S")
         {
            dto.NumeroOrdenCompra = string.Empty;
            dto.TipoDocumentoComercialId = null;
            dto.SerieDocumento = string.Empty;
            dto.NumeroDocumento = string.Empty;
         }
         else // "T"
         {
            dto.PersonalId = null;
            dto.CentroCostoId = null;
            dto.NumeroOrdenCompra = string.Empty;
            dto.TipoDocumentoComercialId = null;
            dto.SerieDocumento = string.Empty;
            dto.NumeroDocumento = string.Empty;
         }

         dto.NumeroOrdenCompra ??= string.Empty;
         dto.NumeroGuiaRemision ??= string.Empty;
         dto.SerieDocumento ??= string.Empty;
         dto.NumeroDocumento ??= string.Empty;
         dto.Observacion ??= string.Empty;
         if (string.IsNullOrEmpty(dto.TieneGuiaRemision)) dto.TieneGuiaRemision = SiNoConstante.N;
         if (string.IsNullOrEmpty(dto.GuiaRemisionEnModificacion)) dto.GuiaRemisionEnModificacion = SiNoConstante.N;
         if (string.IsNullOrEmpty(dto.AfectaSaldo)) dto.AfectaSaldo = SiNoConstante.S;

         dto.Estado = EstadoConstante.ACTIVO;
         AuditDTO(dto);
         return dto;
      }

      [HttpPost("Eliminar")]
      public ActionResult Eliminar([FromBody] AlmacenInternoViewModel model)
      {
         Logger.InfoStart();
         ResultResponse resultResponse = new();

         try
         {
            MovimientoAlmacenDTO existing = movimientoAlmacenProxy.GetById(
               new MovimientoAlmacenDTO { MovimientoAlmacenId = model.MovimientoAlmacenDTO.MovimientoAlmacenId });
            if (existing == null || existing.Id <= 0)
               throw new Exception("Movimiento no encontrado.");

            if (!AlmacenInternoHelper.UsuarioTieneAccesoAlmacen(ConnStr, existing.AlmacenId, ObtenerUsuarioId(), EsAdministrador()))
               throw new Exception("No tiene autorización para anular movimientos de este almacén.");

            var estMov = existing.EstadoMovimientoAlmacenId > 0
               ? estadoMovimientoAlmacenProxy.GetById(new EstadoMovimientoAlmacenDTO { EstadoMovimientoAlmacenId = existing.EstadoMovimientoAlmacenId })
               : null;
            if (existing.TransaccionAlmacenDTO?.Codigo == TransaccionAlmacenConstante.TRANSFERENCIA_ENTRE_ALMACENES
                && existing.TipoMovimientoAlmacenDTO?.Codigo == TipoMovimientoAlmacenConstante.SALIDA
                && estMov?.Codigo == EstadoMovimientoAlmacenConstante.MOVIMIENTO)
            {
               throw new Exception("No se puede anular una transferencia que ya fue recepcionada en el almacén destino.");
            }

            model.MovimientoAlmacenDTO.DTOState = DTOState.Modified;
            AuditDTO(model.MovimientoAlmacenDTO);
            movimientoAlmacenProxy.Delete(model.MovimientoAlmacenDTO);

            resultResponse.Message = SR.GetString("IV_movimiento_almacen_anulado", existing.Codigo);
         }
         catch (Exception e)
         {
            Logger.Error(e);
            resultResponse.Message = e.Message;
            resultResponse.Success = false;
         }

         Logger.InfoFinish();
         return Json(resultResponse, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
      }

      [HttpPost("RecepcionarTransferencia")]
      public ActionResult RecepcionarTransferencia([FromBody] AlmacenInternoViewModel model)
      {
         Logger.InfoStart();
         ResultResponse resultResponse = new();

         try
         {
            int origenId = model?.MovimientoAlmacenDTO?.MovimientoAlmacenId ?? 0;
            if (origenId <= 0)
               throw new Exception("Seleccione la transferencia pendiente a recepcionar.");

            MovimientoAlmacenDTO origen = movimientoAlmacenProxy.GetById(new MovimientoAlmacenDTO { MovimientoAlmacenId = origenId });
            if (origen == null || origen.Id <= 0 || !origen.AlmacenDestinoId.HasValue)
               throw new Exception("No se encontró la transferencia origen.");

            EstadoMovimientoAlmacenDTO estTransito = estadoMovimientoAlmacenProxy.ObtenerPorCodigo(
               new EstadoMovimientoAlmacenDTO { Codigo = EstadoMovimientoAlmacenConstante.TRANSITO });
            if (origen.Estado != EstadoConstante.ACTIVO || origen.EstadoMovimientoAlmacenId != estTransito.Id)
               throw new Exception("La transferencia ya fue recepcionada o anulada.");

            var periodoSede = ObtenerPeriodoEmpresaSedeDTO(model.ViewModelState?.CID);
            int almacenDestinoId = origen.AlmacenDestinoId.Value;

            if (!AlmacenInternoHelper.UsuarioTieneAccesoAlmacen(ConnStr, almacenDestinoId, ObtenerUsuarioId(), EsAdministrador()))
               throw new Exception("No tiene autorización para recepcionar en el almacén destino.");

            AlmacenDTO destino = almacenProxy.GetById(new AlmacenDTO { AlmacenId = almacenDestinoId });
            if (destino.EmpresaSedeId != periodoSede.EmpresaSedeId)
               throw new Exception("Cambie a la sede correspondiente del almacén destino para recepcionar esta transferencia.");

            AlmacenInternoHelper.AsegurarTransaccionesEstandarInterno(ConnStr, almacenDestinoId, ObtenerUsuarioId());

            TipoMovimientoAlmacenDTO tipoIngreso = tipoMovimientoAlmacenProxy.ObtenerPorCodigo(
               new TipoMovimientoAlmacenDTO { Codigo = TipoMovimientoAlmacenConstante.INGRESO });

            DateTime fechaRecepcion = model.MovimientoAlmacenDTO.Fecha != default
               ? model.MovimientoAlmacenDTO.Fecha
               : DateTime.Today;
            string mesContable = string.Format(StringFormatConstant.DATE_MONTH, fechaRecepcion);
            MesContableDTO mesDto = mesContableProxy.ObtenerPorCodigo(new MesContableDTO { Codigo = mesContable });

            EstadoMovimientoAlmacenDTO estMov = estadoMovimientoAlmacenProxy.ObtenerPorCodigo(
               new EstadoMovimientoAlmacenDTO { Codigo = EstadoMovimientoAlmacenConstante.MOVIMIENTO });

            MovimientoAlmacenDTO recepcionDto = origen;
            recepcionDto.PeriodoEmpresaSedeId = periodoSede.PeriodoEmpresaSedeId;
            recepcionDto.AlmacenId = almacenDestinoId;
            recepcionDto.TipoMovimientoAlmacenId = tipoIngreso.Id;
            recepcionDto.AlmacenDestinoId = null;
            recepcionDto.MovimientoAlmacenReferencialId = origenId;
            recepcionDto.Fecha = fechaRecepcion;
            recepcionDto.MesContableId = mesDto.Id;
            recepcionDto.AfectaSaldo = SiNoConstante.S;
            recepcionDto.EstadoMovimientoAlmacenId = estMov.Id;
            recepcionDto.NumeroOrdenCompra ??= string.Empty;
            recepcionDto.SerieDocumento ??= string.Empty;
            recepcionDto.NumeroDocumento ??= string.Empty;
            recepcionDto.NumeroGuiaRemision ??= string.Empty;
            if (!string.IsNullOrWhiteSpace(model.MovimientoAlmacenDTO.Observacion))
               recepcionDto.Observacion = model.MovimientoAlmacenDTO.Observacion;
            recepcionDto.Observacion ??= string.Empty;
            if (string.IsNullOrEmpty(recepcionDto.TieneGuiaRemision)) recepcionDto.TieneGuiaRemision = SiNoConstante.N;
            if (string.IsNullOrEmpty(recepcionDto.GuiaRemisionEnModificacion)) recepcionDto.GuiaRemisionEnModificacion = SiNoConstante.N;
            recepcionDto.Estado = EstadoConstante.ACTIVO;
            AuditDTO(recepcionDto);

            int newId = movimientoAlmacenProxy.RecepcionarTransferencia(recepcionDto);
            MovimientoAlmacenDTO creado = movimientoAlmacenProxy.GetById(new MovimientoAlmacenDTO { MovimientoAlmacenId = newId });

            resultResponse.Message = $"Transferencia recepcionada correctamente. Ingreso generado: {creado.Codigo}";
            resultResponse.Data = new { creado.Id, creado.Codigo };
         }
         catch (Exception e)
         {
            Logger.Error(e);
            resultResponse.Message = e.Message;
            resultResponse.Success = false;
         }

         Logger.InfoFinish();
         return Json(resultResponse, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
      }

      [HttpPost("ListarMovimientoAlmacenProducto")]
      public ActionResult ListarMovimientoAlmacenProducto(string jsonModel)
      {
         Logger.InfoStart();
         AlmacenInternoViewModel model = JsonSerializer.Deserialize<AlmacenInternoViewModel>(jsonModel);

         model.MovimientoAlmacenProductoDTO.PageSize = 1000;
         model.MovimientoAlmacenProductoDTO.OrderBy = "map.mov_alm_prod_id";
         model.MovimientoAlmacenProductoDTO.Estado = EstadoConstante.ACTIVO;

         try
         {
            List<MovimientoAlmacenProductoDTO> list = movimientoAlmacenProductoProxy.Search(model.MovimientoAlmacenProductoDTO);
            int index = 1;
            var jsonData = new
            {
               total = 1,
               page = 1,
               records = list.Count,
               rows = from f in list.AsEnumerable()
                      select new
                      {
                         id = index++,
                         cell = new
                         {
                            f.MovimientoAlmacenProductoId,
                            f.MovimientoAlmacenId,
                            f.ProductoId,
                            f.ProductoDTO.Codigo,
                            ProductoNombre = f.ProductoDTO.Descripcion,
                            UnidadMedidaNombre = f.ProductoDTO.UnidadMedidaDTO.Abreviatura,
                            f.Descripcion,
                            f.CantidadDocumento,
                            f.PesoNetoDocumento,
                            f.PesoBrutoDocumento,
                            f.Cantidad,
                            f.PesoNeto,
                            f.PesoBruto,
                            f.ValorUnitario,
                            Total = f.ValorUnitario * f.Cantidad,
                            f.RegistroReferencialId,
                            f.Estado,
                            DTOState = DTOState.Unchanged
                         }
                      }
            };

            Logger.InfoFinish();
            return Json(jsonData, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
         }
         catch (Exception e)
         {
            Logger.Error(e);
            throw;
         }
      }

      [HttpPost("GrabarMovimientoAlmacenProducto")]
      public ActionResult GrabarMovimientoAlmacenProducto([FromBody] AlmacenInternoViewModel model)
      {
         Logger.InfoStart();
         ResultResponse resultResponse = new();

         try
         {
            MovimientoAlmacenProductoDTO item = model.MovimientoAlmacenProductoDTO;
            MovimientoAlmacenDTO cab = movimientoAlmacenProxy.GetById(new MovimientoAlmacenDTO { MovimientoAlmacenId = item.MovimientoAlmacenId });
            if (cab == null || cab.Id <= 0)
               throw new Exception("Guarde primero la cabecera del movimiento.");

            if (!AlmacenInternoHelper.UsuarioTieneAccesoAlmacen(ConnStr, cab.AlmacenId, ObtenerUsuarioId(), EsAdministrador()))
               throw new Exception("No tiene autorización sobre este almacén interno.");

            if (item.Cantidad <= 0)
               throw new Exception("La cantidad debe ser mayor a cero.");

            bool esSalida = cab.TipoMovimientoAlmacenDTO?.Codigo == TipoMovimientoAlmacenConstante.SALIDA;
            if (esSalida)
            {
               validarStockDisponibleSalida(cab, item);
            }

            item.Descripcion ??= string.Empty;
            item.Estado = EstadoConstante.ACTIVO;
            AuditDTO(item);

            string messageResourceKey = string.Empty;
            switch (item.DTOState)
            {
               case DTOState.Added:
                  movimientoAlmacenProductoProxy.Insert(item);
                  messageResourceKey = "IV_producto_agregado";
                  break;

               case DTOState.Modified:
                  movimientoAlmacenProductoProxy.Update(item);
                  messageResourceKey = "IV_producto_actualizado";
                  break;
            }

            resultResponse.Message = SR.GetString(messageResourceKey);
         }
         catch (Exception e)
         {
            Logger.Error(e);
            resultResponse.Message = e.Message;
            resultResponse.Success = false;
         }

         Logger.InfoFinish();
         return Json(resultResponse, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
      }

      private void validarStockDisponibleSalida(MovimientoAlmacenDTO cab, MovimientoAlmacenProductoDTO item)
      {
         using var conn = new SqlConnection(ConnStr);
         conn.Open();

         decimal saldoMes = 0;
         using (var cmd = conn.CreateCommand())
         {
            cmd.CommandText = @"
               SELECT ISNULL(SUM(ISNULL(cant_ant, 0) + ISNULL(cant_ing, 0) - ISNULL(cant_sal, 0)), 0)
               FROM dbo.mov_alm_saldo
               WHERE almacen_id = @almacenId
                 AND producto_id = @productoId
                 AND periodo_emp_sede_id = @pesId
                 AND mes_contable_id = @mesId";
            cmd.Parameters.AddWithValue("@almacenId", cab.AlmacenId);
            cmd.Parameters.AddWithValue("@productoId", item.ProductoId);
            cmd.Parameters.AddWithValue("@pesId", cab.PeriodoEmpresaSedeId);
            cmd.Parameters.AddWithValue("@mesId", cab.MesContableId);
            saldoMes = Convert.ToDecimal(cmd.ExecuteScalar());
         }

         decimal cantidadAnteriorLinea = 0;
         if (item.DTOState == DTOState.Modified && item.MovimientoAlmacenProductoId > 0)
         {
            using var cmdPrev = conn.CreateCommand();
            cmdPrev.CommandText = "SELECT ISNULL(cantidad, 0) FROM dbo.mov_alm_prod WHERE mov_alm_prod_id = @id";
            cmdPrev.Parameters.AddWithValue("@id", item.MovimientoAlmacenProductoId);
            object val = cmdPrev.ExecuteScalar();
            if (val != null && val != DBNull.Value)
               cantidadAnteriorLinea = Convert.ToDecimal(val);
         }

         decimal disponibleReal = saldoMes + cantidadAnteriorLinea;
         if (item.Cantidad > disponibleReal)
         {
            throw new Exception($"Stock insuficiente en el almacén para realizar esta salida. Disponible: {disponibleReal:N2}, solicitado: {item.Cantidad:N2}.");
         }
      }

      [HttpPost("EliminarMovimientoAlmacenProducto")]
      public ActionResult EliminarMovimientoAlmacenProducto([FromBody] AlmacenInternoViewModel model)
      {
         Logger.InfoStart();
         ResultResponse resultResponse = new();

         try
         {
            if (model.MovimientoAlmacenProductoDTO.MovimientoAlmacenId > 0)
            {
               MovimientoAlmacenDTO cab = movimientoAlmacenProxy.GetById(
                  new MovimientoAlmacenDTO { MovimientoAlmacenId = model.MovimientoAlmacenProductoDTO.MovimientoAlmacenId });
               if (cab != null && !AlmacenInternoHelper.UsuarioTieneAccesoAlmacen(ConnStr, cab.AlmacenId, ObtenerUsuarioId(), EsAdministrador()))
                  throw new Exception("No tiene autorización para modificar este almacén.");
            }

            model.MovimientoAlmacenProductoDTO.DTOState = DTOState.Modified;
            AuditDTO(model.MovimientoAlmacenProductoDTO);
            movimientoAlmacenProductoProxy.Delete(model.MovimientoAlmacenProductoDTO);

            resultResponse.Message = SR.GetString("IV_producto_anulado");
         }
         catch (Exception e)
         {
            Logger.Error(e);
            resultResponse.Message = e.Message;
            resultResponse.Success = false;
         }

         Logger.InfoFinish();
         return Json(resultResponse, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
      }

      [HttpGet("ImprimirCargoPdf")]
      public ActionResult ImprimirCargoPdf(int id)
      {
         Logger.InfoStart();
         try
         {
            MovimientoAlmacenDTO cab = movimientoAlmacenProxy.GetById(new MovimientoAlmacenDTO { MovimientoAlmacenId = id });
            if (cab == null || cab.Id <= 0)
               throw new Exception("Movimiento no encontrado.");

            int usuarioId = ObtenerUsuarioId();
            bool esAdmin = EsAdministrador();
            bool tieneAcceso = AlmacenInternoHelper.UsuarioTieneAccesoAlmacen(ConnStr, cab.AlmacenId, usuarioId, esAdmin)
               || (cab.AlmacenDestinoId.HasValue && AlmacenInternoHelper.UsuarioTieneAccesoAlmacen(ConnStr, cab.AlmacenDestinoId.Value, usuarioId, esAdmin));

            if (!tieneAcceso)
               throw new Exception("No tiene autorización para descargar el cargo de este almacén.");

            byte[] pdfBytes = AlmacenInternoHelper.GenerarCargoEntregaPdf(ConnStr, id);
            string fileName = $"Cargo_{cab.Codigo}_{DateTime.Now:yyyyMMddHHmm}.pdf";
            Logger.InfoFinish();
            return File(pdfBytes, "application/pdf", fileName);
         }
         catch (Exception e)
         {
            Logger.Error(e);
            return BadRequest(e.Message);
         }
      }

      [Route("ProductoListPopup")]
      [HttpPost("ProductoListPopup")]
      [HttpGet("ProductoListPopup")]
      public IActionResult ProductoListPopup(int? almacenId, bool soloConStock = false, bool esMultiple = false)
      {
         bool isMulti = esMultiple || string.Equals(Request.Query["esMultiple"], "true", StringComparison.OrdinalIgnoreCase);
         ViewBag.AlmacenId = almacenId ?? 0;
         ViewBag.SoloConStock = soloConStock;
         ViewBag.EsMultiple = isMulti;
         return PartialView();
      }

      [HttpPost("ListarProductosMarketing")]
      public ActionResult ListarProductosMarketing(int? almacenId, bool soloConStock, string filtroTexto)
      {
         Logger.InfoStart();
         try
         {
            filtroTexto = (filtroTexto ?? string.Empty).Trim();
            var rows = new List<object>();
            using (var conn = new SqlConnection(ConnStr))
            {
               conn.Open();
               using var cmd = conn.CreateCommand();
               cmd.CommandText = @"
                  SELECT p.producto_id,
                         p.producto AS codigo,
                         p.descripcion,
                         ISNULL(um.abrev, 'UND') AS unidad_medida,
                         ISNULL(fp.nombre, 'CATALOGOS') AS familia_nombre,
                         ISNULL(st.stock_disponible, 0) AS stock_disponible
                  FROM dbo.producto p
                  INNER JOIN dbo.familia_producto fp ON p.familia_producto_id = fp.familia_producto_id
                  LEFT JOIN dbo.unidad_medida um ON p.unidad_medida_id = um.unidad_medida_id
                  OUTER APPLY (
                     SELECT ISNULL(SUM(mas.cant_ant + mas.cant_ing - mas.cant_sal), 0) AS stock_disponible
                     FROM dbo.mov_alm_saldo mas
                     WHERE mas.producto_id = p.producto_id AND (@almacenId = 0 OR mas.almacen_id = @almacenId)
                  ) st
                  WHERE p.estado = 'A'
                    AND (fp.clase_producto_id = 80 OR p.producto LIKE 'INTMKT%')
                    AND (@soloStock = 0 OR ISNULL(st.stock_disponible, 0) > 0)
                    AND (
                          @filtro = ''
                          OR p.producto LIKE '%' + @filtro + '%'
                          OR p.descripcion LIKE '%' + @filtro + '%'
                          OR fp.nombre LIKE '%' + @filtro + '%'
                    )
                  ORDER BY fp.nombre ASC, p.descripcion ASC";
               cmd.Parameters.AddWithValue("@almacenId", almacenId ?? 0);
               cmd.Parameters.AddWithValue("@soloStock", soloConStock ? 1 : 0);
               cmd.Parameters.AddWithValue("@filtro", filtroTexto);

               int idx = 1;
               using var r = cmd.ExecuteReader();
               while (r.Read())
               {
                  int prodId = Convert.ToInt32(r["producto_id"]);
                  string cod = r["codigo"].ToString().Trim();
                  string desc = r["descripcion"].ToString().Trim();
                  string um = r["unidad_medida"].ToString().Trim();
                  string fam = r["familia_nombre"].ToString().Trim();
                  decimal stk = Convert.ToDecimal(r["stock_disponible"]);

                  rows.Add(new
                  {
                     id = idx++,
                     ProductoId = prodId,
                     Codigo = cod,
                     Descripcion = desc,
                     FamiliaNombre = fam,
                     UnidadMedidaNombre = um,
                     Stock = stk,
                     cell = new
                     {
                        ProductoId = prodId,
                        Codigo = cod,
                        Descripcion = desc,
                        FamiliaNombre = fam,
                        UnidadMedidaNombre = um,
                        Stock = stk
                     }
                  });
               }
            }

            Logger.InfoFinish();
            return Json(new { total = 1, page = 1, records = rows.Count, rows }, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
         }
         catch (Exception e)
         {
            Logger.Error(e);
            return Json(new { total = 0, page = 1, records = 0, rows = new List<object>(), error = e.Message }, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
         }
      }
   }
}
