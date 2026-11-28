using ESD.Core.Web;
using ESD.ERP.DTO;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;

namespace ESD.ERP.Web.Areas.RH.Models
{
   public class CargoPersonalViewModel : ViewModel
   {
      public CargoPersonalViewModel() {
         Title = "Cargo Personal";
      }

      public CargoPersonalDTO CargoPersonalDTO { get; set; }
      public List<SelectListItem> AreaList { get; set; }
   }
}
