using iText.Kernel.Colors;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Borders;
using iText.Layout.Element;
using iText.Layout.Properties;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;

namespace ESD.ERP.Web.Infrastructure
{
   /// <summary>
   /// Provee acceso centralizado para almacenes de tipo Interno ('I'), permisos por usuario,
   /// reportes de consumo/entregas y generación de cargos de entrega en PDF y Excel.
   /// </summary>
   public static class AlmacenInternoHelper
   {
      public class AlmacenInternoItem
      {
         public int AlmacenId { get; set; }
         public int EmpresaSedeId { get; set; }
         public string SedeNombre { get; set; }
         public string Nombre { get; set; }
         public string Abreviatura { get; set; }
         public string EsVenta { get; set; }
      }

      public class AlmacenUsuarioItem
      {
         public int AlmacenUsuarioId { get; set; }
         public int AlmacenId { get; set; }
         public int UsuarioId { get; set; }
         public string UsuarioLogon { get; set; }
         public string NombreCompleto { get; set; }
         public string Roles { get; set; }
         public string FechaCreacion { get; set; }
      }

      /// <summary>
      /// Retorna los almacenes internos activos ('I') autorizados para el usuario en sesión.
      /// Si <paramref name="empresaSedeId"/> es mayor a 0 filtra por sede; si es null o 0 lista todas las sedes de la empresa.
      /// </summary>
      public static List<AlmacenInternoItem> ObtenerAlmacenesInternosAutorizados(
         string connStr, int empresaId, int? empresaSedeId, int usuarioId, bool esAdmin, bool soloMarketing = true)
      {
         var list = new List<AlmacenInternoItem>();
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            SELECT a.almacen_id, a.empresa_sede_id, es.nombre AS sede_nombre, a.nombre, a.abrev, a.es_venta
            FROM dbo.almacen a
            INNER JOIN dbo.empresa_sede es ON a.empresa_sede_id = es.empresa_sede_id
            WHERE a.estado = 'A'
              AND a.es_venta = 'I'
              AND es.empresa_id = @empresaId
              AND (@empresaSedeId IS NULL OR @empresaSedeId = 0 OR a.empresa_sede_id = @empresaSedeId)
              AND (@soloMarketing = 0 OR (a.nombre LIKE '%MARKET%' OR a.abrev LIKE '%MK%'))
              AND (
                    @esAdmin = 1
                    OR EXISTS (
                        SELECT 1 FROM dbo.almacen_usuario au
                        WHERE au.almacen_id = a.almacen_id
                          AND au.usuario_id = @usuarioId
                          AND au.estado = 'A'
                    )
              )
            ORDER BY es.empresa_sede_id ASC, a.nombre ASC";
         cmd.Parameters.AddWithValue("@empresaId", empresaId);
         cmd.Parameters.AddWithValue("@empresaSedeId", empresaSedeId ?? 0);
         cmd.Parameters.AddWithValue("@soloMarketing", soloMarketing ? 1 : 0);
         cmd.Parameters.AddWithValue("@esAdmin", esAdmin ? 1 : 0);
         cmd.Parameters.AddWithValue("@usuarioId", usuarioId);

         using var reader = cmd.ExecuteReader();
         while (reader.Read())
         {
            list.Add(new AlmacenInternoItem
            {
               AlmacenId = Convert.ToInt32(reader["almacen_id"]),
               EmpresaSedeId = Convert.ToInt32(reader["empresa_sede_id"]),
               SedeNombre = reader["sede_nombre"].ToString(),
               Nombre = reader["nombre"].ToString(),
               Abreviatura = reader["abrev"].ToString(),
               EsVenta = reader["es_venta"].ToString().Trim()
            });
         }
         return list;
      }

      /// <summary>
      /// Valida si el usuario actual puede operar sobre un almacén interno específico.
      /// </summary>
      public static bool UsuarioTieneAccesoAlmacen(string connStr, int almacenId, int usuarioId, bool esAdmin)
      {
         if (almacenId <= 0) return false;
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            SELECT COUNT(1)
            FROM dbo.almacen a
            WHERE a.almacen_id = @almacenId
              AND a.estado = 'A'
              AND a.es_venta = 'I'
              AND (
                    @esAdmin = 1
                    OR EXISTS (
                        SELECT 1 FROM dbo.almacen_usuario au
                        WHERE au.almacen_id = a.almacen_id
                          AND au.usuario_id = @usuarioId
                          AND au.estado = 'A'
                    )
              )";
         cmd.Parameters.AddWithValue("@almacenId", almacenId);
         cmd.Parameters.AddWithValue("@esAdmin", esAdmin ? 1 : 0);
         cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
         return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
      }

      /// <summary>
      /// Asegura que un almacén marcado como Interno ('I') cuente con las transacciones estándar mínimas habilitadas.
      /// </summary>
      public static void AsegurarTransaccionesEstandarInterno(string connStr, int almacenId, int usuarioId)
      {
         if (almacenId <= 0) return;
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            IF EXISTS (SELECT 1 FROM dbo.almacen WHERE almacen_id = @almacenId AND es_venta = 'I')
            BEGIN
                INSERT INTO dbo.alm_transa (alm_transa_id, almacen_id, trans_alma_id, estado, usuario_creacion_id, fecha_creacion)
                SELECT NEXT VALUE FOR dbo.alm_transa_seq, @almacenId, ta.trans_alma_id, 'A', @usuarioId, GETDATE()
                FROM dbo.trans_alma ta
                WHERE ta.trans_alma_id IN (1, 3, 4, 9, 11, 16, 18)
                  AND NOT EXISTS (
                      SELECT 1 FROM dbo.alm_transa x
                      WHERE x.almacen_id = @almacenId AND x.trans_alma_id = ta.trans_alma_id
                  );
            END";
         cmd.Parameters.AddWithValue("@almacenId", almacenId);
         cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
         cmd.ExecuteNonQuery();
      }

