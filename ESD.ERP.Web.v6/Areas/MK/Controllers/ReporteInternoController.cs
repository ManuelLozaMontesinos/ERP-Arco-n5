using ESD.Core.Logging;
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
using System.Linq;
using System.Text.Json;

namespace ESD.ERP.Web.Areas.MK.Controllers
{
   [Area("MK")]
   [Route("[controller]")]
   [CheckAndHandleFileResult]
   public class ReporteInternoController : AuthorizedController
   {
      private readonly ICentroCostoProxy centroCostoProxy;
      private readonly IConfiguration configuration;

      public ReporteInternoController(
         ICentroCostoProxy centroCostoProxy,
         IConfiguration configuration
         )
      {
         this.centroCostoProxy = centroCostoProxy;
         this.configuration = configuration;
      }

      private string ConnStr => DatabaseConnectionHelper.GetConnectionString(configuration);

      [Route("[action]")]
      public IActionResult Index()
      {
         var model = new ReporteInternoViewModel();
         var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
         int empresaId = periodoSede.EmpresaSedeDTO.EmpresaId;

         var autorizados = AlmacenInternoHelper.ObtenerAlmacenesInternosAutorizados(
            ConnStr, empresaId, null, ObtenerUsuarioId(), EsAdministrador());
         model.TieneAlmacenesAutorizados = autorizados.Count > 0;
         model.AlmacenList = WebHelper.ToSelectListItem(
            autorizados,
            x => x.AlmacenId.ToString(),
            x => $"{x.SedeNombre} - {x.Nombre}",
            SelectListFirstOptionType.Select);

         model.TipoFiltroList = new List<SelectListItem>
         {
            new SelectListItem { Value = "", Text = "(TODOS)" },
            new SelectListItem { Value = "S", Text = "SALIDAS / ENTREGAS" },
            new SelectListItem { Value = "I", Text = "INGRESOS" },
            new SelectListItem { Value = "T", Text = "TRANSFERENCIAS" }
         };

         var clases = AlmacenInternoHelper.ObtenerClasesInternas(ConnStr);
         model.ClaseProductoList = WebHelper.ToSelectListItem(
            clases,
            x => x.ClaseProductoId.ToString(),
            x => x.Nombre,
            SelectListFirstOptionType.Select);

         var ccList = centroCostoProxy.Search(new CentroCostoDTO
         {
            EmpresaId = empresaId,
            Estado = EstadoConstante.ACTIVO
         });
         model.CentroCostoList = WebHelper.ToSelectListItem(ccList, x => x.Id.ToString(), x => x.Nombre, SelectListFirstOptionType.Select);

         model.MenuItemList = new List<MenuItem>
         {
            new MenuItem() { MenuItemType = MenuItemType.ExportXLS },
            new MenuItem() { MenuItemType = MenuItemType.Preview },
            new MenuItem() { Key = "cargo_pdf", Content = "Cargo PDF" }
         };

         return PartialView(model);
      }

