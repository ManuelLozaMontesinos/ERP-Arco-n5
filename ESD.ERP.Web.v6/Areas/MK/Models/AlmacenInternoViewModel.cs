using ESD.Core.Web;
using ESD.ERP.DTO;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;

namespace ESD.ERP.Web.Areas.MK.Models
{
   public class AlmacenInternoViewModel : ViewModel
   {
      public AlmacenInternoViewModel()
      {
         Title = "Almacenes Internos - Movimientos";
         MovimientoAlmacenDTO = new MovimientoAlmacenDTO();
         MovimientoAlmacenProductoDTO = new MovimientoAlmacenProductoDTO();
         AlmacenList = new List<SelectListItem>();
         AlmacenTodosList = new List<SelectListItem>();
         AlmacenDestinoList = new List<SelectListItem>();
         TransaccionOperacionList = new List<SelectListItem>();
         CentroCostoList = new List<SelectListItem>();
         TipoDocumentoComercialList = new List<SelectListItem>();
      }

      public MovimientoAlmacenDTO MovimientoAlmacenDTO { get; set; }
      public MovimientoAlmacenProductoDTO MovimientoAlmacenProductoDTO { get; set; }

      public List<SelectListItem> AlmacenList { get; set; }
      public List<SelectListItem> AlmacenTodosList { get; set; }
      public List<SelectListItem> AlmacenDestinoList { get; set; }
      public List<SelectListItem> TransaccionOperacionList { get; set; }
      public List<SelectListItem> CentroCostoList { get; set; }
      public List<SelectListItem> TipoDocumentoComercialList { get; set; }

      public string OperacionCodigo { get; set; }
      public string TipoOperacionGrupo { get; set; } // "I" Ingreso, "S" Salida/Entrega, "T" Transferencia
      public string PersonalNombre { get; set; }
      public string PersonalDocumento { get; set; }
      public string RegRestringido { get; set; }
      public string SoloSedeActual { get; set; } = "S";
      public bool TieneAlmacenesAutorizados { get; set; }
      public int CantidadTransferenciasPendientes { get; set; }
   }
}

