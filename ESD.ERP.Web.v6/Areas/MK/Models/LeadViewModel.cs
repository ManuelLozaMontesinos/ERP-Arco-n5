using System;
using System.Collections.Generic;
using ESD.ERP.Web.Infrastructure;

namespace ESD.ERP.Web.Areas.MK.Models
{
    public class LeadViewModel
    {
        public List<LeadItemDTO> Items { get; set; } = new List<LeadItemDTO>();
        public LeadMetricasDTO Metricas { get; set; } = new LeadMetricasDTO();

        // Filtros de búsqueda
        public string FiltroTexto { get; set; }
        public DateTime? FechaDesde { get; set; }
        public DateTime? FechaHasta { get; set; }
        public string LineaNegocio { get; set; } = "TODOS";
        public string RubroPerfil { get; set; } = "TODOS";
        public string CanalOrigen { get; set; } = "TODOS";
        public string EstadoLead { get; set; } = "TODOS";
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
        public int TotalRegistros { get; set; }
        public int TotalPaginas => (int)Math.Ceiling((double)TotalRegistros / Math.Max(1, PageSize));

        // Catálogos para formularios
        public List<string> LineasNegocioDisponibles { get; set; } = new List<string>
        {
            "DISTRIBUCIÓN B2B",
            "PROYECTOS / VENTA DIRECTA"
        };

        public List<string> RubrosPerfilDisponibles { get; set; } = new List<string>
        {
            "Arquitecto / Diseñador",
            "Constructor / Contratista",
            "Distribuidor / Ferretería",
            "Cliente Final",
            "Otro"
        };

        public List<string> CanalesOrigenDisponibles { get; set; } = new List<string>
        {
            "WhatsApp Web / Redes",
            "Visita Moodboard",
            "Formulario Capacitación",
            "Showroom / Tienda",
            "Prospección"
        };

        public List<string> EstadosLeadDisponibles { get; set; } = new List<string>
        {
            "NUEVO",
            "CONTACTADO",
            "CALIFICADO",
            "COTIZANDO",
            "CONVERTIDO_CLIENTE",
            "DESCARTADO"
        };

        public List<AsesorVentaDTO> AsesoresDisponibles { get; set; } = new List<AsesorVentaDTO>();
    }
}
