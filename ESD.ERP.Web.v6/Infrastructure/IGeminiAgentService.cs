using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ESD.ERP.Web.Infrastructure
{
    public class HistorialMensajeItem
    {
        public string Rol { get; set; } // "user" o "model"
        public string Texto { get; set; }
    }

    public class AgentQueryRequest
    {
        public string Mensaje { get; set; }
        public string RutaActual { get; set; }
        public string ModuloActual { get; set; }
        public int UsuarioId { get; set; }
        public string UsuarioNombre { get; set; }
        public string RolNombre { get; set; }
        public List<HistorialMensajeItem> Historial { get; set; } = new List<HistorialMensajeItem>();
        public bool EsAdministrador { get; set; }
        public List<int> MenuIdsPermitidos { get; set; } = new List<int>();
        public List<string> ModulosPermitidos { get; set; } = new List<string>();
        public List<string> AreasPermitidas { get; set; } = new List<string>();
        public string SedeNombre { get; set; }
        public int EmpresaSedeId { get; set; }
        public int PeriodoAnio { get; set; }
        public string EmpresaNombre { get; set; }
        public string ClientRequestId { get; set; }
        public string ArchivoAdjuntoBase64 { get; set; }
        public string ArchivoAdjuntoNombre { get; set; }
        public string ArchivoAdjuntoMime { get; set; }

        [JsonIgnore]
        public Func<string, Task> OnProgressAsync { get; set; }
    }

    public class CopilotAlertaProactivaItem
    {
        public string Codigo { get; set; }
        public string Icono { get; set; }
        public string Severidad { get; set; } // "danger", "warning", "info"
        public string Titulo { get; set; }
        public string Valor { get; set; }
        public string PromptSugerido { get; set; }
    }

    public class CopilotArchivoDescarga
    {
        public string FileId { get; set; }
        public string Nombre { get; set; }
        public string Extension { get; set; }
        public string Tipo { get; set; } // "EXCEL", "PDF", "WORD"
        public long TamanoBytes { get; set; }
        public string TamanoFormateado { get; set; }
        public string UrlDescarga { get; set; }
    }

    public class CopilotGraficoData
    {
        public string Tipo { get; set; } // "doughnut", "bar", "line", "pie"
        public string Titulo { get; set; }
        public List<string> Etiquetas { get; set; } = new List<string>();
        public List<double> Valores { get; set; } = new List<double>();
        public List<string> Colores { get; set; }
        public string Nota { get; set; }
    }

    public class AgentQueryResponse
    {
        public bool Success { get; set; } = true;
        public string RespuestaMarkdown { get; set; }
        public string AccionSugerida { get; set; }
        public string UrlSugerida { get; set; }
        public string NombreModuloSugerido { get; set; }
        public bool EsGeminiActivo { get; set; }
        public string ModeloUsado { get; set; }
        public List<string> FuentesConsultadas { get; set; } = new List<string>();
        public string ErrorMessage { get; set; }
        public CopilotArchivoDescarga ArchivoDescarga { get; set; }
        public CopilotGraficoData Grafico { get; set; }
    }

    public interface IGeminiAgentService
    {
        Task<AgentQueryResponse> ProcesarConsultaAsync(AgentQueryRequest request);
        Task<List<CopilotAlertaProactivaItem>> ObtenerAlertasProactivasAsync(int empresaSedeId = 0, int? anio = null);
        bool TieneApiKeyConfigurada();
        string ObtenerModeloActivo();
    }
}
