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
    public class VisitaMoodboardController : AuthorizedController
    {
        private string ConnStr => DatabaseConnectionHelper.GetConnectionString();

        [HttpGet("")]
        [HttpGet("Index")]
        [HttpPost("")]
        [HttpPost("Index")]
        [Route("[action]")]
        public IActionResult Index(
            DateTime? fechaDesde,
            DateTime? fechaHasta,
            string filtroTexto,
            string tipoRecorrido,
            string estadoOperativo,
            string estadoComercial,
            int? asesorId,
            int page = 1,
            int pageSize = 50)
        {
            if (pageSize <= 0) pageSize = 50;
            if (page <= 0) page = 1;

            var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
            int sedeId = periodoSede?.EmpresaSedeId ?? 1;

            var (items, metricas, total) = MarketingLeadsHelper.ObtenerBandejaVisitas(
                sedeId,
                fechaDesde,
                fechaHasta,
                filtroTexto,
                tipoRecorrido,
                estadoOperativo,
                estadoComercial,
                asesorId,
                page,
                pageSize: pageSize
            );

            var model = new VisitaMoodboardViewModel
            {
                Items = items,
                Metricas = metricas,
                TotalRegistros = total,
                Page = page,
                PageSize = pageSize,
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta,
                FiltroTexto = filtroTexto,
                TipoRecorrido = tipoRecorrido ?? "TODOS",
                EstadoOperativo = estadoOperativo ?? "TODOS",
                EstadoComercial = estadoComercial ?? "TODOS",
                AsesorId = asesorId,
                AsesoresDisponibles = MarketingLeadsHelper.ObtenerAsesoresVenta(ConnStr)
            };

            bool isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest"
                          || Request.Headers.ContainsKey("x-app-cid");
            if (isAjax)
            {
                return PartialView(model);
            }
            return View(model);
        }

        [HttpPost("Guardar")]
        public JsonResult Guardar([FromBody] VisitaItemDTO item)
        {
            int usuarioId = ObtenerUsuarioId();
            var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
            if (item != null && item.EmpresaSedeId <= 0)
            {
                item.EmpresaSedeId = periodoSede?.EmpresaSedeId ?? 1;
            }

            var res = MarketingLeadsHelper.GuardarVisita(item, usuarioId);
            return Json(new { success = res.Success, message = res.Mensaje, visitaId = res.VisitaId });
        }

        [HttpPost("ActualizarEstadoRapido")]
        public JsonResult ActualizarEstadoRapido(int visitaId, string estadoOperativo, string estadoComercial, string motivoPerdida)
        {
            int usuarioId = ObtenerUsuarioId();
            var res = MarketingLeadsHelper.ActualizarEstadoRapidoVisita(visitaId, estadoOperativo, estadoComercial, motivoPerdida, usuarioId);
            return Json(new { success = res.Success, message = res.Mensaje });
        }

        [HttpGet("BuscarContactos")]
        public JsonResult BuscarContactos(string q)
        {
            var resultados = MarketingLeadsHelper.BuscarLeadsOClientes(ConnStr, q);
            return Json(resultados);
        }

        [HttpGet("ObtenerDatosRecordatorio")]
        public JsonResult ObtenerDatosRecordatorio(int visitaId)
        {
            var res = MarketingLeadsHelper.ObtenerDatosRecordatorio(ConnStr, visitaId);
            return Json(new { success = res.Success, message = res.Mensaje, data = res.Datos });
        }

        [HttpPost("MarcarRecordatorio")]
        public JsonResult MarcarRecordatorio(int visitaId)
        {
            int usuarioId = ObtenerUsuarioId();
            var res = MarketingLeadsHelper.MarcarRecordatorioEnviado(ConnStr, visitaId, usuarioId);
            return Json(new { success = res.Success, message = res.Mensaje });
        }
    }
}
