using OfficeOpenXml;
using ExcelFillStyle = OfficeOpenXml.Style.ExcelFillStyle;
using ExcelHorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment;
using ExcelVerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment;
using ExcelBorderStyle = OfficeOpenXml.Style.ExcelBorderStyle;
using iText.Barcodes;
using iText.IO.Image;
using iText.Kernel.Colors;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Borders;
using iText.Layout.Element;
using iText.Layout.Properties;
using ESD.ERP.Web.Areas.MK.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;

namespace ESD.ERP.Web.Infrastructure
{
   public static class EntregaCatalogoHelper
   {
      public static (List<EntregaCatalogoBandejaItem> Items, int TotalRecords, int TotalEntregadosMes, int TotalPendientes, int TotalVentas, int TotalObsequios) 
         ObtenerBandeja(string connStr, int empresaSedeId, DateTime fechaDesde, DateTime fechaHasta, string filtroTexto, int? tipoId, int? estadoId, int page, int pageSize)
      {
         var items = new List<EntregaCatalogoBandejaItem>();
         int totalRecords = 0;
         int totalEntregadosMes = 0;
         int totalPendientes = 0;
         int totalVentas = 0;
         int totalObsequios = 0;

         using var conn = new SqlConnection(connStr);
         conn.Open();

         // 1. Obtener métricas de resumen
         using (var cmdMetrics = conn.CreateCommand())
         {
            cmdMetrics.CommandText = @"
               SELECT 
                  ISNULL(SUM(CASE WHEN estado_entrega_id = 1 AND MONTH(fecha_entrega) = MONTH(GETDATE()) AND YEAR(fecha_entrega) = YEAR(GETDATE()) THEN 1 ELSE 0 END), 0) AS EntregadosMes,
                  ISNULL(SUM(CASE WHEN estado_entrega_id = 2 THEN 1 ELSE 0 END), 0) AS Pendientes,
                  ISNULL(SUM(CASE WHEN tipo_entrega_id = 1 AND MONTH(fecha_entrega) = MONTH(GETDATE()) AND YEAR(fecha_entrega) = YEAR(GETDATE()) THEN 1 ELSE 0 END), 0) AS VentasMes,
                  ISNULL(SUM(CASE WHEN tipo_entrega_id = 2 AND MONTH(fecha_entrega) = MONTH(GETDATE()) AND YEAR(fecha_entrega) = YEAR(GETDATE()) THEN 1 ELSE 0 END), 0) AS ObsequiosMes
               FROM dbo.entrega_catalogo
               WHERE estado = 'A'";
            if (empresaSedeId > 0)
            {
               cmdMetrics.CommandText += " AND empresa_sede_id = @sedeId";
               cmdMetrics.Parameters.AddWithValue("@sedeId", empresaSedeId);
            }

            using var rMetrics = cmdMetrics.ExecuteReader();
            if (rMetrics.Read())
            {
               totalEntregadosMes = Convert.ToInt32(rMetrics["EntregadosMes"]);
               totalPendientes = Convert.ToInt32(rMetrics["Pendientes"]);
               totalVentas = Convert.ToInt32(rMetrics["VentasMes"]);
               totalObsequios = Convert.ToInt32(rMetrics["ObsequiosMes"]);
            }
         }

         // 2. Consulta de bandeja con filtros y paginación
         using (var cmd = conn.CreateCommand())
         {
            string where = "ec.estado = 'A' AND CAST(ec.fecha_entrega AS DATE) BETWEEN @desde AND @hasta";
            cmd.Parameters.AddWithValue("@desde", fechaDesde.Date);
            cmd.Parameters.AddWithValue("@hasta", fechaHasta.Date);

            if (empresaSedeId > 0)
            {
               where += " AND ec.empresa_sede_id = @sedeId";
               cmd.Parameters.AddWithValue("@sedeId", empresaSedeId);
            }
            if (tipoId.HasValue && tipoId.Value > 0)
            {
               where += " AND ec.tipo_entrega_id = @tipoId";
               cmd.Parameters.AddWithValue("@tipoId", tipoId.Value);
            }
            if (estadoId.HasValue && estadoId.Value > 0)
            {
               where += " AND ec.estado_entrega_id = @estadoId";
               cmd.Parameters.AddWithValue("@estadoId", estadoId.Value);
            }
            if (!string.IsNullOrWhiteSpace(filtroTexto))
            {
               where += @" AND (
                  ec.codigo LIKE @filtro OR 
                  ec.cliente_nombre LIKE @filtro OR 
                  ec.cliente_ruc_dni LIKE @filtro OR 
                  ec.vendedora_nombre LIKE @filtro OR
                  ec.comprobante_serie_num LIKE @filtro OR
                  ec.tier_cliente LIKE @filtro
               )";
               cmd.Parameters.AddWithValue("@filtro", $"%{filtroTexto.Trim()}%");
            }

            cmd.CommandText = $@"
               SELECT COUNT(*) FROM dbo.entrega_catalogo ec WHERE {where};

               SELECT 
                  ec.entrega_catalogo_id, ec.codigo, ec.fecha_entrega,
                  es.nombre AS sede_nombre, a.nombre AS almacen_nombre,
                  ect.tipo_entrega_id, ect.nombre AS tipo_entrega_nombre,
                  ece.estado_entrega_id, ece.nombre AS estado_entrega_nombre, ece.color_badge,
                  ec.cliente_nombre, ISNULL(ec.cliente_ruc_dni, '') AS cliente_ruc_dni,
                  ec.vendedora_nombre,
                  ec.mov_almacen_id, ISNULL(ma.mov_almacen, '') AS mov_almacen_codigo,
                  LTRIM(RTRIM(ISNULL(ec.comprobante_tipo, '') + ' ' + ISNULL(ec.comprobante_serie_num, ''))) AS comprobante,
                  ISNULL(ec.observaciones, '') AS observaciones,
                  ISNULL(u.usuario_logon, '') AS usuario_reg,
                  ISNULL(ec.tier_cliente, 'REGULAR') AS tier_cliente,
                  ISNULL(ec.cumple_regla_fidelizacion, 'S') AS cumple_regla,
                  ISNULL(ec.monto_compra_anual, 0) AS monto_anual,
                  ISNULL(ec.meses_recurrencia, 0) AS meses_recurrencia,
                  ISNULL((SELECT SUM(d.cantidad) FROM dbo.entrega_catalogo_detalle d WHERE d.entrega_catalogo_id = ec.entrega_catalogo_id AND d.estado = 'A'), 0) AS total_unidades,
                  ISNULL((
                     SELECT STRING_AGG(p.descripcion + ' (' + CAST(d.cantidad AS VARCHAR) + ')', ', ')
                     FROM dbo.entrega_catalogo_detalle d
                     INNER JOIN dbo.producto p ON d.producto_id = p.producto_id
                     WHERE d.entrega_catalogo_id = ec.entrega_catalogo_id AND d.estado = 'A'
                  ), 'Sin detalle') AS resumen_catalogos
               FROM dbo.entrega_catalogo ec
               INNER JOIN dbo.entrega_catalogo_tipo ect ON ec.tipo_entrega_id = ect.tipo_entrega_id
               INNER JOIN dbo.entrega_catalogo_estado ece ON ec.estado_entrega_id = ece.estado_entrega_id
               INNER JOIN dbo.empresa_sede es ON ec.empresa_sede_id = es.empresa_sede_id
               INNER JOIN dbo.almacen a ON ec.almacen_id = a.almacen_id
               LEFT JOIN dbo.mov_almacen ma ON ec.mov_almacen_id = ma.mov_almacen_id
               LEFT JOIN dbo.usuario u ON ec.usuario_creacion_id = u.usuario_id
               WHERE {where}
               ORDER BY ec.fecha_entrega DESC, ec.entrega_catalogo_id DESC
               OFFSET @offset ROWS FETCH NEXT @limit ROWS ONLY;";

            cmd.Parameters.AddWithValue("@offset", (page - 1) * pageSize);
            cmd.Parameters.AddWithValue("@limit", pageSize);

            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
               totalRecords = Convert.ToInt32(r[0]);
            }

            if (r.NextResult())
            {
               while (r.Read())
               {
                  string tier = r["tier_cliente"].ToString();
                  string tierBadge = "secondary";
                  if (tier == "PLATINO") tierBadge = "purple text-white";
                  else if (tier == "ORO") tierBadge = "warning text-dark";
                  else if (tier == "PLATA") tierBadge = "info";

                  items.Add(new EntregaCatalogoBandejaItem
                  {
                     EntregaCatalogoId = Convert.ToInt32(r["entrega_catalogo_id"]),
                     Codigo = r["codigo"].ToString(),
                     MovAlmacenId = r["mov_almacen_id"] != DBNull.Value ? Convert.ToInt32(r["mov_almacen_id"]) : (int?)null,
                     MovAlmacenCodigo = r["mov_almacen_codigo"]?.ToString(),
                     Fecha = Convert.ToDateTime(r["fecha_entrega"]).ToString("dd/MM/yyyy HH:mm"),
                     SedeNombre = r["sede_nombre"].ToString(),
                     AlmacenNombre = r["almacen_nombre"].ToString(),
                     TipoEntregaId = Convert.ToInt32(r["tipo_entrega_id"]),
                     TipoEntregaNombre = r["tipo_entrega_nombre"].ToString(),
                     EstadoEntregaId = Convert.ToInt32(r["estado_entrega_id"]),
                     EstadoEntregaNombre = r["estado_entrega_nombre"].ToString(),
                     EstadoBadge = r["color_badge"].ToString(),
                     ClienteNombre = r["cliente_nombre"].ToString(),
                     ClienteRucDni = r["cliente_ruc_dni"].ToString(),
                     VendedoraNombre = r["vendedora_nombre"].ToString(),
                     Comprobante = string.IsNullOrWhiteSpace(r["comprobante"].ToString()) ? "-" : r["comprobante"].ToString().Trim(),
                     Observaciones = r["observaciones"].ToString(),
                     UsuarioRegistro = r["usuario_reg"].ToString(),
                     TotalUnidades = Convert.ToInt32(r["total_unidades"]),
                     ResumenCatalogos = r["resumen_catalogos"].ToString(),
                     TierCliente = tier,
                     TierBadgeColor = tierBadge,
                     CumpleReglaFidelizacion = r["cumple_regla"].ToString(),
                     MontoCompraAnual = Convert.ToDecimal(r["monto_anual"]),
                     MesesRecurrencia = Convert.ToInt32(r["meses_recurrencia"])
                  });
               }
            }
         }

