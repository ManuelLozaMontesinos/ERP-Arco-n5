using ESD.Core.Logging;
using ESD.Core.Web;
using ESD.ERP.Common;
using ESD.ERP.DTO;
using ESD.ERP.Web.Areas.IV.Models;
using ESD.ERP.Web.Infrastructure;
using ESD.ERP.WebApiProxy;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ESD.ERP.Web.Areas.IV.Controllers
{
   [Area("IV")]
   [Route("[controller]")]
   public class ConsultaLlegadaController : AuthorizedController
   {
      private readonly IOrdenCompraEntregaProxy ordenCompraEntregaProxy;
      public ConsultaLlegadaController(
         IOrdenCompraEntregaProxy ordenCompraEntregaProxy
         )
      {
         this.ordenCompraEntregaProxy = ordenCompraEntregaProxy;
      }
      [Route("[action]")]
      public IActionResult Index()
      {
         ConsultaLlegadaViewModel controlMermaViewModel = new();

         controlMermaViewModel.MenuItemList = new List<MenuItem>
         {
            new MenuItem() { MenuItemType = MenuItemType.New }
         };

         controlMermaViewModel.SinProveedor = SiNoConstante.N;
         if (UsuarioEnRol(new List<string>() { "00004" }))
         {
            controlMermaViewModel.SinProveedor = SiNoConstante.S;
         }

         return PartialView(controlMermaViewModel);
      }
      [HttpPost("ListarBandeja")]
      public ActionResult ListarBandeja(string jsonModel)
      {

         Logger.InfoStart();

         ConsultaLlegadaViewModel model = JsonSerializer.Deserialize<ConsultaLlegadaViewModel>(jsonModel);

         model.OrdenCompraEntregaDTO.PageSize = ObtenerMaximoRegistrosBusqueda();
         // El SP aplica TOP(N): con esta expresión se queda con las N llegadas más cercanas a hoy
         // (antes "oce.fecha asc" se quedaba con las más antiguas). @orderBy es VARCHAR(100): mantenerla corta.
         // El orden final de presentación lo da OrdenarPorProximidad.
         model.OrdenCompraEntregaDTO.OrderBy = "ABS(DATEDIFF(d,GETDATE(),oce.fecha)),prv.razon_social,p.producto";

         model.OrdenCompraEntregaDTO.OrdenCompraProductoDTO.OrdenCompraDTO.PeriodoEmpresaSedeDTO = ObtenerPeriodoEmpresaSedeDTO(model.ViewModelState.CID);
         model.OrdenCompraEntregaDTO.OrdenCompraProductoDTO.OrdenCompraDTO.EstadoAprobacionDTO = new EstadoAprobacionDTO() { Codigo = EstadoAprobacionConstante.APROBADO };
         model.OrdenCompraEntregaDTO.OrdenCompraProductoDTO.ConCantidadPendiente = SiNoConstante.S;
         model.OrdenCompraEntregaDTO.Estado = EstadoConstante.ACTIVO;
         model.OrdenCompraEntregaDTO.OrdenCompraProductoDTO.OrdenCompraDTO.EstadoOrdenCompraList =
            new List<string>() { EstadoOrdenCompraConstante.INGRESO_PARCIAL, EstadoOrdenCompraConstante.ORDEN_COMPRA };

         try
         {
            List<OrdenCompraEntregaDTO> ordenCompraEntregaDTOList = OrdenarPorProximidad(ordenCompraEntregaProxy.Search(model.OrdenCompraEntregaDTO));

            int index = 1;
            var jsonData = new
            {
               total = 1,
               page = 1,
               records = ordenCompraEntregaDTOList.Count,
               rows = from f in ordenCompraEntregaDTOList.AsEnumerable()
                      select new
                      {
                         id = index++,
                         cell = new
                         {
                            f.OrdenCompraEntregaId,
                            RazonSocial = f.OrdenCompraProductoDTO?.OrdenCompraDTO?.ProveedorDTO?.RazonSocial ?? string.Empty,
                            Codigo = f.OrdenCompraProductoDTO?.ProductoDTO?.Codigo ?? string.Empty,
                            Producto = f.OrdenCompraProductoDTO?.ProductoDTO?.Descripcion ?? f.OrdenCompraProductoDTO?.Descripcion ?? string.Empty,
                            UnidadMedida = f.OrdenCompraProductoDTO?.ProductoDTO?.UnidadMedidaDTO?.Abreviatura ?? string.Empty,
                            Fecha = f.Fecha.HasValue ? f.Fecha.Value.ToShortDateString() : string.Empty,
                            f.Cantidad,
                            f.Estado
                         }
                      }
            };

            Logger.InfoFinish();
            return Json(jsonData, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
         }
         catch (Exception e)
         {
            Logger.Error(e);
            throw;
         }
      }

      /// <summary>
      /// Orden inicial de la bandeja: 1) Fecha, de la más próxima a hoy a la más lejana
      /// (primero hoy y las próximas llegadas en orden ascendente; luego las ya vencidas, de la más reciente a la más antigua),
      /// 2) Proveedor, 3) Código de producto. El usuario puede reordenar después desde la cabecera de la grilla.
      /// </summary>
      private static List<OrdenCompraEntregaDTO> OrdenarPorProximidad(List<OrdenCompraEntregaDTO> lista)
      {
         DateTime hoy = DateTime.Today;

         return (lista ?? new List<OrdenCompraEntregaDTO>())
            .OrderBy(x => x.Fecha.HasValue ? (x.Fecha.Value.Date >= hoy ? 0 : 1) : 2)
            .ThenBy(x => x.Fecha.HasValue ? Math.Abs((x.Fecha.Value.Date - hoy).Days) : int.MaxValue)
            .ThenBy(x => x.OrdenCompraProductoDTO?.OrdenCompraDTO?.ProveedorDTO?.RazonSocial ?? string.Empty, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.OrdenCompraProductoDTO?.ProductoDTO?.Codigo ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ToList();
      }
   }
}