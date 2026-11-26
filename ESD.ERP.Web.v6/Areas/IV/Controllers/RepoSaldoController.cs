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

namespace ESD.ERP.Web.Areas.VT.Controllers
{
   [Area("IV")]
   [Route("[controller]")]
   public class RepoSaldoController : AuthorizedController
   {
      private readonly IAlmacenProxy almacenProxy;
      private readonly IMesContableProxy mesContableProxy;
      private readonly AppHelper appHelper;
      private readonly IConfiguration configuration;

      public RepoSaldoController(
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
      [Route("[action]")]
      public IActionResult Index()
      {
         ReporteGenViewModel reporteGenViewModel = new()
         {
            Title = "Saldo de Unidades",
            Fecha = DateTime.Today
         };

         PeriodoEmpresaSedeDTO periodoEmpresaSedeDTO = ObtenerPeriodoEmpresaSedeDTO();

         AlmacenDTO almacenDTO = new()
         {
            EmpresaSedeDTO = new EmpresaSedeDTO() { EmpresaId = periodoEmpresaSedeDTO.EmpresaSedeDTO.EmpresaId },
            Estado = EstadoConstante.ACTIVO
         };

         if (!EsAdministrador())
            almacenDTO.EmpresaSedeId = periodoEmpresaSedeDTO.EmpresaSedeId;

         List<AlmacenDTO> almacenDTOList = almacenProxy.Search(almacenDTO);
         reporteGenViewModel.AlmacenList = WebHelper.ToSelectListItem(almacenDTOList, x => x.Id.ToString(), x => x.Nombre,
            SelectListFirstOptionType.Select);

         List<MesContableDTO> mesContableDTOList = mesContableProxy.Search(new MesContableDTO()
         {
            OrderBy = "mc.mes_contable",
            NotMesContableList = new List<string>() { MesContableConstante.APERTURA,MesContableConstante.CIERRE},
            Estado = EstadoConstante.ACTIVO,
         });

         reporteGenViewModel.MesList = WebHelper.ToSelectListItem(mesContableDTOList, x => x.Id.ToString(), x => x.Nombre,
            SelectListFirstOptionType.Select);

         // Mes actual preseleccionado (si no existe, el último mes activo).
         string mesActualCod = DateTime.Today.ToString("MM");
         var mesActual = mesContableDTOList.FirstOrDefault(x => x.Codigo == mesActualCod) ?? mesContableDTOList.LastOrDefault();
         if (mesActual != null)
            WebHelper.SelectedListItemSetValue(reporteGenViewModel.MesList, mesActual.Id);

         return PartialView(reporteGenViewModel);
      }
      [HttpGet("ReportTo")]
      public FileContentResult ReportTo(string format, string cid, string tipoReporte, string almacenId, string mesId, string fecha, 
         string productoId, string incluirReserva)
      {
         Dictionary<string, string> parameters = obtenerParametrosReporte(cid, tipoReporte,almacenId, mesId, fecha, productoId, incluirReserva);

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
               if(tipoReporte == DigitoConstante.DOS)
                  fileContentResult = appHelper.ReportToExcel(reportName, parameters, downloadFileName);
               else
                  fileContentResult = appHelper.ReportToExcelData(dataName, parameters, downloadFileName);
               break;
         }

         return fileContentResult;
      }

