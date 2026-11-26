using ESD.Core.Logging;
using ESD.ERP.Web.Areas.RH.Models;
using ESD.ERP.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Text.Json;

namespace ESD.ERP.Web.Areas.RH.Controllers
{
   // Capital Humano > Maestros > Personal > Entrega de EPPs y Uniformes (menú url: entregaEpp/index).
   // Reemplaza la pestaña "Control de Uniformes y EPPs" que estaba en Marketing > Entrega de Catálogos.
   [Area("RH")]
   [Route("[controller]")]
   public class EntregaEppController : AuthorizedController
   {
      private readonly IConfiguration configuration;

      public EntregaEppController(IConfiguration configuration)
      {
         this.configuration = configuration;
      }

      private string ConnStr => DatabaseConnectionHelper.GetConnectionString(configuration);

      [Route("[action]")]
      public IActionResult Index()
      {
         var model = new EntregaEppViewModel();
         try
         {
            int sedeId = ObtenerPeriodoEmpresaSedeDTO().EmpresaSedeId;
            model.EntregasList = EntregaEppHelper.Listar(ConnStr, sedeId, null);
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
         }
         return PartialView(model);
      }

      [HttpGet("Listar")]
      public IActionResult Listar([FromQuery] EntregaEppFiltro f)
      {
         try
         {
            int sedeId = ObtenerPeriodoEmpresaSedeDTO().EmpresaSedeId;
            var list = EntregaEppHelper.Listar(ConnStr, sedeId, f?.Texto, f);
            return Json(new { success = true, data = list });
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return Json(new { success = false, message = ex.Message });
         }
      }

      [HttpPost("Guardar")]
      public IActionResult Guardar([FromBody] EntregaEppItem item)
      {
         try
         {
            if (!TienePermisoEscritura())
               return Json(new { success = false, message = "Su perfil solo tiene permiso de lectura en esta opción." });
            if (item == null) return Json(new { success = false, message = "Datos del formulario incompletos." });
            if (string.IsNullOrWhiteSpace(item.ColaboradorNombre)) return Json(new { success = false, message = "Debe indicar el colaborador." });
            if (string.IsNullOrWhiteSpace(item.DescripcionArticulo)) return Json(new { success = false, message = "Debe indicar la descripción del EPP o uniforme." });

            int sedeId = ObtenerPeriodoEmpresaSedeDTO().EmpresaSedeId;
            var res = EntregaEppHelper.Guardar(ConnStr, item, ObtenerUsuarioId(), sedeId);
            return Json(new { success = res.Success, message = res.Message, codigo = res.Codigo });
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return Json(new { success = false, message = ex.Message });
         }
      }

      [HttpPost("Anular")]
      public IActionResult Anular([FromBody] JsonElement body)
      {
         try
         {
            if (!TienePermisoEscritura())
               return Json(new { success = false, message = "Su perfil solo tiene permiso de lectura en esta opción." });

            int id = 0;
            if (body.ValueKind == JsonValueKind.Object && body.TryGetProperty("id", out var pId) && pId.TryGetInt32(out var idVal))
               id = idVal;

            var (success, message) = EntregaEppHelper.Anular(ConnStr, id, ObtenerUsuarioId());
            return Json(new { success, message });
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return Json(new { success = false, message = ex.Message });
         }
      }

      [HttpGet("ExportarExcel")]
      public IActionResult ExportarExcel([FromQuery] EntregaEppFiltro f)
      {
         try
         {
            int sedeId = ObtenerPeriodoEmpresaSedeDTO().EmpresaSedeId;
            byte[] bytes = EntregaEppHelper.GenerarExcel(ConnStr, sedeId, f);
            string fileName = $"Entrega_EPPs_Uniformes_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return BadRequest("Error al generar el archivo Excel: " + ex.Message);
         }
      }

      [HttpGet("BuscarColaboradores")]
      public IActionResult BuscarColaboradores(string term)
      {
         try
         {
            return Json(EntregaEppHelper.BuscarColaboradores(ConnStr, term ?? ""));
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return Json(new { error = ex.Message });
         }
      }
   }
}
