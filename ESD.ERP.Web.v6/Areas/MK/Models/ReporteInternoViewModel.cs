using ESD.Core.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;

namespace ESD.ERP.Web.Areas.MK.Models
{
   public class ReporteInternoViewModel : ViewModel
   {
      public ReporteInternoViewModel()
      {
         Title = "Reporte de Entregas y Movimientos Internos";
         FechaDesde = DateTime.Today.AddDays(-30);
         FechaHasta = DateTime.Today;
         AlmacenList = new List<SelectListItem>();
         TipoFiltroList = new List<SelectListItem>();
         ClaseProductoList = new List<SelectListItem>();
         CentroCostoList = new List<SelectListItem>();
      }

      public DateTime FechaDesde { get; set; }
      public DateTime FechaHasta { get; set; }
      public int AlmacenId { get; set; }
      public string TipoFiltro { get; set; } = "";
      public int ClaseProductoId { get; set; }
      public int CentroCostoId { get; set; }
      public string PersonalTexto { get; set; }
      public string ProductoTexto { get; set; }
      public string SoloSedeActual { get; set; } = "S";
      public bool TieneAlmacenesAutorizados { get; set; }

      public List<SelectListItem> AlmacenList { get; set; }
      public List<SelectListItem> TipoFiltroList { get; set; }
      public List<SelectListItem> ClaseProductoList { get; set; }
      public List<SelectListItem> CentroCostoList { get; set; }
   }
}

