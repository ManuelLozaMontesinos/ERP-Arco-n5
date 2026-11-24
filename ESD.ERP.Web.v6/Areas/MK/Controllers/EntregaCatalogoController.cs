using System.IO;
using ESD.Core;
using ESD.Core.Logging;
using ESD.Core.Service.DTO;
using ESD.Core.Web;
using ESD.ERP.Common;
using ESD.ERP.DTO;
using ESD.ERP.Web.Areas.MK.Models;
using ESD.ERP.Web.Infrastructure;
using Microsoft.AspNetCore.Hosting;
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
   public class EntregaCatalogoController : AuthorizedController
   {
      private readonly IConfiguration configuration;
      private readonly IWebHostEnvironment webHostEnvironment;

      public EntregaCatalogoController(
         IConfiguration configuration,
         IWebHostEnvironment webHostEnvironment
      )
      {
         this.configuration = configuration;
         this.webHostEnvironment = webHostEnvironment;
      }

      private string ConnStr => DatabaseConnectionHelper.GetConnectionString(configuration);

      private static bool TryParseFechaFlexible(string raw, out DateTime result)
      {
         result = DateTime.Today;
         if (string.IsNullOrWhiteSpace(raw)) return false;
         string[] formats = { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "yyyyMMdd", "dd-MM-yyyy", "MM/dd/yyyy" };
         if (DateTime.TryParseExact(raw.Trim(), formats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out result))
            return true;
         return DateTime.TryParse(raw.Trim(), new System.Globalization.CultureInfo("es-PE"), System.Globalization.DateTimeStyles.None, out result);
      }

      [Route("[action]")]
      public IActionResult Index()
      {
         var model = new EntregaCatalogoViewModel();
         var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
         int sedeId = periodoSede.EmpresaSedeId;
         int usuarioId = ObtenerUsuarioId();
         bool esAdmin = EsAdministrador();

         cargarListas(model, sedeId, usuarioId, esAdmin, esFiltro: true);
         model.ReglasFidelizacionList = EntregaCatalogoHelper.ListarReglasFidelizacion(ConnStr);
         model.Dashboard = EntregaCatalogoHelper.ObtenerDashboardGerencial(ConnStr, DateTime.Today.Year, sedeId);
         model.ClientesEnEsperaList = EntregaCatalogoHelper.ListarClientesEnEspera(ConnStr, sedeId);
         model.UniformesList = EntregaCatalogoHelper.ListarEntregasUniformes(ConnStr, sedeId, null);

         // Métricas iniciales
         var result = EntregaCatalogoHelper.ObtenerBandeja(
            ConnStr, sedeId, model.FechaDesde, model.FechaHasta, null, null, null, 1, 1);
         model.TotalEntregadosMes = result.TotalEntregadosMes;
         model.TotalPendientes = result.TotalPendientes;
         model.TotalVentas = result.TotalVentas;
         model.TotalObsequios = result.TotalObsequios;

         return PartialView(model);
      }

      [HttpPost("ListarBandeja")]
      public ActionResult ListarBandeja(string jsonModel)
      {
         Logger.InfoStart();
         try
         {
            var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
            int sedeId = periodoSede.EmpresaSedeId;

            DateTime desde = DateTime.Today.AddDays(-30);
            DateTime hasta = DateTime.Today;
            string filtro = "";
            int? tipoId = null;
            int? estadoId = null;
            int page = 1;
            int pageSize = ObtenerMaximoRegistrosBusqueda();

            if (!string.IsNullOrWhiteSpace(jsonModel))
            {
               try
               {
                  using var doc = JsonDocument.Parse(jsonModel);
                  var root = doc.RootElement;
                  if (root.TryGetProperty("FechaDesde", out var pDesde) && pDesde.ValueKind == JsonValueKind.String)
                  {
                     if (TryParseFechaFlexible(pDesde.GetString(), out var d)) desde = d;
                  }
                  if (root.TryGetProperty("FechaHasta", out var pHasta) && pHasta.ValueKind == JsonValueKind.String)
                  {
                     if (TryParseFechaFlexible(pHasta.GetString(), out var h)) hasta = h;
                  }
                  if (root.TryGetProperty("FiltroTexto", out var pFiltro) && pFiltro.ValueKind == JsonValueKind.String)
                  {
                     filtro = pFiltro.GetString();
                  }
                  if (root.TryGetProperty("FiltroTipoEntregaId", out var pTipo) && pTipo.TryGetInt32(out var tVal) && tVal > 0)
                  {
                     tipoId = tVal;
                  }
                  if (root.TryGetProperty("FiltroEstadoEntregaId", out var pEst) && pEst.TryGetInt32(out var eVal) && eVal > 0)
                  {
                     estadoId = eVal;
                  }
                  if (root.TryGetProperty("page", out var pPage) && pPage.TryGetInt32(out var pg))
                  {
                     page = pg > 0 ? pg : 1;
                  }
                  if (root.TryGetProperty("rows", out var pRows) && pRows.TryGetInt32(out var rw))
                  {
                     pageSize = rw > 0 ? rw : pageSize;
                  }
               }
               catch { }
            }

            var (items, totalRecords, entMes, pend, vtas, obseq) = 
               EntregaCatalogoHelper.ObtenerBandeja(ConnStr, sedeId, desde, hasta, filtro, tipoId, estadoId, page, pageSize);

            int totalPages = totalRecords > 0 ? (int)Math.Ceiling((double)totalRecords / pageSize) : 1;

            var rows = items.Select((it, i) => new
            {
               id = it.EntregaCatalogoId,
               it.EntregaCatalogoId,
               it.Codigo,
               it.MovAlmacenId,
               it.MovAlmacenCodigo,
               it.Fecha,
               it.SedeNombre,
               it.AlmacenNombre,
               it.TipoEntregaId,
               it.TipoEntregaNombre,
               it.EstadoEntregaId,
               it.EstadoEntregaNombre,
               it.EstadoBadge,
               it.ClienteNombre,
               it.ClienteRucDni,
               it.VendedoraNombre,
               it.Comprobante,
               it.TotalUnidades,
               it.ResumenCatalogos,
               it.Observaciones,
               it.UsuarioRegistro,
               it.TierCliente,
               it.TierBadgeColor,
               it.CumpleReglaFidelizacion,
               it.MontoCompraAnual,
               it.MesesRecurrencia,
               cell = new
               {
                  it.EntregaCatalogoId,
                  it.Codigo,
                  it.MovAlmacenId,
                  it.MovAlmacenCodigo,
                  it.Fecha,
                  it.SedeNombre,
                  it.AlmacenNombre,
                  it.TipoEntregaId,
                  it.TipoEntregaNombre,
                  it.EstadoEntregaId,
                  it.EstadoEntregaNombre,
                  it.EstadoBadge,
                  it.ClienteNombre,
                  it.ClienteRucDni,
                  it.VendedoraNombre,
                  it.Comprobante,
                  it.TotalUnidades,
                  it.ResumenCatalogos,
                  it.Observaciones,
                  it.UsuarioRegistro,
                  it.TierCliente,
                  it.TierBadgeColor,
                  it.CumpleReglaFidelizacion,
                  it.MontoCompraAnual,
                  it.MesesRecurrencia
               }
            }).ToList();

            var jsonData = new
            {
               total = totalPages,
               page,
               records = totalRecords,
               rows,
               metrics = new
               {
                  entregadosMes = entMes,
                  pendientes = pend,
                  ventasMes = vtas,
                  obsequiosMes = obseq
               }
            };

            Logger.InfoFinish();
            return Json(jsonData, new JsonSerializerOptions() { PropertyNamingPolicy = null });
         }
         catch (Exception e)
         {
            Logger.Error(e);
            throw;
         }
      }

      [HttpPost("Crear")]
      public ActionResult Crear([FromBody] EntregaCatalogoViewModel model)
      {
         Logger.InfoStart();
         var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
         int sedeId = periodoSede.EmpresaSedeId;
         int usuarioId = ObtenerUsuarioId();
         bool esAdmin = EsAdministrador();

         var viewModel = new EntregaCatalogoViewModel
         {
            EditAction = ViewModelEditAction.New,
            IsNew = true,
            EmpresaSedeId = sedeId,
            FechaEntrega = DateTime.Now,
            TipoEntregaId = 1,
            EstadoEntregaId = 1
         };

         // Preasignar nombre de la vendedora si el usuario está asociado a vendedor
         using (var conn = new SqlConnection(ConnStr))
         {
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
               SELECT TOP 1 v.vendedor_id, p.razon_social
               FROM dbo.vendedor v
               INNER JOIN dbo.proveedor p ON v.proveedor_id = p.proveedor_id
               INNER JOIN dbo.usuario u ON u.usuario_id = @uId
               WHERE v.estado = 'A' AND (p.razon_social LIKE '%' + u.usuario_logon + '%' OR u.nombre_completo LIKE '%' + p.razon_social + '%')";
            cmd.Parameters.AddWithValue("@uId", usuarioId);
            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
               viewModel.VendedorId = Convert.ToInt32(r["vendedor_id"]);
               viewModel.VendedoraNombre = r["razon_social"].ToString().Trim();
            }
         }

         cargarListas(viewModel, sedeId, usuarioId, esAdmin);

         Logger.InfoFinish();
         return PartialView(PartialViewNameConstant.CRUD, viewModel);
      }

      [HttpPost("Editar")]
      public ActionResult Editar([FromBody] EntregaCatalogoViewModel model)
      {
         Logger.InfoStart();
         if (model == null || model.EntregaCatalogoId <= 0)
            return BadRequest("ID no válido");

         var viewModel = EntregaCatalogoHelper.ObtenerPorId(ConnStr, model.EntregaCatalogoId);
         if (viewModel == null)
            return NotFound("Registro no encontrado");

         viewModel.EditAction = ViewModelEditAction.Edit;
         viewModel.IsNew = false;

         var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
         cargarListas(viewModel, viewModel.EmpresaSedeId, ObtenerUsuarioId(), EsAdministrador());

         Logger.InfoFinish();
         return PartialView(PartialViewNameConstant.CRUD, viewModel);
      }

      [HttpPost("Grabar")]
      public ActionResult Grabar([FromBody] EntregaCatalogoViewModel model)
      {
         Logger.InfoStart();
         ResultResponse resultResponse = new();

         try
         {
            if (model.EmpresaSedeId <= 0)
            {
               var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
               model.EmpresaSedeId = periodoSede.EmpresaSedeId;
            }

            var (success, msg, id, codigo) = EntregaCatalogoHelper.Guardar(ConnStr, model, ObtenerUsuarioId());
            resultResponse.Success = success;
            resultResponse.Message = msg;
            resultResponse.Data = new { id, codigo };
         }
         catch (Exception e)
         {
            Logger.Error(e);
            resultResponse.Success = false;
            resultResponse.Message = e.Message;
         }

         Logger.InfoFinish();
         return Json(resultResponse, new JsonSerializerOptions() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
      }

      [HttpPost("CambiarEstado")]
      public ActionResult CambiarEstado([FromBody] EntregaCatalogoViewModel model)
      {
         Logger.InfoStart();
         ResultResponse resultResponse = new();

         try
         {
            var (success, msg) = EntregaCatalogoHelper.CambiarEstado(ConnStr, model.EntregaCatalogoId, model.EstadoEntregaId, ObtenerUsuarioId());
            resultResponse.Success = success;
            resultResponse.Message = msg;
         }
         catch (Exception e)
         {
            Logger.Error(e);
            resultResponse.Success = false;
            resultResponse.Message = e.Message;
         }

         Logger.InfoFinish();
         return Json(resultResponse, new JsonSerializerOptions() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
      }

      [HttpGet("DescargarCargoPdf")]
      public IActionResult DescargarCargoPdf(int id)
      {
         if (id <= 0) return BadRequest("ID no válido");

         try
         {
            byte[] pdfBytes = EntregaCatalogoHelper.GenerarCargoPdf(ConnStr, id, webHostEnvironment.WebRootPath);
            return File(pdfBytes, "application/pdf", $"Cargo_Entrega_{id}.pdf");
         }
         catch (Exception ex)
         {
            return Content("Error al generar PDF: " + ex.Message);
         }
      }

      [HttpGet("ObtenerPerfilCliente")]
      public ActionResult ObtenerPerfilCliente(int clienteId)
      {
         try
         {
            var perfil = EntregaCatalogoHelper.ObtenerPerfilFidelizacionCliente(ConnStr, clienteId);
            return Json(perfil, new JsonSerializerOptions() { PropertyNamingPolicy = null });
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return StatusCode(500, ex.Message);
         }
      }

      [HttpGet("ListarReglas")]
      public ActionResult ListarReglas()
      {
         try
         {
            var reglas = EntregaCatalogoHelper.ListarReglasFidelizacion(ConnStr);
            return Json(new { success = true, data = reglas });
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return Json(new { success = false, message = ex.Message });
         }
      }

      [HttpPost("GuardarRegla")]
      public IActionResult GuardarRegla([FromBody] EntregaCatalogoReglaItem item)
      {
         try
         {
            var (success, message, reglaId) = EntregaCatalogoHelper.GuardarReglaFidelizacion(ConnStr, item, ObtenerUsuarioId());
            return Json(new { success, message, id = reglaId });
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return Json(new { success = false, message = ex.Message });
         }
      }

      [HttpPost("EliminarRegla")]
      public IActionResult EliminarRegla([FromBody] JsonElement body)
      {
         try
         {
            int reglaId = 0;
            if (body.TryGetProperty("id", out var pId) && pId.TryGetInt32(out var idVal)) reglaId = idVal;
            else if (body.TryGetProperty("reglaId", out var pRId) && pRId.TryGetInt32(out var rVal)) reglaId = rVal;

            var (success, message) = EntregaCatalogoHelper.EliminarReglaFidelizacion(ConnStr, reglaId, ObtenerUsuarioId());
            return Json(new { success, message });
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return Json(new { success = false, message = ex.Message });
         }
      }

      [HttpGet("BuscarClientes")]
      public JsonResult BuscarClientes(string term)
      {
         var list = EntregaCatalogoHelper.BuscarClientes(ConnStr, term ?? "");
         return Json(list);
      }

      [HttpGet("ObtenerCatalogosDisponibles")]
      public JsonResult ObtenerCatalogosDisponibles(int almacenId)
      {
         var list = EntregaCatalogoHelper.ObtenerCatalogosDisponibles(ConnStr, almacenId);
         return Json(list);
      }

            // =========================================================================
      // FASE 3: DASHBOARD GERENCIAL (BI) Y CLIENTES EN ESPERA (BACKORDER)
      // =========================================================================

      [HttpGet("ObtenerDashboard")]
      public IActionResult ObtenerDashboard(int? anio, int? sedeId)
      {
         try
         {
            int anioActual = anio.HasValue && anio.Value > 2000 ? anio.Value : DateTime.Today.Year;
            int sedeFiltro = sedeId.HasValue ? sedeId.Value : ObtenerPeriodoEmpresaSedeDTO().EmpresaSedeId;

            var data = EntregaCatalogoHelper.ObtenerDashboardGerencial(ConnStr, anioActual, sedeFiltro);
            return Json(new { success = true, data });
         }
         catch (Exception ex)
         {
            return Json(new { success = false, message = ex.Message });
         }
      }

      [HttpGet("ListarClientesEspera")]
      public IActionResult ListarClientesEspera(int? sedeId)
      {
         try
         {
            int? sedeFiltro = sedeId.HasValue
               ? (sedeId.Value > 0 ? sedeId.Value : (int?)null)
               : ObtenerPeriodoEmpresaSedeDTO().EmpresaSedeId;
            var list = EntregaCatalogoHelper.ListarClientesEnEspera(ConnStr, sedeFiltro);
            return Json(new { success = true, data = list });
         }
         catch (Exception ex)
         {
            return Json(new { success = false, message = ex.Message });
         }
      }

      [HttpPost("AtenderClienteEspera")]
      public IActionResult AtenderClienteEspera([FromBody] JsonElement body)
      {
         try
         {
            int entregaId = 0;
            if (body.TryGetProperty("id", out var pId) && pId.TryGetInt32(out var idVal))
            {
               entregaId = idVal;
            }
            if (entregaId <= 0) return Json(new { success = false, message = "ID de entrega inválido." });

            var res = EntregaCatalogoHelper.AtenderClienteEnEspera(ConnStr, entregaId, ObtenerUsuarioId());
            return Json(new { success = res.Success, message = res.Message });
         }
         catch (Exception ex)
         {
            return Json(new { success = false, message = ex.Message });
         }
      }

      // =========================================================================
      // FASE 4: EXPORTACIÓN A EXCEL NATIVO PROFESIONAL (EPPlus)
      // =========================================================================

      [HttpGet("ExportarExcel")]
      public IActionResult ExportarExcel(string fechaDesde, string fechaHasta, string filtroTexto, int? tipoId, int? estadoId)
      {
         try
         {
            var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
            int sedeId = periodoSede.EmpresaSedeId;

            DateTime desde = DateTime.Today.AddDays(-30);
            DateTime hasta = DateTime.Today;

            if (!string.IsNullOrWhiteSpace(fechaDesde) && TryParseFechaFlexible(fechaDesde, out var d)) desde = d;
            if (!string.IsNullOrWhiteSpace(fechaHasta) && TryParseFechaFlexible(fechaHasta, out var h)) hasta = h;

            byte[] bytes = EntregaCatalogoHelper.GenerarExcelBandeja(
               ConnStr, sedeId, desde, hasta, filtroTexto, tipoId, estadoId);

            string fileName = $"Reporte_Entregas_Catalogos_Arco_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return BadRequest("Error al generar archivo Excel: " + ex.Message);
         }
      }

      // =========================================================================
      // FASE 4: CONTROL MATRICIAL DE UNIFORMES Y EPPS
      // =========================================================================

      [HttpGet("ListarUniformes")]
      public IActionResult ListarUniformes(string filtro, int? sedeId)
      {
         try
         {
            int? sedeFiltro = sedeId.HasValue
               ? (sedeId.Value > 0 ? sedeId.Value : (int?)null)
               : ObtenerPeriodoEmpresaSedeDTO().EmpresaSedeId;
            var list = EntregaCatalogoHelper.ListarEntregasUniformes(ConnStr, sedeFiltro, filtro);
            return Json(new { success = true, data = list });
         }
         catch (Exception ex)
         {
            return Json(new { success = false, message = ex.Message });
         }
      }

      [HttpPost("GuardarUniforme")]
      public IActionResult GuardarUniforme([FromBody] EntregaUniformeItem item)
      {
         try
         {
            if (item == null) return Json(new { success = false, message = "Datos del formulario incompletos." });
            if (string.IsNullOrWhiteSpace(item.ColaboradorNombre)) return Json(new { success = false, message = "Debe indicar el nombre del colaborador." });
            if (string.IsNullOrWhiteSpace(item.DescripcionArticulo)) return Json(new { success = false, message = "Debe indicar la descripción del uniforme o EPP." });

            int sedeId = ObtenerPeriodoEmpresaSedeDTO().EmpresaSedeId;
            var res = EntregaCatalogoHelper.GuardarEntregaUniforme(ConnStr, item, ObtenerUsuarioId(), sedeId);
            return Json(new { success = res.Success, message = res.Message, codigo = res.Codigo });
         }
         catch (Exception ex)
         {
            return Json(new { success = false, message = ex.Message });
         }
      }

      [HttpPost("EliminarUniforme")]
      public IActionResult EliminarUniforme([FromBody] JsonElement body)
      {
         try
         {
            int id = 0;
            if (body.TryGetProperty("id", out var pId) && pId.TryGetInt32(out var idVal)) id = idVal;
            else if (body.TryGetProperty("entregaUniformeId", out var pUId) && pUId.TryGetInt32(out var uVal)) id = uVal;

            var (success, message) = EntregaCatalogoHelper.EliminarEntregaUniforme(ConnStr, id, ObtenerUsuarioId());
            return Json(new { success, message });
         }
         catch (Exception ex)
         {
            return Json(new { success = false, message = ex.Message });
         }
      }

      [HttpGet("BuscarColaboradores")]
      public IActionResult BuscarColaboradores(string term)
      {
         try
         {
            var list = EntregaCatalogoHelper.BuscarColaboradores(ConnStr, term ?? "");
            return Json(list);
         }
         catch (Exception ex)
         {
            return Json(new { error = ex.Message });
         }
      }

      
      [HttpGet("DescargarInformeEjecutivoPdf")]
      public IActionResult DescargarInformeEjecutivoPdf()
      {
         try
         {
            byte[] bytes = EntregaCatalogoHelper.GenerarInformeEjecutivoPdf();
            string fileName = $"Informe_Ejecutivo_Modulo_Catalogos_Marketing_ERP_Arco_{DateTime.Now:yyyyMMdd}.pdf";
            return File(bytes, "application/pdf", fileName);
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return BadRequest("Error al generar PDF ejecutivo: " + ex.Message);
         }
      }
      private void cargarListas(EntregaCatalogoViewModel model, int sedeId, int usuarioId, bool esAdmin, bool esFiltro = false)
      {
         var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
         int empresaId = periodoSede.EmpresaSedeDTO.EmpresaId;

         using var conn = new SqlConnection(ConnStr);
         conn.Open();

         // 1. Almacenes Internos autorizados para esta sede
         var autorizados = AlmacenInternoHelper.ObtenerAlmacenesInternosAutorizados(ConnStr, empresaId, sedeId, usuarioId, esAdmin);
         model.AlmacenesList = autorizados.Select(a => new SelectListItem
         {
            Value = a.AlmacenId.ToString(),
            Text = $"{a.SedeNombre} - {a.Nombre}",
            Selected = model.AlmacenId == a.AlmacenId
         }).ToList();

         if (model.AlmacenId <= 0 && model.AlmacenesList.Count > 0)
         {
            model.AlmacenId = Convert.ToInt32(model.AlmacenesList[0].Value);
            model.AlmacenesList[0].Selected = true;
         }

         // 2. Tipos de Entrega
         model.TiposEntregaList = new List<SelectListItem>();
         if (esFiltro)
         {
            model.TiposEntregaList.Add(new SelectListItem { Value = "", Text = "-- Todas las Modalidades --", Selected = true });
         }
         using (var cmdTipo = conn.CreateCommand())
         {
            cmdTipo.CommandText = "SELECT tipo_entrega_id, nombre FROM dbo.entrega_catalogo_tipo WHERE estado = 'A' ORDER BY tipo_entrega_id ASC";
            using var rTipo = cmdTipo.ExecuteReader();
            while (rTipo.Read())
            {
               int tId = Convert.ToInt32(rTipo["tipo_entrega_id"]);
               model.TiposEntregaList.Add(new SelectListItem
               {
                  Value = tId.ToString(),
                  Text = rTipo["nombre"].ToString(),
                  Selected = !esFiltro && model.TipoEntregaId == tId
               });
            }
         }

         // 3. Estados de Entrega
         model.EstadosEntregaList = new List<SelectListItem>();
         if (esFiltro)
         {
            model.EstadosEntregaList.Add(new SelectListItem { Value = "", Text = "-- Todos los Estados --", Selected = true });
         }
         using (var cmdEst = conn.CreateCommand())
         {
            cmdEst.CommandText = "SELECT estado_entrega_id, nombre FROM dbo.entrega_catalogo_estado WHERE estado = 'A' ORDER BY estado_entrega_id ASC";
            using var rEst = cmdEst.ExecuteReader();
            while (rEst.Read())
            {
               int eId = Convert.ToInt32(rEst["estado_entrega_id"]);
               model.EstadosEntregaList.Add(new SelectListItem
               {
                  Value = eId.ToString(),
                  Text = rEst["nombre"].ToString(),
                  Selected = !esFiltro && model.EstadoEntregaId == eId
               });
            }
         }

         // 4. Vendedores
         model.VendedoresList = new List<SelectListItem>
         {
            new SelectListItem { Value = "", Text = "-- Seleccionar Vendedora --" }
         };
         using (var cmdVend = conn.CreateCommand())
         {
            cmdVend.CommandText = @"
               SELECT v.vendedor_id, p.razon_social
               FROM dbo.vendedor v
               INNER JOIN dbo.proveedor p ON v.proveedor_id = p.proveedor_id
               WHERE v.estado = 'A'
               ORDER BY p.razon_social ASC";
            using var rVend = cmdVend.ExecuteReader();
            while (rVend.Read())
            {
               int vId = Convert.ToInt32(rVend["vendedor_id"]);
               model.VendedoresList.Add(new SelectListItem
               {
                  Value = vId.ToString(),
                  Text = rVend["razon_social"].ToString().Trim(),
                  Selected = model.VendedorId == vId
               });
            }
         }

         // 5. Catálogos disponibles (tipados con código, descripción y stock real)
         var catsTipados = EntregaCatalogoHelper.ObtenerCatalogosDisponiblesTipados(ConnStr, model.AlmacenId);
         model.CatalogosDisponiblesList = catsTipados;
         model.CatalogosList = catsTipados.Select(d => new SelectListItem
         {
            Value = d.ProductoId.ToString(),
            Text = $"{d.Codigo} - {d.Descripcion} (Stock: {d.StockDisponible})"
         }).ToList();
      }
   }
}
