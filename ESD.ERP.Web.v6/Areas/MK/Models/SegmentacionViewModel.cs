using System;
using System.Collections.Generic;
using System.Linq;
using ESD.ERP.Web.Infrastructure;

namespace ESD.ERP.Web.Areas.MK.Models
{
    public class SegmentacionViewModel
    {
        public SegmentacionFiltroDTO Filtro { get; set; } = new SegmentacionFiltroDTO();
        public List<SegmentacionItemDTO> Resultados { get; set; } = new List<SegmentacionItemDTO>();

        // Paginación
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
        public int TotalRegistros => Resultados?.Count ?? 0;
        public int TotalPaginas => (int)Math.Ceiling((double)TotalRegistros / Math.Max(1, PageSize));
        public List<SegmentacionItemDTO> ItemsPaginados =>
            Resultados?.Skip((Page - 1) * PageSize).Take(PageSize).ToList() ?? new List<SegmentacionItemDTO>();

        // Métricas del segmento seleccionado
        public int TotalAudiencia => Resultados?.Count ?? 0;
        public decimal TotalFacturadoAudiencia => Resultados?.Sum(r => r.TotalFacturado) ?? 0;
        public decimal TicketPromedio => TotalAudiencia > 0 ? (TotalFacturadoAudiencia / TotalAudiencia) : 0;
        public int TotalVisitasMoodboard => Resultados?.Sum(r => r.TotalVisitasMoodboard) ?? 0;

        // Catálogos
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
            "Cliente Final"
        };

        public List<string> CanalesOrigenDisponibles { get; set; } = new List<string>
        {
            "WhatsApp Web / Redes",
            "Visita Moodboard",
            "Formulario Capacitación",
            "Showroom / Tienda",
            "Prospección"
        };

        public List<string> DistritosFrecuentes { get; set; } = new List<string>
        {
            "Miraflores",
            "Surco",
            "San Isidro",
            "San Borja",
            "La Molina",
            "Barranco",
            "Chorrillos",
            "Arequipa",
            "Ilo"
        };
    }
}
