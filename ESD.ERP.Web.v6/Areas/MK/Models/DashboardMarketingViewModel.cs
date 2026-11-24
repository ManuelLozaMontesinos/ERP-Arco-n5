using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ESD.ERP.Web.Areas.MK.Models
{
    public class DashboardMarketingViewModel
    {
        public int Anio { get; set; } = DateTime.Today.Year;
        public int? SedeId { get; set; }
        public string SedeNombre { get; set; } = "Todas las Sedes";
        public List<SelectListItem> SedesDisponibles { get; set; } = new List<SelectListItem>();
        public List<int> AniosDisponibles { get; set; } = new List<int>();

        // Métricas Principales (KPI Cards)
        public int TotalLeads { get; set; }
        public int TotalLeadsNuevos { get; set; }
        public int TotalLeadsCalificados { get; set; }
        public double TasaCalificacionLeads { get; set; }
        
        public int TotalVisitasRealizadas { get; set; }
        public int TotalVisitasAgendadas { get; set; }
        public int TotalVisitasGanadas { get; set; }
        public double TasaConversionMoodboard { get; set; }
        
        public decimal MontoTotalFacturado { get; set; }
        public decimal InversionCatalogosMes { get; set; }
        public decimal InversionCatalogosAnual { get; set; }
        public int TotalCatalogosEntregadosAnual { get; set; }

        // Funnel Comercial (4 Etapas)
        public int FunnelAgendadas { get; set; }
        public int FunnelRealizadas { get; set; }
        public int FunnelCotizadas { get; set; }
        public int FunnelGanadas { get; set; }

        // Gráfico 2: Evolución Mensual por Canal (JSON para Chart.js)
        public string MesesLabelsJson { get; set; } = "[]";
        public string LeadsCanalesSeriesJson { get; set; } = "[]";

        // Gráfico 3: Distribución por Marca de Catálogos (JSON para Chart.js)
        public string MarcasLabelsJson { get; set; } = "[]";
        public string MarcasValoresJson { get; set; } = "[]";

        // Gráfico 4: Rendimiento Comercial por Asesor (Top Asesores)
        public List<DashboardAsesorRendimientoDTO> TopAsesores { get; set; } = new List<DashboardAsesorRendimientoDTO>();
    }

    public class DashboardAsesorRendimientoDTO
    {
        public int AsesorId { get; set; }
        public string AsesorNombre { get; set; }
        public int VisitasAtendidas { get; set; }
        public int Cotizaciones { get; set; }
        public int VentasCerradas { get; set; }
        public decimal MontoFacturado { get; set; }
        public double TasaConversion => VisitasAtendidas > 0 ? Math.Round((double)VentasCerradas / VisitasAtendidas * 100, 1) : 0;
    }
}