      // Previsualización en grilla (Consultar): usa los mismos SPs que el reporte PDF/Excel.
      // Adaptado del antiguo Marketing > Almacenes Internos > Saldo Unidades (RepoSaldoInterno), ya retirado.
      [HttpPost("ListarBandeja")]
      public ActionResult ListarBandeja(string tipoReporte, int? almacenId, int? mesId, string fecha, int? productoId,
         string incluirReserva, string cid)
      {
         Logger.InfoStart();
         try
         {
            PeriodoEmpresaSedeDTO periodoEmpresaSedeDTO = !string.IsNullOrWhiteSpace(cid)
               ? ObtenerPeriodoEmpresaSedeDTO(cid)
               : ObtenerPeriodoEmpresaSedeDTO();

            tipoReporte ??= DigitoConstante.TRES;
            object prodParam = (productoId.HasValue && productoId.Value > 0) ? productoId.Value : DBNull.Value;

            string spName;
            List<SqlParameter> sqlParams = new()
            {
               new SqlParameter("@periodoId", SqlDbType.Int) { Value = periodoEmpresaSedeDTO.PeriodoId }
            };

            if (tipoReporte == DigitoConstante.UNO)
            {
               spName = "sp_rptiv_saldoUnidadConso";
               sqlParams.Add(new SqlParameter("@mesContableId", SqlDbType.Int) { Value = mesId ?? 0 });
               sqlParams.Add(new SqlParameter("@productoId", SqlDbType.Int) { Value = prodParam });
            }
            else if (tipoReporte == DigitoConstante.DOS)
            {
               spName = "sp_rptiv_saldoConsoAlmacen";
               sqlParams.Add(new SqlParameter("@mesContableId", SqlDbType.Int) { Value = mesId ?? 0 });
               sqlParams.Add(new SqlParameter("@productoId", SqlDbType.Int) { Value = prodParam });
               sqlParams.Add(new SqlParameter("@incluirReserva", SqlDbType.Char, 1)
               {
                  Value = string.Equals(incluirReserva, SiNoConstante.S, StringComparison.OrdinalIgnoreCase) ? "S" : "N"
               });
            }
            else
            {
               if (!almacenId.HasValue || almacenId.Value <= 0)
                  return Json(new { total = 0, page = 1, records = 0, rows = new List<object>() });

               spName = "sp_rptiv_saldoUnidad";
               sqlParams.Add(new SqlParameter("@almacenId", SqlDbType.Int) { Value = almacenId.Value });
               sqlParams.Add(new SqlParameter("@mesContableId", SqlDbType.Int) { Value = mesId ?? 0 });

               DateTime fechaCorte;
               if (mesId.HasValue && mesId.Value > 0)
               {
                  MesContableDTO mesContableDTO = mesContableProxy.GetById(new MesContableDTO() { MesContableId = mesId.Value });
                  fechaCorte = new DateTime(periodoEmpresaSedeDTO.PeriodoDTO.Codigo, Convert.ToInt32(mesContableDTO.Codigo), 1)
                     .AddMonths(1).AddDays(-1);
               }
               else
                  fechaCorte = Convert.ToDateTime(fecha);

               sqlParams.Add(new SqlParameter("@fecha", SqlDbType.VarChar, 10) { Value = fechaCorte.ToString("yyyy-MM-dd") });
               sqlParams.Add(new SqlParameter("@productoId", SqlDbType.Int) { Value = prodParam });
            }

            List<object> rows = new();
            int index = 1;
            using (SqlConnection conn = new(DatabaseConnectionHelper.GetConnectionString(configuration)))
            {
               conn.Open();
               using SqlCommand cmd = conn.CreateCommand();
               cmd.CommandType = CommandType.StoredProcedure;
               cmd.CommandText = spName;
               cmd.CommandTimeout = 120;
               cmd.Parameters.AddRange(sqlParams.ToArray());

               using SqlDataReader reader = cmd.ExecuteReader();
               HashSet<string> cols = new(StringComparer.OrdinalIgnoreCase);
               for (int i = 0; i < reader.FieldCount; i++)
                  cols.Add(reader.GetName(i));

               string texto(string col) => cols.Contains(col) && reader[col] != DBNull.Value ? reader[col].ToString().Trim() : string.Empty;
               decimal numero(string col) => cols.Contains(col) && reader[col] != DBNull.Value ? Convert.ToDecimal(reader[col]) : 0;

               while (reader.Read())
               {
                  string prodNom = texto("producto_nombre");
                  if (string.IsNullOrEmpty(prodNom))
                     prodNom = texto("descripcion");

                  rows.Add(new
                  {
                     id = index++,
                     AlmacenNombre = texto("almacen_nombre"),
                     ProductoCodigo = texto("producto"),
                     ProductoNombre = prodNom,
                     UnidadMedida = texto("unidad_medida_nombre"),
                     MesNombre = texto("mes_nombre"),
                     CantAnt = numero("cant_ant"),
                     CantIng = numero("cant_ing"),
                     CantSal = numero("cant_sal"),
                     CantReserva = numero("cant_reserva"),
                     CantSaldo = numero("cant_saldo")
                  });
               }
            }

            Logger.InfoFinish();
            return Json(new { total = 1, page = 1, records = rows.Count, rows },
               new System.Text.Json.JsonSerializerOptions() { PropertyNamingPolicy = null });
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return Json(new { total = 0, page = 1, records = 0, rows = new List<object>(), error = ex.Message });
         }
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
   }
}