         return (items, totalRecords, totalEntregadosMes, totalPendientes, totalVentas, totalObsequios);
      }

      public static EntregaCatalogoViewModel ObtenerPorId(string connStr, int entregaCatalogoId)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();

         var model = new EntregaCatalogoViewModel();

         using (var cmd = conn.CreateCommand())
         {
            cmd.CommandText = @"
               SELECT 
                  ec.entrega_catalogo_id, ec.codigo, ec.empresa_sede_id, ec.almacen_id,
                  ec.tipo_entrega_id, ec.estado_entrega_id, ec.fecha_entrega,
                  ec.cliente_proveedor_id, ec.cliente_nombre, ec.cliente_ruc_dni,
                  ec.cliente_telefono, ec.cliente_correo,
                  ec.vendedor_id, ec.vendedora_nombre,
                  ec.comprobante_tipo, ec.comprobante_serie_num,
                  ec.observaciones, ec.cargo_digital_url, ec.monto_compra_anual,
                  ISNULL(ec.tier_cliente, 'REGULAR') AS tier_cliente,
                  ISNULL(ec.cumple_regla_fidelizacion, 'S') AS cumple_regla,
                  ISNULL(ec.meses_recurrencia, 0) AS meses_recurrencia
               FROM dbo.entrega_catalogo ec
               WHERE ec.entrega_catalogo_id = @id";
            cmd.Parameters.AddWithValue("@id", entregaCatalogoId);

            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;

            model.EntregaCatalogoId = Convert.ToInt32(r["entrega_catalogo_id"]);
            model.Codigo = r["codigo"].ToString();
            model.EmpresaSedeId = Convert.ToInt32(r["empresa_sede_id"]);
            model.AlmacenId = Convert.ToInt32(r["almacen_id"]);
            model.TipoEntregaId = Convert.ToInt32(r["tipo_entrega_id"]);
            model.EstadoEntregaId = Convert.ToInt32(r["estado_entrega_id"]);
            model.FechaEntrega = Convert.ToDateTime(r["fecha_entrega"]);
            model.ClienteProveedorId = r["cliente_proveedor_id"] != DBNull.Value ? Convert.ToInt32(r["cliente_proveedor_id"]) : null;
            model.ClienteNombre = r["cliente_nombre"].ToString();
            model.ClienteRucDni = r["cliente_ruc_dni"] != DBNull.Value ? r["cliente_ruc_dni"].ToString() : "";
            model.ClienteTelefono = r["cliente_telefono"] != DBNull.Value ? r["cliente_telefono"].ToString() : "";
            model.ClienteCorreo = r["cliente_correo"] != DBNull.Value ? r["cliente_correo"].ToString() : "";
            model.VendedorId = r["vendedor_id"] != DBNull.Value ? Convert.ToInt32(r["vendedor_id"]) : null;
            model.VendedoraNombre = r["vendedora_nombre"].ToString();
            model.ComprobanteTipo = r["comprobante_tipo"] != DBNull.Value ? r["comprobante_tipo"].ToString() : "";
            model.ComprobanteSerieNum = r["comprobante_serie_num"] != DBNull.Value ? r["comprobante_serie_num"].ToString() : "";
            model.Observaciones = r["observaciones"] != DBNull.Value ? r["observaciones"].ToString() : "";
            model.CargoDigitalUrl = r["cargo_digital_url"] != DBNull.Value ? r["cargo_digital_url"].ToString() : "";
            model.MontoCompraAnual = r["monto_compra_anual"] != DBNull.Value ? Convert.ToDecimal(r["monto_compra_anual"]) : null;
            model.TierCliente = r["tier_cliente"].ToString();
            model.CumpleReglaFidelizacion = r["cumple_regla"].ToString();
            model.MesesRecurrencia = Convert.ToInt32(r["meses_recurrencia"]);
         }

         using (var cmdDet = conn.CreateCommand())
         {
            cmdDet.CommandText = @"
               SELECT 
                  ecd.entrega_catalogo_detalle_id, ecd.producto_id,
                  p.producto, p.descripcion, ecd.cantidad, ecd.precio_unitario,
                  ISNULL(ecd.observacion, '') AS observacion
               FROM dbo.entrega_catalogo_detalle ecd
               INNER JOIN dbo.producto p ON ecd.producto_id = p.producto_id
               WHERE ecd.entrega_catalogo_id = @id AND ecd.estado = 'A'
               ORDER BY ecd.entrega_catalogo_detalle_id ASC";
            cmdDet.Parameters.AddWithValue("@id", entregaCatalogoId);

            using var rDet = cmdDet.ExecuteReader();
            while (rDet.Read())
            {
               model.DetalleItems.Add(new EntregaCatalogoDetalleItem
               {
                  EntregaCatalogoDetalleId = Convert.ToInt32(rDet["entrega_catalogo_detalle_id"]),
                  ProductoId = Convert.ToInt32(rDet["producto_id"]),
                  ProductoCodigo = rDet["producto"].ToString(),
                  ProductoDescripcion = rDet["descripcion"].ToString(),
                  Cantidad = Convert.ToInt32(rDet["cantidad"]),
                  PrecioUnitario = Convert.ToDecimal(rDet["precio_unitario"]),
                  Observacion = rDet["observacion"].ToString()
               });
            }
         }

         if (model.ClienteProveedorId.HasValue && model.ClienteProveedorId.Value > 0)
         {
            model.PerfilCliente = ObtenerPerfilFidelizacionCliente(connStr, model.ClienteProveedorId.Value);
         }

         return model;
      }

      public static ClientePerfilFidelizacionDTO ObtenerPerfilFidelizacionCliente(string connStr, int clienteProveedorId)
      {
         var perfil = new ClientePerfilFidelizacionDTO
         {
            ClienteProveedorId = clienteProveedorId,
            TierCodigo = "REGULAR",
            TierNombre = "Cliente Regular / Sin compras suficientes",
            BadgeColor = "badge-secondary",
            EsElegibleObsequio = false,
            MensajeRegla = "Cliente sin compras suficientes en los últimos 12 meses. Modalidad requerida: Venta Directa o excepción."
         };

         if (clienteProveedorId <= 0) return perfil;

         using var conn = new SqlConnection(connStr);
         conn.Open();

         decimal montoAnual = 0;
         int mesesRecurrencia = 0;
         int totalComprobantes = 0;
         DateTime? ultimaFecha = null;
         int entregasAnio = 0;

         // 1. Consultar compras anuales y meses de recurrencia en dbo.comprobante
         using (var cmdCompras = conn.CreateCommand())
         {
            cmdCompras.CommandText = @"
               SELECT 
                  ISNULL(SUM(monto_total), 0) AS MontoAnual,
                  COUNT(DISTINCT MONTH(fecha)) AS MesesRecurrencia,
                  COUNT(comprobante_id) AS TotalFacturas,
                  MAX(fecha) AS UltimaCompra
               FROM dbo.comprobante
               WHERE proveedor_id = @clienteId
                 AND estado = 'A'
                 AND estado_compro_id != 4 -- Excluir anulados
                 AND fecha >= DATEADD(YEAR, -1, GETDATE());";
            cmdCompras.Parameters.AddWithValue("@clienteId", clienteProveedorId);

            using var rCompras = cmdCompras.ExecuteReader();
            if (rCompras.Read())
            {
               montoAnual = Convert.ToDecimal(rCompras["MontoAnual"]);
               mesesRecurrencia = Convert.ToInt32(rCompras["MesesRecurrencia"]);
               totalComprobantes = Convert.ToInt32(rCompras["TotalFacturas"]);
               if (rCompras["UltimaCompra"] != DBNull.Value)
                  ultimaFecha = Convert.ToDateTime(rCompras["UltimaCompra"]);
            }
         }

         // 2. Consultar cuántos catálogos se le entregaron este año como Obsequio / Fidelización
         using (var cmdEntregas = conn.CreateCommand())
         {
            cmdEntregas.CommandText = @"
               SELECT ISNULL(SUM(d.cantidad), 0)
               FROM dbo.entrega_catalogo ec
               INNER JOIN dbo.entrega_catalogo_detalle d ON ec.entrega_catalogo_id = d.entrega_catalogo_id
               WHERE ec.cliente_proveedor_id = @clienteId
                 AND ec.tipo_entrega_id = 2 -- Obsequio / Fidelización
                 AND ec.estado = 'A'
                 AND ec.estado_entrega_id = 1 -- Entregado
                 AND YEAR(ec.fecha_entrega) = YEAR(GETDATE());";
            cmdEntregas.Parameters.AddWithValue("@clienteId", clienteProveedorId);
            entregasAnio = Convert.ToInt32(cmdEntregas.ExecuteScalar());
         }

         perfil.MontoComprasAnual = montoAnual;
         perfil.MesesRecurrencia = mesesRecurrencia;
         perfil.TotalFacturas = totalComprobantes;
         perfil.UltimaCompraFecha = ultimaFecha.HasValue ? ultimaFecha.Value.ToString("dd/MM/yyyy") : "Sin compras registradas";
         perfil.EntregasRecibidasAnio = entregasAnio;

         // 3. Evaluar la Regla de Fidelización en dbo.entrega_catalogo_regla
         using (var cmdRegla = conn.CreateCommand())
         {
            cmdRegla.CommandText = @"
               SELECT TOP 1
                  tier_codigo, nombre_regla, monto_minimo_anual, meses_recurrencia_minima,
                  cantidad_max_bonificada, badge_color, descripcion
               FROM dbo.entrega_catalogo_regla
               WHERE estado = 'A'
                 AND @montoAnual >= monto_minimo_anual
                 AND @meses >= meses_recurrencia_minima
               ORDER BY monto_minimo_anual DESC;";
            cmdRegla.Parameters.AddWithValue("@montoAnual", montoAnual);
            cmdRegla.Parameters.AddWithValue("@meses", mesesRecurrencia);

            using var rRegla = cmdRegla.ExecuteReader();
            if (rRegla.Read())
            {
               perfil.TierCodigo = rRegla["tier_codigo"].ToString();
               perfil.TierNombre = rRegla["nombre_regla"].ToString();
               perfil.BadgeColor = rRegla["badge_color"].ToString();
               perfil.CantidadMaxBonificada = Convert.ToInt32(rRegla["cantidad_max_bonificada"]);
               perfil.CupoDisponible = Math.Max(0, perfil.CantidadMaxBonificada - entregasAnio);
               perfil.EsElegibleObsequio = perfil.CupoDisponible > 0 && perfil.TierCodigo != "REGULAR";

               if (perfil.TierCodigo == "PLATINO")
               {
                  perfil.MensajeRegla = perfil.CupoDisponible > 0
                     ? $"⭐ CLIENTE VIP PLATINO: Compras anuales de S/ {montoAnual:N2} en {mesesRecurrencia} meses activos ({totalComprobantes} facturas). Califica a Catálogo Pelíkano Sentir 2026 Caja o Vesto Forest como Obsequio (Cupo disponible: {perfil.CupoDisponible})."
                     : $"⚠️ CLIENTE PLATINO: Ya recibió {entregasAnio} catálogos este año (Cupo anual de {perfil.CantidadMaxBonificada} cubierto). Entregas adicionales requieren Venta Directa o autorización.";
               }
               else if (perfil.TierCodigo == "ORO")
               {
                  perfil.MensajeRegla = perfil.CupoDisponible > 0
                     ? $"🥇 CLIENTE ORO: Compras anuales de S/ {montoAnual:N2} en {mesesRecurrencia} meses activos. Califica a 1 Catálogo Pelíkano Sentir 2026 o Masisa Revestimiento como Obsequio."
                     : $"⚠️ CLIENTE ORO: Ya recibió su catálogo bonificado de este año ({entregasAnio}/{perfil.CantidadMaxBonificada}).";
               }
               else if (perfil.TierCodigo == "PLATA")
               {
                  perfil.MensajeRegla = perfil.CupoDisponible > 0
                     ? $"🥈 CLIENTE PLATA: Compras anuales de S/ {montoAnual:N2} en {mesesRecurrencia} meses activos. Califica a Colección Masisa o Muestrarios/Llaveros bonificados."
                     : $"⚠️ CLIENTE PLATA: Cupo anual bonificado utilizado ({entregasAnio}/{perfil.CantidadMaxBonificada}).";
               }
               else
               {
                  perfil.MensajeRegla = $"ℹ️ CLIENTE REGULAR: Compras anuales de S/ {montoAnual:N2} (Mínimo anual requerido: S/ 8,000.00 con recurrencia). Corresponde Venta Directa o justificación de excepción.";
               }
            }
         }

         return perfil;
      }

      public static List<EntregaCatalogoReglaItem> ListarReglasFidelizacion(string connStr)
      {
         var list = new List<EntregaCatalogoReglaItem>();
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            SELECT regla_id, tier_codigo, nombre_regla, monto_minimo_anual,
                   meses_recurrencia_minima, cantidad_max_bonificada, badge_color,
                   ISNULL(descripcion, '') AS descripcion, estado
            FROM dbo.entrega_catalogo_regla
            WHERE estado = 'A'
            ORDER BY monto_minimo_anual DESC;";
         using var r = cmd.ExecuteReader();
         while (r.Read())
         {
            list.Add(new EntregaCatalogoReglaItem
            {
               ReglaId = Convert.ToInt32(r["regla_id"]),
               TierCodigo = r["tier_codigo"].ToString(),
               NombreRegla = r["nombre_regla"].ToString(),
               MontoMinimoAnual = Convert.ToDecimal(r["monto_minimo_anual"]),
               MesesRecurrenciaMinima = Convert.ToInt32(r["meses_recurrencia_minima"]),
               CantidadMaxBonificada = Convert.ToInt32(r["cantidad_max_bonificada"]),
               BadgeColor = r["badge_color"].ToString(),
               Descripcion = r["descripcion"].ToString(),
               Estado = r["estado"].ToString()
            });
         }
         return list;
      }

      public static (bool Success, string Message, int ReglaId) GuardarReglaFidelizacion(string connStr, EntregaCatalogoReglaItem item, int usuarioId)
      {
         if (item == null) return (false, "Datos de la regla incompletos.", 0);
         string tier = (item.TierCodigo ?? "").Trim().ToUpperInvariant();
         string nombre = (item.NombreRegla ?? "").Trim();
         if (string.IsNullOrWhiteSpace(tier)) return (false, "Debe indicar el código de Tier / Nivel (ej. PLATINO, ORO, PLATA).", 0);
         if (string.IsNullOrWhiteSpace(nombre)) return (false, "Debe indicar el nombre de la regla.", 0);
         if (item.MontoMinimoAnual < 0) return (false, "El monto mínimo anual no puede ser negativo.", 0);
         if (item.MesesRecurrenciaMinima < 0 || item.MesesRecurrenciaMinima > 12) return (false, "La recurrencia mínima debe estar entre 0 y 12 meses.", 0);
         if (item.CantidadMaxBonificada < 0) return (false, "La cuota gratuita no puede ser negativa.", 0);

         string badgeColor = string.IsNullOrWhiteSpace(item.BadgeColor) ? "badge-secondary" : item.BadgeColor.Trim();

         using var conn = new SqlConnection(connStr);
         conn.Open();

         try
         {
            // Evitar duplicados de Tier activo
            using (var cmdDup = conn.CreateCommand())
            {
               cmdDup.CommandText = "SELECT COUNT(1) FROM dbo.entrega_catalogo_regla WHERE UPPER(tier_codigo) = @tier AND estado = 'A' AND regla_id <> @id";
               cmdDup.Parameters.AddWithValue("@tier", tier);
               cmdDup.Parameters.AddWithValue("@id", item.ReglaId);
               if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                  return (false, $"Ya existe una regla activa con el código de Tier '{tier}'.", 0);
            }

            if (item.ReglaId <= 0)
            {
               using var cmdIns = conn.CreateCommand();
               cmdIns.CommandText = @"
                  INSERT INTO dbo.entrega_catalogo_regla (
                     tier_codigo, nombre_regla, monto_minimo_anual, meses_recurrencia_minima,
                     cantidad_max_bonificada, badge_color, descripcion, estado,
                     usuario_creacion_id, fecha_creacion
                  ) VALUES (
                     @tier, @nombre, @monto, @meses, @cant, @badge, @desc, 'A', @usr, GETDATE()
                  );
                  SELECT SCOPE_IDENTITY();";
               cmdIns.Parameters.AddWithValue("@tier", tier);
               cmdIns.Parameters.AddWithValue("@nombre", nombre);
               cmdIns.Parameters.AddWithValue("@monto", item.MontoMinimoAnual);
               cmdIns.Parameters.AddWithValue("@meses", item.MesesRecurrenciaMinima);
               cmdIns.Parameters.AddWithValue("@cant", item.CantidadMaxBonificada);
               cmdIns.Parameters.AddWithValue("@badge", badgeColor);
               cmdIns.Parameters.AddWithValue("@desc", (object)(item.Descripcion ?? "").Trim() ?? DBNull.Value);
               cmdIns.Parameters.AddWithValue("@usr", usuarioId);
               int newId = Convert.ToInt32(cmdIns.ExecuteScalar());
               return (true, $"Regla '{tier}' creada correctamente.", newId);
            }
            else
            {
               using var cmdUpd = conn.CreateCommand();
               cmdUpd.CommandText = @"
                  UPDATE dbo.entrega_catalogo_regla
                  SET tier_codigo = @tier,
                      nombre_regla = @nombre,
                      monto_minimo_anual = @monto,
                      meses_recurrencia_minima = @meses,
                      cantidad_max_bonificada = @cant,
                      badge_color = @badge,
                      descripcion = @desc,
                      usuario_modifica_id = @usr,
                      fecha_modifica = GETDATE()
                  WHERE regla_id = @id";
               cmdUpd.Parameters.AddWithValue("@id", item.ReglaId);
               cmdUpd.Parameters.AddWithValue("@tier", tier);
               cmdUpd.Parameters.AddWithValue("@nombre", nombre);
               cmdUpd.Parameters.AddWithValue("@monto", item.MontoMinimoAnual);
               cmdUpd.Parameters.AddWithValue("@meses", item.MesesRecurrenciaMinima);
               cmdUpd.Parameters.AddWithValue("@cant", item.CantidadMaxBonificada);
               cmdUpd.Parameters.AddWithValue("@badge", badgeColor);
               cmdUpd.Parameters.AddWithValue("@desc", (object)(item.Descripcion ?? "").Trim() ?? DBNull.Value);
               cmdUpd.Parameters.AddWithValue("@usr", usuarioId);
               cmdUpd.ExecuteNonQuery();
               return (true, $"Regla '{tier}' actualizada correctamente.", item.ReglaId);
            }
         }
         catch (Exception ex)
         {
            return (false, "Error al guardar regla de fidelización: " + ex.Message, 0);
         }
      }

      public static (bool Success, string Message) EliminarReglaFidelizacion(string connStr, int reglaId, int usuarioId)
      {
         if (reglaId <= 0) return (false, "ID de regla no válido.");
         using var conn = new SqlConnection(connStr);
         conn.Open();
         try
         {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
               UPDATE dbo.entrega_catalogo_regla
               SET estado = 'I',
                   usuario_modifica_id = @usr,
                   fecha_modifica = GETDATE()
               WHERE regla_id = @id";
            cmd.Parameters.AddWithValue("@id", reglaId);
            cmd.Parameters.AddWithValue("@usr", usuarioId);
            cmd.ExecuteNonQuery();
            return (true, "Regla de fidelización desactivada correctamente.");
         }
         catch (Exception ex)
         {
            return (false, "Error al eliminar regla: " + ex.Message);
         }
      }

      /// <summary>
      /// Ajusta cant_sal en dbo.mov_alm_saldo respetando periodo_emp_sede_id y mes_contable_id activos.
      /// deltaCantidad > 0 descuenta stock (incrementa cant_sal); deltaCantidad < 0 devuelve stock (reduce cant_sal).
      /// </summary>
      private static void AjustarStockMovAlmSaldo(SqlConnection conn, SqlTransaction tran, int almacenId, int productoId, DateTime fecha, decimal deltaCantidad)
      {
         if (almacenId <= 0 || productoId <= 0 || deltaCantidad == 0) return;

         int empresaSedeId = 1;
         using (var cmdSede = conn.CreateCommand())
         {
            cmdSede.Transaction = tran;
            cmdSede.CommandText = "SELECT ISNULL(empresa_sede_id, 1) FROM dbo.almacen WHERE almacen_id = @almId";
            cmdSede.Parameters.AddWithValue("@almId", almacenId);
            object obj = cmdSede.ExecuteScalar();
            if (obj != null && obj != DBNull.Value) empresaSedeId = Convert.ToInt32(obj);
         }

         int periodoEmpSedeId = 0;
         using (var cmdPes = conn.CreateCommand())
         {
            cmdPes.Transaction = tran;
            cmdPes.CommandText = @"
               SELECT TOP 1 pes.periodo_emp_sede_id
               FROM dbo.periodo_emp_sede pes
               INNER JOIN dbo.periodo p ON pes.periodo_id = p.periodo_id
               WHERE pes.empresa_sede_id = @sedeId
               ORDER BY CASE WHEN p.periodo = @anio THEN 0 ELSE 1 END, p.periodo DESC";
            cmdPes.Parameters.AddWithValue("@sedeId", empresaSedeId);
            cmdPes.Parameters.AddWithValue("@anio", fecha.Year);
            object obj = cmdPes.ExecuteScalar();
            if (obj != null && obj != DBNull.Value) periodoEmpSedeId = Convert.ToInt32(obj);
         }

         if (periodoEmpSedeId <= 0)
         {
            using var cmdFallback = conn.CreateCommand();
            cmdFallback.Transaction = tran;
            cmdFallback.CommandText = "SELECT TOP 1 periodo_emp_sede_id FROM dbo.periodo_emp_sede ORDER BY periodo_emp_sede_id DESC";
            object obj = cmdFallback.ExecuteScalar();
            if (obj != null && obj != DBNull.Value) periodoEmpSedeId = Convert.ToInt32(obj);
         }

         int mesContableId = 12;
         string mesCod = fecha.ToString("MM");
         using (var cmdMes = conn.CreateCommand())
         {
            cmdMes.Transaction = tran;
            cmdMes.CommandText = "SELECT TOP 1 mes_contable_id FROM dbo.mes_contable WHERE mes_contable = @mesCod AND estado = 'A'";
            cmdMes.Parameters.AddWithValue("@mesCod", mesCod);
            object obj = cmdMes.ExecuteScalar();
            if (obj != null && obj != DBNull.Value) mesContableId = Convert.ToInt32(obj);
         }

         using var cmdSaldo = conn.CreateCommand();
         cmdSaldo.Transaction = tran;
         cmdSaldo.CommandText = @"
            IF EXISTS (
               SELECT 1 FROM dbo.mov_alm_saldo
               WHERE periodo_emp_sede_id = @pesId AND almacen_id = @almId AND producto_id = @prodId AND mes_contable_id = @mesId
            )
            BEGIN
               UPDATE dbo.mov_alm_saldo
               SET cant_sal = CASE WHEN ISNULL(cant_sal, 0) + @delta < 0 THEN 0 ELSE ISNULL(cant_sal, 0) + @delta END
               WHERE periodo_emp_sede_id = @pesId AND almacen_id = @almId AND producto_id = @prodId AND mes_contable_id = @mesId;
            END
            ELSE IF @delta > 0
            BEGIN
               DECLARE @cantAnt DECIMAL(18,4) = 0;
               DECLARE @valUnitAnt DECIMAL(18,4) = 0;
               SELECT TOP 1
                  @cantAnt = ISNULL(cant_ant, 0) + ISNULL(cant_ing, 0) - ISNULL(cant_sal, 0),
                  @valUnitAnt = ISNULL(valor_unit, 0)
               FROM dbo.mov_alm_saldo
               WHERE almacen_id = @almId AND producto_id = @prodId
               ORDER BY periodo_emp_sede_id DESC, mes_contable_id DESC;

               DECLARE @newSaldoId INT = NEXT VALUE FOR dbo.mov_alm_saldo_seq;

               INSERT INTO dbo.mov_alm_saldo (
                  mov_alm_saldo_id, periodo_emp_sede_id, almacen_id, producto_id, mes_contable_id,
                  cant_ant, valor_unit_ant, cant_ing, cant_sal, cant_reserva, valor_unit
               )
               VALUES (
                  @newSaldoId, @pesId, @almId, @prodId, @mesId,
                  ISNULL(@cantAnt, 0), ISNULL(@valUnitAnt, 0), 0, @delta, 0, ISNULL(@valUnitAnt, 0)
               );
            END";
         cmdSaldo.Parameters.AddWithValue("@pesId", periodoEmpSedeId);
         cmdSaldo.Parameters.AddWithValue("@almId", almacenId);
         cmdSaldo.Parameters.AddWithValue("@prodId", productoId);
         cmdSaldo.Parameters.AddWithValue("@mesId", mesContableId);
         cmdSaldo.Parameters.AddWithValue("@delta", deltaCantidad);
         cmdSaldo.ExecuteNonQuery();
      }

      private static int GenerarMovimientoAlmacenS09(
         SqlConnection conn,
         SqlTransaction tran,
         int entregaCatalogoId,
         string codigoEntrega,
         int empresaSedeId,
         int almacenId,
         DateTime fecha,
         string clienteNombre,
         List<EntregaCatalogoDetalleItem> items,
         int usuarioId)
      {
         if (entregaCatalogoId <= 0 || almacenId <= 0 || items == null || items.Count == 0) return 0;

         // 1. Obtener periodo_emp_sede_id
         int periodoEmpSedeId = 0;
         using (var cmdPes = conn.CreateCommand())
         {
            cmdPes.Transaction = tran;
            cmdPes.CommandText = @"
               SELECT TOP 1 pes.periodo_emp_sede_id
               FROM dbo.periodo_emp_sede pes
               INNER JOIN dbo.periodo p ON pes.periodo_id = p.periodo_id
               WHERE pes.empresa_sede_id = @sedeId
               ORDER BY CASE WHEN p.periodo = @anio THEN 0 ELSE 1 END, p.periodo DESC";
            cmdPes.Parameters.AddWithValue("@sedeId", empresaSedeId > 0 ? empresaSedeId : 1);
            cmdPes.Parameters.AddWithValue("@anio", fecha.Year);
            object obj = cmdPes.ExecuteScalar();
            if (obj != null && obj != DBNull.Value) periodoEmpSedeId = Convert.ToInt32(obj);
         }
         if (periodoEmpSedeId <= 0)
         {
            using var cmdFallback = conn.CreateCommand();
            cmdFallback.Transaction = tran;
            cmdFallback.CommandText = "SELECT TOP 1 periodo_emp_sede_id FROM dbo.periodo_emp_sede ORDER BY periodo_emp_sede_id DESC";
            object obj = cmdFallback.ExecuteScalar();
            if (obj != null && obj != DBNull.Value) periodoEmpSedeId = Convert.ToInt32(obj);
         }

         // 2. Mes contable
         int mesContableId = 12;
         string mesCod = fecha.ToString("MM");
         using (var cmdMes = conn.CreateCommand())
         {
            cmdMes.Transaction = tran;
            cmdMes.CommandText = "SELECT TOP 1 mes_contable_id FROM dbo.mes_contable WHERE mes_contable = @mesCod AND estado = 'A'";
            cmdMes.Parameters.AddWithValue("@mesCod", mesCod);
            object obj = cmdMes.ExecuteScalar();
            if (obj != null && obj != DBNull.Value) mesContableId = Convert.ToInt32(obj);
         }

         // 3. Correlativo mov_almacen
         int correl = 1;
         using (var cmdCorrel = conn.CreateCommand())
         {
            cmdCorrel.Transaction = tran;
            cmdCorrel.CommandText = @"
               SELECT ISNULL(MAX(CAST(SUBSTRING(mov_almacen, 2, 9) AS INT)), 0) + 1
               FROM dbo.mov_almacen WITH (UPDLOCK, HOLDLOCK)
               WHERE almacen_id = @almId AND tipo_mov_alma_id = 2 AND ISNUMERIC(SUBSTRING(mov_almacen, 2, 9)) = 1";
            cmdCorrel.Parameters.AddWithValue("@almId", almacenId);
            object obj = cmdCorrel.ExecuteScalar();
            if (obj != null && obj != DBNull.Value) correl = Convert.ToInt32(obj);
         }
         string codMov = "S" + correl.ToString("D9");

         // 4. Actualizar correla en mov_alm_corre
         using (var cmdCorre = conn.CreateCommand())
         {
            cmdCorre.Transaction = tran;
            cmdCorre.CommandText = @"
               IF EXISTS (SELECT 1 FROM dbo.mov_alm_corre WHERE almacen_id = @almId AND tipo_mov_alma_id = 2)
               BEGIN
                  UPDATE dbo.mov_alm_corre
                  SET correla = @correl, fecha_modifica = GETDATE()
                  WHERE almacen_id = @almId AND tipo_mov_alma_id = 2;
               END";
            cmdCorre.Parameters.AddWithValue("@correl", correl);
            cmdCorre.Parameters.AddWithValue("@almId", almacenId);
            cmdCorre.ExecuteNonQuery();
         }

         // 5. Generar mov_almacen_id
         int movId = 0;
         using (var cmdSeq = conn.CreateCommand())
         {
            cmdSeq.Transaction = tran;
            cmdSeq.CommandText = "SELECT NEXT VALUE FOR dbo.mov_almacen_seq";
            movId = Convert.ToInt32(cmdSeq.ExecuteScalar());
         }

         // 6. Insertar cabecera mov_almacen
         string obs = $"ENTREGA DE CATÁLOGOS {codigoEntrega} - {clienteNombre}".Trim();
         if (obs.Length > 200) obs = obs.Substring(0, 200);

         using (var cmdInsMov = conn.CreateCommand())
         {
            cmdInsMov.Transaction = tran;
            cmdInsMov.CommandText = @"
               INSERT INTO dbo.mov_almacen (
                  mov_almacen_id, periodo_emp_sede_id, almacen_id, trans_alma_id, tipo_mov_alma_id,
                  mov_almacen, fecha, mes_contable_id, orden_cs, nro_guia_rem, serie_doc, numero_doc,
                  tiene_guia_rem, g_r_en_modi, centro_costo_id, orden_reclasi, observacion, estado_mov_alm_id,
                  estado, afecta_saldo, es_editable, usuario_creacion_id, fecha_creacion
               )
               VALUES (
                  @movId, @pesId, @almId, 9, 2,
                  @codMov, @fecha, @mesId, '', '', '', '',
                  'N', 'N', 1, 0, @obs, 1,
                  'A', 'S', 'N', @usuarioId, GETDATE()
               );";
            cmdInsMov.Parameters.AddWithValue("@movId", movId);
            cmdInsMov.Parameters.AddWithValue("@pesId", periodoEmpSedeId);
            cmdInsMov.Parameters.AddWithValue("@almId", almacenId);
            cmdInsMov.Parameters.AddWithValue("@codMov", codMov);
            cmdInsMov.Parameters.AddWithValue("@fecha", fecha);
            cmdInsMov.Parameters.AddWithValue("@mesId", mesContableId);
            cmdInsMov.Parameters.AddWithValue("@obs", obs);
            cmdInsMov.Parameters.AddWithValue("@usuarioId", usuarioId);
            cmdInsMov.ExecuteNonQuery();
         }

         // 7. Insertar detalle mov_alm_prod
         foreach (var it in items)
         {
            if (it.ProductoId <= 0 || it.Cantidad <= 0) continue;

            using var cmdProd = conn.CreateCommand();
            cmdProd.Transaction = tran;
            cmdProd.CommandText = @"
               DECLARE @pDesc VARCHAR(250) = 'CATÁLOGO/MUESTRARIO';
               SELECT @pDesc = descripcion FROM dbo.producto WHERE producto_id = @prodId;

               INSERT INTO dbo.mov_alm_prod (
                  mov_alm_prod_id, mov_almacen_id, producto_id, descripcion,
                  cant_docu, peso_n_docu, peso_b_docu, cantidad, peso_neto, peso_bruto,
                  valor_unitario, cant_recla, estado,
                  usuario_creacion_id, fecha_creacion
               )
               VALUES (
                  NEXT VALUE FOR dbo.mov_alm_prod_seq, @movId, @prodId, ISNULL(@pDesc, 'CATÁLOGO/MUESTRARIO'),
                  @cant, 0, 0, @cant, 0, 0,
                  @precio, 0, 'A',
                  @usuarioId, GETDATE()
               );";
            cmdProd.Parameters.AddWithValue("@movId", movId);
            cmdProd.Parameters.AddWithValue("@prodId", it.ProductoId);
            cmdProd.Parameters.AddWithValue("@cant", it.Cantidad);
            cmdProd.Parameters.AddWithValue("@precio", it.PrecioUnitario);
            cmdProd.Parameters.AddWithValue("@usuarioId", usuarioId);
            cmdProd.ExecuteNonQuery();
         }

         // 8. Vincular en entrega_catalogo
         using (var cmdLink = conn.CreateCommand())
         {
            cmdLink.Transaction = tran;
            cmdLink.CommandText = "UPDATE dbo.entrega_catalogo SET mov_almacen_id = @movId WHERE entrega_catalogo_id = @id";
            cmdLink.Parameters.AddWithValue("@movId", movId);
            cmdLink.Parameters.AddWithValue("@id", entregaCatalogoId);
            cmdLink.ExecuteNonQuery();
         }

         return movId;
      }

      public static (bool Success, string Message, int EntregaCatalogoId, string Codigo) 
         Guardar(string connStr, EntregaCatalogoViewModel model, int usuarioId)
      {
         if (model == null) return (false, "Datos no válidos.", 0, "");
         if (string.IsNullOrWhiteSpace(model.ClienteNombre)) return (false, "Debe especificar el nombre del cliente o receptor.", 0, "");
         if (model.AlmacenId <= 0) return (false, "Debe seleccionar un almacén interno de despacho.", 0, "");
         if (model.DetalleItems == null || model.DetalleItems.Count == 0) return (false, "Debe agregar al menos un catálogo o muestrario a la entrega.", 0, "");

         string vendedoraNombre = (model.VendedoraNombre ?? "").Trim();
         if (string.IsNullOrWhiteSpace(vendedoraNombre) || vendedoraNombre.StartsWith("--"))
         {
            return (false, "Debe seleccionar la vendedora o responsable de la entrega.", 0, "");
         }

         if (model.FechaEntrega < new DateTime(2000, 1, 1))
         {
            model.FechaEntrega = DateTime.Now;
         }

         // Evaluar fidelización automática si hay cliente seleccionado
         if (model.ClienteProveedorId.HasValue && model.ClienteProveedorId.Value > 0)
         {
            var perfil = ObtenerPerfilFidelizacionCliente(connStr, model.ClienteProveedorId.Value);
            model.TierCliente = perfil.TierCodigo;
            model.MontoCompraAnual = perfil.MontoComprasAnual;
            model.MesesRecurrencia = perfil.MesesRecurrencia;
            model.CumpleReglaFidelizacion = perfil.EsElegibleObsequio ? "S" : "N";
         }
         else
         {
            model.TierCliente = "REGULAR";
            model.CumpleReglaFidelizacion = "S";
         }

         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var tran = conn.BeginTransaction();

         try
         {
            int entregaId = model.EntregaCatalogoId;
            string codigo = model.Codigo;

            if (entregaId <= 0)
            {
               // Generar correlativo anual EC-YYYY-00001
               int anio = model.FechaEntrega.Year;
               using (var cmdCorrel = conn.CreateCommand())
               {
                  cmdCorrel.Transaction = tran;
                  cmdCorrel.CommandText = @"
                     SELECT ISNULL(MAX(CAST(RIGHT(codigo, 5) AS INT)), 0) + 1
                     FROM dbo.entrega_catalogo WITH (TABLOCKX)
                     WHERE codigo LIKE 'EC-' + CAST(@anio AS VARCHAR) + '-%'";
                  cmdCorrel.Parameters.AddWithValue("@anio", anio);
                  int correl = Convert.ToInt32(cmdCorrel.ExecuteScalar());
                  codigo = $"EC-{anio}-{correl:D5}";
               }

               using (var cmdIns = conn.CreateCommand())
               {
                  cmdIns.Transaction = tran;
                  cmdIns.CommandText = @"
                     INSERT INTO dbo.entrega_catalogo (
                        codigo, empresa_sede_id, almacen_id, tipo_entrega_id, estado_entrega_id,
                        fecha_entrega, cliente_proveedor_id, cliente_nombre, cliente_ruc_dni,
                        cliente_telefono, cliente_correo, vendedor_id, vendedora_nombre,
                        comprobante_tipo, comprobante_serie_num, observaciones,
                        monto_compra_anual, tier_cliente, cumple_regla_fidelizacion, meses_recurrencia,
                        estado, usuario_creacion_id, fecha_creacion
                     )
                     VALUES (
                        @codigo, @sedeId, @almacenId, @tipoId, @estadoId,
                        @fecha, @clienteId, @clienteNombre, @clienteRucDni,
                        @telefono, @correo, @vendedorId, @vendedoraNombre,
                        @compTipo, @compNum, @obs,
                        @montoAnual, @tierCliente, @cumpleRegla, @mesesRecurrencia,
                        'A', @usuarioId, GETDATE()
                     );
                     SELECT SCOPE_IDENTITY();";

                  cmdIns.Parameters.AddWithValue("@codigo", codigo);
                  cmdIns.Parameters.AddWithValue("@sedeId", model.EmpresaSedeId);
                  cmdIns.Parameters.AddWithValue("@almacenId", model.AlmacenId);
                  cmdIns.Parameters.AddWithValue("@tipoId", model.TipoEntregaId);
                  cmdIns.Parameters.AddWithValue("@estadoId", model.EstadoEntregaId);
                  cmdIns.Parameters.AddWithValue("@fecha", model.FechaEntrega);
                  cmdIns.Parameters.AddWithValue("@clienteId", (object)model.ClienteProveedorId ?? DBNull.Value);
                  cmdIns.Parameters.AddWithValue("@clienteNombre", model.ClienteNombre.Trim());
                  cmdIns.Parameters.AddWithValue("@clienteRucDni", (object)model.ClienteRucDni ?? DBNull.Value);
                  cmdIns.Parameters.AddWithValue("@telefono", (object)model.ClienteTelefono ?? DBNull.Value);
                  cmdIns.Parameters.AddWithValue("@correo", (object)model.ClienteCorreo ?? DBNull.Value);
                  cmdIns.Parameters.AddWithValue("@vendedorId", (object)model.VendedorId ?? DBNull.Value);
                  cmdIns.Parameters.AddWithValue("@vendedoraNombre", vendedoraNombre);
                  cmdIns.Parameters.AddWithValue("@compTipo", (object)model.ComprobanteTipo ?? DBNull.Value);
                  cmdIns.Parameters.AddWithValue("@compNum", (object)model.ComprobanteSerieNum ?? DBNull.Value);
                  cmdIns.Parameters.AddWithValue("@obs", (object)model.Observaciones ?? DBNull.Value);
                  cmdIns.Parameters.AddWithValue("@montoAnual", (object)model.MontoCompraAnual ?? DBNull.Value);
                  cmdIns.Parameters.AddWithValue("@tierCliente", (object)model.TierCliente ?? DBNull.Value);
                  cmdIns.Parameters.AddWithValue("@cumpleRegla", (object)model.CumpleReglaFidelizacion ?? "S");
                  cmdIns.Parameters.AddWithValue("@mesesRecurrencia", model.MesesRecurrencia);
                  cmdIns.Parameters.AddWithValue("@usuarioId", usuarioId);

                  entregaId = Convert.ToInt32(cmdIns.ExecuteScalar());
               }
            }
            else
            {
               // Leer estado, almacén, fecha y detalle anteriores para reconciliar Kardex correctamente
               int prevAlmacenId = model.AlmacenId;
               int prevEstadoId = 0;
               DateTime prevFecha = model.FechaEntrega;
               var prevItems = new List<(int ProductoId, int Cantidad)>();

               using (var cmdPrev = conn.CreateCommand())
               {
                  cmdPrev.Transaction = tran;
                  cmdPrev.CommandText = "SELECT codigo, almacen_id, estado_entrega_id, fecha_entrega FROM dbo.entrega_catalogo WHERE entrega_catalogo_id = @id";
                  cmdPrev.Parameters.AddWithValue("@id", entregaId);
                  using var rPrev = cmdPrev.ExecuteReader();
                  if (!rPrev.Read()) return (false, "Registro de entrega no encontrado.", 0, "");
                  codigo = rPrev["codigo"].ToString();
                  prevAlmacenId = Convert.ToInt32(rPrev["almacen_id"]);
                  prevEstadoId = Convert.ToInt32(rPrev["estado_entrega_id"]);
                  prevFecha = Convert.ToDateTime(rPrev["fecha_entrega"]);
               }

               if (prevEstadoId == 1)
               {
                  using (var cmdPrevDet = conn.CreateCommand())
                  {
                     cmdPrevDet.Transaction = tran;
                     cmdPrevDet.CommandText = "SELECT producto_id, cantidad FROM dbo.entrega_catalogo_detalle WHERE entrega_catalogo_id = @id AND estado = 'A'";
                     cmdPrevDet.Parameters.AddWithValue("@id", entregaId);
                     using var rPrevDet = cmdPrevDet.ExecuteReader();
                     while (rPrevDet.Read())
                     {
                        prevItems.Add((Convert.ToInt32(rPrevDet["producto_id"]), Convert.ToInt32(rPrevDet["cantidad"])));
                     }
                  }

                  // Revertir descargo previo antes de aplicar los nuevos ítems
                  foreach (var prev in prevItems)
                  {
                     AjustarStockMovAlmSaldo(conn, tran, prevAlmacenId, prev.ProductoId, prevFecha, -prev.Cantidad);
                  }
               }

               // Actualizar cabecera
               using (var cmdUpd = conn.CreateCommand())
               {
                  cmdUpd.Transaction = tran;
                  cmdUpd.CommandText = @"
                     UPDATE dbo.entrega_catalogo
                     SET empresa_sede_id = @sedeId,
                         almacen_id = @almacenId,
                         tipo_entrega_id = @tipoId,
                         estado_entrega_id = @estadoId,
                         fecha_entrega = @fecha,
                         cliente_proveedor_id = @clienteId,
                         cliente_nombre = @clienteNombre,
                         cliente_ruc_dni = @clienteRucDni,
                         cliente_telefono = @telefono,
                         cliente_correo = @correo,
                         vendedor_id = @vendedorId,
                         vendedora_nombre = @vendedoraNombre,
                         comprobante_tipo = @compTipo,
                         comprobante_serie_num = @compNum,
                         observaciones = @obs,
                         tier_cliente = @tierCliente,
                         cumple_regla_fidelizacion = @cumpleRegla,
                         meses_recurrencia = @mesesRecurrencia,
                         monto_compra_anual = @montoAnual,
                         usuario_modifica_id = @usuarioId,
                         fecha_modifica = GETDATE()
                     WHERE entrega_catalogo_id = @id";

                  cmdUpd.Parameters.AddWithValue("@id", entregaId);
                  cmdUpd.Parameters.AddWithValue("@sedeId", model.EmpresaSedeId);
                  cmdUpd.Parameters.AddWithValue("@almacenId", model.AlmacenId);
                  cmdUpd.Parameters.AddWithValue("@tipoId", model.TipoEntregaId);
                  cmdUpd.Parameters.AddWithValue("@estadoId", model.EstadoEntregaId);
                  cmdUpd.Parameters.AddWithValue("@fecha", model.FechaEntrega);
                  cmdUpd.Parameters.AddWithValue("@clienteId", (object)model.ClienteProveedorId ?? DBNull.Value);
                  cmdUpd.Parameters.AddWithValue("@clienteNombre", model.ClienteNombre.Trim());
                  cmdUpd.Parameters.AddWithValue("@clienteRucDni", (object)model.ClienteRucDni ?? DBNull.Value);
                  cmdUpd.Parameters.AddWithValue("@telefono", (object)model.ClienteTelefono ?? DBNull.Value);
                  cmdUpd.Parameters.AddWithValue("@correo", (object)model.ClienteCorreo ?? DBNull.Value);
                  cmdUpd.Parameters.AddWithValue("@vendedorId", (object)model.VendedorId ?? DBNull.Value);
                  cmdUpd.Parameters.AddWithValue("@vendedoraNombre", vendedoraNombre);
                  cmdUpd.Parameters.AddWithValue("@compTipo", (object)model.ComprobanteTipo ?? DBNull.Value);
                  cmdUpd.Parameters.AddWithValue("@compNum", (object)model.ComprobanteSerieNum ?? DBNull.Value);
                  cmdUpd.Parameters.AddWithValue("@obs", (object)model.Observaciones ?? DBNull.Value);
                  cmdUpd.Parameters.AddWithValue("@tierCliente", (object)model.TierCliente ?? DBNull.Value);
                  cmdUpd.Parameters.AddWithValue("@cumpleRegla", (object)model.CumpleReglaFidelizacion ?? "S");
                  cmdUpd.Parameters.AddWithValue("@mesesRecurrencia", model.MesesRecurrencia);
                  cmdUpd.Parameters.AddWithValue("@montoAnual", (object)model.MontoCompraAnual ?? DBNull.Value);
                  cmdUpd.Parameters.AddWithValue("@usuarioId", usuarioId);

                  cmdUpd.ExecuteNonQuery();
               }

               // Limpiar detalles anteriores para reinsertar
               using (var cmdDel = conn.CreateCommand())
               {
                  cmdDel.Transaction = tran;
                  cmdDel.CommandText = "DELETE FROM dbo.entrega_catalogo_detalle WHERE entrega_catalogo_id = @id";
                  cmdDel.Parameters.AddWithValue("@id", entregaId);
                  cmdDel.ExecuteNonQuery();
               }
            }

            // Insertar detalle y descargar inventario en tiempo real si el estado es Entregado
            foreach (var item in model.DetalleItems)
            {
               if (item.ProductoId <= 0 || item.Cantidad <= 0) continue;

               using var cmdDet = conn.CreateCommand();
               cmdDet.Transaction = tran;
               cmdDet.CommandText = @"
                  INSERT INTO dbo.entrega_catalogo_detalle (
                     entrega_catalogo_id, producto_id, cantidad, precio_unitario, observacion, estado
                  )
                  VALUES (
                     @entregaId, @prodId, @cant, @precio, @obs, 'A'
                  )";
               cmdDet.Parameters.AddWithValue("@entregaId", entregaId);
               cmdDet.Parameters.AddWithValue("@prodId", item.ProductoId);
               cmdDet.Parameters.AddWithValue("@cant", item.Cantidad);
               cmdDet.Parameters.AddWithValue("@precio", item.PrecioUnitario);
               cmdDet.Parameters.AddWithValue("@obs", (object)item.Observacion ?? DBNull.Value);
               cmdDet.ExecuteNonQuery();

               if (model.EstadoEntregaId == 1)
               {
                  AjustarStockMovAlmSaldo(conn, tran, model.AlmacenId, item.ProductoId, model.FechaEntrega, item.Cantidad);
               }
            }

            if (model.EstadoEntregaId == 1)
            {
               GenerarMovimientoAlmacenS09(conn, tran, entregaId, codigo, model.EmpresaSedeId, model.AlmacenId, model.FechaEntrega, model.ClienteNombre, model.DetalleItems, usuarioId);
            }

            tran.Commit();
            return (true, model.EntregaCatalogoId > 0
               ? $"Entrega {codigo} actualizada exitosamente."
               : $"Entrega registrada exitosamente con código {codigo}.", entregaId, codigo);
         }
         catch (Exception ex)
         {
            tran.Rollback();
            return (false, "Error al registrar la entrega: " + ex.Message, 0, "");
         }
      }

      public static (bool Success, string Message) CambiarEstado(string connStr, int entregaCatalogoId, int nuevoEstadoId, int usuarioId)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var tran = conn.BeginTransaction();

         try
         {
            int almacenId = 0;
            int estadoActualId = 0;
            DateTime fechaEntrega = DateTime.Today;

            using (var cmdInfo = conn.CreateCommand())
            {
               cmdInfo.Transaction = tran;
               cmdInfo.CommandText = "SELECT almacen_id, estado_entrega_id, fecha_entrega FROM dbo.entrega_catalogo WHERE entrega_catalogo_id = @id";
               cmdInfo.Parameters.AddWithValue("@id", entregaCatalogoId);
               using var r = cmdInfo.ExecuteReader();
               if (!r.Read()) return (false, "Registro de entrega no encontrado.");
               almacenId = Convert.ToInt32(r["almacen_id"]);
               estadoActualId = Convert.ToInt32(r["estado_entrega_id"]);
               fechaEntrega = Convert.ToDateTime(r["fecha_entrega"]);
            }

            if (estadoActualId == nuevoEstadoId)
            {
               tran.Commit();
               return (true, "El registro ya se encuentra en el estado solicitado.");
            }

            using (var cmd = conn.CreateCommand())
            {
               cmd.Transaction = tran;
               cmd.CommandText = @"
                  UPDATE dbo.entrega_catalogo
                  SET estado_entrega_id = @estadoId,
                      usuario_modifica_id = @usuarioId,
                      fecha_modifica = GETDATE()
                  WHERE entrega_catalogo_id = @id";
               cmd.Parameters.AddWithValue("@estadoId", nuevoEstadoId);
               cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
               cmd.Parameters.AddWithValue("@id", entregaCatalogoId);
               cmd.ExecuteNonQuery();
            }

            // Reconciliar stock en Kardex según transición de estado
            bool debeDescontar = (nuevoEstadoId == 1 && estadoActualId != 1);
            bool debeDevolver = (estadoActualId == 1 && nuevoEstadoId != 1);

            if (debeDescontar || debeDevolver)
            {
               var items = new List<(int ProductoId, int Cantidad)>();
               using (var cmdItems = conn.CreateCommand())
               {
                  cmdItems.Transaction = tran;
                  cmdItems.CommandText = "SELECT producto_id, cantidad FROM dbo.entrega_catalogo_detalle WHERE entrega_catalogo_id = @id AND estado = 'A'";
                  cmdItems.Parameters.AddWithValue("@id", entregaCatalogoId);
                  using var rIt = cmdItems.ExecuteReader();
                  while (rIt.Read())
                  {
                     items.Add((Convert.ToInt32(rIt["producto_id"]), Convert.ToInt32(rIt["cantidad"])));
                  }
               }

               foreach (var (pId, cant) in items)
               {
                  AjustarStockMovAlmSaldo(conn, tran, almacenId, pId, fechaEntrega, debeDescontar ? cant : -cant);
               }

               if (debeDescontar)
               {
                  var detalleList = new List<EntregaCatalogoDetalleItem>();
                  string codigoEnt = "";
                  int empSedeId = 1;
                  string cliNombre = "";

                  using (var cmdEntInfo = conn.CreateCommand())
                  {
                     cmdEntInfo.Transaction = tran;
                     cmdEntInfo.CommandText = "SELECT codigo, empresa_sede_id, cliente_nombre FROM dbo.entrega_catalogo WHERE entrega_catalogo_id = @id";
                     cmdEntInfo.Parameters.AddWithValue("@id", entregaCatalogoId);
                     using var rEnt = cmdEntInfo.ExecuteReader();
                     if (rEnt.Read())
                     {
                        codigoEnt = rEnt["codigo"]?.ToString();
                        empSedeId = Convert.ToInt32(rEnt["empresa_sede_id"]);
                        cliNombre = rEnt["cliente_nombre"]?.ToString();
                     }
                  }

                  using (var cmdDetInfo = conn.CreateCommand())
                  {
                     cmdDetInfo.Transaction = tran;
                     cmdDetInfo.CommandText = "SELECT producto_id, cantidad, precio_unitario, observacion FROM dbo.entrega_catalogo_detalle WHERE entrega_catalogo_id = @id AND estado = 'A'";
                     cmdDetInfo.Parameters.AddWithValue("@id", entregaCatalogoId);
                     using var rDet = cmdDetInfo.ExecuteReader();
                     while (rDet.Read())
                     {
                        detalleList.Add(new EntregaCatalogoDetalleItem
                        {
                           ProductoId = Convert.ToInt32(rDet["producto_id"]),
                           Cantidad = Convert.ToInt32(rDet["cantidad"]),
                           PrecioUnitario = Convert.ToDecimal(rDet["precio_unitario"]),
                           Observacion = rDet["observacion"]?.ToString()
                        });
                     }
                  }

                  GenerarMovimientoAlmacenS09(conn, tran, entregaCatalogoId, codigoEnt, empSedeId, almacenId, fechaEntrega, cliNombre, detalleList, usuarioId);
               }
            }

            if (nuevoEstadoId == 3) // Anular movimiento si existe
            {
               using (var cmdAnulaMov = conn.CreateCommand())
               {
                  cmdAnulaMov.Transaction = tran;
                  cmdAnulaMov.CommandText = @"
                     UPDATE ma
                     SET ma.estado_mov_alm_id = 3,
                         ma.estado = 'I',
                         ma.observacion = ma.observacion + ' [ANULADO]',
                         ma.usuario_modifica_id = @usuarioId,
                         ma.fecha_modifica = GETDATE()
                     FROM dbo.mov_almacen ma
                     INNER JOIN dbo.entrega_catalogo ec ON ec.mov_almacen_id = ma.mov_almacen_id
                     WHERE ec.entrega_catalogo_id = @id";
                  cmdAnulaMov.Parameters.AddWithValue("@usuarioId", usuarioId);
                  cmdAnulaMov.Parameters.AddWithValue("@id", entregaCatalogoId);
                  cmdAnulaMov.ExecuteNonQuery();
               }
            }

            tran.Commit();
            string accionMsg = nuevoEstadoId == 3
               ? "Entrega anulada correctamente" + (debeDevolver ? " y stock restituido en Kardex." : ".")
               : "Estado de entrega y Kardex actualizados con éxito.";
            return (true, accionMsg);
         }
         catch (Exception ex)
         {
            tran.Rollback();
            return (false, "Error al actualizar estado: " + ex.Message);
         }
      }

      public static List<object> BuscarClientes(string connStr, string term)
      {
         var list = new List<object>();
         string q = (term ?? "").Trim();
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         if (string.IsNullOrEmpty(q))
         {
            cmd.CommandText = @"
               SELECT TOP 25
                  proveedor_id, razon_social, ISNULL(num_doc_iden, '') AS doc,
                  ISNULL(telefono, '') AS tel, ISNULL(email, '') AS mail
               FROM dbo.proveedor
               WHERE estado = 'A' AND LTRIM(RTRIM(ISNULL(razon_social, ''))) <> ''
               ORDER BY razon_social ASC";
         }
         else
         {
            cmd.CommandText = @"
               SELECT TOP 25
                  proveedor_id, razon_social, ISNULL(num_doc_iden, '') AS doc,
                  ISNULL(telefono, '') AS tel, ISNULL(email, '') AS mail
               FROM dbo.proveedor
               WHERE estado = 'A' AND (razon_social LIKE @t OR num_doc_iden LIKE @t)
               ORDER BY
                  CASE WHEN num_doc_iden = @exact THEN 0
                       WHEN razon_social LIKE @prefix THEN 1
                       WHEN num_doc_iden LIKE @prefix THEN 2
                       ELSE 3 END,
                  razon_social ASC";
            cmd.Parameters.AddWithValue("@exact", q);
            cmd.Parameters.AddWithValue("@prefix", $"{q}%");
            cmd.Parameters.AddWithValue("@t", $"%{q}%");
         }

         using var r = cmd.ExecuteReader();
         while (r.Read())
         {
            list.Add(new
            {
               id = Convert.ToInt32(r["proveedor_id"]),
               razonSocial = r["razon_social"].ToString().Trim(),
               doc = r["doc"].ToString().Trim(),
               tel = r["tel"].ToString().Trim(),
               mail = r["mail"].ToString().Trim()
            });
         }
         return list;
      }

      public static List<CatalogoDisponibleDTO> ObtenerCatalogosDisponiblesTipados(string connStr, int almacenId)
      {
         var list = new List<CatalogoDisponibleDTO>();
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            SELECT 
               p.producto_id, p.producto, p.descripcion,
               ISNULL(st.stock_disponible, 0) AS stock_disponible
            FROM dbo.producto p
            INNER JOIN dbo.familia_producto fp ON p.familia_producto_id = fp.familia_producto_id
            OUTER APPLY (
               SELECT TOP 1 (mas.cant_ant + mas.cant_ing - mas.cant_sal) AS stock_disponible
               FROM dbo.mov_alm_saldo mas
               WHERE mas.producto_id = p.producto_id AND mas.almacen_id = @almId
               ORDER BY mas.periodo_emp_sede_id DESC, mas.mes_contable_id DESC
            ) st
            WHERE (fp.clase_producto_id = 80 OR p.producto LIKE 'INTMKT%') AND p.estado = 'A'
            ORDER BY p.descripcion ASC";
         cmd.Parameters.AddWithValue("@almId", almacenId);

         using var r = cmd.ExecuteReader();
         while (r.Read())
         {
            list.Add(new CatalogoDisponibleDTO
            {
               ProductoId = Convert.ToInt32(r["producto_id"]),
               Codigo = r["producto"].ToString().Trim(),
               Descripcion = r["descripcion"].ToString().Trim(),
               StockDisponible = Convert.ToDecimal(r["stock_disponible"])
            });
         }
         return list;
      }

      public static List<object> ObtenerCatalogosDisponibles(string connStr, int almacenId)
      {
         return ObtenerCatalogosDisponiblesTipados(connStr, almacenId)
            .Select(c => (object)new
            {
               productoId = c.ProductoId,
               codigo = c.Codigo,
               descripcion = c.Descripcion,
               stockDisponible = c.StockDisponible
            })
            .ToList();
      }

      public static byte[] GenerarCargoPdf(string connStr, int entregaCatalogoId, string webRootPath)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();

         string codigo = "", fechaStr = "", sedeNombre = "", almacenNombre = "",
                tipoNombre = "", estadoNombre = "", clienteNombre = "", clienteDoc = "",
                clienteTel = "", clienteMail = "", vendedoraNombre = "", comprobante = "",
                observaciones = "", usuarioReg = "", tierCliente = "";

         using (var cmd = conn.CreateCommand())
         {
            cmd.CommandText = @"
               SELECT 
                  ec.codigo, ec.fecha_entrega,
                  es.nombre AS sede_nombre, a.nombre AS almacen_nombre,
                  ect.nombre AS tipo_entrega_nombre, ece.nombre AS estado_entrega_nombre,
                  ec.cliente_nombre, ISNULL(ec.cliente_ruc_dni, '') AS cliente_ruc_dni,
                  ISNULL(ec.cliente_telefono, '') AS cliente_telefono, ISNULL(ec.cliente_correo, '') AS cliente_correo,
                  ec.vendedora_nombre,
                  LTRIM(RTRIM(ISNULL(ec.comprobante_tipo, '') + ' ' + ISNULL(ec.comprobante_serie_num, ''))) AS comprobante,
                  ISNULL(ec.observaciones, '') AS observaciones,
                  ISNULL(u.usuario_logon, '') AS usuario_reg,
                  ISNULL(ec.tier_cliente, 'REGULAR') AS tier_cliente
               FROM dbo.entrega_catalogo ec
               INNER JOIN dbo.entrega_catalogo_tipo ect ON ec.tipo_entrega_id = ect.tipo_entrega_id
               INNER JOIN dbo.entrega_catalogo_estado ece ON ec.estado_entrega_id = ece.estado_entrega_id
               INNER JOIN dbo.empresa_sede es ON ec.empresa_sede_id = es.empresa_sede_id
               INNER JOIN dbo.almacen a ON ec.almacen_id = a.almacen_id
               LEFT JOIN dbo.mov_almacen ma ON ec.mov_almacen_id = ma.mov_almacen_id
               LEFT JOIN dbo.usuario u ON ec.usuario_creacion_id = u.usuario_id
               WHERE ec.entrega_catalogo_id = @id";
            cmd.Parameters.AddWithValue("@id", entregaCatalogoId);

            using var r = cmd.ExecuteReader();
            if (!r.Read()) throw new Exception("No se encontró el registro de entrega solicitado.");

            codigo = r["codigo"].ToString();
            fechaStr = Convert.ToDateTime(r["fecha_entrega"]).ToString("dd/MM/yyyy HH:mm");
            sedeNombre = r["sede_nombre"].ToString();
            almacenNombre = r["almacen_nombre"].ToString();
            tipoNombre = r["tipo_entrega_nombre"].ToString();
            estadoNombre = r["estado_entrega_nombre"].ToString();
            clienteNombre = r["cliente_nombre"].ToString();
            clienteDoc = r["cliente_ruc_dni"].ToString();
            clienteTel = r["cliente_telefono"].ToString();
            clienteMail = r["cliente_correo"].ToString();
            vendedoraNombre = r["vendedora_nombre"].ToString();
            comprobante = r["comprobante"].ToString().Trim();
            observaciones = r["observaciones"].ToString();
            usuarioReg = r["usuario_reg"].ToString();
            tierCliente = r["tier_cliente"].ToString();
         }

         var items = new List<(string Codigo, string Descripcion, int Cantidad, decimal Precio, string Obs)>();
         using (var cmdItems = conn.CreateCommand())
         {
            cmdItems.CommandText = @"
               SELECT p.producto, p.descripcion, d.cantidad, d.precio_unitario, ISNULL(d.observacion, '') AS obs
               FROM dbo.entrega_catalogo_detalle d
               INNER JOIN dbo.producto p ON d.producto_id = p.producto_id
               WHERE d.entrega_catalogo_id = @id AND d.estado = 'A'";
            cmdItems.Parameters.AddWithValue("@id", entregaCatalogoId);

            using var rDet = cmdItems.ExecuteReader();
            while (rDet.Read())
            {
               items.Add((
                  rDet["producto"].ToString(),
                  rDet["descripcion"].ToString(),
                  Convert.ToInt32(rDet["cantidad"]),
                  Convert.ToDecimal(rDet["precio_unitario"]),
                  rDet["obs"].ToString()
               ));
            }
         }

         using var ms = new MemoryStream();
         using (var writer = new PdfWriter(ms))
         using (var pdfDoc = new PdfDocument(writer))
         using (var doc = new Document(pdfDoc, PageSize.A4))
         {
            doc.SetMargins(28, 28, 28, 28);

            DeviceRgb primaryBlue = new DeviceRgb(13, 110, 253);
            DeviceRgb darkNavy = new DeviceRgb(30, 41, 59);
            DeviceRgb lightBg = new DeviceRgb(248, 249, 250);
            DeviceRgb borderGray = new DeviceRgb(222, 226, 230);

            // Cabecera institucional
            Table headerTbl = new Table(UnitValue.CreatePercentArray(new float[] { 55, 45 })).UseAllAvailableWidth();

            Cell cellLeft = new Cell().SetBorder(Border.NO_BORDER);
            string logoPath = System.IO.Path.Combine(webRootPath ?? "", "images", "logo_arco.png");
            if (File.Exists(logoPath))
            {
               try
               {
                  Image img = new Image(ImageDataFactory.Create(logoPath)).SetMaxHeight(38);
                  cellLeft.Add(img);
               }
               catch { }
            }

            cellLeft.Add(new Paragraph("DISTRIBUIDORA ARCO S.A.C.")
               .SetFontSize(11).SetBold().SetFontColor(darkNavy).SetMarginTop(4).SetMarginBottom(0));
            cellLeft.Add(new Paragraph("R.U.C. 20601234567 | Tableros, Herrajes y Mueblería Fina")
               .SetFontSize(7.5f).SetFontColor(ColorConstants.GRAY).SetMarginTop(0));
            cellLeft.Add(new Paragraph($"Sede: {sedeNombre} | Almacén: {almacenNombre}")
               .SetFontSize(7.5f).SetFontColor(ColorConstants.GRAY).SetMarginTop(0));
            headerTbl.AddCell(cellLeft);

            Cell cellRight = new Cell().SetBorder(new SolidBorder(primaryBlue, 1.5f))
               .SetBackgroundColor(lightBg).SetPadding(8).SetTextAlignment(TextAlignment.CENTER);
            cellRight.Add(new Paragraph("CONSTANCIA DE ENTREGA")
               .SetFontSize(11).SetBold().SetFontColor(primaryBlue).SetMarginBottom(2));
            cellRight.Add(new Paragraph("CATÁLOGOS Y MUESTRARIOS COMERCIALES")
               .SetFontSize(8).SetBold().SetFontColor(darkNavy).SetMarginBottom(4));
            cellRight.Add(new Paragraph(codigo)
               .SetFontSize(13).SetBold().SetFontColor(darkNavy).SetMarginBottom(2));
            cellRight.Add(new Paragraph($"Fecha: {fechaStr}")
               .SetFontSize(8).SetFontColor(ColorConstants.GRAY));
            headerTbl.AddCell(cellRight);

            doc.Add(headerTbl);
            doc.Add(new Paragraph(" ").SetFontSize(3));

            // Datos de la Entrega y Cliente
            Table dataTbl = new Table(UnitValue.CreatePercentArray(new float[] { 50, 50 })).UseAllAvailableWidth();
            dataTbl.SetBorder(new SolidBorder(borderGray, 1));

            Cell CellBox(string label, string val, bool highlight = false)
            {
               Cell c = new Cell().SetPadding(4).SetBorder(new SolidBorder(borderGray, 0.5f));
               c.Add(new Paragraph(label).SetFontSize(7.2f).SetFontColor(ColorConstants.GRAY).SetMarginBottom(1));
               Paragraph pVal = new Paragraph(val).SetFontSize(8.5f);
               if (highlight) pVal.SetBold().SetFontColor(primaryBlue);
               c.Add(pVal);
               return c;
            }

            string tierTxt = tierCliente != "REGULAR" ? $"{clienteNombre} [TIER VIP {tierCliente}]" : clienteNombre;
            dataTbl.AddCell(CellBox("CLIENTE / RECEPTOR:", tierTxt, true));
            dataTbl.AddCell(CellBox("MODALIDAD DE ENTREGA:", tipoNombre));

            dataTbl.AddCell(CellBox("R.U.C. / D.N.I.:", string.IsNullOrWhiteSpace(clienteDoc) ? "No especificado" : clienteDoc));
            dataTbl.AddCell(CellBox("ESTADO DEL DESPACHO:", estadoNombre, true));

            dataTbl.AddCell(CellBox("TELÉFONO / CELULAR:", string.IsNullOrWhiteSpace(clienteTel) ? "-" : clienteTel));
            dataTbl.AddCell(CellBox("VENDEDORA RESPONSABLE:", vendedoraNombre));

            if (!string.IsNullOrWhiteSpace(comprobante) && comprobante != "-")
            {
               dataTbl.AddCell(CellBox("COMPROBANTE ASOCIADO:", comprobante));
               dataTbl.AddCell(CellBox("USUARIO REGISTRO:", usuarioReg));
            }

            doc.Add(dataTbl);

            if (!string.IsNullOrWhiteSpace(observaciones))
            {
               doc.Add(new Paragraph($"Observaciones: {observaciones}")
                  .SetFontSize(8.5f)
                  .SetBackgroundColor(lightBg)
                  .SetBorder(new SolidBorder(borderGray, 0.5f))
                  .SetPadding(4)
                  .SetMarginTop(4));
            }

            doc.Add(new Paragraph("Catálogos y Muestrarios Entregados")
               .SetFontSize(9.5f).SetBold().SetFontColor(darkNavy).SetMarginTop(8).SetMarginBottom(4));

            // Tabla de artículos
            Table itemsTbl = new Table(UnitValue.CreatePercentArray(new float[] { 5, 20, 50, 10, 15 })).UseAllAvailableWidth();
            void AddHdrCell(string t, TextAlignment align = TextAlignment.LEFT) =>
               itemsTbl.AddHeaderCell(new Cell().SetBackgroundColor(primaryBlue).SetBorder(Border.NO_BORDER).SetPadding(4)
                  .SetTextAlignment(align).Add(new Paragraph(t).SetFontSize(8).SetBold().SetFontColor(ColorConstants.WHITE)));

            AddHdrCell("#", TextAlignment.CENTER);
            AddHdrCell("Código");
            AddHdrCell("Catálogo / Muestrario");
            AddHdrCell("Cant.", TextAlignment.RIGHT);
            AddHdrCell("Detalle / Obs");

            int idx = 1;
            int totalCant = 0;
            foreach (var it in items)
            {
               DeviceRgb rowBg = idx % 2 == 0 ? lightBg : new DeviceRgb(255, 255, 255);
               itemsTbl.AddCell(new Cell().SetBackgroundColor(rowBg).SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
                  .SetTextAlignment(TextAlignment.CENTER).Add(new Paragraph(idx.ToString()).SetFontSize(8)));
               itemsTbl.AddCell(new Cell().SetBackgroundColor(rowBg).SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
                  .Add(new Paragraph(it.Codigo).SetFontSize(8).SetBold()));
               itemsTbl.AddCell(new Cell().SetBackgroundColor(rowBg).SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
                  .Add(new Paragraph(it.Descripcion).SetFontSize(8.5f)));
               itemsTbl.AddCell(new Cell().SetBackgroundColor(rowBg).SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
                  .SetTextAlignment(TextAlignment.RIGHT).Add(new Paragraph(it.Cantidad.ToString()).SetFontSize(8.5f).SetBold()));
               itemsTbl.AddCell(new Cell().SetBackgroundColor(rowBg).SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
                  .Add(new Paragraph(string.IsNullOrWhiteSpace(it.Obs) ? "-" : it.Obs).SetFontSize(7.8f)));

               totalCant += it.Cantidad;
               idx++;
            }

            // Fila de Total
            itemsTbl.AddCell(new Cell(1, 3).SetBackgroundColor(lightBg).SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
               .SetTextAlignment(TextAlignment.RIGHT).Add(new Paragraph("TOTAL UNIDADES:").SetFontSize(8.5f).SetBold()));
            itemsTbl.AddCell(new Cell().SetBackgroundColor(lightBg).SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
               .SetTextAlignment(TextAlignment.RIGHT).Add(new Paragraph(totalCant.ToString()).SetFontSize(9).SetBold().SetFontColor(primaryBlue)));
            itemsTbl.AddCell(new Cell().SetBackgroundColor(lightBg).SetBorder(new SolidBorder(borderGray, 0.5f)));

            doc.Add(itemsTbl);

            // Bloque de Firma y Validación con QR
            doc.Add(new Paragraph(" ").SetMarginTop(24));
            Table signTbl = new Table(UnitValue.CreatePercentArray(new float[] { 40, 20, 40 })).UseAllAvailableWidth();

            Cell SignBox(string title, string sub) =>
               new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER)
                  .Add(new Paragraph("________________________________________").SetFontSize(8.5f))
                  .Add(new Paragraph(title).SetFontSize(8.5f).SetBold().SetFontColor(darkNavy))
                  .Add(new Paragraph(sub).SetFontSize(7.8f).SetFontColor(ColorConstants.GRAY));

            signTbl.AddCell(SignBox("ENTREGADO POR (VENDEDORA)", $"Vendedora: {vendedoraNombre}"));

            // Celda central: Código QR de validación digital
            Cell qrCell = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER);
            try
            {
               string qrContent = $"ARCO|CATALOGOS|{codigo}|{fechaStr}|CLIENTE:{clienteDoc}|TIER:{tierCliente}|TOTAL:{totalCant}";
               BarcodeQRCode qr = new BarcodeQRCode(qrContent);
               var qrXObj = qr.CreateFormXObject(pdfDoc);
               Image qrImg = new Image(qrXObj).SetWidth(65).SetHeight(65).SetHorizontalAlignment(HorizontalAlignment.CENTER);
               qrCell.Add(qrImg);
               qrCell.Add(new Paragraph("Validación Digital").SetFontSize(6.8f).SetFontColor(ColorConstants.GRAY));
            }
            catch { }

            signTbl.AddCell(qrCell);
            signTbl.AddCell(SignBox("RECIBIDO CONFORME (CLIENTE)", $"Nombre: {clienteNombre}\nDNI / RUC: {clienteDoc}"));

            doc.Add(signTbl);
         }

         return ms.ToArray();
      }

      // =========================================================================
      // FASE 3: DASHBOARD GERENCIAL (BI) Y CLIENTES EN ESPERA (BACKORDER)
      // =========================================================================

      public static DashboardGerencialDTO ObtenerDashboardGerencial(string connStr, int anio, int sedeId)
      {
         var dto = new DashboardGerencialDTO();

         using var conn = new SqlConnection(connStr);
         conn.Open();

         // 1. Métricas de Inversión y Totales (excluye anulados)
         using (var cmd = conn.CreateCommand())
         {
            cmd.CommandText = @"
               SELECT 
                  ISNULL(SUM(CASE WHEN MONTH(ec.fecha_entrega) = MONTH(GETDATE()) AND YEAR(ec.fecha_entrega) = @anio AND ec.estado_entrega_id = 1 THEN ecd.cantidad * 35.00 ELSE 0 END), 0) AS InversionMes,
                  ISNULL(SUM(CASE WHEN YEAR(ec.fecha_entrega) = @anio AND ec.estado_entrega_id = 1 THEN ecd.cantidad * 35.00 ELSE 0 END), 0) AS InversionAnual,
                  ISNULL(SUM(CASE WHEN MONTH(ec.fecha_entrega) = MONTH(GETDATE()) AND YEAR(ec.fecha_entrega) = @anio AND ec.estado_entrega_id = 1 THEN ecd.cantidad ELSE 0 END), 0) AS EntregadosMes,
                  ISNULL(SUM(CASE WHEN YEAR(ec.fecha_entrega) = @anio AND ec.estado_entrega_id = 1 THEN ecd.cantidad ELSE 0 END), 0) AS EntregadosAnual,
                  ISNULL(SUM(CASE WHEN MONTH(ec.fecha_entrega) = MONTH(GETDATE()) AND YEAR(ec.fecha_entrega) = @anio AND ec.estado_entrega_id <> 3 AND ec.tipo_entrega_id = 1 THEN ecd.cantidad ELSE 0 END), 0) AS VentasMes,
                  ISNULL(SUM(CASE WHEN MONTH(ec.fecha_entrega) = MONTH(GETDATE()) AND YEAR(ec.fecha_entrega) = @anio AND ec.estado_entrega_id <> 3 AND ec.tipo_entrega_id = 2 THEN ecd.cantidad ELSE 0 END), 0) AS ObsequiosMes
               FROM dbo.entrega_catalogo ec
               INNER JOIN dbo.entrega_catalogo_detalle ecd ON ecd.entrega_catalogo_id = ec.entrega_catalogo_id AND ecd.estado = 'A'
               WHERE ec.estado = 'A' AND ec.estado_entrega_id <> 3";
            if (sedeId > 0)
            {
               cmd.CommandText += " AND ec.empresa_sede_id = @sedeId";
               cmd.Parameters.AddWithValue("@sedeId", sedeId);
            }
            cmd.Parameters.AddWithValue("@anio", anio);

            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
               dto.InversionTotalMes = Convert.ToDecimal(r["InversionMes"]);
               dto.InversionTotalAnual = Convert.ToDecimal(r["InversionAnual"]);
               dto.TotalEntregadosMes = Convert.ToInt32(r["EntregadosMes"]);
               dto.TotalEntregadosAnual = Convert.ToInt32(r["EntregadosAnual"]);
               dto.TotalVentasMes = Convert.ToInt32(r["VentasMes"]);
               dto.TotalObsequiosMes = Convert.ToInt32(r["ObsequiosMes"]);

               int totalMes = dto.TotalVentasMes + dto.TotalObsequiosMes;
               if (totalMes > 0)
               {
                  dto.PorcentajeBonificados = Math.Round((double)dto.TotalObsequiosMes / totalMes * 100, 1);
                  dto.PorcentajeVentas = Math.Round((double)dto.TotalVentasMes / totalMes * 100, 1);
               }
            }
         }

         // 2. Clientes en espera y catálogo en quiebre
         using (var cmd = conn.CreateCommand())
         {
            cmd.CommandText = "SELECT COUNT(*) FROM dbo.entrega_catalogo WHERE estado = 'A' AND estado_entrega_id = 2";
            dto.TotalClientesEnEspera = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
         }

         // 3. Top 10 Catálogos más Solicitados
         using (var cmd = conn.CreateCommand())
         {
            cmd.CommandText = @"
               SELECT TOP 8 
                  p.descripcion, 
                  SUM(ecd.cantidad) as TotalCant
               FROM dbo.entrega_catalogo ec
               INNER JOIN dbo.entrega_catalogo_detalle ecd ON ecd.entrega_catalogo_id = ec.entrega_catalogo_id
               INNER JOIN dbo.producto p ON p.producto_id = ecd.producto_id
               WHERE ec.estado = 'A' AND ec.estado_entrega_id = 1
               GROUP BY p.descripcion
               ORDER BY TotalCant DESC";

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
               string desc = r["descripcion"].ToString();
               // Simplificar nombre para gráfico
               if (desc.Length > 28) desc = desc.Substring(0, 25) + "...";
               dto.TopCatalogosLabels.Add(desc);
               dto.TopCatalogosData.Add(Convert.ToInt32(r["TotalCant"]));
            }
         }

         // 4. Distribución por Tier de Cliente
         using (var cmd = conn.CreateCommand())
         {
            cmd.CommandText = @"
               SELECT 
                  ISNULL(NULLIF(ec.tier_cliente, ''), 'REGULAR') as Tier,
                  COUNT(*) as Total
               FROM dbo.entrega_catalogo ec
               WHERE ec.estado = 'A'
               GROUP BY ec.tier_cliente
               ORDER BY Total DESC";

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
               dto.TierLabels.Add(r["Tier"].ToString());
               dto.TierData.Add(Convert.ToInt32(r["Total"]));
            }
         }

         // 5. Histórico últimos 6 meses
         using (var cmd = conn.CreateCommand())
         {
            cmd.CommandText = @"
               SELECT 
                  DATENAME(MONTH, ec.fecha_entrega) as MesNombre,
                  MONTH(ec.fecha_entrega) as MesNum,
                  YEAR(ec.fecha_entrega) as AnioNum,
                  SUM(ecd.cantidad) as TotalCant
               FROM dbo.entrega_catalogo ec
               INNER JOIN dbo.entrega_catalogo_detalle ecd ON ecd.entrega_catalogo_id = ec.entrega_catalogo_id
               WHERE ec.estado = 'A' AND ec.fecha_entrega >= DATEADD(MONTH, -5, GETDATE())
               GROUP BY DATENAME(MONTH, ec.fecha_entrega), MONTH(ec.fecha_entrega), YEAR(ec.fecha_entrega)
               ORDER BY AnioNum ASC, MesNum ASC";

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
               dto.MesesLabels.Add(r["MesNombre"].ToString());
               dto.MesesData.Add(Convert.ToInt32(r["TotalCant"]));
            }
         }

         // 6. Comparativa por Sede
         using (var cmd = conn.CreateCommand())
         {
            cmd.CommandText = @"
               SELECT 
                  ISNULL(s.nombre, 'SEDE CENTRAL') as SedeNombre,
                  ISNULL(SUM(ecd.cantidad), 0) as TotalCant
               FROM dbo.entrega_catalogo ec
               INNER JOIN dbo.entrega_catalogo_detalle ecd ON ecd.entrega_catalogo_id = ec.entrega_catalogo_id
               LEFT JOIN dbo.empresa_sede s ON s.empresa_sede_id = ec.empresa_sede_id
               WHERE ec.estado = 'A'
               GROUP BY s.nombre";

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
               dto.SedeLabels.Add(r["SedeNombre"].ToString());
               dto.SedeData.Add(Convert.ToInt32(r["TotalCant"]));
            }
         }

         // 7. Semáforo de Reposición de Inventario (44 Catálogos) en Almacenes de Marketing (Central=5, Ilo=6)
         int almMktCentralId = 5;
         int almMktIloId = 6;
         using (var cmdAlm = conn.CreateCommand())
         {
            cmdAlm.CommandText = @"
               SELECT almacen_id, empresa_sede_id, UPPER(nombre) AS nombre
               FROM dbo.almacen
               WHERE estado = 'A' AND UPPER(nombre) LIKE '%MARKETING%'";
            using var rAlm = cmdAlm.ExecuteReader();
            while (rAlm.Read())
            {
               int aId = Convert.ToInt32(rAlm["almacen_id"]);
               int sId = Convert.ToInt32(rAlm["empresa_sede_id"]);
               if (sId == 1) almMktCentralId = aId;
               else if (sId == 2) almMktIloId = aId;
            }
         }

         using (var cmd = conn.CreateCommand())
         {
            cmd.CommandText = @"
               SELECT 
                  p.producto_id,
                  p.producto as codigo,
                  p.descripcion,
                  ISNULL(s_cen.stock, 0) as stock_central,
                  ISNULL(s_ilo.stock, 0) as stock_ilo
               FROM dbo.producto p
               OUTER APPLY (
                  SELECT TOP 1 (mas.cant_ant + mas.cant_ing - mas.cant_sal) AS stock
                  FROM dbo.mov_alm_saldo mas
                  WHERE mas.producto_id = p.producto_id AND mas.almacen_id = @almCen
                  ORDER BY mas.periodo_emp_sede_id DESC, mas.mes_contable_id DESC
               ) s_cen
               OUTER APPLY (
                  SELECT TOP 1 (mas.cant_ant + mas.cant_ing - mas.cant_sal) AS stock
                  FROM dbo.mov_alm_saldo mas
                  WHERE mas.producto_id = p.producto_id AND mas.almacen_id = @almIlo
                  ORDER BY mas.periodo_emp_sede_id DESC, mas.mes_contable_id DESC
               ) s_ilo
               WHERE p.familia_producto_id = 244 AND p.estado = 'A'
               ORDER BY (ISNULL(s_cen.stock, 0) + ISNULL(s_ilo.stock, 0)) ASC, p.descripcion ASC";
            cmd.Parameters.AddWithValue("@almCen", almMktCentralId);
            cmd.Parameters.AddWithValue("@almIlo", almMktIloId);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
               decimal stockCen = Convert.ToDecimal(r["stock_central"]);
               decimal stockIlo = Convert.ToDecimal(r["stock_ilo"]);
               decimal total = stockCen + stockIlo;

               string badge = "badge-success";
               string texto = "ÓPTIMO";
               int lote = 0;

               if (total <= 0)
               {
                  badge = "badge-danger";
                  texto = "AGOTADO";
                  lote = 100;
                  dto.CatalogosEnQuiebreStock++;
               }
               else if (total <= 5)
               {
                  badge = "badge-warning";
                  texto = "CRÍTICO";
                  lote = 50;
                  dto.CatalogosEnQuiebreStock++;
               }

               dto.SemaforoStockList.Add(new SemaforoStockItem
               {
                  ProductoId = Convert.ToInt32(r["producto_id"]),
                  Codigo = r["codigo"].ToString(),
                  Descripcion = r["descripcion"].ToString(),
                  StockCentral = stockCen,
                  StockIlo = stockIlo,
                  StockTotal = total,
                  SemaforoBadge = badge,
                  SemaforoTexto = texto,
                  SugerenciaLote = lote
               });
            }
         }

         return dto;
      }

      public static List<ClienteEnEsperaDTO> ListarClientesEnEspera(string connStr, int? sedeId)
      {
         var list = new List<ClienteEnEsperaDTO>();

         using var conn = new SqlConnection(connStr);
         conn.Open();

         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            SELECT 
               ec.entrega_catalogo_id,
               ec.codigo,
               CONVERT(VARCHAR(10), ec.fecha_entrega, 103) as fecha_solicitud,
               DATEDIFF(day, ec.fecha_entrega, GETDATE()) as dias_espera,
               ec.cliente_nombre,
               ISNULL(ec.cliente_ruc_dni, '-') as cliente_doc,
               ISNULL(ec.cliente_telefono, '-') as cliente_tel,
               ISNULL(ec.vendedora_nombre, '-') as vendedora_nombre,
               ISNULL(ec.tier_cliente, 'REGULAR') as tier_cliente,
               ISNULL(r.badge_color, 'badge-secondary') as badge_color,
               ecd.producto_id,
               p.descripcion as catalogo_nombre,
               ecd.cantidad as cantidad_solicitada,
               ISNULL(st.stock_actual, 0) as stock_actual,
               ec.observaciones
            FROM dbo.entrega_catalogo ec
            INNER JOIN dbo.entrega_catalogo_detalle ecd ON ecd.entrega_catalogo_id = ec.entrega_catalogo_id AND ecd.estado = 'A'
            INNER JOIN dbo.producto p ON p.producto_id = ecd.producto_id
            OUTER APPLY (
               SELECT TOP 1 (s.cant_ant + s.cant_ing - s.cant_sal) AS stock_actual
               FROM dbo.mov_alm_saldo s
               WHERE s.producto_id = ecd.producto_id AND s.almacen_id = ec.almacen_id
               ORDER BY s.periodo_emp_sede_id DESC, s.mes_contable_id DESC
            ) st
            LEFT JOIN dbo.entrega_catalogo_regla r ON r.tier_codigo = ec.tier_cliente AND r.estado = 'A'
            WHERE ec.estado = 'A' AND ec.estado_entrega_id = 2";
         if (sedeId.HasValue && sedeId.Value > 0)
         {
            cmd.CommandText += " AND ec.empresa_sede_id = @sedeId";
            cmd.Parameters.AddWithValue("@sedeId", sedeId.Value);
         }
         cmd.CommandText += " ORDER BY ec.fecha_entrega ASC";

         using var r = cmd.ExecuteReader();
         while (r.Read())
         {
            decimal stockActual = Convert.ToDecimal(r["stock_actual"]);
            int cantSolicitada = Convert.ToInt32(r["cantidad_solicitada"]);
            bool tieneStock = stockActual >= cantSolicitada;

            list.Add(new ClienteEnEsperaDTO
            {
               EntregaCatalogoId = Convert.ToInt32(r["entrega_catalogo_id"]),
               Codigo = r["codigo"].ToString(),
               FechaSolicitud = r["fecha_solicitud"].ToString(),
               DiasEnEspera = Convert.ToInt32(r["dias_espera"]),
               ClienteNombre = r["cliente_nombre"].ToString(),
               ClienteRucDni = r["cliente_doc"].ToString(),
               ClienteTelefono = r["cliente_tel"].ToString(),
               VendedoraNombre = r["vendedora_nombre"].ToString(),
               TierCliente = r["tier_cliente"].ToString(),
               TierBadgeColor = r["badge_color"].ToString(),
               ProductoId = Convert.ToInt32(r["producto_id"]),
               CatalogoNombre = r["catalogo_nombre"].ToString(),
               CantidadSolicitada = cantSolicitada,
               StockActualAlmacen = stockActual,
               TieneStockDisponible = tieneStock,
               Observaciones = r["observaciones"]?.ToString() ?? ""
            });
         }

         return list;
      }

      public static (bool Success, string Message) AtenderClienteEnEspera(string connStr, int entregaCatalogoId, int usuarioId)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var tx = conn.BeginTransaction();

         try
         {
            string codigo = "";
            string clienteNombre = "";
            int empresaSedeId = 1;
            int almacenId = 5;
            DateTime fechaEntrega = DateTime.Today;

            using (var cmdChk = conn.CreateCommand())
            {
               cmdChk.Transaction = tx;
               cmdChk.CommandText = "SELECT codigo, empresa_sede_id, almacen_id, cliente_nombre, estado_entrega_id, fecha_entrega FROM dbo.entrega_catalogo WHERE entrega_catalogo_id = @id";
               cmdChk.Parameters.AddWithValue("@id", entregaCatalogoId);
               using var r = cmdChk.ExecuteReader();
               if (!r.Read()) return (false, "Entrega no encontrada.");
               if (Convert.ToInt32(r["estado_entrega_id"]) != 2) return (false, "La entrega no se encuentra en estado Pendiente / En Espera.");
               codigo = r["codigo"]?.ToString() ?? "";
               empresaSedeId = Convert.ToInt32(r["empresa_sede_id"]);
               almacenId = Convert.ToInt32(r["almacen_id"]);
               clienteNombre = r["cliente_nombre"]?.ToString() ?? "";
               fechaEntrega = Convert.ToDateTime(r["fecha_entrega"]);
            }

            // Descargar stock en Kardex para cada ítem y preparar lista para movimiento oficial S09
            var detalleList = new List<EntregaCatalogoDetalleItem>();
            using (var cmdIt = conn.CreateCommand())
            {
               cmdIt.Transaction = tx;
               cmdIt.CommandText = "SELECT producto_id, cantidad, precio_unitario FROM dbo.entrega_catalogo_detalle WHERE entrega_catalogo_id = @id AND estado = 'A'";
               cmdIt.Parameters.AddWithValue("@id", entregaCatalogoId);
               using var r = cmdIt.ExecuteReader();
               while (r.Read())
               {
                  detalleList.Add(new EntregaCatalogoDetalleItem
                  {
                     ProductoId = Convert.ToInt32(r["producto_id"]),
                     Cantidad = Convert.ToInt32(r["cantidad"]),
                     PrecioUnitario = r["precio_unitario"] != DBNull.Value ? Convert.ToDecimal(r["precio_unitario"]) : 0m
                  });
               }
            }

            foreach (var it in detalleList)
            {
               AjustarStockMovAlmSaldo(conn, tx, almacenId, it.ProductoId, DateTime.Today, it.Cantidad);
            }

            // Generar movimiento oficial de almacén S09
            GenerarMovimientoAlmacenS09(conn, tx, entregaCatalogoId, codigo, empresaSedeId, almacenId, DateTime.Today, clienteNombre, detalleList, usuarioId);

            // Actualizar estado a Entregado (1)
            using (var cmdUpd = conn.CreateCommand())
            {
               cmdUpd.Transaction = tx;
               cmdUpd.CommandText = @"
                  UPDATE dbo.entrega_catalogo
                  SET estado_entrega_id = 1,
                      fecha_modifica = GETDATE(),
                      usuario_modifica_id = @usr
                  WHERE entrega_catalogo_id = @id";
               cmdUpd.Parameters.AddWithValue("@id", entregaCatalogoId);
               cmdUpd.Parameters.AddWithValue("@usr", usuarioId);
               cmdUpd.ExecuteNonQuery();
            }

            tx.Commit();
            return (true, "Entrega atendida exitosamente: Stock descargado de Almacén, movimiento S09 generado y marcado como Entregado.");
         }
         catch (Exception ex)
         {
            tx.Rollback();
            return (false, "Error al atender cliente en espera: " + ex.Message);
         }
      }

      // =========================================================================
      // FASE 4: CONTROL MATRICIAL DE UNIFORMES Y EPPS
      // =========================================================================

      public static List<EntregaUniformeItem> ListarEntregasUniformes(string connStr, int? sedeId, string filtro)
      {
         var list = new List<EntregaUniformeItem>();

         using var conn = new SqlConnection(connStr);
         conn.Open();

         using var cmd = conn.CreateCommand();
         string sql = @"
            SELECT 
               u.entrega_uniforme_id,
               u.codigo,
               u.empresa_sede_id,
               ISNULL(s.nombre, 'SEDE CENTRAL') as sede_nombre,
               u.personal_id,
               u.colaborador_nombre,
               ISNULL(u.colaborador_doc, '-') as colaborador_doc,
               ISNULL(u.cargo, '-') as cargo,
               u.tipo_articulo,
               u.descripcion_articulo,
               ISNULL(u.talla, 'Estándar') as talla,
               u.cantidad,
               CONVERT(VARCHAR(10), u.fecha_entrega, 103) as fecha_entrega,
               CONVERT(VARCHAR(10), u.fecha_renovacion, 103) as fecha_renovacion,
               CONVERT(VARCHAR(10), u.fecha_entrega, 23) as fecha_entrega_iso,
               CONVERT(VARCHAR(10), u.fecha_renovacion, 23) as fecha_renovacion_iso,
               u.estado_entrega_id,
               ISNULL(DATEDIFF(day, GETDATE(), u.fecha_renovacion), 999) as dias_para_renovacion,
               u.observaciones
            FROM dbo.entrega_uniforme_epp u
            LEFT JOIN dbo.empresa_sede s ON s.empresa_sede_id = u.empresa_sede_id
            WHERE u.estado_entrega_id <> 3";

         if (sedeId.HasValue && sedeId.Value > 0)
         {
            sql += " AND u.empresa_sede_id = @sedeId";
            cmd.Parameters.AddWithValue("@sedeId", sedeId.Value);
         }
         if (!string.IsNullOrWhiteSpace(filtro))
         {
            sql += @" AND (
               u.codigo LIKE @filtro OR
               u.colaborador_nombre LIKE @filtro OR
               u.colaborador_doc LIKE @filtro OR
               u.cargo LIKE @filtro OR
               u.descripcion_articulo LIKE @filtro OR
               u.tipo_articulo LIKE @filtro
            )";
            cmd.Parameters.AddWithValue("@filtro", $"%{filtro.Trim()}%");
         }

         sql += " ORDER BY u.fecha_entrega DESC, u.entrega_uniforme_id DESC";
         cmd.CommandText = sql;

         using var r = cmd.ExecuteReader();
         while (r.Read())
         {
            int diasRenovacion = Convert.ToInt32(r["dias_para_renovacion"]);
            bool requiereRenovacion = diasRenovacion <= 30;

            list.Add(new EntregaUniformeItem
            {
               EntregaUniformeId = Convert.ToInt32(r["entrega_uniforme_id"]),
               Codigo = r["codigo"].ToString(),
               EmpresaSedeId = Convert.ToInt32(r["empresa_sede_id"]),
               SedeNombre = r["sede_nombre"].ToString(),
               PersonalId = r["personal_id"] != DBNull.Value ? Convert.ToInt32(r["personal_id"]) : (int?)null,
               ColaboradorNombre = r["colaborador_nombre"].ToString(),
               ColaboradorDoc = r["colaborador_doc"].ToString(),
               Cargo = r["cargo"].ToString(),
               TipoArticulo = r["tipo_articulo"].ToString(),
               DescripcionArticulo = r["descripcion_articulo"].ToString(),
               Talla = r["talla"].ToString(),
               Cantidad = Convert.ToInt32(r["cantidad"]),
               FechaEntrega = r["fecha_entrega"].ToString(),
               FechaRenovacion = r["fecha_renovacion"] != DBNull.Value ? r["fecha_renovacion"].ToString() : "-",
               FechaEntregaIso = r["fecha_entrega_iso"] != DBNull.Value ? r["fecha_entrega_iso"].ToString() : "",
               FechaRenovacionIso = r["fecha_renovacion_iso"] != DBNull.Value ? r["fecha_renovacion_iso"].ToString() : "",
               EstadoEntregaId = Convert.ToInt32(r["estado_entrega_id"]),
               EstadoEntregaNombre = Convert.ToInt32(r["estado_entrega_id"]) == 1 ? "Entregado" : "Pendiente",
               EstadoBadge = Convert.ToInt32(r["estado_entrega_id"]) == 1 ? "badge-success" : "badge-warning",
               DiasParaRenovacion = diasRenovacion,
               RequiereRenovacion = requiereRenovacion,
               Observaciones = r["observaciones"]?.ToString() ?? ""
            });
         }

         return list;
      }

      public static (bool Success, string Message, string Codigo) GuardarEntregaUniforme(string connStr, EntregaUniformeItem item, int usuarioId, int sedeDefecto = 1)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();

         try
         {
            DateTime fechaEntrega = DateTime.TryParse(item.FechaEntrega, out var fe) ? fe : DateTime.Today;
            DateTime? fechaRenovacion = null;
            if (!string.IsNullOrWhiteSpace(item.FechaRenovacion) && DateTime.TryParse(item.FechaRenovacion, out var fr))
            {
               fechaRenovacion = fr;
            }
            else
            {
               fechaRenovacion = fechaEntrega.AddMonths(6);
            }

            if (item.EntregaUniformeId <= 0)
            {
               int anio = fechaEntrega.Year;
               string codigo = item.Codigo;
               if (string.IsNullOrWhiteSpace(codigo))
               {
                  using var cmdCode = conn.CreateCommand();
                  cmdCode.CommandText = @"
                     SELECT ISNULL(MAX(CAST(RIGHT(codigo, 4) AS INT)), 0) + 1
                     FROM dbo.entrega_uniforme_epp WITH (TABLOCKX)
                     WHERE codigo LIKE 'UNI-' + CAST(@anio AS VARCHAR) + '-%'";
                  cmdCode.Parameters.AddWithValue("@anio", anio);
                  int correl = Convert.ToInt32(cmdCode.ExecuteScalar());
                  codigo = $"UNI-{anio}-{correl:D4}";
               }

               using var cmd = conn.CreateCommand();
               cmd.CommandText = @"
                  INSERT INTO dbo.entrega_uniforme_epp (
                     codigo, empresa_sede_id, personal_id, colaborador_nombre, colaborador_doc, cargo,
                     tipo_articulo, descripcion_articulo, talla, cantidad, fecha_entrega, fecha_renovacion,
                     estado_entrega_id, observaciones, usuario_creacion_id, fecha_creacion
                  ) VALUES (
                     @codigo, @sedeId, @personalId, @colaboradorNombre, @colaboradorDoc, @cargo,
                     @tipoArticulo, @descArticulo, @talla, @cantidad, @fechaEntrega, @fechaRenovacion,
                     1, @obs, @usr, GETDATE()
                  )";

               cmd.Parameters.AddWithValue("@codigo", codigo);
               cmd.Parameters.AddWithValue("@sedeId", item.EmpresaSedeId > 0 ? item.EmpresaSedeId : (sedeDefecto > 0 ? sedeDefecto : 1));
               cmd.Parameters.AddWithValue("@personalId", (object)item.PersonalId ?? DBNull.Value);
               cmd.Parameters.AddWithValue("@colaboradorNombre", item.ColaboradorNombre?.Trim() ?? "");
               cmd.Parameters.AddWithValue("@colaboradorDoc", (object)item.ColaboradorDoc?.Trim() ?? DBNull.Value);
               cmd.Parameters.AddWithValue("@cargo", (object)item.Cargo?.Trim() ?? DBNull.Value);
               cmd.Parameters.AddWithValue("@tipoArticulo", item.TipoArticulo?.Trim() ?? "Uniforme");
               cmd.Parameters.AddWithValue("@descArticulo", item.DescripcionArticulo?.Trim() ?? "");
               cmd.Parameters.AddWithValue("@talla", item.Talla?.Trim() ?? "M");
               cmd.Parameters.AddWithValue("@cantidad", item.Cantidad > 0 ? item.Cantidad : 1);
               cmd.Parameters.AddWithValue("@fechaEntrega", fechaEntrega);
               cmd.Parameters.AddWithValue("@fechaRenovacion", (object)fechaRenovacion ?? DBNull.Value);
               cmd.Parameters.AddWithValue("@obs", (object)item.Observaciones?.Trim() ?? DBNull.Value);
               cmd.Parameters.AddWithValue("@usr", usuarioId);

               cmd.ExecuteNonQuery();
               return (true, $"Entrega de uniforme/EPP registrada correctamente ({codigo}).", codigo);
            }
            else
            {
               using var cmd = conn.CreateCommand();
               cmd.CommandText = @"
                  UPDATE dbo.entrega_uniforme_epp
                  SET personal_id = @personalId,
                      colaborador_nombre = @colaboradorNombre,
                      colaborador_doc = @colaboradorDoc,
                      cargo = @cargo,
                      tipo_articulo = @tipoArticulo,
                      descripcion_articulo = @descArticulo,
                      talla = @talla,
                      cantidad = @cantidad,
                      fecha_entrega = @fechaEntrega,
                      fecha_renovacion = @fechaRenovacion,
                      observaciones = @obs,
                      usuario_modifica_id = @usr,
                      fecha_modifica = GETDATE()
                  WHERE entrega_uniforme_id = @id";

               cmd.Parameters.AddWithValue("@id", item.EntregaUniformeId);
               cmd.Parameters.AddWithValue("@personalId", (object)item.PersonalId ?? DBNull.Value);
               cmd.Parameters.AddWithValue("@colaboradorNombre", item.ColaboradorNombre?.Trim() ?? "");
               cmd.Parameters.AddWithValue("@colaboradorDoc", (object)item.ColaboradorDoc?.Trim() ?? DBNull.Value);
               cmd.Parameters.AddWithValue("@cargo", (object)item.Cargo?.Trim() ?? DBNull.Value);
               cmd.Parameters.AddWithValue("@tipoArticulo", item.TipoArticulo?.Trim() ?? "Uniforme");
               cmd.Parameters.AddWithValue("@descArticulo", item.DescripcionArticulo?.Trim() ?? "");
               cmd.Parameters.AddWithValue("@talla", item.Talla?.Trim() ?? "M");
               cmd.Parameters.AddWithValue("@cantidad", item.Cantidad > 0 ? item.Cantidad : 1);
               cmd.Parameters.AddWithValue("@fechaEntrega", fechaEntrega);
               cmd.Parameters.AddWithValue("@fechaRenovacion", (object)fechaRenovacion ?? DBNull.Value);
               cmd.Parameters.AddWithValue("@obs", (object)item.Observaciones?.Trim() ?? DBNull.Value);
               cmd.Parameters.AddWithValue("@usr", usuarioId);

               cmd.ExecuteNonQuery();
               return (true, "Registro de uniforme/EPP actualizado correctamente.", item.Codigo);
            }
         }
         catch (Exception ex)
         {
            return (false, "Error al guardar entrega de uniforme/EPP: " + ex.Message, null);
         }
      }

      public static (bool Success, string Message) EliminarEntregaUniforme(string connStr, int entregaUniformeId, int usuarioId)
      {
         if (entregaUniformeId <= 0) return (false, "ID de registro inválido.");
         using var conn = new SqlConnection(connStr);
         conn.Open();
         try
         {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
               UPDATE dbo.entrega_uniforme_epp
               SET estado_entrega_id = 3,
                   usuario_modifica_id = @usr,
                   fecha_modifica = GETDATE()
               WHERE entrega_uniforme_id = @id";
            cmd.Parameters.AddWithValue("@id", entregaUniformeId);
            cmd.Parameters.AddWithValue("@usr", usuarioId);
            cmd.ExecuteNonQuery();
            return (true, "Registro de uniforme/EPP anulado correctamente.");
         }
         catch (Exception ex)
         {
            return (false, "Error al anular registro de uniforme/EPP: " + ex.Message);
         }
      }

      public static List<object> BuscarColaboradores(string connStr, string term)
      {
         var list = new List<object>();
         string q = (term ?? "").Trim();

         using var conn = new SqlConnection(connStr);
         conn.Open();

         using var cmd = conn.CreateCommand();
         if (string.IsNullOrEmpty(q))
         {
            cmd.CommandText = @"
               SELECT TOP 25
                  per.personal_id,
                  p.razon_social,
                  ISNULL(p.num_doc_iden, '') as num_doc,
                  ISNULL(per.num_fotocheck, '') as fotocheck,
                  ISNULL(cp.nombre, '') as cargo_nombre
               FROM dbo.personal per
               INNER JOIN dbo.proveedor p ON p.proveedor_id = per.proveedor_id
               LEFT JOIN dbo.cargo_perso cp ON cp.cargo_perso_id = per.cargo_perso_id
               WHERE per.estado = 'A'
               ORDER BY p.razon_social ASC";
         }
         else
         {
            cmd.CommandText = @"
               SELECT TOP 25
                  per.personal_id,
                  p.razon_social,
                  ISNULL(p.num_doc_iden, '') as num_doc,
                  ISNULL(per.num_fotocheck, '') as fotocheck,
                  ISNULL(cp.nombre, '') as cargo_nombre
               FROM dbo.personal per
               INNER JOIN dbo.proveedor p ON p.proveedor_id = per.proveedor_id
               LEFT JOIN dbo.cargo_perso cp ON cp.cargo_perso_id = per.cargo_perso_id
               WHERE per.estado = 'A' AND (
                  p.razon_social LIKE @term OR
                  p.num_doc_iden LIKE @term OR
                  per.num_fotocheck LIKE @term OR
                  cp.nombre LIKE @term
               )
               ORDER BY
                  CASE WHEN p.num_doc_iden = @exact THEN 0
                       WHEN p.razon_social LIKE @prefix THEN 1
                       WHEN p.num_doc_iden LIKE @prefix THEN 2
                       ELSE 3 END,
                  p.razon_social ASC";
            cmd.Parameters.AddWithValue("@exact", q);
            cmd.Parameters.AddWithValue("@prefix", $"{q}%");
            cmd.Parameters.AddWithValue("@term", $"%{q}%");
         }

         using var r = cmd.ExecuteReader();
         while (r.Read())
         {
            list.Add(new
            {
               id = Convert.ToInt32(r["personal_id"]),
               nombre = r["razon_social"].ToString().Trim(),
               doc = r["num_doc"].ToString().Trim(),
               fotocheck = r["fotocheck"].ToString().Trim(),
               cargo = r["cargo_nombre"].ToString().Trim()
            });
         }

         return list;
      }

      // =========================================================================
      // FASE 4: EXPORTACIÓN MASIVA A EXCEL PROFESIONAL (EPPlus)
      // =========================================================================

      
      // =========================================================================
      // INFORME EJECUTIVO EN PDF PARA GERENCIA GENERAL (iText 7)
      // =========================================================================

      public static byte[] GenerarInformeEjecutivoPdf()
      {
         using var ms = new MemoryStream();
         using (var writer = new PdfWriter(ms))
         using (var pdfDoc = new PdfDocument(writer))
         using (var doc = new Document(pdfDoc, PageSize.A4))
         {
            doc.SetMargins(28, 30, 28, 30);

            // Paleta de Colores Institucionales
            DeviceRgb navy = new DeviceRgb(0, 51, 102);
            DeviceRgb primaryBlue = new DeviceRgb(13, 110, 253);
            DeviceRgb goldOrange = new DeviceRgb(230, 110, 10);
            DeviceRgb lightBg = new DeviceRgb(245, 247, 250);
            DeviceRgb darkText = new DeviceRgb(40, 40, 40);
            DeviceRgb borderGray = new DeviceRgb(215, 220, 228);
            DeviceRgb green = new DeviceRgb(25, 135, 84);
            DeviceRgb purple = new DeviceRgb(111, 66, 193);

            // -------------------------------------------------------------
            // ENCABEZADO PRINCIPAL INSTITUCIONAL
            // -------------------------------------------------------------
            Table headerTbl = new Table(UnitValue.CreatePercentArray(new float[] { 68, 32 })).UseAllAvailableWidth();

            Cell titleCell = new Cell().SetBorder(Border.NO_BORDER).SetPadding(0);
            titleCell.Add(new Paragraph("DISTRIBUIDORA ARCO S.A.C.  •  HAZLO REALIDAD")
               .SetFontSize(9).SetBold().SetFontColor(goldOrange).SetMarginBottom(2));
            titleCell.Add(new Paragraph("INFORME EJECUTIVO DE IMPLEMENTACIÓN")
               .SetFontSize(15).SetBold().SetFontColor(navy).SetMarginBottom(2));
            titleCell.Add(new Paragraph("Modernización y Control del Módulo de Entrega de Catálogos, Muestrarios, Marketing y Dotación de Uniformes")
               .SetFontSize(8.5f).SetFontColor(darkText));
            headerTbl.AddCell(titleCell);

            Cell metaBox = new Cell().SetBackgroundColor(lightBg)
               .SetBorder(new SolidBorder(primaryBlue, 1.5f))
               .SetPadding(6).SetTextAlignment(TextAlignment.CENTER);
            metaBox.Add(new Paragraph("SISTEMA ERP-ARCO v6").SetFontSize(8.5f).SetBold().SetFontColor(navy));
            metaBox.Add(new Paragraph("SIGANET 6 - MARKETING / VENTAS").SetFontSize(7.2f).SetFontColor(ColorConstants.GRAY));
            metaBox.Add(new Paragraph("100% OPERATIVO EN PRODUCCIÓN").SetFontSize(7.8f).SetBold().SetFontColor(green).SetMarginTop(3));
            headerTbl.AddCell(metaBox);

            doc.Add(headerTbl);

            // Barra divisoria decorativa
            Table sepLine = new Table(UnitValue.CreatePercentArray(new float[] { 100 })).UseAllAvailableWidth().SetMarginTop(6).SetMarginBottom(8);
            sepLine.AddCell(new Cell().SetHeight(2.5f).SetBackgroundColor(primaryBlue).SetBorder(Border.NO_BORDER));
            doc.Add(sepLine);

            // -------------------------------------------------------------
            // FICHA DE DESTINATARIOS
            // -------------------------------------------------------------
            Table infoTbl = new Table(UnitValue.CreatePercentArray(new float[] { 22, 78 })).UseAllAvailableWidth().SetMarginBottom(8);
            void AddInfoRow(string label, string val, bool isGreen = false)
            {
               infoTbl.AddCell(new Cell().SetBackgroundColor(lightBg).SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(3.5f)
                  .Add(new Paragraph(label).SetFontSize(8).SetBold().SetFontColor(navy)));
               var p = new Paragraph(val).SetFontSize(8).SetFontColor(isGreen ? green : darkText);
               if (isGreen) p.SetBold();
               infoTbl.AddCell(new Cell().SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(3.5f).Add(p));
            }
            AddInfoRow("Dirigido a:", "Gerencia General (Pablo Loaiza / Almendra Loaiza) y Jefatura Comercial");
            AddInfoRow("Elaborado por:", "Área de Sistemas / Desarrollo TI - Proyecto ERP-Arco");
            AddInfoRow("Fecha de Entrega:", "Noviembre 2026 - Puesta en Marcha Final");
            AddInfoRow("Estado General:", "Todas las Fases (1, 2, 3 y 4) implementadas, probadas y operativas", true);
            doc.Add(infoTbl);

            // -------------------------------------------------------------
            // SECCIÓN 1: RESUMEN EJECUTIVO
            // -------------------------------------------------------------
            void AddSecHeader(string num, string title)
            {
               Table hTbl = new Table(UnitValue.CreatePercentArray(new float[] { 100 })).UseAllAvailableWidth().SetMarginTop(8).SetMarginBottom(4);
               Cell c = new Cell().SetBackgroundColor(navy).SetPadding(4).SetBorder(Border.NO_BORDER);
               c.Add(new Paragraph($"{num} {title}").SetFontSize(9.5f).SetBold().SetFontColor(ColorConstants.WHITE));
               hTbl.AddCell(c);
               doc.Add(hTbl);
            }

            AddSecHeader("1.", "RESUMEN EJECUTIVO: LA TRANSFORMACIÓN DIGITAL DE MARKETING");

            doc.Add(new Paragraph(
               "Hasta la fecha, la distribución de catálogos comerciales, muestrarios de melaminas y acabados, e indumentaria corporativa " +
               "se gestionaba a través de 4 archivos independientes de Excel (ALMACEN 2026, OFICINA 2026, CATALOGOS LIMA y CATALOGOS ILO). " +
               "Dicho esquema generaba una pérdida de 5 a 10 minutos por atención en tienda, doble digitación manual, descuadres físicos en " +
               "inventario con saldos negativos (-3 unidades) y falta total de visibilidad para la toma de decisiones directivas.")
               .SetFontSize(8.2f).SetTextAlignment(TextAlignment.JUSTIFIED).SetMarginBottom(4));

            doc.Add(new Paragraph(
               "Con este desarrollo integrado directamente en el ERP-Arco (SIGANET 6), la empresa unificó las operaciones comerciales y de almacén " +
               "en un solo flujo institucional en tiempo real, logrando un costo de licencias de S/ 0.00 al aprovechar la plataforma institucional existente.")
               .SetFontSize(8.2f).SetTextAlignment(TextAlignment.JUSTIFIED).SetMarginBottom(6));

            // Callout Box
            Table callout1 = new Table(UnitValue.CreatePercentArray(new float[] { 100 })).UseAllAvailableWidth().SetMarginBottom(8);
            Cell callout1Cell = new Cell().SetBackgroundColor(new DeviceRgb(240, 246, 255))
               .SetBorderLeft(new SolidBorder(primaryBlue, 3.5f))
               .SetBorderTop(new SolidBorder(borderGray, 0.5f))
               .SetBorderRight(new SolidBorder(borderGray, 0.5f))
               .SetBorderBottom(new SolidBorder(borderGray, 0.5f))
               .SetPadding(6);
            callout1Cell.Add(new Paragraph("Logro Clave para la Dirección General:")
               .SetFontSize(8.5f).SetBold().SetFontColor(navy));
            callout1Cell.Add(new Paragraph("Hoy en día, cuando una vendedora atiende a un cliente en Sede Central o Sede Ilo, el sistema valida en 1 segundo si califica para catálogo gratuito, descuenta el stock físico del Kardex de Almacén de inmediato y emite un Cargo Digital en PDF con código QR y firmas de conformidad.")
               .SetFontSize(8).SetFontColor(darkText));
            callout1.AddCell(callout1Cell);
            doc.Add(callout1);

            // -------------------------------------------------------------
            // SECCIÓN 2: CUMPLIMIENTO DE LA DIRECTIVA DE GERENCIA GENERAL
            // -------------------------------------------------------------
            AddSecHeader("2.", "CUMPLIMIENTO DE LA POLÍTICA COMERCIAL DE GERENCIA (REGLA ALMENDRA LOAIZA - AL)");

            doc.Add(new Paragraph(
               "El módulo cumple al 100% la directiva comercial establecida por Gerencia General (Almendra Loaiza - AL): " +
               "\"Por compra de mínimo X monto de compra anual, cliente recibirá Z catálogo. Con compras recurrentes mensuales.\"")
               .SetFontSize(8.2f).SetItalic().SetFontColor(navy).SetMarginBottom(4));

            doc.Add(new Paragraph(
               "Para ejecutar esta regla, el sistema desarrolló un Motor de Perfil Comercial en tiempo real. Al ingresar el RUC o nombre del cliente, " +
               "el sistema consulta en milisegundos su volumen de compras facturadas en los últimos 365 días y cuenta los meses con compras activas, " +
               "clasificándolo automáticamente en los siguientes niveles:")
               .SetFontSize(8.2f).SetTextAlignment(TextAlignment.JUSTIFIED).SetMarginBottom(6));

            // Tabla de Reglas y Tiers
            Table tblTiers = new Table(UnitValue.CreatePercentArray(new float[] { 20, 25, 25, 15, 15 })).UseAllAvailableWidth().SetMarginBottom(8);
            void AddTh(string text, TextAlignment align = TextAlignment.LEFT) =>
               tblTiers.AddHeaderCell(new Cell().SetBackgroundColor(navy).SetBorder(Border.NO_BORDER).SetPadding(4)
                  .SetTextAlignment(align).Add(new Paragraph(text).SetFontSize(7.8f).SetBold().SetFontColor(ColorConstants.WHITE)));

            AddTh("Nivel / Tier", TextAlignment.CENTER);
            AddTh("Compra Mínima Anual (X)", TextAlignment.RIGHT);
            AddTh("Recurrencia Mínima Requerida", TextAlignment.CENTER);
            AddTh("Cuota Anual (Z)", TextAlignment.CENTER);
            AddTh("Modalidad", TextAlignment.CENTER);

            void AddTrTier(string tier, string monto, string recurrencia, string cuota, string mod, DeviceRgb tierBg)
            {
               tblTiers.AddCell(new Cell().SetBackgroundColor(tierBg).SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
                  .SetTextAlignment(TextAlignment.CENTER).Add(new Paragraph(tier).SetFontSize(8).SetBold().SetFontColor(ColorConstants.WHITE)));
               tblTiers.AddCell(new Cell().SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
                  .SetTextAlignment(TextAlignment.RIGHT).Add(new Paragraph(monto).SetFontSize(8).SetBold().SetFontColor(navy)));
               tblTiers.AddCell(new Cell().SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
                  .SetTextAlignment(TextAlignment.CENTER).Add(new Paragraph(recurrencia).SetFontSize(8)));
               tblTiers.AddCell(new Cell().SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
                  .SetTextAlignment(TextAlignment.CENTER).Add(new Paragraph(cuota).SetFontSize(8).SetBold().SetFontColor(green)));
               tblTiers.AddCell(new Cell().SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
                  .SetTextAlignment(TextAlignment.CENTER).Add(new Paragraph(mod).SetFontSize(7.8f)));
            }

            AddTrTier("👑 PLATINO", "≥ S/ 50,000.00 / año", "≥ 6 meses con compras", "2 catálogos / año", "Bonificado", purple);
            AddTrTier("👑 ORO", "≥ S/ 20,000.00 / año", "≥ 3 meses con compras", "1 catálogo / año", "Bonificado", goldOrange);
            AddTrTier("👑 PLATA", "≥ S/ 8,000.00 / año", "≥ 2 meses con compras", "1 catálogo / año", "Bonificado", new DeviceRgb(13, 202, 240));
            AddTrTier("REGULAR", "Menos de S/ 8,000.00", "Sin mínimo", "0 (Sin bonificación)", "Venta Directa", new DeviceRgb(108, 117, 125));

            doc.Add(tblTiers);

            doc.Add(new Paragraph(
               "Blindaje contra fugas de material: Si un cliente Regular solicita un catálogo, el sistema bloquea su entrega gratuita y exige registrar " +
               "el comprobante de pago electrónico respectivo (a precio oficial de S/ 35.00). Si un cliente calificado ya agotó su cupo del año, " +
               "el sistema advierte de inmediato para evitar obsequios duplicados.")
               .SetFontSize(8).SetTextAlignment(TextAlignment.JUSTIFIED).SetMarginBottom(8));

            // -------------------------------------------------------------
            // SECCIÓN 3: CUADRO COMPARATIVO ANTES vs. AHORA
            // -------------------------------------------------------------
            AddSecHeader("3.", "CUADRO COMPARATIVO: ANTES (EXCEL) vs. AHORA (ERP-ARCO)");

            Table tblComp = new Table(UnitValue.CreatePercentArray(new float[] { 26, 37, 37 })).UseAllAvailableWidth().SetMarginBottom(8);
            tblComp.AddHeaderCell(new Cell().SetBackgroundColor(navy).SetBorder(Border.NO_BORDER).SetPadding(4)
               .Add(new Paragraph("Aspecto Operativo").SetFontSize(8).SetBold().SetFontColor(ColorConstants.WHITE)));
            tblComp.AddHeaderCell(new Cell().SetBackgroundColor(navy).SetBorder(Border.NO_BORDER).SetPadding(4)
               .Add(new Paragraph("Antes (4 Hojas de Excel)").SetFontSize(8).SetBold().SetFontColor(ColorConstants.WHITE)));
            tblComp.AddHeaderCell(new Cell().SetBackgroundColor(primaryBlue).SetBorder(Border.NO_BORDER).SetPadding(4)
               .Add(new Paragraph("Ahora (ERP-Arco en Producción)").SetFontSize(8).SetBold().SetFontColor(ColorConstants.WHITE)));

            void AddTrComp(string asp, string antes, string ahora)
            {
               tblComp.AddCell(new Cell().SetBackgroundColor(lightBg).SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(3.5f)
                  .Add(new Paragraph(asp).SetFontSize(7.8f).SetBold().SetFontColor(navy)));
               tblComp.AddCell(new Cell().SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(3.5f)
                  .Add(new Paragraph(antes).SetFontSize(7.8f).SetFontColor(darkText)));
               tblComp.AddCell(new Cell().SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(3.5f)
                  .Add(new Paragraph(ahora).SetFontSize(7.8f).SetBold().SetFontColor(green)));
            }

            AddTrComp("Tiempo de atención por entrega", "5 a 10 minutos (doble digitación en Kardex y Excel).", "Menos de 30 segundos en 1 sola pantalla integrada.");
            AddTrComp("Exactitud del stock físico", "Descuadres continuos y saldos negativos (-3 unidades en C019).", "100% exacto con bloqueo automático si no hay saldo disponible.");
            AddTrComp("Clientes sin stock en tienda", "Anotados en hojas sueltas que se olvidaban o traspapelaban.", "Bandeja activa con alerta visual de stock entrante y botón WhatsApp.");
            AddTrComp("Control de entrega de uniformes", "Sin control de tallas ni fechas; entregas duplicadas frecuentes.", "Matriz por colaborador, cargo y talla con alerta preventiva semestral.");
            AddTrComp("Reportes e inversión para Gerencia", "Horas de consolidación manual en archivos desvinculados.", "Instantáneos en 1 clic: Dashboard gráfico en vivo y exportador Excel.");

            doc.Add(tblComp);

            // -------------------------------------------------------------
            // SECCIÓN 4: DETALLE DE LAS 4 FASES IMPLEMENTADAS
            // -------------------------------------------------------------
            AddSecHeader("4.", "ALCANCE DE LAS 4 FASES ENTREGADAS");

            void AddFaseBox(string tituloFase, string descFase)
            {
               Paragraph p = new Paragraph().SetMarginBottom(3);
               p.Add(new Text(tituloFase + ": ").SetFontSize(8.2f).SetBold().SetFontColor(navy));
               p.Add(new Text(descFase).SetFontSize(8.2f).SetFontColor(darkText));
               doc.Add(p);
            }

            AddFaseBox("Fase 1 (Catálogo Unificado)", "Homologación total de los 44 modelos de catálogos y muestrarios (Pelíkano, Novopan, Vesto, Masisa, acabados y herrajes) vinculados a los almacenes físicos de Sede Central e Ilo.");
            AddFaseBox("Fase 2 (Atención Rápida y Descargo Kardex)", "Formulario express de 30 segundos, validación de fidelización en vivo, descuento automático en Kardex (dbo.mov_alm_saldo) y emisión del Cargo Digital PDF con código QR.");
            AddFaseBox("Fase 3 (Clientes en Espera y Dashboard BI)", "Bandeja inteligente de clientes en espera con alerta de stock entrante y aviso WhatsApp; panel gerencial con 4 gráficos interactivos (Top más pedidos, dona de tiers, evolución de consumo y sedes) y Semáforo de reposición de imprenta.");
            AddFaseBox("Fase 4 (Uniformes, Excel y Guía Operativa)", "Control matricial de indumentaria por colaborador y talla (polos, chalecos, cascos y calzado) con alerta preventiva semestral; exportación masiva a Excel profesional (.xlsx) y Manual Operativo integrado en pantalla.");

            doc.Add(new Paragraph(" ").SetFontSize(4));

            // -------------------------------------------------------------
            // SECCIÓN 5: BENEFICIOS DIRECTOS PARA LA ALTA DIRECCIÓN
            // -------------------------------------------------------------
            AddSecHeader("5.", "BENEFICIOS DIRECTOS Y RETORNO DE INVERSIÓN (ROI)");

            Table tblRoi = new Table(UnitValue.CreatePercentArray(new float[] { 50, 50 })).UseAllAvailableWidth().SetMarginBottom(8);

            Cell CellRoi(string icon, string t, string sub)
            {
               Cell c = new Cell().SetBackgroundColor(lightBg).SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(6);
               c.Add(new Paragraph($"{icon} {t}").SetFontSize(8.5f).SetBold().SetFontColor(navy));
               c.Add(new Paragraph(sub).SetFontSize(7.8f).SetFontColor(darkText).SetMarginTop(2));
               return c;
            }

            tblRoi.AddCell(CellRoi("⏱️", "Ahorro de +40 Horas / Mes en Ventas", "El equipo comercial ya no pierde tiempo transcribiendo datos a Excel, dedicando ese tiempo al cierre de ventas de tableros y herrajes."));
            tblRoi.AddCell(CellRoi("🛡️", "Eliminación Total de Fugas de Material", "Se acabaron las entregas no autorizadas o clientes que reciben catálogos repetidos sin generar compras a la empresa."));
            tblRoi.AddCell(CellRoi("📊", "Negociación Oportuna con Imprentas", "El Semáforo de Inventario avisa con semanas de anticipación qué catálogos se están agotando, permitiendo conseguir mejores costos de impresión."));
            tblRoi.AddCell(CellRoi("⭐", "Imagen Corporativa de Alto Nivel", "Los clientes reciben comprobantes formales digitales con validación QR, proyectando la formalidad y solidez de Distribuidora Arco."));

            doc.Add(tblRoi);

            // -------------------------------------------------------------
            // SECCIÓN 6: CONCLUSIÓN Y FIRMAS
            // -------------------------------------------------------------
            AddSecHeader("6.", "CONCLUSIÓN Y CONFORMIDAD INSTITUCIONAL");

            doc.Add(new Paragraph(
               "El módulo de Entrega de Catálogos, Muestrarios, Marketing y Dotación de Uniformes se encuentra 100% implementado, " +
               "compilado y verificado en la base de datos de producción de ERP-Arco (SIGANET 6). " +
               "Se recomienda a la Gerencia General dar por formalmente concluida la etapa de desarrollo e iniciar la salida en vivo oficial.")
               .SetFontSize(8.2f).SetTextAlignment(TextAlignment.JUSTIFIED).SetMarginBottom(18));

            // Bloque de Firmas
            Table signTbl = new Table(UnitValue.CreatePercentArray(new float[] { 45, 10, 45 })).UseAllAvailableWidth();

            Cell SignBox(string cargo, string entidad)
            {
               Cell c = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER);
               c.Add(new Paragraph("____________________________________________").SetFontSize(8));
               c.Add(new Paragraph(cargo).SetFontSize(8.5f).SetBold().SetFontColor(navy));
               c.Add(new Paragraph(entidad).SetFontSize(7.5f).SetFontColor(ColorConstants.GRAY));
               return c;
            }

            signTbl.AddCell(SignBox("ÁREA DE SISTEMAS / DESARROLLO TI", "ERP-Arco (SIGANET 6)"));
            signTbl.AddCell(new Cell().SetBorder(Border.NO_BORDER));
            signTbl.AddCell(SignBox("GERENCIA GENERAL / JEFATURA COMERCIAL", "Distribuidora Arco S.A.C."));

            doc.Add(signTbl);
         }

         return ms.ToArray();
      }
      public static byte[] GenerarExcelBandeja(string connStr, int empresaSedeId, DateTime fechaDesde, DateTime fechaHasta, string filtroTexto, int? tipoId, int? estadoId)
      {
         ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

         var (items, _, _, _, _, _) = ObtenerBandeja(
            connStr, empresaSedeId, fechaDesde, fechaHasta, filtroTexto, tipoId, estadoId, 1, 10000);

         using var package = new ExcelPackage();
         var ws = package.Workbook.Worksheets.Add("Entregas de Catálogos");

         // Título General
         ws.Cells["A1:L1"].Merge = true;
         ws.Cells["A1"].Value = "DISTRIBUIDORA ARCO - REPORTE DE ENTREGA DE CATÁLOGOS, MUESTRARIOS Y MARKETING";
         ws.Cells["A1"].Style.Font.Bold = true;
         ws.Cells["A1"].Style.Font.Size = 13;
         ws.Cells["A1"].Style.Font.Color.SetColor(System.Drawing.Color.FromArgb(0, 51, 102));
         ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

         ws.Cells["A2:L2"].Merge = true;
         ws.Cells["A2"].Value = $"Período: {fechaDesde:dd/MM/yyyy} al {fechaHasta:dd/MM/yyyy} | Total Registros: {items.Count} | Generado: {DateTime.Now:dd/MM/yyyy HH:mm}";
         ws.Cells["A2"].Style.Font.Italic = true;
         ws.Cells["A2"].Style.Font.Size = 9.5f;
         ws.Cells["A2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

         // Cabeceras de tabla (Fila 4)
         string[] headers = new string[] {
            "#", "Código", "Fecha", "Modalidad", "Nivel / Tier", "Estado", 
            "Cliente / Receptor", "RUC / DNI", "Vendedora", "Cant.", "Catálogos Entregados", "Comprobante", "Sede"
         };

         for (int i = 0; i < headers.Length; i++)
         {
            var cell = ws.Cells[4, i + 1];
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.Color.SetColor(System.Drawing.Color.White);
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(13, 110, 253)); // Blue
            cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, System.Drawing.Color.Gray);
         }

         int row = 5;
         int idx = 1;
         int totalUnidades = 0;

         foreach (var it in items)
         {
            ws.Cells[row, 1].Value = idx;
            ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws.Cells[row, 2].Value = it.Codigo;
            ws.Cells[row, 2].Style.Font.Bold = true;
            ws.Cells[row, 2].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws.Cells[row, 3].Value = it.Fecha;
            ws.Cells[row, 3].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws.Cells[row, 4].Value = it.TipoEntregaNombre;
            ws.Cells[row, 5].Value = it.TierCliente;
            ws.Cells[row, 5].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws.Cells[row, 5].Style.Font.Bold = true;

            ws.Cells[row, 6].Value = it.EstadoEntregaNombre;
            ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws.Cells[row, 7].Value = it.ClienteNombre;
            ws.Cells[row, 8].Value = it.ClienteRucDni;
            ws.Cells[row, 8].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws.Cells[row, 9].Value = it.VendedoraNombre;
            ws.Cells[row, 10].Value = it.TotalUnidades;
            ws.Cells[row, 10].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
            ws.Cells[row, 10].Style.Font.Bold = true;

            ws.Cells[row, 11].Value = it.ResumenCatalogos;
            ws.Cells[row, 12].Value = it.Comprobante;
            ws.Cells[row, 12].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws.Cells[row, 13].Value = it.SedeNombre;

            // Zebra striping
            if (row % 2 == 0)
            {
               ws.Cells[row, 1, row, 13].Style.Fill.PatternType = ExcelFillStyle.Solid;
               ws.Cells[row, 1, row, 13].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(248, 249, 250));
            }

            for (int col = 1; col <= 13; col++)
            {
               ws.Cells[row, col].Style.Border.BorderAround(ExcelBorderStyle.Hair, System.Drawing.Color.LightGray);
            }

            totalUnidades += it.TotalUnidades;
            row++;
            idx++;
         }

         // Fila de Totales
         ws.Cells[row, 1, row, 9].Merge = true;
         ws.Cells[row, 1].Value = "TOTAL UNIDADES ENTREGADAS:";
         ws.Cells[row, 1].Style.Font.Bold = true;
         ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

         ws.Cells[row, 10].Value = totalUnidades;
         ws.Cells[row, 10].Style.Font.Bold = true;
         ws.Cells[row, 10].Style.Font.Size = 11;
         ws.Cells[row, 10].Style.Font.Color.SetColor(System.Drawing.Color.FromArgb(13, 110, 253));
         ws.Cells[row, 10].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

         ws.Cells[row, 1, row, 13].Style.Fill.PatternType = ExcelFillStyle.Solid;
         ws.Cells[row, 1, row, 13].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(233, 236, 239));

         ws.Cells.AutoFitColumns();

         return package.GetAsByteArray();
      }
   }
}