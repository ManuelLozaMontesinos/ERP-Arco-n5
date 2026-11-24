using System;
using ESD.ERP.Web.Areas.MK.Models;
using ESD.ERP.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace ESD.ERP.Web.Areas.MK.Controllers
{
    [Area("MK")]
    [Route("[controller]")]
    [Route("[area]/[controller]")]
    [CheckAndHandleFileResult]
    public class DashboardMarketingController : AuthorizedController
    {
        private string ConnStr => DatabaseConnectionHelper.GetConnectionString();

        [HttpGet("")]
        [HttpGet("Index")]
        [HttpPost("")]
        [HttpPost("Index")]
        [Route("[action]")]
        public IActionResult Index(int? anio, int? sedeId)
        {
            var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
            int selectedAnio = anio ?? DateTime.Today.Year;
            int? selectedSede = sedeId ?? (EsAdministrador() ? (int?)null : periodoSede?.EmpresaSedeId);

            var model = MarketingLeadsHelper.ObtenerDashboardMarketingData(ConnStr, selectedAnio, selectedSede);

            bool isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest"
                          || Request.Headers.ContainsKey("x-app-cid");
            if (isAjax)
            {
                return PartialView(model);
            }
            return View(model);
        }

        [HttpGet("ObtenerDatosAjax")]
        [HttpPost("ObtenerDatosAjax")]
        public JsonResult ObtenerDatosAjax(int anio, int? sedeId)
        {
            var model = MarketingLeadsHelper.ObtenerDashboardMarketingData(ConnStr, anio, sedeId);
            return Json(new { success = true, data = model });
        }
    }
}
