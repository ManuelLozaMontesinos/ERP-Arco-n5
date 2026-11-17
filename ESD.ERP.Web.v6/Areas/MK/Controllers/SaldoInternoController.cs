using ESD.Core.Logging;
using ESD.Core.Web;
using ESD.ERP.Common;
using ESD.ERP.DTO;
using ESD.ERP.Web.Areas.MK.Models;
using ESD.ERP.Web.Infrastructure;
using ESD.ERP.WebApiProxy;
using Microsoft.AspNetCore.Mvc;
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
   public class SaldoInternoController : AuthorizedController
   {
      private readonly IMesContableProxy mesContableProxy;
      private readonly IConfiguration configuration;

      public SaldoInternoController(
         IMesContableProxy mesContableProxy,
         IConfiguration configuration
         )
      {
         this.mesContableProxy = mesContableProxy;
         this.configuration = configuration;
      }

      private string ConnStr => DatabaseConnectionHelper.GetConnectionString(configuration);

      [Route("[action]")]
      public IActionResult Index()
      {
         var model = new SaldoInternoViewModel();
         var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
         int empresaId = periodoSede.EmpresaSedeDTO.EmpresaId;
         int usuarioId = ObtenerUsuarioId();
         bool esAdmin = EsAdministrador();

         var autorizados = AlmacenInternoHelper.ObtenerAlmacenesInternosAutorizados(ConnStr, empresaId, null, usuarioId, esAdmin);
         model.TieneAlmacenesAutorizados = autorizados.Count > 0;
         model.AlmacenList = WebHelper.ToSelectListItem(
            autorizados,
            x => x.AlmacenId.ToString(),
            x => $"{x.SedeNombre} - {x.Nombre}",
            SelectListFirstOptionType.Select);

         var meses = mesContableProxy.Search(new MesContableDTO { Estado = EstadoConstante.ACTIVO })
            .Where(x => x.Codigo != "00" && x.Codigo != "13")
            .OrderBy(x => x.Codigo)
            .ToList();
         model.MesContableList = WebHelper.ToSelectListItem(meses, x => x.Id.ToString(), x => $"{x.Codigo} - {x.Nombre}", SelectListFirstOptionType.Select);

         string mesActualCod = DateTime.Today.ToString("MM");
         var mesActual = meses.FirstOrDefault(x => x.Codigo == mesActualCod) ?? meses.LastOrDefault();
         if (mesActual != null)
         {
            model.MesContableId = mesActual.Id;
            WebHelper.SelectedListItemSetValue(model.MesContableList, mesActual.Id);
         }

         var clases = AlmacenInternoHelper.ObtenerClasesInternas(ConnStr);
         model.ClaseProductoList = WebHelper.ToSelectListItem(
            clases,
            x => x.ClaseProductoId.ToString(),
            x => x.Nombre,
            SelectListFirstOptionType.Select);

         model.MenuItemList = new List<MenuItem>
         {
            new MenuItem() { MenuItemType = MenuItemType.ExportXLS }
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
               ? new SaldoInternoViewModel()
               : JsonSerializer.Deserialize<SaldoInternoViewModel>(jsonModel);

            var periodoSede = ObtenerPeriodoEmpresaSedeDTO(model.ViewModelState?.CID);
            int? sedeFilter = model.SoloSedeActual != SiNoConstante.N ? periodoSede.EmpresaSedeId : (int?)null;

            var items = AlmacenInternoHelper.ObtenerSaldosInternos(
               ConnStr,
               periodoSede.EmpresaSedeDTO.EmpresaId,
               sedeFilter,
               periodoSede.PeriodoEmpresaSedeId,
               model.AlmacenId,
               model.MesContableId,
               model.ClaseProductoId,
               model.FiltroTexto,
               model.SoloConStock != SiNoConstante.N,
               model.SoloStockCritico == SiNoConstante.S,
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
                     x.AlmacenId,
                     x.SedeNombre,
                     x.AlmacenNombre,
                     x.ProductoId,
                     x.Codigo,
                     x.Descripcion,
                     x.ClaseNombre,
                     x.FamiliaNombre,
                     x.UnidadMedida,
                     x.CantidadAnterior,
                     x.CantidadIngreso,
                     x.CantidadSalida,
                     x.Saldo,
                     x.Disponible,
                     x.EstadoStock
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
      public ActionResult ExportarExcel(int almacenId, int mesContableId, int claseProductoId, string filtroTexto, string soloSedeActual, string soloConStock, string soloStockCritico, string cid)
      {
         Logger.InfoStart();
         try
         {
            var periodoSede = ObtenerPeriodoEmpresaSedeDTO(cid);
            int empresaId = periodoSede.EmpresaSedeDTO.EmpresaId;
            int? sedeFilter = soloSedeActual != SiNoConstante.N ? periodoSede.EmpresaSedeId : (int?)null;

            var items = AlmacenInternoHelper.ObtenerSaldosInternos(
               ConnStr,
               empresaId,
               sedeFilter,
               periodoSede.PeriodoEmpresaSedeId,
               almacenId,
               mesContableId,
               claseProductoId,
               filtroTexto,
               soloConStock != SiNoConstante.N,
               soloStockCritico == SiNoConstante.S,
               ObtenerUsuarioId(),
               EsAdministrador());

            string empNombre = AlmacenInternoHelper.ObtenerNombreEmpresa(ConnStr, empresaId);
            string mesNombre = mesContableId > 0
               ? (mesContableProxy.GetById(new MesContableDTO { MesContableId = mesContableId })?.Nombre ?? "MES")
               : "TODOS LOS MESES";

            byte[] bytes = AlmacenInternoHelper.ExportarSaldosExcel(items, empNombre, mesNombre);
            Logger.InfoFinish();
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Saldos_Internos_{DateTime.Now:yyyyMMddHHmm}.xlsx");
         }
         catch (Exception e)
         {
            Logger.Error(e);
            return BadRequest(e.Message);
         }
      }
   }
}

