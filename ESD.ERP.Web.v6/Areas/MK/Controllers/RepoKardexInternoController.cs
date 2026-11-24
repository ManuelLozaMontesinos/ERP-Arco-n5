using ESD.Core;
using ESD.Core.Logging;
using ESD.Core.Web;
using ESD.ERP.Common;
using ESD.ERP.DTO;
using ESD.ERP.Web.Areas.IV.Models;
using ESD.ERP.Web.Infrastructure;
using ESD.ERP.WebApiProxy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace ESD.ERP.Web.Areas.MK.Controllers
{
   [Area("MK")]
   [Route("[controller]")]
   public class RepoKardexInternoController : AuthorizedController
   {
      private readonly IAlmacenProxy almacenProxy;
      private readonly IMesProxy mesProxy;
      private readonly AppHelper appHelper;
      private readonly IConfiguration configuration;

      public RepoKardexInternoController(
         IAlmacenProxy almacenProxy,
         IMesProxy mesProxy,
         AppHelper appHelper,
         IConfiguration configuration
         )
      {
         this.almacenProxy = almacenProxy;
         this.mesProxy = mesProxy;
         this.appHelper = appHelper;
         this.configuration = configuration;
      }

      private string ConnStr => DatabaseConnectionHelper.GetConnectionString(configuration);

      [Route("[action]")]
      public IActionResult Index()
      {
         ReporteGenViewModel reporteGenViewModel = new()
         {
            Title = "Kardex de Unidades",
            Fecha = DateTime.Today
         };

         PeriodoEmpresaSedeDTO periodoEmpresaSedeDTO = ObtenerPeriodoEmpresaSedeDTO();
         int empresaId = periodoEmpresaSedeDTO.EmpresaSedeDTO.EmpresaId;
         int usuarioId = ObtenerUsuarioId();
         bool esAdmin = EsAdministrador();

         var autorizados = AlmacenInternoHelper.ObtenerAlmacenesInternosAutorizados(ConnStr, empresaId, null, usuarioId, esAdmin);
         reporteGenViewModel.AlmacenList = WebHelper.ToSelectListItem(
            autorizados,
            x => x.AlmacenId.ToString(),
            x => $"{x.SedeNombre} - {x.Nombre}",
            SelectListFirstOptionType.Select);

         List<MesDTO> mesDTOList = mesProxy.Search(new MesDTO()
         {
            OrderBy = "m.mes",
            Estado = EstadoConstante.ACTIVO,
         });

         reporteGenViewModel.MesList = WebHelper.ToSelectListItem(mesDTOList, x => x.Id.ToString(), x => x.Nombre, SelectListFirstOptionType.Select);

         string mesActualCod = DateTime.Today.ToString("MM");
         var mesActual = mesDTOList.FirstOrDefault(x => x.Codigo == mesActualCod) ?? mesDTOList.LastOrDefault();
         if (mesActual != null)
         {
            WebHelper.SelectedListItemSetValue(reporteGenViewModel.MesList, mesActual.Id);
         }

         return PartialView(reporteGenViewModel);
      }

      [HttpGet("ReportTo")]
      public FileContentResult ReportTo(string format, string cid, string almacenId, string anual, string mesId, string fecha, string productoId)
      {
         int usuarioId = ObtenerUsuarioId();
         bool esAdmin = EsAdministrador();
         if (int.TryParse(almacenId, out int aId) && aId > 0)
         {
            if (!AlmacenInternoHelper.UsuarioTieneAccesoAlmacen(ConnStr, aId, usuarioId, esAdmin))
               return null;
         }

         Dictionary<string, string> parameters = obtenerParametrosReporte(cid, almacenId, anual, mesId, fecha, productoId);

         string reportName = string.Empty;
         string dataName = string.Empty;

         if (anual == SiNoConstante.N)
         {
            reportName = string.IsNullOrEmpty(mesId) ? "LG_KardexUnidadFecha" : "LG_KardexUnidadMensual";
            dataName = string.IsNullOrEmpty(mesId) ? "sp_rptiv_kardexUnidadFecha" : "sp_rptiv_kardexUnidadMensual";
         }
         else
         {
            reportName = "LG_KardexUnidadAnual";
            dataName = "sp_rptiv_kardexUnidadAnual";
         }

         string downloadFileName = reportName;

         FileContentResult fileContentResult = null;
         switch (format)
         {
            case ReportFormatConstant.PDF:
               fileContentResult = appHelper.ReportToPdf(reportName, parameters, downloadFileName);
               break;

            case ReportFormatConstant.EXCEL:
               fileContentResult = appHelper.ReportToExcel(reportName, parameters, downloadFileName);
               break;

            case ReportFormatConstant.EXCELDATA:
               fileContentResult = appHelper.ReportToExcelData(dataName, parameters, downloadFileName);
               break;
         }

         return fileContentResult;
      }

      private Dictionary<string, string> obtenerParametrosReporte(string cid, string almacenId, string anual, string mesId, string fecha, string productoId)
      {
         PeriodoEmpresaSedeDTO periodoEmpresaSedeDTO = ObtenerPeriodoEmpresaSedeDTO(cid);

         Dictionary<string, string> parameters = new()
         {
            { "periodoId", periodoEmpresaSedeDTO.PeriodoId.ToString() },
            { "almacenId", almacenId }
         };

         if (!string.IsNullOrEmpty(mesId))
         {
            MesDTO mesDTO = mesProxy.GetById(new MesDTO() { MesId = Convert.ToInt32(mesId) });
            parameters.Add("mes", mesDTO.Codigo);
         }

         if (!string.IsNullOrEmpty(fecha))
         {
            DateTime date = Convert.ToDateTime(fecha);
            fecha = string.Format(StringFormatConstant.DATE_ISO, date);
            parameters.Add("fecha", fecha);
         }

         if (!string.IsNullOrEmpty(productoId))
            parameters.Add("productoId", productoId);

         return parameters;
      }

      [HttpPost("ListarBandeja")]
      public ActionResult ListarBandeja(
         int? almacenId,
         string modo,
         string anual,
         int? mesId,
         string fecha,
         int? productoId,
         string productoCodigos,
         string cid)
      {
         Logger.InfoStart();

         try
         {
            if (!almacenId.HasValue || almacenId.Value <= 0)
            {
               return Json(new { total = 0, page = 1, records = 0, rows = new List<object>() });
            }

            int usuarioId = ObtenerUsuarioId();
            bool esAdmin = EsAdministrador();
            if (!AlmacenInternoHelper.UsuarioTieneAccesoAlmacen(ConnStr, almacenId.Value, usuarioId, esAdmin))
            {
               return Json(new { total = 0, page = 1, records = 0, rows = new List<object>(), error = "No tiene autorización para consultar este almacén interno." });
            }

            PeriodoEmpresaSedeDTO periodoEmpresaSedeDTO = null;
            try
            {
               periodoEmpresaSedeDTO = !string.IsNullOrWhiteSpace(cid)
                  ? ObtenerPeriodoEmpresaSedeDTO(cid)
                  : ObtenerPeriodoEmpresaSedeDTO();
            }
            catch { }

            int periodoId = periodoEmpresaSedeDTO?.PeriodoId ?? 0;
            if (periodoId <= 0)
            {
               try { periodoId = ObtenerPeriodoDTO()?.PeriodoId ?? 0; } catch { }
            }

            if (periodoId <= 0)
            {
               using SqlConnection connP = new(ConnStr);
               connP.Open();
               using SqlCommand cmdP = connP.CreateCommand();
               cmdP.CommandText = "SELECT TOP 1 periodo_id FROM periodo WHERE estado = 'A' ORDER BY periodo DESC";
               object pObj = cmdP.ExecuteScalar();
               if (pObj != null && pObj != DBNull.Value)
                  periodoId = Convert.ToInt32(pObj);
            }

            bool esAnual = string.Equals(modo, "ANUAL", StringComparison.OrdinalIgnoreCase)
                           || string.Equals(anual, SiNoConstante.S, StringComparison.OrdinalIgnoreCase);
            bool esDia = string.Equals(modo, "DIA", StringComparison.OrdinalIgnoreCase)
                         || (!esAnual && (!mesId.HasValue || mesId.Value <= 0) && !string.IsNullOrWhiteSpace(fecha));

            HashSet<string> codigosFiltrar = null;
            if (!string.IsNullOrWhiteSpace(productoCodigos))
            {
               var split = productoCodigos.Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
                                          .Select(x => x.Trim())
                                          .Where(x => !string.IsNullOrEmpty(x));
               codigosFiltrar = new HashSet<string>(split, StringComparer.OrdinalIgnoreCase);
            }

            // Si hay múltiples productos seleccionados, pasamos DBNull a la SP para obtener todos y luego filtrar en memoria
            object sqlProductoId = DBNull.Value;
            if (codigosFiltrar != null && codigosFiltrar.Count == 1 && productoId.HasValue && productoId.Value > 0)
            {
               sqlProductoId = productoId.Value;
            }
            else if ((codigosFiltrar == null || codigosFiltrar.Count == 0) && productoId.HasValue && productoId.Value > 0)
            {
               sqlProductoId = productoId.Value;
            }

            string spName;
            List<SqlParameter> sqlParams = new()
            {
               new SqlParameter("@periodoId", SqlDbType.Int) { Value = periodoId },
               new SqlParameter("@almacenId", SqlDbType.Int) { Value = almacenId.Value }
            };

            if (esAnual)
            {
               spName = "sp_rptiv_kardexUnidadAnual";
               sqlParams.Add(new SqlParameter("@productoId", SqlDbType.Int) { Value = sqlProductoId });
            }
            else if (esDia)
            {
               spName = "sp_rptiv_kardexUnidadFecha";
               DateTime date;
               string[] dateFormats = { "d/M/yyyy", "dd/MM/yyyy", "yyyy-MM-dd", "yyyyMMdd", "M/d/yyyy", "MM/dd/yyyy" };
               if (!DateTime.TryParseExact(fecha?.Trim(), dateFormats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out date)
                   && !DateTime.TryParse(fecha?.Trim(), new System.Globalization.CultureInfo("es-PE"), System.Globalization.DateTimeStyles.None, out date))
               {
                  date = Convert.ToDateTime(fecha);
               }
               string fechaIso = date.ToString("yyyyMMdd");
               sqlParams.Add(new SqlParameter("@fecha", SqlDbType.VarChar, 10) { Value = fechaIso });
               sqlParams.Add(new SqlParameter("@productoId", SqlDbType.Int) { Value = sqlProductoId });
            }
            else
            {
               spName = "sp_rptiv_kardexUnidadMensual";
               string mesCodigo = (mesId.HasValue && mesId.Value > 0)
                  ? mesId.Value.ToString("D2")
                  : "01";

               sqlParams.Add(new SqlParameter("@mes", SqlDbType.Char, 2) { Value = mesCodigo });
               sqlParams.Add(new SqlParameter("@productoId", SqlDbType.Int) { Value = sqlProductoId });
            }

            Logger.Info($"RepoKardexInterno.ListarBandeja => SP: {spName}, PeriodoId: {periodoId}, AlmacenId: {almacenId}, MesId: {mesId}, ProductoId: {productoId}, ProductoCodigos: {productoCodigos}");

            List<KardexItemRow> lista = new();

            using (SqlConnection conn = new(ConnStr))
            {
               conn.Open();
               using SqlCommand cmd = conn.CreateCommand();
               cmd.CommandType = CommandType.StoredProcedure;
               cmd.CommandText = spName;
               cmd.CommandTimeout = 120;
               cmd.Parameters.AddRange(sqlParams.ToArray());

               using SqlDataReader reader = cmd.ExecuteReader();
               while (reader.Read())
               {
                  lista.Add(new KardexItemRow
                  {
                     Fecha = reader["fecha"] != DBNull.Value ? Convert.ToDateTime(reader["fecha"]) : null,
                     NroOperacion = reader["nro_operacion"] != DBNull.Value ? reader["nro_operacion"].ToString().Trim() : string.Empty,
                     Transaccion = reader["transaccion_almacen"] != DBNull.Value ? reader["transaccion_almacen"].ToString().Trim() : string.Empty,
                     GuiaRemision = reader["nro_guia_rem"] != DBNull.Value ? reader["nro_guia_rem"].ToString().Trim() : string.Empty,
                     DocReferencia = reader["nro_docu_adic"] != DBNull.Value ? reader["nro_docu_adic"].ToString().Trim() : string.Empty,
                     TipoMovimiento = reader["tipo_movimiento"] != DBNull.Value ? reader["tipo_movimiento"].ToString().Trim() : string.Empty,
                     Producto = reader["producto"] != DBNull.Value ? reader["producto"].ToString().Trim() : string.Empty,
                     ProductoNombre = reader["producto_nombre"] != DBNull.Value ? reader["producto_nombre"].ToString().Trim() : string.Empty,
                     UnidadMedida = reader["unidad_medida"] != DBNull.Value ? reader["unidad_medida"].ToString().Trim() : string.Empty,
                     Detalle = reader["descripcion"] != DBNull.Value ? reader["descripcion"].ToString().Trim() : string.Empty,
                     CantIngreso = reader["cant_ingreso"] != DBNull.Value ? Convert.ToDecimal(reader["cant_ingreso"]) : 0,
                     CantSalida = reader["cant_salida"] != DBNull.Value ? Convert.ToDecimal(reader["cant_salida"]) : 0,
                     CantSaldoRaw = reader["cant_saldo"] != DBNull.Value ? Convert.ToDecimal(reader["cant_saldo"]) : 0,
                     OrdenRegistro = reader["orden_registro"] != DBNull.Value ? Convert.ToInt32(reader["orden_registro"]) : 1
                  });
               }
            }

            Logger.Info($"RepoKardexInterno.ListarBandeja => Filas obtenidas de BD: {lista.Count}");

            // Filtrar exclusivamente artículos pertenecientes a Marketing (INTMKT)
            lista = lista.Where(x => x.Producto.StartsWith("INTMKT", StringComparison.OrdinalIgnoreCase)).ToList();

            if (codigosFiltrar != null && codigosFiltrar.Count > 0)
            {
               lista = lista.Where(x => codigosFiltrar.Contains(x.Producto)).ToList();
               Logger.Info($"RepoKardexInterno.ListarBandeja => Filas filtradas por {codigosFiltrar.Count} productos: {lista.Count}");
            }

            // Cálculo correlativo de saldo acumulado agrupado por producto
            string currentProd = null;
            decimal runningSaldo = 0;

            foreach (var item in lista)
            {
               if (!string.Equals(item.Producto, currentProd, StringComparison.OrdinalIgnoreCase))
               {
                  currentProd = item.Producto;
                  runningSaldo = 0;
               }

               if (item.OrdenRegistro == 0)
               {
                  runningSaldo = item.CantSaldoRaw;
               }
               else
               {
                  runningSaldo += (item.CantIngreso - item.CantSalida);
               }

               item.CantSaldoCalculado = runningSaldo;
            }

            int index = 1;
            List<object> rows = new();
            var productosAgrupados = lista.GroupBy(x => x.Producto);

            foreach (var grupo in productosAgrupados)
            {
               var primerItem = grupo.First();

               // Fila Encabezado de Producto (Código | Nombre | U.M.)
               rows.Add(new
               {
                  id = index++,
                  Fecha = primerItem.Producto,
                  NroOperacion = string.Empty,
                  Transaccion = primerItem.ProductoNombre,
                  GuiaRemision = string.Empty,
                  UnidadMedida = primerItem.UnidadMedida,
                  DocReferencia = string.Empty,
                  Detalle = string.Empty,
                  CantIngreso = (decimal?)null,
                  CantSalida = (decimal?)null,
                  CantSaldo = (decimal?)null,
                  TipoFila = "HEADER",
                  OrdenRegistro = -1,
                  Producto = primerItem.Producto
               });

               // Filas de Movimiento (incluyendo Saldo Inicial)
               foreach (var m in grupo)
               {
                  string fechaStr = m.Fecha.HasValue ? m.Fecha.Value.ToString("dd/MM/yyyy") : string.Empty;
                  decimal? cantIng = (m.OrdenRegistro == 0 || m.CantIngreso > 0) ? (decimal?)m.CantIngreso : null;
                  decimal? cantSal = (m.OrdenRegistro == 0 || m.CantSalida > 0) ? (decimal?)m.CantSalida : null;

                  rows.Add(new
                  {
                     id = index++,
                     Fecha = fechaStr,
                     NroOperacion = m.NroOperacion,
                     Transaccion = m.Transaccion,
                     GuiaRemision = m.GuiaRemision,
                     UnidadMedida = string.Empty,
                     DocReferencia = m.DocReferencia,
                     Detalle = m.Detalle,
                     CantIngreso = cantIng,
                     CantSalida = cantSal,
                     CantSaldo = (decimal?)m.CantSaldoCalculado,
                     TipoFila = "DETAIL",
                     OrdenRegistro = m.OrdenRegistro,
                     Producto = m.Producto
                  });
               }

               // Fila de Total de Producto (TOTAL | Sum(Ingreso) | Sum(Salida))
               decimal totIng = grupo.Where(x => x.OrdenRegistro > 0).Sum(x => x.CantIngreso);
               decimal totSal = grupo.Where(x => x.OrdenRegistro > 0).Sum(x => x.CantSalida);
               decimal saldoFin = grupo.Last().CantSaldoCalculado;

               rows.Add(new
               {
                  id = index++,
                  Fecha = string.Empty,
                  NroOperacion = string.Empty,
                  Transaccion = string.Empty,
                  GuiaRemision = string.Empty,
                  UnidadMedida = string.Empty,
                  DocReferencia = string.Empty,
                  Detalle = "TOTAL",
                  CantIngreso = (decimal?)totIng,
                  CantSalida = (decimal?)totSal,
                  CantSaldo = (decimal?)saldoFin,
                  TipoFila = "TOTAL",
                  OrdenRegistro = 999,
                  Producto = primerItem.Producto
               });
            }

            int totalItems = productosAgrupados.Count();
            decimal totalIngresosGlobal = lista.Where(x => x.OrdenRegistro > 0).Sum(x => x.CantIngreso);
            decimal totalSalidasGlobal = lista.Where(x => x.OrdenRegistro > 0).Sum(x => x.CantSalida);
            decimal saldoNetoGlobal = totalIngresosGlobal - totalSalidasGlobal;

            var jsonData = new
            {
               total = 1,
               page = 1,
               records = rows.Count,
               kpiItems = totalItems,
               kpiIngresos = totalIngresosGlobal,
               kpiSalidas = totalSalidasGlobal,
               kpiNeto = saldoNetoGlobal,
               rows
            };

            Logger.Info($"RepoKardexInterno.ListarBandeja => Filas enviadas al cliente: {rows.Count}");
            Logger.InfoFinish();
            return Json(jsonData, new System.Text.Json.JsonSerializerOptions() { PropertyNamingPolicy = null });
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return Json(new
            {
               total = 0,
               page = 1,
               records = 0,
               rows = new List<object>(),
               error = ex.Message
            });
         }
      }

      private class KardexItemRow
      {
         public DateTime? Fecha { get; set; }
         public string NroOperacion { get; set; }
         public string Transaccion { get; set; }
         public string GuiaRemision { get; set; }
         public string DocReferencia { get; set; }
         public string TipoMovimiento { get; set; }
         public string Producto { get; set; }
         public string ProductoNombre { get; set; }
         public string UnidadMedida { get; set; }
         public string Detalle { get; set; }
         public decimal CantIngreso { get; set; }
         public decimal CantSalida { get; set; }
         public decimal CantSaldoRaw { get; set; }
         public decimal CantSaldoCalculado { get; set; }
         public int OrdenRegistro { get; set; }
      }
   }
}