      [HttpPost("ListarBandeja")]
      public ActionResult ListarBandeja(string jsonModel)
      {
         Logger.InfoStart();
         try
         {
            var model = string.IsNullOrWhiteSpace(jsonModel)
               ? new ReporteInternoViewModel()
               : JsonSerializer.Deserialize<ReporteInternoViewModel>(jsonModel);

            var periodoSede = ObtenerPeriodoEmpresaSedeDTO(model.ViewModelState?.CID);
            int? sedeFilter = model.SoloSedeActual != SiNoConstante.N ? periodoSede.EmpresaSedeId : (int?)null;

            var items = AlmacenInternoHelper.ObtenerReporteMovimientos(
               ConnStr,
               periodoSede.EmpresaSedeDTO.EmpresaId,
               sedeFilter,
               model.FechaDesde == default ? DateTime.Today.AddDays(-30) : model.FechaDesde,
               model.FechaHasta == default ? DateTime.Today : model.FechaHasta,
               model.AlmacenId,
               model.TipoFiltro,
               model.ClaseProductoId,
               model.CentroCostoId,
               model.PersonalTexto,
               model.ProductoTexto,
               ObtenerUsuarioId(),
               EsAdministrador());

            int idx = 1;
            var jsonData = new
            {
               total = 1,
               page = 1,
               records = items.Count,
               rows = items.Select(x => new
               {
                  id = idx++,
                  cell = new
                  {
                     x.MovimientoAlmacenId,
                     x.CodigoMovimiento,
                     x.Fecha,
                     x.SedeNombre,
                     x.AlmacenNombre,
                     x.TipoCodigo,
                     x.TransaccionNombre,
                     x.ProductoCodigo,
                     x.ProductoDescripcion,
                     x.ClaseNombre,
                     x.UnidadMedida,
                     x.Cantidad,
                     Receptor = !string.IsNullOrWhiteSpace(x.PersonalNombre)
                        ? x.PersonalNombre
                        : (!string.IsNullOrWhiteSpace(x.AlmacenDestinoNombre) ? $"-> {x.AlmacenDestinoNombre}" : x.ProveedorNombre),
                     x.CentroCostoNombre,
                     x.Observacion,
                     x.UsuarioRegistro,
                     x.EstadoMovimiento
                  }
               }).ToList()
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

      [HttpGet("ExportarExcel")]
      public ActionResult ExportarExcel(DateTime? fechaDesde, DateTime? fechaHasta, int almacenId, string tipoFiltro, int claseProductoId, int centroCostoId, string personalTexto, string productoTexto, string soloSedeActual, string cid)
      {
         Logger.InfoStart();
         try
         {
            var periodoSede = ObtenerPeriodoEmpresaSedeDTO(cid);
            int empresaId = periodoSede.EmpresaSedeDTO.EmpresaId;
            int? sedeFilter = soloSedeActual != SiNoConstante.N ? periodoSede.EmpresaSedeId : (int?)null;
            DateTime d1 = fechaDesde ?? DateTime.Today.AddDays(-30);
            DateTime d2 = fechaHasta ?? DateTime.Today;

            var items = AlmacenInternoHelper.ObtenerReporteMovimientos(
               ConnStr, empresaId, sedeFilter, d1, d2, almacenId, tipoFiltro,
               claseProductoId, centroCostoId, personalTexto, productoTexto,
               ObtenerUsuarioId(), EsAdministrador());

            string empNombre = AlmacenInternoHelper.ObtenerNombreEmpresa(ConnStr, empresaId);
            byte[] bytes = AlmacenInternoHelper.ExportarReporteMovimientosExcel(items, empNombre, d1, d2);
            Logger.InfoFinish();
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Reporte_Entregas_Internas_{DateTime.Now:yyyyMMddHHmm}.xlsx");
         }
         catch (Exception e)
         {
            Logger.Error(e);
            return BadRequest(e.Message);
         }
      }

      [HttpGet("ExportarPdf")]
      public ActionResult ExportarPdf(DateTime? fechaDesde, DateTime? fechaHasta, int almacenId, string tipoFiltro, int claseProductoId, int centroCostoId, string personalTexto, string productoTexto, string soloSedeActual, string cid)
      {
         Logger.InfoStart();
         try
         {
            var periodoSede = ObtenerPeriodoEmpresaSedeDTO(cid);
            int empresaId = periodoSede.EmpresaSedeDTO.EmpresaId;
            int? sedeFilter = soloSedeActual != SiNoConstante.N ? periodoSede.EmpresaSedeId : (int?)null;
            DateTime d1 = fechaDesde ?? DateTime.Today.AddDays(-30);
            DateTime d2 = fechaHasta ?? DateTime.Today;

            var items = AlmacenInternoHelper.ObtenerReporteMovimientos(
               ConnStr, empresaId, sedeFilter, d1, d2, almacenId, tipoFiltro,
               claseProductoId, centroCostoId, personalTexto, productoTexto,
               ObtenerUsuarioId(), EsAdministrador());

            string empNombre = AlmacenInternoHelper.ObtenerNombreEmpresa(ConnStr, empresaId);
            byte[] bytes = AlmacenInternoHelper.ExportarReporteMovimientosPdf(items, empNombre, d1, d2);
            Logger.InfoFinish();
            return File(bytes, "application/pdf", $"Reporte_Entregas_Internas_{DateTime.Now:yyyyMMddHHmm}.pdf");
         }
         catch (Exception e)
         {
            Logger.Error(e);
            return BadRequest(e.Message);
         }
      }
   }
}

