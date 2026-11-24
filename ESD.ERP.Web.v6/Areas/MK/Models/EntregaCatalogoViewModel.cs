using ESD.Core.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;

namespace ESD.ERP.Web.Areas.MK.Models
{
   public class EntregaCatalogoViewModel : ViewModel
   {
      public EntregaCatalogoViewModel()
      {
         Title = "Entrega de Catálogos y Muestrarios";
         FechaDesde = DateTime.Today.AddDays(-30);
         FechaHasta = DateTime.Today;
         FechaEntrega = DateTime.Today;
         TipoEntregaId = 1;
         EstadoEntregaId = 1;
         DetalleItems = new List<EntregaCatalogoDetalleItem>();
         BandejaItems = new List<EntregaCatalogoBandejaItem>();
         ReglasFidelizacionList = new List<EntregaCatalogoReglaItem>();
         PerfilCliente = new ClientePerfilFidelizacionDTO();
         Dashboard = new DashboardGerencialDTO();
         ClientesEnEsperaList = new List<ClienteEnEsperaDTO>();
         UniformesList = new List<EntregaUniformeItem>();
         CatalogosDisponiblesList = new List<CatalogoDisponibleDTO>();
      }

      // Identificadores de cabecera
      public int EntregaCatalogoId { get; set; }
      public string Codigo { get; set; }
      public int? MovAlmacenId { get; set; }
      public string MovAlmacenCodigo { get; set; }
      public int EmpresaSedeId { get; set; }
      public int AlmacenId { get; set; }
      public int TipoEntregaId { get; set; }
      public int EstadoEntregaId { get; set; }
      public DateTime FechaEntrega { get; set; }

      // Cliente / Receptor
      public int? ClienteProveedorId { get; set; }
      public string ClienteNombre { get; set; }
      public string ClienteRucDni { get; set; }
      public string ClienteTelefono { get; set; }
      public string ClienteCorreo { get; set; }

      // Perfil y Reglas de Fidelización (Fase 2)
      public string TierCliente { get; set; }
      public string CumpleReglaFidelizacion { get; set; }
      public decimal? MontoCompraAnual { get; set; }
      public int MesesRecurrencia { get; set; }
      public ClientePerfilFidelizacionDTO PerfilCliente { get; set; }
      public List<EntregaCatalogoReglaItem> ReglasFidelizacionList { get; set; }

      // Fases 3 y 4: Clientes en Espera, Dashboard BI y Uniformes
      public DashboardGerencialDTO Dashboard { get; set; }
      public List<ClienteEnEsperaDTO> ClientesEnEsperaList { get; set; }
      public List<EntregaUniformeItem> UniformesList { get; set; }

      // Vendedora / Responsable
      public int? VendedorId { get; set; }
      public string VendedoraNombre { get; set; }

      // Comprobante referencial (si es Venta)
      public string ComprobanteTipo { get; set; }
      public string ComprobanteSerieNum { get; set; }

      public string Observaciones { get; set; }
      public string CargoDigitalUrl { get; set; }

      // Filtros de búsqueda para Index
      public DateTime FechaDesde { get; set; }
      public DateTime FechaHasta { get; set; }
      public string FiltroTexto { get; set; }
      public int? FiltroTipoEntregaId { get; set; }
      public int? FiltroEstadoEntregaId { get; set; }

      // Tarjetas de Métricas Resumen
      public int TotalEntregadosMes { get; set; }
      public int TotalPendientes { get; set; }
      public int TotalVentas { get; set; }
      public int TotalObsequios { get; set; }

      // Detalle de productos
      public List<EntregaCatalogoDetalleItem> DetalleItems { get; set; }
      public List<EntregaCatalogoBandejaItem> BandejaItems { get; set; }

      // Listas desplegables para UI
      public List<SelectListItem> SedesList { get; set; }
      public List<SelectListItem> AlmacenesList { get; set; }
      public List<SelectListItem> TiposEntregaList { get; set; }
      public List<SelectListItem> EstadosEntregaList { get; set; }
      public List<SelectListItem> VendedoresList { get; set; }
      public List<SelectListItem> CatalogosList { get; set; }
      public List<CatalogoDisponibleDTO> CatalogosDisponiblesList { get; set; }
   }

   public class CatalogoDisponibleDTO
   {
      public int ProductoId { get; set; }
      public string Codigo { get; set; }
      public string Descripcion { get; set; }
      public decimal StockDisponible { get; set; }
   }

   public class EntregaCatalogoDetalleItem
   {
      public int EntregaCatalogoDetalleId { get; set; }
      public int ProductoId { get; set; }
      public string ProductoCodigo { get; set; }
      public string ProductoDescripcion { get; set; }
      public int Cantidad { get; set; }
      public decimal PrecioUnitario { get; set; }
      public decimal StockDisponible { get; set; }
      public string Observacion { get; set; }
   }

   public class EntregaCatalogoBandejaItem
   {
      public int EntregaCatalogoId { get; set; }
      public string Codigo { get; set; }
      public int? MovAlmacenId { get; set; }
      public string MovAlmacenCodigo { get; set; }
      public string Fecha { get; set; }
      public string SedeNombre { get; set; }
      public string AlmacenNombre { get; set; }
      public int TipoEntregaId { get; set; }
      public string TipoEntregaNombre { get; set; }
      public int EstadoEntregaId { get; set; }
      public string EstadoEntregaNombre { get; set; }
      public string EstadoBadge { get; set; }
      public string ClienteNombre { get; set; }
      public string ClienteRucDni { get; set; }
      public string VendedoraNombre { get; set; }
      public string Comprobante { get; set; }
      public int TotalUnidades { get; set; }
      public string ResumenCatalogos { get; set; }
      public string Observaciones { get; set; }
      public string CargoUrl { get; set; }
      public string UsuarioRegistro { get; set; }

