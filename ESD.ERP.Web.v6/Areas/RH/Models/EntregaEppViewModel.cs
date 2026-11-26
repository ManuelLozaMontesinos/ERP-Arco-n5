using ESD.Core.Web;
using System.Collections.Generic;

namespace ESD.ERP.Web.Areas.RH.Models
{
   // Capital Humano > Maestros > Personal > Entrega de EPPs y Uniformes.
   // Antes era la pestaña "Control de Uniformes y EPPs" de Marketing > Entrega de Catálogos;
   // usa la misma tabla dbo.entrega_uniforme_epp, así que los registros existentes se conservan.
   public class EntregaEppViewModel : ViewModel
   {
      public EntregaEppViewModel()
      {
         Title = "Entrega de EPPs y Uniformes";
         EntregasList = new List<EntregaEppItem>();
      }

      public List<EntregaEppItem> EntregasList { get; set; }
   }

   // Filtros de la bandeja y de la exportación a Excel.
   public class EntregaEppFiltro
   {
      public string Texto { get; set; }
      public string CampoFecha { get; set; } // E = fecha de entrega, R = próxima renovación
      public string Desde { get; set; }      // yyyy-MM-dd
      public string Hasta { get; set; }      // yyyy-MM-dd
      public string Tipo { get; set; }
      public string Alerta { get; set; }     // V = vigente, P = por renovar, X = vencido
   }

   public class EntregaEppItem
   {
      public int EntregaUniformeId { get; set; }
      public string Codigo { get; set; }
      public int EmpresaSedeId { get; set; }
      public string SedeNombre { get; set; }
      public int? PersonalId { get; set; }
      public string ColaboradorNombre { get; set; }
      public string ColaboradorDoc { get; set; }
      public string Cargo { get; set; }
      public string TipoArticulo { get; set; }
      public string DescripcionArticulo { get; set; }
      public string Talla { get; set; }
      public int Cantidad { get; set; }
      public string FechaEntrega { get; set; }
      public string FechaRenovacion { get; set; }
      public string FechaEntregaIso { get; set; }
      public string FechaRenovacionIso { get; set; }
      public int EstadoEntregaId { get; set; }
      public int DiasParaRenovacion { get; set; }
      public bool RequiereRenovacion { get; set; }
      public string Observaciones { get; set; }
   }
}
