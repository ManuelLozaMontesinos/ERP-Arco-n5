using ESD.Core.Web;
using ESD.ERP.DTO;

namespace ESD.ERP.Web.Areas.RH.Models
{
   public class AreaViewModel : ViewModel
   {
      public AreaViewModel()
      {
         Title = "Áreas";
      }

      public AreaDTO AreaDTO { get; set; }
      public int CargosActivos { get; set; }
   }
}