      // Datos de Fidelización (Fase 2)
      public string TierCliente { get; set; }
      public string TierBadgeColor { get; set; }
      public string CumpleReglaFidelizacion { get; set; }
      public decimal MontoCompraAnual { get; set; }
      public int MesesRecurrencia { get; set; }
   }

   public class ClientePerfilFidelizacionDTO
   {
      public int ClienteProveedorId { get; set; }
      public string TierCodigo { get; set; } = "REGULAR";
      public string TierNombre { get; set; } = "Cliente Regular / Sin compras suficientes";
      public string BadgeColor { get; set; } = "badge-secondary";
      public decimal MontoComprasAnual { get; set; }
      public int MesesRecurrencia { get; set; }
      public int TotalFacturas { get; set; }
      public string UltimaCompraFecha { get; set; }
      public int EntregasRecibidasAnio { get; set; }
      public int CantidadMaxBonificada { get; set; }
      public int CupoDisponible { get; set; }
      public bool EsElegibleObsequio { get; set; }
      public string MensajeRegla { get; set; }
   }

   public class EntregaCatalogoReglaItem
   {
      public int ReglaId { get; set; }
      public string TierCodigo { get; set; }
      public string NombreRegla { get; set; }
      public decimal MontoMinimoAnual { get; set; }
      public int MesesRecurrenciaMinima { get; set; }
      public int CantidadMaxBonificada { get; set; }
      public string BadgeColor { get; set; }
      public string Descripcion { get; set; }
      public string Estado { get; set; }
   }

   // ==========================================
   // FASE 3: CLIENTES EN ESPERA Y DASHBOARD BI
   // ==========================================

   public class ClienteEnEsperaDTO
   {
      public int EntregaCatalogoId { get; set; }
      public string Codigo { get; set; }
      public int? MovAlmacenId { get; set; }
      public string MovAlmacenCodigo { get; set; }
      public string FechaSolicitud { get; set; }
      public int DiasEnEspera { get; set; }
      public string ClienteNombre { get; set; }
      public string ClienteRucDni { get; set; }
      public string ClienteTelefono { get; set; }
      public string VendedoraNombre { get; set; }
      public string TierCliente { get; set; }
      public string TierBadgeColor { get; set; }
      public int ProductoId { get; set; }
      public string CatalogoNombre { get; set; }
      public int CantidadSolicitada { get; set; }
      public decimal StockActualAlmacen { get; set; }
      public bool TieneStockDisponible { get; set; }
      public string Observaciones { get; set; }
   }

   public class DashboardGerencialDTO
   {
      public decimal InversionTotalMes { get; set; }
      public decimal InversionTotalAnual { get; set; }
      public int TotalEntregadosMes { get; set; }
      public int TotalEntregadosAnual { get; set; }
      public int TotalVentasMes { get; set; }
      public int TotalObsequiosMes { get; set; }
      public double PorcentajeBonificados { get; set; }
      public double PorcentajeVentas { get; set; }
      public int TotalClientesEnEspera { get; set; }
      public int CatalogosEnQuiebreStock { get; set; }

      public List<string> TopCatalogosLabels { get; set; } = new List<string>();
      public List<int> TopCatalogosData { get; set; } = new List<int>();

      public List<string> TierLabels { get; set; } = new List<string>();
      public List<int> TierData { get; set; } = new List<int>();

      public List<string> MesesLabels { get; set; } = new List<string>();
      public List<int> MesesData { get; set; } = new List<int>();

      public List<string> SedeLabels { get; set; } = new List<string>();
      public List<int> SedeData { get; set; } = new List<int>();

      public List<SemaforoStockItem> SemaforoStockList { get; set; } = new List<SemaforoStockItem>();
   }

   public class SemaforoStockItem
   {
      public int ProductoId { get; set; }
      public string Codigo { get; set; }
      public string Descripcion { get; set; }
      public decimal StockCentral { get; set; }
      public decimal StockIlo { get; set; }
      public decimal StockTotal { get; set; }
      public decimal ConsumoMes { get; set; }
      public string SemaforoBadge { get; set; } // "badge-danger", "badge-warning", "badge-success"
      public string SemaforoTexto { get; set; } // "AGOTADO", "CRÍTICO", "ÓPTIMO"
      public int SugerenciaLote { get; set; }
   }

   // ==========================================
   // FASE 4: CONTROL DE UNIFORMES Y EPPS
   // ==========================================

   public class EntregaUniformeItem
   {
      public int EntregaUniformeId { get; set; }
      public string Codigo { get; set; }
      public int? MovAlmacenId { get; set; }
      public string MovAlmacenCodigo { get; set; }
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
      public string EstadoEntregaNombre { get; set; }
      public string EstadoBadge { get; set; }
      public int DiasParaRenovacion { get; set; }
      public bool RequiereRenovacion { get; set; }
      public string Observaciones { get; set; }
   }
}