      /// <summary>
      /// Lista los usuarios asignados y los usuarios activos disponibles para un almacén.
      /// </summary>
      public static (List<AlmacenUsuarioItem> asignados, List<AlmacenUsuarioItem> disponibles) ObtenerUsuariosPorAlmacen(
         string connStr, int almacenId)
      {
         var asignados = new List<AlmacenUsuarioItem>();
         var disponibles = new List<AlmacenUsuarioItem>();
         using var conn = new SqlConnection(connStr);
         conn.Open();

         using (var cmd = conn.CreateCommand())
         {
            cmd.CommandText = @"
               SELECT au.almacen_usuario_id, au.almacen_id, u.usuario_id, u.usuario_logon, u.nombre_completo,
                      au.fecha_creacion,
                      ISNULL(STRING_AGG(r.nombre, ', '), 'Sin rol') AS roles
               FROM dbo.almacen_usuario au
               INNER JOIN dbo.usuario u ON au.usuario_id = u.usuario_id
               LEFT JOIN dbo.rol_usuario ru ON u.usuario_id = ru.usuario_id
               LEFT JOIN dbo.rol r ON ru.rol_id = r.rol_id
               WHERE au.almacen_id = @almacenId AND au.estado = 'A'
               GROUP BY au.almacen_usuario_id, au.almacen_id, u.usuario_id, u.usuario_logon, u.nombre_completo, au.fecha_creacion
               ORDER BY u.nombre_completo ASC";
            cmd.Parameters.AddWithValue("@almacenId", almacenId);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
               asignados.Add(new AlmacenUsuarioItem
               {
                  AlmacenUsuarioId = Convert.ToInt32(reader["almacen_usuario_id"]),
                  AlmacenId = Convert.ToInt32(reader["almacen_id"]),
                  UsuarioId = Convert.ToInt32(reader["usuario_id"]),
                  UsuarioLogon = reader["usuario_logon"].ToString(),
                  NombreCompleto = reader["nombre_completo"].ToString(),
                  Roles = reader["roles"].ToString(),
                  FechaCreacion = Convert.ToDateTime(reader["fecha_creacion"]).ToString("dd/MM/yyyy")
               });
            }
         }

         using (var cmd = conn.CreateCommand())
         {
            cmd.CommandText = @"
               SELECT u.usuario_id, u.usuario_logon, u.nombre_completo,
                      ISNULL(STRING_AGG(r.nombre, ', '), 'Sin rol') AS roles
               FROM dbo.usuario u
               LEFT JOIN dbo.rol_usuario ru ON u.usuario_id = ru.usuario_id
               LEFT JOIN dbo.rol r ON ru.rol_id = r.rol_id
               WHERE u.estado = 'A'
                 AND NOT EXISTS (
                     SELECT 1 FROM dbo.almacen_usuario au
                     WHERE au.almacen_id = @almacenId AND au.usuario_id = u.usuario_id AND au.estado = 'A'
                 )
               GROUP BY u.usuario_id, u.usuario_logon, u.nombre_completo
               ORDER BY u.nombre_completo ASC";
            cmd.Parameters.AddWithValue("@almacenId", almacenId);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
               disponibles.Add(new AlmacenUsuarioItem
               {
                  AlmacenId = almacenId,
                  UsuarioId = Convert.ToInt32(reader["usuario_id"]),
                  UsuarioLogon = reader["usuario_logon"].ToString(),
                  NombreCompleto = reader["nombre_completo"].ToString(),
                  Roles = reader["roles"].ToString()
               });
            }
         }

