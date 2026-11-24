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
   public class RepoSaldoInternoController : AuthorizedController
   {
      private readonly IAlmacenProxy almacenProxy;
      private readonly IMesContableProxy mesContableProxy;
      private readonly AppHelper appHelper;
      private readonly IConfiguration configuration;

      public RepoSaldoInternoController(
         IAlmacenProxy almacenProxy,
         IMesContableProxy mesContableProxy,
         AppHelper appHelper,
         IConfiguration configuration
         )
      {
         this.almacenProxy = almacenProxy;
         this.mesContableProxy = mesContableProxy;
         this.appHelper = appHelper;
         this.configuration = configuration;
      }

      private string ConnStr => DatabaseConnectionHelper.GetConnectionString(configuration);

      [Route("[action]")]
      public IActionResult Index()
      {
         ReporteGenViewModel reporteGenViewModel = new()
         {
            Title = "Saldo de Unidades",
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

         List<MesContableDTO> mesContableDTOList = mesContableProxy.Search(new MesContableDTO()
         {
            OrderBy = "mc.mes_contable",
            NotMesContableList = new List<string>() { MesContableConstante.APERTURA, MesContableConstante.CIERRE },
            Estado = EstadoConstante.ACTIVO,
         });

         reporteGenViewModel.MesList = WebHelper.ToSelectListItem(mesContableDTOList, x => x.Id.ToString(), x => x.Nombre,
            SelectListFirstOptionType.Select);

         string mesActualCod = DateTime.Today.ToString("MM");
         var mesActual = mesContableDTOList.FirstOrDefault(x => x.Codigo == mesActualCod) ?? mesContableDTOList.LastOrDefault();
         if (mesActual != null)
         {
            WebHelper.SelectedListItemSetValue(reporteGenViewModel.MesList, mesActual.Id);
         }

         return PartialView(reporteGenViewModel);
      }

      [HttpGet("ReportTo")]
      public FileContentResult ReportTo(string format, string cid, string tipoReporte, string almacenId, string mesId, string fecha, 
         string productoId, string incluirReserva)
      {
         int usuarioId = ObtenerUsuarioId();
         bool esAdmin = EsAdministrador();
         if (int.TryParse(almacenId, out int aId) && aId > 0)
         {
            if (!AlmacenInternoHelper.UsuarioTieneAccesoAlmacen(ConnStr, aId, usuarioId, esAdmin))
               return null;
         }

         Dictionary<string, string> parameters = obtenerParametrosReporte(cid, tipoReporte, almacenId, mesId, fecha, productoId, incluirReserva);

         string reportName = string.Empty;
         string dataName = string.Empty;

         switch (tipoReporte)
         {
            case DigitoConstante.UNO:
               reportName = "LG_SaldoUnidadConsolidado";
               dataName = "sp_rptiv_saldoUnidadConso";
               break;
            case DigitoConstante.DOS:
               reportName = "LG_SaldoConsoAlmacen";
               dataName = "sp_rptiv_saldoConsoAlmacen";
               break;
            case DigitoConstante.TRES:
               reportName = "LG_SaldoUnidad";
               dataName = "sp_rptiv_saldoUnidad";
               break;
         }

         string downloadFileName = reportName;

         FileContentResult fileContentResult = null;
         switch (format)
         {
            case ReportFormatConstant.PDF:
               fileContentResult = appHelper.ReportToPdf(reportName, parameters, downloadFileName);
               break;

            case ReportFormatConstant.EXCEL:
            case ReportFormatConstant.EXCELDATA:
               if (tipoReporte == DigitoConstante.DOS)
                  fileContentResult = appHelper.ReportToExcel(reportName, parameters, downloadFileName);
               else
                  fileContentResult = appHelper.ReportToExcelData(dataName, parameters, downloadFileName);
               break;
         }

         return fileContentResult;
      }

      private Dictionary<string, string> obtenerParametrosReporte(string cid, string tipoReporte, string almacenId, string mesId, string fecha, 
         string productoId, string incluirReserva)
      {
         PeriodoEmpresaSedeDTO periodoEmpresaSedeDTO = ObtenerPeriodoEmpresaSedeDTO(cid);

         Dictionary<string, string> parameters = new()
         {
            { "periodoId", periodoEmpresaSedeDTO.PeriodoId.ToString() }
         };

         switch (tipoReporte)
         {
            case DigitoConstante.UNO:
               parameters.Add("mesContableId", mesId);
               if (!string.IsNullOrEmpty(productoId))
                  parameters.Add("productoId", productoId);
               break;

            case DigitoConstante.DOS:
               parameters.Add("mesContableId", mesId);
               if (!string.IsNullOrEmpty(productoId))
                  parameters.Add("productoId", productoId);
               parameters.Add("incluirReserva", incluirReserva);
               break;

            case DigitoConstante.TRES:
               parameters.Add("almacenId", almacenId);
               if (string.IsNullOrEmpty(mesId))
                  mesId = DigitoConstante.CERO;

               parameters.Add("mesContableId", mesId);

               DateTime date;
               if (mesId != DigitoConstante.CERO)
               {
                  MesContableDTO mesContableDTO = mesContableProxy.GetById(new MesContableDTO() { MesContableId = Convert.ToInt32(mesId) });
                  DateTime newDate = new(periodoEmpresaSedeDTO.PeriodoDTO.Codigo, Convert.ToInt32(mesContableDTO.Codigo), 1);
                  date = newDate.AddMonths(1).AddDays(-1);
               }
               else
                  date = Convert.ToDateTime(fecha);

               fecha = string.Format(StringFormatConstant.DATE_ISO, date);
               parameters.Add("fecha", fecha);

               if (!string.IsNullOrEmpty(productoId))
                  parameters.Add("productoId", productoId);
               break;
         }

         return parameters;
      }

      [HttpPost("ListarBandeja")]
      public ActionResult ListarBandeja(
         string tipoReporte,
         int? almacenId,
         int? mesId,
         string fecha,
         int? productoId,
         string incluirReserva,
         string cid)
      {
         Logger.InfoStart();

         try
         {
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

            int usuarioId = ObtenerUsuarioId();
            bool esAdmin = EsAdministrador();

            string spName;
            List<SqlParameter> sqlParams = new()
            {
               new SqlParameter("@periodoId", SqlDbType.Int) { Value = periodoId }
            };

            tipoReporte ??= DigitoConstante.TRES;

            if (tipoReporte == DigitoConstante.UNO)
            {
               spName = "sp_rptiv_saldoUnidadConso";
               sqlParams.Add(new SqlParameter("@mesContableId", SqlDbType.Int) { Value = mesId ?? 0 });
               sqlParams.Add(new SqlParameter("@productoId", SqlDbType.Int)
               {
                  Value = (productoId.HasValue && productoId.Value > 0) ? (object)productoId.Value : DBNull.Value
               });
            }
            else if (tipoReporte == DigitoConstante.DOS)
            {
               spName = "sp_rptiv_saldoConsoAlmacen";
               sqlParams.Add(new SqlParameter("@mesContableId", SqlDbType.Int) { Value = mesId ?? 0 });
               sqlParams.Add(new SqlParameter("@productoId", SqlDbType.Int)
               {
                  Value = (productoId.HasValue && productoId.Value > 0) ? (object)productoId.Value : DBNull.Value
               });
               sqlParams.Add(new SqlParameter("@incluirReserva", SqlDbType.Char, 1)
               {
                  Value = string.Equals(incluirReserva, SiNoConstante.S, StringComparison.OrdinalIgnoreCase) ? "S" : "N"
               });
            }
            else
            {
               if (!almacenId.HasValue || almacenId.Value <= 0)
               {
                  return Json(new { total = 0, page = 1, records = 0, rows = new List<object>() });
               }

               if (!AlmacenInternoHelper.UsuarioTieneAccesoAlmacen(ConnStr, almacenId.Value, usuarioId, esAdmin))
               {
                  return Json(new { total = 0, page = 1, records = 0, rows = new List<object>(), error = "No tiene autorización para este almacén interno." });
               }

               spName = "sp_rptiv_saldoUnidad";
               sqlParams.Add(new SqlParameter("@almacenId", SqlDbType.Int) { Value = almacenId.Value });
               sqlParams.Add(new SqlParameter("@mesContableId", SqlDbType.Int) { Value = mesId ?? 0 });

               string fechaIso;
               if (mesId.HasValue && mesId.Value > 0)
               {
                  MesContableDTO mesContableDTO = mesContableProxy.GetById(new MesContableDTO() { MesContableId = mesId.Value });
                  int year = periodoEmpresaSedeDTO?.PeriodoDTO?.Codigo ?? DateTime.Today.Year;
                  DateTime newDate = new(year, Convert.ToInt32(mesContableDTO.Codigo), 1);
                  DateTime lastDay = newDate.AddMonths(1).AddDays(-1);
                  fechaIso = lastDay.ToString("yyyy-MM-dd");
               }
               else
               {
                  DateTime dt = Convert.ToDateTime(fecha);
                  fechaIso = dt.ToString("yyyy-MM-dd");
               }

               sqlParams.Add(new SqlParameter("@fecha", SqlDbType.VarChar, 10) { Value = fechaIso });
               sqlParams.Add(new SqlParameter("@productoId", SqlDbType.Int)
               {
                  Value = (productoId.HasValue && productoId.Value > 0) ? (object)productoId.Value : DBNull.Value
               });
            }

            Logger.Info($"RepoSaldoInterno.ListarBandeja => SP: {spName}, Tipo: {tipoReporte}, AlmacenId: {almacenId}, MesId: {mesId}");

            List<object> rows = new();
            int index = 1;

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
                  string almNom = reader.HasColumn("almacen_nombre") && reader["almacen_nombre"] != DBNull.Value ? reader["almacen_nombre"].ToString().Trim() : string.Empty;
                  string prodCod = reader.HasColumn("producto") && reader["producto"] != DBNull.Value ? reader["producto"].ToString().Trim() : string.Empty;
                  string prodNom = reader.HasColumn("producto_nombre") && reader["producto_nombre"] != DBNull.Value ? reader["producto_nombre"].ToString().Trim() : (reader.HasColumn("descripcion") && reader["descripcion"] != DBNull.Value ? reader["descripcion"].ToString().Trim() : string.Empty);
                  string um = reader.HasColumn("unidad_medida_nombre") && reader["unidad_medida_nombre"] != DBNull.Value ? reader["unidad_medida_nombre"].ToString().Trim() : string.Empty;
                  string mesNom = reader.HasColumn("mes_nombre") && reader["mes_nombre"] != DBNull.Value ? reader["mes_nombre"].ToString().Trim() : string.Empty;
                  decimal cantAnt = reader.HasColumn("cant_ant") && reader["cant_ant"] != DBNull.Value ? Convert.ToDecimal(reader["cant_ant"]) : 0;
                  decimal cantIng = reader.HasColumn("cant_ing") && reader["cant_ing"] != DBNull.Value ? Convert.ToDecimal(reader["cant_ing"]) : 0;
                  decimal cantSal = reader.HasColumn("cant_sal") && reader["cant_sal"] != DBNull.Value ? Convert.ToDecimal(reader["cant_sal"]) : 0;
                  decimal cantReserva = reader.HasColumn("cant_reserva") && reader["cant_reserva"] != DBNull.Value ? Convert.ToDecimal(reader["cant_reserva"]) : 0;
                  decimal cantSaldo = reader.HasColumn("cant_saldo") && reader["cant_saldo"] != DBNull.Value ? Convert.ToDecimal(reader["cant_saldo"]) : 0;

                  rows.Add(new
                  {
                     id = index++,
                     AlmacenNombre = almNom,
                     ProductoCodigo = prodCod,
                     ProductoNombre = prodNom,
                     UnidadMedida = um,
                     MesNombre = mesNom,
                     CantAnt = cantAnt,
                     CantIng = cantIng,
                     CantSal = cantSal,
                     CantReserva = cantReserva,
                     CantSaldo = cantSaldo
                  });
               }
            }

            // Filtrar exclusivamente productos de Marketing (INTMKT)
            rows = rows.Where(r => {
               var prop = r.GetType().GetProperty("ProductoCodigo");
               string cod = prop?.GetValue(r)?.ToString() ?? string.Empty;
               return cod.StartsWith("INTMKT", StringComparison.OrdinalIgnoreCase);
            }).ToList();

            var jsonData = new
            {
               total = 1,
               page = 1,
               records = rows.Count,
               rows
            };

            Logger.Info($"RepoSaldoInterno.ListarBandeja => Filas devueltas: {rows.Count}");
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
   }

   internal static class SqlDataReaderExtensions
   {
      public static bool HasColumn(this SqlDataReader reader, string columnName)
      {
         for (int i = 0; i < reader.FieldCount; i++)
         {
            if (reader.GetName(i).Equals(columnName, StringComparison.OrdinalIgnoreCase))
               return true;
         }
         return false;
      }
   }
}
