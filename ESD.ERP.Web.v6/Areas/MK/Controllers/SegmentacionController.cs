using System;
using Microsoft.AspNetCore.Mvc;
using ESD.ERP.Web.Areas.MK.Models;
using ESD.ERP.Web.Infrastructure;

namespace ESD.ERP.Web.Areas.MK.Controllers
{
    [Area("MK")]
    [Route("[controller]")]
    [Route("[area]/[controller]")]
    [CheckAndHandleFileResult]
    public class SegmentacionController : AuthorizedController
    {
        [HttpGet("")]
        [HttpGet("Index")]
        [HttpPost("")]
        [HttpPost("Index")]
        [Route("[action]")]
        public IActionResult Index(
            string comportamientoCompra,
            decimal? montoMinimoCompra,
            string lineaNegocio,
            string rubroPerfil,
            string distrito,
            string interaccionMoodboard,
            string canalOrigen,
            string codigoCampana,
            int page = 1,
            int pageSize = 50)
        {
            if (pageSize <= 0) pageSize = 50;
            if (page <= 0) page = 1;

            var filtro = new SegmentacionFiltroDTO
            {
                ComportamientoCompra = string.IsNullOrWhiteSpace(comportamientoCompra) ? "TODOS" : comportamientoCompra,
                MontoMinimoCompra = montoMinimoCompra,
                LineaNegocio = string.IsNullOrWhiteSpace(lineaNegocio) ? "TODOS" : lineaNegocio,
                RubroPerfil = string.IsNullOrWhiteSpace(rubroPerfil) ? "TODOS" : rubroPerfil,
                Distrito = string.IsNullOrWhiteSpace(distrito) ? "TODOS" : distrito,
                InteraccionMoodboard = string.IsNullOrWhiteSpace(interaccionMoodboard) ? "TODOS" : interaccionMoodboard,
                CanalOrigen = string.IsNullOrWhiteSpace(canalOrigen) ? "TODOS" : canalOrigen,
                CodigoCampana = codigoCampana
            };

            var resultados = MarketingLeadsHelper.EjecutarSegmentacion3D(filtro);

            var model = new SegmentacionViewModel
            {
                Filtro = filtro,
                Resultados = resultados,
                Page = page,
                PageSize = pageSize
            };

            bool isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest"
                          || Request.Headers.ContainsKey("x-app-cid");
            if (isAjax)
            {
                return PartialView(model);
            }
            return View(model);
        }

        [HttpPost("ExportarExcel")]
        public IActionResult ExportarExcel(
            string comportamientoCompra,
            decimal? montoMinimoCompra,
            string lineaNegocio,
            string rubroPerfil,
            string distrito,
            string interaccionMoodboard,
            string canalOrigen,
            string codigoCampana)
        {
            var filtro = new SegmentacionFiltroDTO
            {
                ComportamientoCompra = string.IsNullOrWhiteSpace(comportamientoCompra) ? "TODOS" : comportamientoCompra,
                MontoMinimoCompra = montoMinimoCompra,
                LineaNegocio = string.IsNullOrWhiteSpace(lineaNegocio) ? "TODOS" : lineaNegocio,
                RubroPerfil = string.IsNullOrWhiteSpace(rubroPerfil) ? "TODOS" : rubroPerfil,
                Distrito = string.IsNullOrWhiteSpace(distrito) ? "TODOS" : distrito,
                InteraccionMoodboard = string.IsNullOrWhiteSpace(interaccionMoodboard) ? "TODOS" : interaccionMoodboard,
                CanalOrigen = string.IsNullOrWhiteSpace(canalOrigen) ? "TODOS" : canalOrigen,
                CodigoCampana = codigoCampana
            };

            var resultados = MarketingLeadsHelper.EjecutarSegmentacion3D(filtro);
            string tituloSegmento = $"Campaña Segmentada - {filtro.LineaNegocio} / {filtro.RubroPerfil}";
            byte[] fileBytes = MarketingLeadsHelper.ExportarSegmentacionAExcel(resultados, tituloSegmento);

            string fileName = $"Campana_Segmentada_Arco_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
    }
}
