using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using ESD.ERP.DTO;
using ESD.ERP.Web.Areas.MK.Models;
using ESD.ERP.Web.Infrastructure;
using ESD.ERP.WebApiProxy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ESD.ERP.Web.Areas.MK.Controllers
{
    [Area("MK")]
    [Route("[controller]")]
    [Route("[area]/[controller]")]
    [CheckAndHandleFileResult]
    public class LeadController : AuthorizedController
    {
        private readonly IIntegrationApiProxy _integrationApiProxy;

        public LeadController(IIntegrationApiProxy integrationApiProxy)
        {
            _integrationApiProxy = integrationApiProxy;
        }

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
            string lineaNegocio,
            string rubroPerfil,
            string canalOrigen,
            string estadoLead,
            int page = 1,
            int pageSize = 50)
        {
            if (pageSize <= 0) pageSize = 50;
            if (page <= 0) page = 1;

            var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
            int sedeId = periodoSede?.EmpresaSedeId ?? 1;

            var (items, metricas, total) = MarketingLeadsHelper.ObtenerBandejaLeads(
                sedeId,
                fechaDesde,
                fechaHasta,
                filtroTexto,
                lineaNegocio,
                rubroPerfil,
                canalOrigen,
                estadoLead,
                page,
                pageSize: pageSize
            );

            var model = new LeadViewModel
            {
                Items = items,
                Metricas = metricas,
                TotalRegistros = total,
                Page = page,
                PageSize = pageSize,
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta,
                FiltroTexto = filtroTexto,
                LineaNegocio = lineaNegocio ?? "TODOS",
                RubroPerfil = rubroPerfil ?? "TODOS",
                CanalOrigen = canalOrigen ?? "TODOS",
                EstadoLead = estadoLead ?? "TODOS",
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
        public JsonResult Guardar([FromBody] LeadItemDTO item)
        {
            int usuarioId = ObtenerUsuarioId();
            var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
            if (item != null && item.EmpresaSedeId <= 0)
            {
                item.EmpresaSedeId = periodoSede?.EmpresaSedeId ?? 1;
            }

            var res = MarketingLeadsHelper.GuardarLead(item, usuarioId);
            return Json(new { success = res.Success, message = res.Mensaje, leadId = res.LeadId });
        }

        [HttpGet("ConsultarRucSunat")]
        public JsonResult ConsultarRucSunat(string ruc)
        {
            if (string.IsNullOrWhiteSpace(ruc) || ruc.Trim().Length != 11)
            {
                return Json(new { success = false, message = "El RUC debe tener 11 dígitos numéricos." });
            }

            try
            {
                string cleanRuc = ruc.Trim();
                object rawResult = _integrationApiProxy?.ObtenerPorRuc(cleanRuc);
                if (rawResult != null && !string.IsNullOrEmpty(rawResult.ToString()))
                {
                    var rucDto = JsonSerializer.Deserialize<RucDTO>(rawResult.ToString());
                    if (rucDto != null)
                    {
                        string direccionCompleta = $"{rucDto.TipoVia} {rucDto.NombreVia} {rucDto.Numero} {rucDto.Interior} {rucDto.NombreZona}".Trim();
                        string ubigeo = $"{rucDto.UbigeoDepartamento}{rucDto.UbigeoProvincia}{rucDto.UbigeoDistrito}";
                        return Json(new
                        {
                            success = true,
                            data = new
                            {
                                RazonSocial = rucDto.RazonSocial,
                                NombreComercial = rucDto.RazonSocial,
                                Direccion = direccionCompleta,
                                Ubigeo = ubigeo,
                                Estado = rucDto.EstadoNombre,
                                Condicion = rucDto.CondicionDomicilio,
                                EsActivo = rucDto.EstadoNombre == "ACTIVO" || rucDto.Activo == "ACTIVO",
                                EsHabido = rucDto.CondicionDomicilio == "HABIDO"
                            }
                        });
                    }
                }

                return Json(new { success = false, message = "No se encontraron datos en SUNAT para el RUC ingresado." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error en la consulta SUNAT: {ex.Message}" });
            }
        }

        [HttpGet("DescargarPlantilla")]
        public IActionResult DescargarPlantilla()
        {
            byte[] bytes = MarketingLeadsHelper.GenerarPlantillaExcelImportacion();
            string nombre = $"Plantilla_Importacion_Leads_{DateTime.Now:yyyyMMdd}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombre);
        }

        [HttpPost("ImportarExcel")]
        public async Task<JsonResult> ImportarExcel(IFormFile archivoExcel)
        {
            if (archivoExcel == null || archivoExcel.Length == 0)
            {
                return Json(new { success = false, message = "Por favor selecciona un archivo Excel válido (.xlsx)." });
            }

            try
            {
                var periodoSede = ObtenerPeriodoEmpresaSedeDTO();
                int sedeId = periodoSede?.EmpresaSedeId ?? 1;
                int usuarioId = ObtenerUsuarioId();

                using var stream = new MemoryStream();
                await archivoExcel.CopyToAsync(stream);
                stream.Position = 0;

                var res = MarketingLeadsHelper.ProcesarImportacionMasivaExcel(stream, sedeId, usuarioId);
                return Json(new
                {
                    success = res.Success,
                    total = res.TotalFilas,
                    insertados = res.Insertados,
                    duplicados = res.DuplicadosOmitidos,
                    errores = res.Errores,
                    mensajes = res.MensajesDetalle
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error al procesar la importación: {ex.Message}" });
            }
        }

        [HttpGet("BuscarContactos")]
        public JsonResult BuscarContactos(string term)
        {
            var list = MarketingLeadsHelper.BuscarLeadsOClientes(ConnStr, term);
            return Json(list);
        }
    }
}