         return (asignados, disponibles);
      }

      /// <summary>
      /// Asigna o reactiva un usuario en un almacén.
      /// </summary>
      public static void AsignarUsuarioAlmacen(string connStr, int almacenId, int usuarioId, int accionUsuarioId)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            IF EXISTS (SELECT 1 FROM dbo.almacen_usuario WHERE almacen_id = @almacenId AND usuario_id = @usuarioId)
            BEGIN
                UPDATE dbo.almacen_usuario
                SET estado = 'A', usuario_creacion_id = @accionUsuarioId, fecha_creacion = GETDATE()
                WHERE almacen_id = @almacenId AND usuario_id = @usuarioId;
            END
            ELSE
            BEGIN
                INSERT INTO dbo.almacen_usuario (almacen_id, usuario_id, estado, usuario_creacion_id, fecha_creacion)
                VALUES (@almacenId, @usuarioId, 'A', @accionUsuarioId, GETDATE());
            END";
         cmd.Parameters.AddWithValue("@almacenId", almacenId);
         cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
         cmd.Parameters.AddWithValue("@accionUsuarioId", accionUsuarioId);
         cmd.ExecuteNonQuery();
      }

      /// <summary>
      /// Desasigna un usuario de un almacén.
      /// </summary>
      public static void RemoverUsuarioAlmacen(string connStr, int almacenId, int usuarioId)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = "DELETE FROM dbo.almacen_usuario WHERE almacen_id = @almacenId AND usuario_id = @usuarioId";
         cmd.Parameters.AddWithValue("@almacenId", almacenId);
         cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
         cmd.ExecuteNonQuery();
      }

      /// <summary>
      /// Genera un documento PDF corporativo (Cargo / Vale de Movimiento o Entrega) usando iText 7.
      /// </summary>
      public static byte[] GenerarCargoEntregaPdf(string connStr, int movimientoAlmacenId)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();

         string empresaNombre = "EMPRESA", empresaRuc = "", sedeNombre = "", codigo = "", fechaStr = "",
                transaccionNombre = "", tipoMovimiento = "", almacenNombre = "", almacenDestinoNombre = "",
                personalNombre = "", personalDoc = "", centroCostoNombre = "", proveedorNombre = "",
                proveedorDoc = "", ordenCompra = "", guiaRem = "", docRef = "", usuarioNombre = "",
                observacion = "", estadoMov = "";

         using (var cmd = conn.CreateCommand())
         {
            cmd.CommandText = @"
               SELECT emp.nombre AS emp_nombre, emp.ruc AS emp_ruc,
                      es.nombre AS sede_nombre,
                      ma.mov_almacen, ma.fecha,
                      ta.nombre AS trans_nombre, tma.tipo_mov_alma, tma.nombre AS tipo_mov_nombre,
                      a.nombre AS alm_nombre, ISNULL(ad.nombre, '') AS alm_dest_nombre,
                      ISNULL(ppr.razon_social, '') AS per_nombre, ISNULL(ppr.num_doc_iden, '') AS per_doc,
                      ISNULL(cc.nombre, '') AS cc_nombre,
                      ISNULL(prv.razon_social, '') AS prv_nombre, ISNULL(prv.num_doc_iden, '') AS prv_doc,
                      ISNULL(ma.orden_cs, '') AS orden_cs,
                      ISNULL(ma.nro_guia_rem, '') AS nro_guia_rem,
                      LTRIM(RTRIM(ISNULL(ma.serie_doc, '') + CASE WHEN ISNULL(ma.numero_doc, '') <> '' THEN '-' + ma.numero_doc ELSE '' END)) AS doc_ref,
                      ISNULL(u.nombre_completo, u.usuario_logon) AS usu_nombre,
                      ISNULL(ma.observacion, '') AS observacion,
                      ISNULL(ema.nombre, '') AS estado_mov
               FROM dbo.mov_almacen ma
               INNER JOIN dbo.periodo_emp_sede pes ON ma.periodo_emp_sede_id = pes.periodo_emp_sede_id
               INNER JOIN dbo.empresa_sede es ON pes.empresa_sede_id = es.empresa_sede_id
               INNER JOIN dbo.empresa emp ON es.empresa_id = emp.empresa_id
               INNER JOIN dbo.almacen a ON ma.almacen_id = a.almacen_id
               LEFT JOIN dbo.almacen ad ON ma.almacen_destino_id = ad.almacen_id
               INNER JOIN dbo.trans_alma ta ON ma.trans_alma_id = ta.trans_alma_id
               INNER JOIN dbo.tipo_mov_alma tma ON ma.tipo_mov_alma_id = tma.tipo_mov_alma_id
               LEFT JOIN dbo.personal per ON ma.personal_id = per.personal_id
               LEFT JOIN dbo.proveedor ppr ON per.proveedor_id = ppr.proveedor_id
               LEFT JOIN dbo.centro_costo cc ON ma.centro_costo_id = cc.centro_costo_id
               LEFT JOIN dbo.proveedor prv ON ma.proveedor_id = prv.proveedor_id
               LEFT JOIN dbo.usuario u ON ma.usuario_creacion_id = u.usuario_id
               LEFT JOIN dbo.estado_mov_alm ema ON ma.estado_mov_alm_id = ema.estado_mov_alm_id
               WHERE ma.mov_almacen_id = @id";
            cmd.Parameters.AddWithValue("@id", movimientoAlmacenId);
            using var r = cmd.ExecuteReader();
            if (!r.Read())
               throw new Exception("No se encontró el movimiento de almacén solicitado.");

            empresaNombre = r["emp_nombre"].ToString();
            empresaRuc = r["emp_ruc"].ToString();
            sedeNombre = r["sede_nombre"].ToString();
            codigo = r["mov_almacen"].ToString().Trim();
            fechaStr = Convert.ToDateTime(r["fecha"]).ToString("dd/MM/yyyy");
            transaccionNombre = r["trans_nombre"].ToString();
            tipoMovimiento = r["tipo_mov_alma"].ToString().Trim();
            almacenNombre = r["alm_nombre"].ToString();
            almacenDestinoNombre = r["alm_dest_nombre"].ToString();
            personalNombre = r["per_nombre"].ToString();
            personalDoc = r["per_doc"].ToString();
            centroCostoNombre = r["cc_nombre"].ToString();
            proveedorNombre = r["prv_nombre"].ToString();
            proveedorDoc = r["prv_doc"].ToString();
            ordenCompra = r["orden_cs"].ToString();
            guiaRem = r["nro_guia_rem"].ToString();
            docRef = r["doc_ref"].ToString();
            usuarioNombre = r["usu_nombre"].ToString();
            observacion = r["observacion"].ToString();
            estadoMov = r["estado_mov"].ToString();
         }

         var items = new List<(string Codigo, string Descripcion, string Detalle, string UM, decimal Cantidad)>();
         using (var cmdItems = conn.CreateCommand())
         {
            cmdItems.CommandText = @"
               SELECT p.producto, p.descripcion, ISNULL(map.descripcion, '') AS detalle,
                      um.abrev AS um_abrev, map.cantidad
               FROM dbo.mov_alm_prod map
               INNER JOIN dbo.producto p ON map.producto_id = p.producto_id
               INNER JOIN dbo.unidad_medida um ON p.unidad_medida_id = um.unidad_medida_id
               WHERE map.mov_almacen_id = @id AND map.estado = 'A'
               ORDER BY map.mov_alm_prod_id ASC";
            cmdItems.Parameters.AddWithValue("@id", movimientoAlmacenId);
            using var r = cmdItems.ExecuteReader();
            while (r.Read())
            {
               items.Add((
                  r["producto"].ToString().Trim(),
                  r["descripcion"].ToString(),
                  r["detalle"].ToString(),
                  r["um_abrev"].ToString().Trim(),
                  Convert.ToDecimal(r["cantidad"])
               ));
            }
         }

         using var ms = new MemoryStream();
         using (var writer = new PdfWriter(ms))
         using (var pdfDoc = new PdfDocument(writer))
         using (var doc = new Document(pdfDoc, PageSize.A4))
         {
            doc.SetMargins(22, 26, 24, 26);

            DeviceRgb darkNavy = new DeviceRgb(15, 23, 42);
            DeviceRgb primaryBlue = new DeviceRgb(30, 58, 138);
            DeviceRgb lightBg = new DeviceRgb(241, 245, 249);
            DeviceRgb borderGray = new DeviceRgb(203, 213, 225);

            // Cabecera corporativa
            Table headerTbl = new Table(UnitValue.CreatePercentArray(new float[] { 65, 35 })).UseAllAvailableWidth();
            Cell leftHdr = new Cell()
               .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
               .Add(new Paragraph(empresaNombre).SetFontSize(12).SetBold().SetFontColor(darkNavy))
               .Add(new Paragraph($"RUC: {empresaRuc}  |  Sede: {sedeNombre}").SetFontSize(8.5f).SetFontColor(ColorConstants.DARK_GRAY))
               .Add(new Paragraph($"Almacén Interno: {almacenNombre}").SetFontSize(9).SetBold().SetFontColor(primaryBlue));

            string tituloDoc = tipoMovimiento == "I"
               ? "CONSTANCIA DE INGRESO INTERNO"
               : (!string.IsNullOrWhiteSpace(almacenDestinoNombre)
                  ? "GUÍA DE TRANSFERENCIA DE ALMACÉN INTERNO"
                  : "CARGO DE ENTREGA DE ALMACÉN INTERNO");
            Cell rightHdr = new Cell()
               .SetBorder(new SolidBorder(primaryBlue, 1.2f))
               .SetBackgroundColor(lightBg)
               .SetPadding(8)
               .SetTextAlignment(TextAlignment.CENTER)
               .Add(new Paragraph(tituloDoc).SetFontSize(9).SetBold().SetFontColor(primaryBlue))
               .Add(new Paragraph($"N° {codigo}").SetFontSize(12).SetBold().SetFontColor(darkNavy))
               .Add(new Paragraph($"Fecha: {fechaStr}  |  {estadoMov}").SetFontSize(8.2f).SetFontColor(ColorConstants.DARK_GRAY));

            headerTbl.AddCell(leftHdr);
            headerTbl.AddCell(rightHdr);
            doc.Add(headerTbl);

            doc.Add(new Paragraph(" ").SetFontSize(4));

            // Datos de trazabilidad
            Table metaTbl = new Table(UnitValue.CreatePercentArray(new float[] { 22, 28, 22, 28 })).UseAllAvailableWidth();
            void AddMetaRow(string k1, string v1, string k2, string v2)
            {
               metaTbl.AddCell(new Cell().SetBackgroundColor(lightBg).SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
                  .Add(new Paragraph(k1).SetFontSize(8).SetBold().SetFontColor(darkNavy)));
               metaTbl.AddCell(new Cell().SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
                  .Add(new Paragraph(string.IsNullOrWhiteSpace(v1) ? "-" : v1).SetFontSize(8.5f)));
               metaTbl.AddCell(new Cell().SetBackgroundColor(lightBg).SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
                  .Add(new Paragraph(k2).SetFontSize(8).SetBold().SetFontColor(darkNavy)));
               metaTbl.AddCell(new Cell().SetBorder(new SolidBorder(borderGray, 0.5f)).SetPadding(4)
                  .Add(new Paragraph(string.IsNullOrWhiteSpace(v2) ? "-" : v2).SetFontSize(8.5f)));
            }

            AddMetaRow("Operación:", transaccionNombre, "Responsable Reg.:", usuarioNombre);
            if (!string.IsNullOrWhiteSpace(almacenDestinoNombre))
            {
               AddMetaRow("Almacén Origen:", almacenNombre, "Almacén Destino:", almacenDestinoNombre);
            }
            if (!string.IsNullOrWhiteSpace(personalNombre) || !string.IsNullOrWhiteSpace(centroCostoNombre))
            {
               string perText = string.IsNullOrWhiteSpace(personalDoc) ? personalNombre : $"{personalNombre} (Doc: {personalDoc})";
               AddMetaRow("Colaborador / Receptor:", perText, "Área / C. Costo:", centroCostoNombre);
            }
            if (!string.IsNullOrWhiteSpace(proveedorNombre) || !string.IsNullOrWhiteSpace(ordenCompra) || !string.IsNullOrWhiteSpace(docRef) || !string.IsNullOrWhiteSpace(guiaRem))
            {
               string prvText = string.IsNullOrWhiteSpace(proveedorDoc) ? proveedorNombre : $"{proveedorNombre} ({proveedorDoc})";
               string docsText = string.Join(" | ", new[] {
                  string.IsNullOrWhiteSpace(ordenCompra) ? "" : $"O/C: {ordenCompra}",
                  string.IsNullOrWhiteSpace(docRef) ? "" : $"Doc: {docRef}",
                  string.IsNullOrWhiteSpace(guiaRem) ? "" : $"G/R: {guiaRem}"
               }.Where(s => !string.IsNullOrWhiteSpace(s)));
               AddMetaRow("Proveedor / Cliente:", prvText, "Referencias:", docsText);
            }
            doc.Add(metaTbl);

            if (!string.IsNullOrWhiteSpace(observacion))
            {
               doc.Add(new Paragraph($"Observación: {observacion}")
                  .SetFontSize(8.5f)
                  .SetBackgroundColor(lightBg)
                  .SetBorder(new SolidBorder(borderGray, 0.5f))
                  .SetPadding(5)
                  .SetMarginTop(5));
            }

            doc.Add(new Paragraph("Detalle de Artículos").SetFontSize(9.5f).SetBold().SetFontColor(darkNavy).SetMarginTop(8).SetMarginBottom(4));

            // Grilla de ítems
            Table itemsTbl = new Table(UnitValue.CreatePercentArray(new float[] { 6, 15, 45, 16, 8, 10 })).UseAllAvailableWidth();
            string[] hdrs = { "#", "Código", "Descripción del Artículo", "Detalle / Uso", "U.M.", "Cantidad" };
            foreach (var h in hdrs)
            {
               itemsTbl.AddHeaderCell(new Cell()
                  .SetBackgroundColor(primaryBlue)
                  .SetFontColor(ColorConstants.WHITE)
                  .SetTextAlignment(TextAlignment.CENTER)
                  .SetPadding(5)
                  .SetBorder(new SolidBorder(primaryBlue, 0.5f))
                  .Add(new Paragraph(h).SetFontSize(8.2f).SetBold()));
            }

            int idx = 1;
            decimal totalCant = 0;
            foreach (var it in items)
            {
               totalCant += it.Cantidad;
               Cell MakeCell(string text, TextAlignment align) =>
                  new Cell()
                     .SetBorder(new SolidBorder(borderGray, 0.5f))
                     .SetPadding(4.5f)
                     .SetTextAlignment(align)
                     .Add(new Paragraph(text ?? "").SetFontSize(8.2f));

               itemsTbl.AddCell(MakeCell(idx.ToString(), TextAlignment.CENTER));
               itemsTbl.AddCell(MakeCell(it.Codigo, TextAlignment.LEFT));
               itemsTbl.AddCell(MakeCell(it.Descripcion, TextAlignment.LEFT));
               itemsTbl.AddCell(MakeCell(it.Detalle, TextAlignment.LEFT));
               itemsTbl.AddCell(MakeCell(it.UM, TextAlignment.CENTER));
               itemsTbl.AddCell(MakeCell(it.Cantidad.ToString("N2"), TextAlignment.RIGHT));
               idx++;
            }

            if (items.Count == 0)
            {
               itemsTbl.AddCell(new Cell(1, 6).SetPadding(10).SetTextAlignment(TextAlignment.CENTER)
                  .SetBorder(new SolidBorder(borderGray, 0.5f))
                  .Add(new Paragraph("Sin artículos registrados en el movimiento.").SetFontSize(8.5f).SetItalic()));
            }
            else
            {
               itemsTbl.AddCell(new Cell(1, 5).SetBackgroundColor(lightBg).SetTextAlignment(TextAlignment.RIGHT).SetPadding(4.5f)
                  .SetBorder(new SolidBorder(borderGray, 0.5f))
                  .Add(new Paragraph($"TOTAL UNIDADES ({items.Count} ítems):").SetFontSize(8.2f).SetBold()));
               itemsTbl.AddCell(new Cell().SetBackgroundColor(lightBg).SetTextAlignment(TextAlignment.RIGHT).SetPadding(4.5f)
                  .SetBorder(new SolidBorder(borderGray, 0.5f))
                  .Add(new Paragraph(totalCant.ToString("N2")).SetFontSize(8.5f).SetBold()));
            }
            doc.Add(itemsTbl);

            // Bloque de firmas al pie
            doc.Add(new Paragraph(" ").SetMarginTop(28));
            Table signTbl = new Table(UnitValue.CreatePercentArray(new float[] { 45, 10, 45 })).UseAllAvailableWidth();
            Cell SignBox(string title, string sub) =>
               new Cell()
                  .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                  .SetTextAlignment(TextAlignment.CENTER)
                  .Add(new Paragraph("________________________________________").SetFontSize(9))
                  .Add(new Paragraph(title).SetFontSize(8.5f).SetBold().SetFontColor(darkNavy))
                  .Add(new Paragraph(sub).SetFontSize(7.8f).SetFontColor(ColorConstants.GRAY));

            string receptorSub = !string.IsNullOrWhiteSpace(personalNombre)
               ? $"Nombre: {personalNombre}\nDNI: {personalDoc}"
               : "Nombre y Apellidos: _______________________\nDNI: ___________________";

            signTbl.AddCell(SignBox("ENTREGADO POR (ALMACÉN INTERNO)", $"Responsable: {usuarioNombre}"));
            signTbl.AddCell(new Cell().SetBorder(iText.Layout.Borders.Border.NO_BORDER));
            signTbl.AddCell(SignBox("RECIBIDO CONFORME", receptorSub));
            doc.Add(signTbl);
         }

         return ms.ToArray();
      }

      public class SaldoInternoItem
      {
         public int AlmacenId { get; set; }
         public string SedeNombre { get; set; }
         public string AlmacenNombre { get; set; }
         public int ProductoId { get; set; }
         public string Codigo { get; set; }
         public string Descripcion { get; set; }
         public string ClaseNombre { get; set; }
         public string FamiliaNombre { get; set; }
         public string UnidadMedida { get; set; }
         public decimal CantidadAnterior { get; set; }
         public decimal CantidadIngreso { get; set; }
         public decimal CantidadSalida { get; set; }
         public decimal Saldo { get; set; }
         public decimal Disponible { get; set; }
         public string EstadoStock { get; set; }
      }

      public class ReporteInternoItem
      {
         public int MovimientoAlmacenId { get; set; }
         public string CodigoMovimiento { get; set; }
         public string Fecha { get; set; }
         public string SedeNombre { get; set; }
         public string AlmacenNombre { get; set; }
         public string AlmacenDestinoNombre { get; set; }
         public string TipoCodigo { get; set; }
         public string TransaccionNombre { get; set; }
         public string ProductoCodigo { get; set; }
         public string ProductoDescripcion { get; set; }
         public string ClaseNombre { get; set; }
         public string UnidadMedida { get; set; }
         public decimal Cantidad { get; set; }
         public decimal ValorUnitario { get; set; }
         public string PersonalNombre { get; set; }
         public string CentroCostoNombre { get; set; }
         public string ProveedorNombre { get; set; }
         public string Observacion { get; set; }
         public string UsuarioRegistro { get; set; }
         public string EstadoMovimiento { get; set; }
      }

      /// <summary>
      /// Consulta saldos consolidados de almacenes internos ('I') restringidos al usuario en sesión.
      /// </summary>
      public static List<SaldoInternoItem> ObtenerSaldosInternos(
         string connStr,
         int empresaId,
         int? empresaSedeId,
         int periodoEmpresaSedeId,
         int? almacenId,
         int? mesContableId,
         int? claseProductoId,
         string filtroTexto,
         bool soloConStock,
         bool soloStockCritico,
         int usuarioId,
         bool esAdmin)
      {
         var list = new List<SaldoInternoItem>();
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            SELECT a.almacen_id,
                   es.nombre AS sede_nombre,
                   a.nombre AS almacen_nombre,
                   p.producto_id,
                   p.producto AS codigo,
                   p.descripcion,
                   ISNULL(cp.nombre, '') AS clase_nombre,
                   ISNULL(fp.nombre, '') AS familia_nombre,
                   ISNULL(um.abrev, '') AS unidad_medida,
                   ISNULL(s.cant_ant, 0) AS cant_ant,
                   ISNULL(s.cant_ing, 0) AS cant_ing,
                   ISNULL(s.cant_sal, 0) AS cant_sal,
                   (ISNULL(s.cant_ant, 0) + ISNULL(s.cant_ing, 0) - ISNULL(s.cant_sal, 0)) AS saldo,
                   (ISNULL(s.cant_ant, 0) + ISNULL(s.cant_ing, 0) - ISNULL(s.cant_sal, 0) - ISNULL(s.cant_reserva, 0)) AS disponible
            FROM dbo.mov_alm_saldo s
            INNER JOIN dbo.almacen a ON s.almacen_id = a.almacen_id
            INNER JOIN dbo.empresa_sede es ON a.empresa_sede_id = es.empresa_sede_id
            INNER JOIN dbo.periodo_emp_sede pes ON s.periodo_emp_sede_id = pes.periodo_emp_sede_id
            INNER JOIN dbo.producto p ON s.producto_id = p.producto_id
            LEFT JOIN dbo.unidad_medida um ON p.unidad_medida_id = um.unidad_medida_id
            LEFT JOIN dbo.familia_producto fp ON p.familia_producto_id = fp.familia_producto_id
            LEFT JOIN dbo.clase_producto cp ON fp.clase_producto_id = cp.clase_producto_id
            WHERE a.estado = 'A'
              AND a.es_venta = 'I'
              AND (a.nombre LIKE '%MARKET%' OR a.abrev LIKE '%MK%')
              AND p.estado = 'A'
              AND (cp.clase_producto_id = 80 OR cp.nombre LIKE '%MARKET%' OR fp.clase_producto_id = 80 OR p.producto LIKE 'INTMKT%')
              AND es.empresa_id = @empresaId
              AND (@empresaSedeId IS NULL OR @empresaSedeId = 0 OR a.empresa_sede_id = @empresaSedeId)
              AND (@periodoEmpSedeId = 0 OR pes.periodo_id = (SELECT TOP 1 periodo_id FROM dbo.periodo_emp_sede WHERE periodo_emp_sede_id = @periodoEmpSedeId))
              AND (@almacenId IS NULL OR @almacenId = 0 OR a.almacen_id = @almacenId)
              AND (@mesContableId IS NULL OR @mesContableId = 0 OR s.mes_contable_id = @mesContableId)
              AND (@claseProductoId IS NULL OR @claseProductoId = 0 OR fp.clase_producto_id = @claseProductoId)
              AND (
                    @esAdmin = 1
                    OR EXISTS (
                        SELECT 1 FROM dbo.almacen_usuario au
                        WHERE au.almacen_id = a.almacen_id AND au.usuario_id = @usuarioId AND au.estado = 'A'
                    )
              )
              AND (
                    @filtroTexto = ''
                    OR p.producto LIKE '%' + @filtroTexto + '%'
                    OR p.descripcion LIKE '%' + @filtroTexto + '%'
              )
              AND (@soloConStock = 0 OR (ISNULL(s.cant_ant, 0) + ISNULL(s.cant_ing, 0) - ISNULL(s.cant_sal, 0)) > 0)
              AND (@soloCritico = 0 OR (ISNULL(s.cant_ant, 0) + ISNULL(s.cant_ing, 0) - ISNULL(s.cant_sal, 0)) <= 5)
            ORDER BY es.empresa_sede_id ASC, a.nombre ASC, p.descripcion ASC";

         cmd.Parameters.AddWithValue("@empresaId", empresaId);
         cmd.Parameters.AddWithValue("@empresaSedeId", empresaSedeId ?? 0);
         cmd.Parameters.AddWithValue("@periodoEmpSedeId", periodoEmpresaSedeId);
         cmd.Parameters.AddWithValue("@almacenId", almacenId ?? 0);
         cmd.Parameters.AddWithValue("@mesContableId", mesContableId ?? 0);
         cmd.Parameters.AddWithValue("@claseProductoId", claseProductoId ?? 0);
         cmd.Parameters.AddWithValue("@esAdmin", esAdmin ? 1 : 0);
         cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
         cmd.Parameters.AddWithValue("@filtroTexto", (filtroTexto ?? string.Empty).Trim());
         cmd.Parameters.AddWithValue("@soloConStock", soloConStock ? 1 : 0);
         cmd.Parameters.AddWithValue("@soloCritico", soloStockCritico ? 1 : 0);

         using var reader = cmd.ExecuteReader();
         while (reader.Read())
         {
            decimal saldo = Convert.ToDecimal(reader["saldo"]);
            list.Add(new SaldoInternoItem
            {
               AlmacenId = Convert.ToInt32(reader["almacen_id"]),
               SedeNombre = reader["sede_nombre"].ToString(),
               AlmacenNombre = reader["almacen_nombre"].ToString(),
               ProductoId = Convert.ToInt32(reader["producto_id"]),
               Codigo = reader["codigo"].ToString().Trim(),
               Descripcion = reader["descripcion"].ToString(),
               ClaseNombre = reader["clase_nombre"].ToString(),
               FamiliaNombre = reader["familia_nombre"].ToString(),
               UnidadMedida = reader["unidad_medida"].ToString().Trim(),
               CantidadAnterior = Convert.ToDecimal(reader["cant_ant"]),
               CantidadIngreso = Convert.ToDecimal(reader["cant_ing"]),
               CantidadSalida = Convert.ToDecimal(reader["cant_sal"]),
               Saldo = saldo,
               Disponible = Convert.ToDecimal(reader["disponible"]),
               EstadoStock = saldo <= 0 ? "SIN STOCK" : (saldo <= 5 ? "STOCK CRÍTICO" : "DISPONIBLE")
            });
         }
         return list;
      }

      /// <summary>
      /// Exporta la consulta de saldos internos a Excel (.xlsx).
      /// </summary>
      public static byte[] ExportarSaldosExcel(List<SaldoInternoItem> items, string empresaNombre, string mesNombre)
      {
         ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
         using var pkg = new ExcelPackage();
         var ws = pkg.Workbook.Worksheets.Add("Saldos Internos");

         ws.Cells["A1"].Value = $"{empresaNombre} - REPORTE DE SALDOS EN ALMACENES INTERNOS ({mesNombre})";
         ws.Cells["A1:L1"].Merge = true;
         ws.Cells["A1"].Style.Font.Bold = true;
         ws.Cells["A1"].Style.Font.Size = 13;

         string[] headers = { "Sede", "Almacén", "Clase", "Familia", "Código", "Artículo", "U.M.", "Saldo Ant.", "Ingresos", "Salidas", "Saldo Actual", "Estado" };
         for (int c = 0; c < headers.Length; c++)
         {
            var cell = ws.Cells[3, c + 1];
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Font.Color.SetColor(System.Drawing.Color.White);
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(30, 58, 138));
         }

         int r = 4;
         foreach (var it in items)
         {
            ws.Cells[r, 1].Value = it.SedeNombre;
            ws.Cells[r, 2].Value = it.AlmacenNombre;
            ws.Cells[r, 3].Value = it.ClaseNombre;
            ws.Cells[r, 4].Value = it.FamiliaNombre;
            ws.Cells[r, 5].Value = it.Codigo;
            ws.Cells[r, 6].Value = it.Descripcion;
            ws.Cells[r, 7].Value = it.UnidadMedida;
            ws.Cells[r, 8].Value = it.CantidadAnterior;
            ws.Cells[r, 9].Value = it.CantidadIngreso;
            ws.Cells[r, 10].Value = it.CantidadSalida;
            ws.Cells[r, 11].Value = it.Saldo;
            ws.Cells[r, 12].Value = it.EstadoStock;
            ws.Cells[r, 8, r, 11].Style.Numberformat.Format = "#,##0.00";
            r++;
         }

         ws.Cells[ws.Dimension.Address].AutoFitColumns();
         return pkg.GetAsByteArray();
      }

      /// <summary>
      /// Consulta detallada de entregas, ingresos y transferencias de almacenes internos ('I').
      /// </summary>
      public static List<ReporteInternoItem> ObtenerReporteMovimientos(
         string connStr,
         int empresaId,
         int? empresaSedeId,
         DateTime fechaDesde,
         DateTime fechaHasta,
         int? almacenId,
         string tipoFiltro,
         int? claseProductoId,
         int? centroCostoId,
         string personalTexto,
         string productoTexto,
         int usuarioId,
         bool esAdmin)
      {
         var list = new List<ReporteInternoItem>();
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            SELECT ma.mov_almacen_id,
                   ma.mov_almacen AS codigo_mov,
                   ma.fecha,
                   es.nombre AS sede_nombre,
                   a.nombre AS almacen_nombre,
                   ISNULL(ad.nombre, '') AS almacen_destino_nombre,
                   tma.tipo_mov_alma AS tipo_codigo,
                   ta.nombre AS trans_nombre,
                   ta.trans_alma AS trans_codigo,
                   p.producto AS prod_codigo,
                   p.descripcion AS prod_desc,
                   ISNULL(cp.nombre, '') AS clase_nombre,
                   ISNULL(um.abrev, '') AS um_abrev,
                   map.cantidad,
                   map.valor_unitario,
                   ISNULL(ppr.razon_social, '') AS per_nombre,
                   ISNULL(cc.nombre, '') AS cc_nombre,
                   ISNULL(prv.razon_social, '') AS prv_nombre,
                   ISNULL(ma.observacion, '') AS observacion,
                   ISNULL(u.usuario_logon, '') AS usuario_registro,
                   ISNULL(ema.nombre, '') AS estado_mov
            FROM dbo.mov_almacen ma
            INNER JOIN dbo.mov_alm_prod map ON ma.mov_almacen_id = map.mov_almacen_id AND map.estado = 'A'
            INNER JOIN dbo.producto p ON map.producto_id = p.producto_id
            LEFT JOIN dbo.unidad_medida um ON p.unidad_medida_id = um.unidad_medida_id
            LEFT JOIN dbo.familia_producto fp ON p.familia_producto_id = fp.familia_producto_id
            LEFT JOIN dbo.clase_producto cp ON fp.clase_producto_id = cp.clase_producto_id
            INNER JOIN dbo.almacen a ON ma.almacen_id = a.almacen_id
            LEFT JOIN dbo.almacen ad ON ma.almacen_destino_id = ad.almacen_id
            INNER JOIN dbo.empresa_sede es ON a.empresa_sede_id = es.empresa_sede_id
            INNER JOIN dbo.trans_alma ta ON ma.trans_alma_id = ta.trans_alma_id
            INNER JOIN dbo.tipo_mov_alma tma ON ma.tipo_mov_alma_id = tma.tipo_mov_alma_id
            LEFT JOIN dbo.personal per ON ma.personal_id = per.personal_id
            LEFT JOIN dbo.proveedor ppr ON per.proveedor_id = ppr.proveedor_id
            LEFT JOIN dbo.centro_costo cc ON ma.centro_costo_id = cc.centro_costo_id
            LEFT JOIN dbo.proveedor prv ON ma.proveedor_id = prv.proveedor_id
            LEFT JOIN dbo.usuario u ON ma.usuario_creacion_id = u.usuario_id
            LEFT JOIN dbo.estado_mov_alm ema ON ma.estado_mov_alm_id = ema.estado_mov_alm_id
            WHERE ma.estado = 'A'
              AND a.estado = 'A'
              AND a.es_venta = 'I'
              AND (a.nombre LIKE '%MARKET%' OR a.abrev LIKE '%MK%')
              AND (cp.clase_producto_id = 80 OR cp.nombre LIKE '%MARKET%' OR fp.clase_producto_id = 80 OR p.producto LIKE 'INTMKT%')
              AND es.empresa_id = @empresaId
              AND (@empresaSedeId IS NULL OR @empresaSedeId = 0 OR a.empresa_sede_id = @empresaSedeId)
              AND ma.fecha >= @fechaDesde AND ma.fecha < DATEADD(DAY, 1, @fechaHasta)
              AND (@almacenId IS NULL OR @almacenId = 0 OR ma.almacen_id = @almacenId)
              AND (@claseProductoId IS NULL OR @claseProductoId = 0 OR fp.clase_producto_id = @claseProductoId)
              AND (@centroCostoId IS NULL OR @centroCostoId = 0 OR ma.centro_costo_id = @centroCostoId)
              AND (
                    @tipoFiltro = ''
                    OR (@tipoFiltro = 'S' AND tma.tipo_mov_alma = 'S' AND ta.trans_alma <> 'S11')
                    OR (@tipoFiltro = 'I' AND tma.tipo_mov_alma = 'I')
                    OR (@tipoFiltro = 'T' AND ta.trans_alma = 'S11')
              )
              AND (
                    @esAdmin = 1
                    OR EXISTS (
                        SELECT 1 FROM dbo.almacen_usuario au
                        WHERE au.almacen_id = a.almacen_id AND au.usuario_id = @usuarioId AND au.estado = 'A'
                    )
              )
              AND (
                    @personalTexto = ''
                    OR ppr.razon_social LIKE '%' + @personalTexto + '%'
                    OR ppr.num_doc_iden LIKE '%' + @personalTexto + '%'
              )
              AND (
                    @productoTexto = ''
                    OR p.producto LIKE '%' + @productoTexto + '%'
                    OR p.descripcion LIKE '%' + @productoTexto + '%'
              )
            ORDER BY ma.fecha DESC, ma.mov_almacen_id DESC, map.mov_alm_prod_id ASC";

         cmd.Parameters.AddWithValue("@empresaId", empresaId);
         cmd.Parameters.AddWithValue("@empresaSedeId", empresaSedeId ?? 0);
         cmd.Parameters.AddWithValue("@fechaDesde", fechaDesde.Date);
         cmd.Parameters.AddWithValue("@fechaHasta", fechaHasta.Date);
         cmd.Parameters.AddWithValue("@almacenId", almacenId ?? 0);
         cmd.Parameters.AddWithValue("@tipoFiltro", (tipoFiltro ?? string.Empty).Trim());
         cmd.Parameters.AddWithValue("@claseProductoId", claseProductoId ?? 0);
         cmd.Parameters.AddWithValue("@centroCostoId", centroCostoId ?? 0);
         cmd.Parameters.AddWithValue("@esAdmin", esAdmin ? 1 : 0);
         cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
         cmd.Parameters.AddWithValue("@personalTexto", (personalTexto ?? string.Empty).Trim());
         cmd.Parameters.AddWithValue("@productoTexto", (productoTexto ?? string.Empty).Trim());

         using var reader = cmd.ExecuteReader();
         while (reader.Read())
         {
            string transCod = reader["trans_codigo"].ToString().Trim();
            string tipoCod = transCod == "S11" ? "T" : reader["tipo_codigo"].ToString().Trim();
            list.Add(new ReporteInternoItem
            {
               MovimientoAlmacenId = Convert.ToInt32(reader["mov_almacen_id"]),
               CodigoMovimiento = reader["codigo_mov"].ToString().Trim(),
               Fecha = Convert.ToDateTime(reader["fecha"]).ToString("dd/MM/yyyy"),
               SedeNombre = reader["sede_nombre"].ToString(),
               AlmacenNombre = reader["almacen_nombre"].ToString(),
               AlmacenDestinoNombre = reader["almacen_destino_nombre"].ToString(),
               TipoCodigo = tipoCod,
               TransaccionNombre = reader["trans_nombre"].ToString(),
               ProductoCodigo = reader["prod_codigo"].ToString().Trim(),
               ProductoDescripcion = reader["prod_desc"].ToString(),
               ClaseNombre = reader["clase_nombre"].ToString(),
               UnidadMedida = reader["um_abrev"].ToString().Trim(),
               Cantidad = Convert.ToDecimal(reader["cantidad"]),
               ValorUnitario = Convert.ToDecimal(reader["valor_unitario"]),
               PersonalNombre = reader["per_nombre"].ToString(),
               CentroCostoNombre = reader["cc_nombre"].ToString(),
               ProveedorNombre = reader["prv_nombre"].ToString(),
               Observacion = reader["observacion"].ToString(),
               UsuarioRegistro = reader["usuario_registro"].ToString(),
               EstadoMovimiento = reader["estado_mov"].ToString()
            });
         }
         return list;
      }

      /// <summary>
      /// Exporta el reporte de movimientos y entregas de almacenes internos a Excel (.xlsx).
      /// </summary>
      public static byte[] ExportarReporteMovimientosExcel(
         List<ReporteInternoItem> items, string empresaNombre, DateTime fechaDesde, DateTime fechaHasta)
      {
         ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
         using var pkg = new ExcelPackage();
         var ws = pkg.Workbook.Worksheets.Add("Entregas e Ingresos");

         ws.Cells["A1"].Value = $"{empresaNombre} - REPORTE DE ENTREGAS Y MOVIMIENTOS INTERNOS ({fechaDesde:dd/MM/yyyy} AL {fechaHasta:dd/MM/yyyy})";
         ws.Cells["A1:O1"].Merge = true;
         ws.Cells["A1"].Style.Font.Bold = true;
         ws.Cells["A1"].Style.Font.Size = 13;

         string[] headers = {
            "#Oper.", "Fecha", "Sede", "Almacén", "Tipo", "Operación", "Código",
            "Artículo", "Clase", "U.M.", "Cantidad", "Colaborador / Receptor",
            "Área / C. Costo", "Observación", "Estado"
         };
         for (int c = 0; c < headers.Length; c++)
         {
            var cell = ws.Cells[3, c + 1];
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Font.Color.SetColor(System.Drawing.Color.White);
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(30, 58, 138));
         }

         int r = 4;
         foreach (var it in items)
         {
            ws.Cells[r, 1].Value = it.CodigoMovimiento;
            ws.Cells[r, 2].Value = it.Fecha;
            ws.Cells[r, 3].Value = it.SedeNombre;
            ws.Cells[r, 4].Value = it.AlmacenNombre;
            ws.Cells[r, 5].Value = it.TipoCodigo == "I" ? "INGRESO" : (it.TipoCodigo == "T" ? "TRANSF." : "SALIDA");
            ws.Cells[r, 6].Value = it.TransaccionNombre;
            ws.Cells[r, 7].Value = it.ProductoCodigo;
            ws.Cells[r, 8].Value = it.ProductoDescripcion;
            ws.Cells[r, 9].Value = it.ClaseNombre;
            ws.Cells[r, 10].Value = it.UnidadMedida;
            ws.Cells[r, 11].Value = it.Cantidad;
            ws.Cells[r, 11].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[r, 12].Value = string.IsNullOrWhiteSpace(it.PersonalNombre) ? it.ProveedorNombre : it.PersonalNombre;
            ws.Cells[r, 13].Value = it.CentroCostoNombre;
            ws.Cells[r, 14].Value = it.Observacion;
            ws.Cells[r, 15].Value = it.EstadoMovimiento;
            r++;
         }

         ws.Cells[ws.Dimension.Address].AutoFitColumns();
         return pkg.GetAsByteArray();
      }

      /// <summary>
      /// Exporta el reporte consolidado de entregas/movimientos de almacenes internos a PDF (A4 horizontal).
      /// </summary>
      public static byte[] ExportarReporteMovimientosPdf(
         List<ReporteInternoItem> items, string empresaNombre, DateTime fechaDesde, DateTime fechaHasta)
      {
         using var ms = new MemoryStream();
         using (var writer = new PdfWriter(ms))
         using (var pdfDoc = new PdfDocument(writer))
         using (var doc = new Document(pdfDoc, PageSize.A4.Rotate()))
         {
            doc.SetMargins(18, 20, 18, 20);
            DeviceRgb primaryBlue = new DeviceRgb(30, 58, 138);
            DeviceRgb lightBg = new DeviceRgb(241, 245, 249);
            DeviceRgb borderGray = new DeviceRgb(203, 213, 225);

            doc.Add(new Paragraph($"{empresaNombre} - REPORTE DE ENTREGAS Y MOVIMIENTOS DE ALMACENES INTERNOS")
               .SetFontSize(12).SetBold().SetFontColor(primaryBlue).SetTextAlignment(TextAlignment.CENTER));
            doc.Add(new Paragraph($"Período: {fechaDesde:dd/MM/yyyy} al {fechaHasta:dd/MM/yyyy}   |   Registros: {items.Count}   |   Generado: {DateTime.Now:dd/MM/yyyy HH:mm}")
               .SetFontSize(8.5f).SetFontColor(ColorConstants.DARK_GRAY).SetTextAlignment(TextAlignment.CENTER).SetMarginBottom(8));

            Table tbl = new Table(UnitValue.CreatePercentArray(new float[] { 8, 8, 11, 6, 8, 20, 6, 7, 14, 12 })).UseAllAvailableWidth();
            string[] hdrs = { "#Oper.", "Fecha", "Almacén", "Tipo", "Código", "Artículo", "U.M.", "Cant.", "Receptor / Trabajador", "Área / C. Costo" };
            foreach (var h in hdrs)
            {
               tbl.AddHeaderCell(new Cell().SetBackgroundColor(primaryBlue).SetFontColor(ColorConstants.WHITE).SetPadding(4)
                  .SetBorder(new SolidBorder(primaryBlue, 0.5f)).SetTextAlignment(TextAlignment.CENTER)
                  .Add(new Paragraph(h).SetFontSize(7.5f).SetBold()));
            }

            foreach (var it in items)
            {
               Cell C(string t, TextAlignment a = TextAlignment.LEFT) =>
                  new Cell().SetPadding(3.5f).SetBorder(new SolidBorder(borderGray, 0.4f)).SetTextAlignment(a)
                     .Add(new Paragraph(t ?? "").SetFontSize(7.5f));

               string receptor = !string.IsNullOrWhiteSpace(it.PersonalNombre) ? it.PersonalNombre : it.ProveedorNombre;
               string tipoLbl = it.TipoCodigo == "I" ? "ING" : (it.TipoCodigo == "T" ? "TRA" : "SAL");

               tbl.AddCell(C(it.CodigoMovimiento, TextAlignment.CENTER));
               tbl.AddCell(C(it.Fecha, TextAlignment.CENTER));
               tbl.AddCell(C(it.AlmacenNombre));
               tbl.AddCell(C(tipoLbl, TextAlignment.CENTER));
               tbl.AddCell(C(it.ProductoCodigo));
               tbl.AddCell(C(it.ProductoDescripcion));
               tbl.AddCell(C(it.UnidadMedida, TextAlignment.CENTER));
               tbl.AddCell(C(it.Cantidad.ToString("N2"), TextAlignment.RIGHT));
               tbl.AddCell(C(receptor));
               tbl.AddCell(C(it.CentroCostoNombre));
            }

            if (items.Count == 0)
            {
               tbl.AddCell(new Cell(1, 10).SetBackgroundColor(lightBg).SetPadding(10).SetTextAlignment(TextAlignment.CENTER)
                  .Add(new Paragraph("No se encontraron movimientos para los filtros seleccionados.").SetFontSize(8.5f).SetItalic()));
            }
            doc.Add(tbl);
         }
         return ms.ToArray();
      }

      /// <summary>
      /// Retorna el nombre de la empresa por ID.
      /// </summary>
      public static string ObtenerNombreEmpresa(string connStr, int empresaId)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = "SELECT ISNULL(nombre, 'EMPRESA') FROM dbo.empresa WHERE empresa_id = @id";
         cmd.Parameters.AddWithValue("@id", empresaId);
         return (cmd.ExecuteScalar()?.ToString() ?? "EMPRESA").Trim();
      }

      /// <summary>
      /// Lista las categorías/clases activas bajo el grupo PRODUCTOS INTERNOS (grupo_producto_id = 11).
      /// Por defecto filtra exclusivamente la clase MARKETING (clase_producto_id = 80).
      /// </summary>
      public static List<(int ClaseProductoId, string Codigo, string Nombre)> ObtenerClasesInternas(string connStr, bool soloMarketing = true)
      {
         var list = new List<(int, string, string)>();
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            SELECT clase_producto_id, clase_producto, nombre
            FROM dbo.clase_producto
            WHERE grupo_producto_id = 11 
              AND estado = 'A'
              AND (@soloMarketing = 0 OR clase_producto_id = 80 OR nombre LIKE '%MARKET%')
            ORDER BY clase_producto_id ASC";
         cmd.Parameters.AddWithValue("@soloMarketing", soloMarketing ? 1 : 0);
         using var r = cmd.ExecuteReader();
         while (r.Read())
         {
            list.Add((
               Convert.ToInt32(r["clase_producto_id"]),
               r["clase_producto"].ToString().Trim(),
               r["nombre"].ToString().Trim()
            ));
         }
         return list;
      }
   }
}
