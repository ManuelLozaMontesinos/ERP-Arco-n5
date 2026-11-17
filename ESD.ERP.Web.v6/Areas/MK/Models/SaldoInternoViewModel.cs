using ESD.Core.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;

namespace ESD.ERP.Web.Areas.MK.Models
{
   public class SaldoInternoViewModel : ViewModel
   {
      public SaldoInternoViewModel()
      {
         Title = "Saldos de Almacenes Internos";
         AlmacenList = new List<SelectListItem>();
         MesContableList = new List<SelectListItem>();
         ClaseProductoList = new List<SelectListItem>();
      }

      public int AlmacenId { get; set; }
      public int MesContableId { get; set; }
      public int ClaseProductoId { get; set; }
      public string FiltroTexto { get; set; }
      public string SoloSedeActual { get; set; } = "S";
      public string SoloConStock { get; set; } = "S";
      public string SoloStockCritico { get; set; } = "N";
      public bool TieneAlmacenesAutorizados { get; set; }

      public List<SelectListItem> AlmacenList { get; set; }
      public List<SelectListItem> MesContableList { get; set; }
      public List<SelectListItem> ClaseProductoList { get; set; }
   }
}

