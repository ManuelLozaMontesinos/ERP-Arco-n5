using ESD.ERP.DTO;
using ESD.ERP.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ESD.ERP.Web.Controllers
{
    public class PreguntaInputModel
    {
        public string Mensaje { get; set; }
        public string RutaActual { get; set; }
        public string ModuloActual { get; set; }
        public List<HistorialMensajeItem> Historial { get; set; }
        public string ClientRequestId { get; set; }
        public string ArchivoAdjuntoBase64 { get; set; }
        public string ArchivoAdjuntoNombre { get; set; }
        public string ArchivoAdjuntoMime { get; set; }
    }

    [Route("[controller]")]
    public class AiAssistantController : AuthorizedController
    {
        private readonly IGeminiAgentService _agentService;
        private readonly IHubContext<NotifyHub> _hubContext;

        public AiAssistantController(IGeminiAgentService agentService, IHubContext<NotifyHub> hubContext)
        {
            _agentService = agentService;
            _hubContext = hubContext;
        }

        [HttpPost("Preguntar")]
        public async Task<IActionResult> Preguntar([FromBody] PreguntaInputModel input)
        {
            if (string.IsNullOrWhiteSpace(input?.Mensaje) && string.IsNullOrWhiteSpace(input?.ArchivoAdjuntoBase64))
            {
                return Json(new { success = false, message = "Por favor escribe una consulta o adjunta un archivo para analizar." });
            }

            try
            {
                int usuarioId = ObtenerUsuarioId();

                // Validación estricta: BOWIE es de uso exclusivo para usuarios con rol Administrador
                if (!EsAdministrador() || !CopilotSecurityHelper.UsuarioTieneAccesoBowie(usuarioId, HttpContext))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Acceso restringido: BOWIE es de uso exclusivo para usuarios con rol de Administrador."
                    });
                }

                var usuarioDto = ObtenerUsuarioDTO();
                var roles = ObtenerRoles();
                string rolNombre = (roles != null && roles.Count > 0) ? string.Join(", ", roles) : "Colaborador";
                string nombreUsuario = usuarioDto?.NombreCompleto ?? usuarioDto?.UsuarioLogon ?? User?.Identity?.Name ?? "Usuario";

                bool esAdmin = EsAdministrador();
                var permisos = ObtenerPermisosUsuario() ?? new List<RolMenuDTO>();
                var menuIds = permisos.Where(p => p.Lectura == "S").Select(p => p.MenuId).Distinct().ToList();
                var modulos = permisos.Where(p => p.Lectura == "S" && p.MenuDTO != null && !string.IsNullOrWhiteSpace(p.MenuDTO.Nombre))
                                      .Select(p => p.MenuDTO.Nombre)
                                      .Distinct().ToList();
                var areas = permisos.Where(p => p.Lectura == "S" && p.MenuDTO != null && !string.IsNullOrWhiteSpace(p.MenuDTO.Area))
                                    .Select(p => p.MenuDTO.Area)
                                    .Distinct().ToList();

                string sedeNombre = "Sede Central";
                string empresaNombre = "Grupo Arco";
                int empresaSedeId = 0;
                int periodoAnio = DateTime.Today.Year;

                try
                {
                    var pesDto = ObtenerPeriodoEmpresaSedeDTO();
                    if (pesDto?.PeriodoDTO != null && pesDto.PeriodoDTO.Codigo > 2000)
                    {
                        periodoAnio = pesDto.PeriodoDTO.Codigo;
                    }
                    if (pesDto?.EmpresaSedeDTO != null)
                    {
                        empresaSedeId = pesDto.EmpresaSedeDTO.EmpresaSedeId;
                        if (!string.IsNullOrWhiteSpace(pesDto.EmpresaSedeDTO.Nombre))
                            sedeNombre = pesDto.EmpresaSedeDTO.Nombre;
                        if (pesDto.EmpresaSedeDTO.EmpresaDTO != null && !string.IsNullOrWhiteSpace(pesDto.EmpresaSedeDTO.EmpresaDTO.NombreComercial))
                            empresaNombre = pesDto.EmpresaSedeDTO.EmpresaDTO.NombreComercial;
                    }
                }
                catch { }

                var req = new AgentQueryRequest
                {
                    Mensaje = (input.Mensaje ?? "").Trim(),
                    RutaActual = input.RutaActual,
                    ModuloActual = input.ModuloActual,
                    UsuarioId = usuarioId,
                    UsuarioNombre = nombreUsuario,
                    RolNombre = rolNombre,
                    Historial = input.Historial ?? new List<HistorialMensajeItem>(),
                    EsAdministrador = esAdmin,
                    MenuIdsPermitidos = menuIds,
                    ModulosPermitidos = modulos,
                    AreasPermitidas = areas,
                    SedeNombre = sedeNombre,
                    EmpresaSedeId = empresaSedeId,
                    PeriodoAnio = periodoAnio,
                    EmpresaNombre = empresaNombre,
                    ClientRequestId = input.ClientRequestId,
                    ArchivoAdjuntoBase64 = input.ArchivoAdjuntoBase64,
                    ArchivoAdjuntoNombre = input.ArchivoAdjuntoNombre,
                    ArchivoAdjuntoMime = input.ArchivoAdjuntoMime,
                    OnProgressAsync = async paso =>
                    {
                        try
                        {
                            if (_hubContext != null && usuarioId > 0 && !string.IsNullOrWhiteSpace(input.ClientRequestId) && !string.IsNullOrWhiteSpace(paso))
                            {
                                await _hubContext.Clients.User(usuarioId.ToString())
                                    .SendAsync("bowieProgress", input.ClientRequestId, paso);
                            }
                        }
                        catch { }
                    }
                };

                var resultado = await _agentService.ProcesarConsultaAsync(req);

                return Json(new
                {
                    success = resultado.Success,
                    respuestaMarkdown = resultado.RespuestaMarkdown,
                    accionSugerida = resultado.AccionSugerida,
                    urlSugerida = resultado.UrlSugerida,
                    nombreModuloSugerido = resultado.NombreModuloSugerido,
                    esGeminiActivo = resultado.EsGeminiActivo,
                    modeloUsado = resultado.ModeloUsado,
                    fuentesConsultadas = resultado.FuentesConsultadas,
                    archivoDescarga = resultado.ArchivoDescarga,
                    grafico = resultado.Grafico
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = $"Error en el asistente: {ex.Message}"
                });
            }
        }

        [HttpGet("DescargarArchivo")]
        public IActionResult DescargarArchivo(string fileId)
        {
            if (string.IsNullOrWhiteSpace(fileId))
                return NotFound();

            int usuarioId = ObtenerUsuarioId();
            if (!EsAdministrador() || !CopilotSecurityHelper.UsuarioTieneAccesoBowie(usuarioId, HttpContext))
                return StatusCode(403, "Acceso denegado: BOWIE es de uso exclusivo para administradores.");

            var archivo = CopilotFileService.ObtenerArchivo(fileId);
            if (archivo == null)
                return Content("<div style='font-family:Segoe UI,sans-serif;padding:30px;color:#B91C1C;'><h3>Archivo no disponible</h3><p>El enlace ha expirado o ya no existe en el servidor. Por favor pídele a Bowie en el chat que vuelva a generar el documento.</p></div>", "text/html");

            if (archivo.SolicitanteUsuarioId > 0 && archivo.SolicitanteUsuarioId != usuarioId && !EsAdministrador())
                return StatusCode(403, "No tienes permiso para descargar este archivo.");

            return File(archivo.Bytes, archivo.TipoMime, archivo.NombreArchivo);
        }

        [HttpGet("Estado")]
        public IActionResult Estado()
        {
            int usuarioId = ObtenerUsuarioId();
            bool tieneAcceso = EsAdministrador() && CopilotSecurityHelper.UsuarioTieneAccesoBowie(usuarioId, HttpContext);

            return Json(new
            {
                tieneApiKey = _agentService.TieneApiKeyConfigurada(),
                modelo = _agentService.ObtenerModeloActivo(),
                usuario = User?.Identity?.Name,
                tieneAcceso = tieneAcceso,
                modoAdmin = EsAdministrador()
            });
        }

        [HttpGet("AlertasProactivas")]
        public async Task<IActionResult> AlertasProactivas()
        {
            int usuarioId = ObtenerUsuarioId();
            if (!EsAdministrador() || !CopilotSecurityHelper.UsuarioTieneAccesoBowie(usuarioId, HttpContext))
            {
                return Json(new { success = false, alertas = Array.Empty<object>() });
            }

            int empresaSedeId = 0;
            int? periodoAnio = null;
            try
            {
                var pesDto = ObtenerPeriodoEmpresaSedeDTO();
                if (pesDto?.EmpresaSedeDTO != null) empresaSedeId = pesDto.EmpresaSedeDTO.EmpresaSedeId;
                if (pesDto?.PeriodoDTO != null && pesDto.PeriodoDTO.Codigo > 2000)
                    periodoAnio = pesDto.PeriodoDTO.Codigo;
            }
            catch { }

            var alertas = await _agentService.ObtenerAlertasProactivasAsync(empresaSedeId, periodoAnio);
            return Json(new { success = true, alertas });
        }
    }
}
