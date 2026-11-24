using System;
using System.Collections.Generic;
using ESD.ERP.Web.Infrastructure;

namespace ESD.ERP.Web.Areas.MK.Models
{
    public class VisitaMoodboardViewModel
    {
        public List<VisitaItemDTO> Items { get; set; } = new List<VisitaItemDTO>();
        public VisitaMetricasDTO Metricas { get; set; } = new VisitaMetricasDTO();

        // Filtros
        public string FiltroTexto { get; set; }
        public DateTime? FechaDesde { get; set; }
        public DateTime? FechaHasta { get; set; }
        public string TipoRecorrido { get; set; } = "TODOS";
        public string EstadoOperativo { get; set; } = "TODOS";
        public string EstadoComercial { get; set; } = "TODOS";
        public int? AsesorId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
        public int TotalRegistros { get; set; }
        public int TotalPaginas => (int)Math.Ceiling((double)TotalRegistros / Math.Max(1, PageSize));

        // Catálogos
        public List<string> TiposRecorridoDisponibles { get; set; } = new List<string>
        {
            "Espacios de Materiales / Moodboard",
            "Asesoría Técnica de Producto",
            "Taller / Capacitación"
        };

        public List<string> EstadosOperativosDisponibles { get; set; } = new List<string>
        {
            "AGENDADA",
            "REALIZADA",
            "NO_ASISTIO",
            "REPROGRAMADA"
        };

        public List<string> EstadosComercialesDisponibles { get; set; } = new List<string>
        {
            "SIN_COTIZAR",
            "COTIZACION_ENVIADA",
            "GANADA_FACTURADA",
            "PERDIDA"
        };

        public List<AsesorVentaDTO> AsesoresDisponibles { get; set; } = new List<AsesorVentaDTO>();
    }
}
