using ESD.ERP.Web.Areas.RH.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;

namespace ESD.ERP.Web.Infrastructure
{
   // Acceso a datos de Entrega de EPPs y Uniformes (Capital Humano).
   // Tabla dbo.entrega_uniforme_epp; estado_entrega_id: 1 = entregado, 3 = anulado.
   public static class EntregaEppHelper
   {
      public const int DIAS_ALERTA_RENOVACION = 30;
      private const int ESTADO_ENTREGADO = 1;
      private const int ESTADO_ANULADO = 3;

      public static List<EntregaEppItem> Listar(string connStr, int? sedeId, string filtro, EntregaEppFiltro f = null)
      {
         var list = new List<EntregaEppItem>();

         using var conn = new SqlConnection(connStr);
         conn.Open();

         using var cmd = conn.CreateCommand();
         string sql = @"
            SELECT
               u.entrega_uniforme_id,
               u.codigo,
               u.empresa_sede_id,
               ISNULL(s.nombre, 'SEDE CENTRAL') AS sede_nombre,
               u.personal_id,
               u.colaborador_nombre,
               ISNULL(u.colaborador_doc, '-') AS colaborador_doc,
               ISNULL(u.cargo, '-') AS cargo,
               u.tipo_articulo,
               u.descripcion_articulo,
               ISNULL(u.talla, 'Estándar') AS talla,
               u.cantidad,
               CONVERT(VARCHAR(10), u.fecha_entrega, 103) AS fecha_entrega,
               CONVERT(VARCHAR(10), u.fecha_renovacion, 103) AS fecha_renovacion,
               CONVERT(VARCHAR(10), u.fecha_entrega, 23) AS fecha_entrega_iso,
               CONVERT(VARCHAR(10), u.fecha_renovacion, 23) AS fecha_renovacion_iso,
               u.estado_entrega_id,
               ISNULL(DATEDIFF(day, CAST(GETDATE() AS DATE), u.fecha_renovacion), 999) AS dias_para_renovacion,
               u.observaciones
            FROM dbo.entrega_uniforme_epp u
            LEFT JOIN dbo.empresa_sede s ON s.empresa_sede_id = u.empresa_sede_id
            WHERE u.estado_entrega_id <> @anulado";
         cmd.Parameters.AddWithValue("@anulado", ESTADO_ANULADO);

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

         if (f != null)
         {
            // Rango de fechas sobre la entrega (E, por defecto) o sobre la próxima renovación (R).
            string campo = string.Equals(f.CampoFecha, "R", StringComparison.OrdinalIgnoreCase) ? "u.fecha_renovacion" : "u.fecha_entrega";
            if (TryParseFecha(f.Desde, out var desde))
            {
               sql += $" AND {campo} >= @desde";
               cmd.Parameters.AddWithValue("@desde", desde.Date);
            }
            if (TryParseFecha(f.Hasta, out var hasta))
            {
               sql += $" AND {campo} < @hasta";
               cmd.Parameters.AddWithValue("@hasta", hasta.Date.AddDays(1));
            }
            if (!string.IsNullOrWhiteSpace(f.Tipo))
            {
               sql += " AND u.tipo_articulo = @tipo";
               cmd.Parameters.AddWithValue("@tipo", f.Tipo.Trim());
            }
            switch ((f.Alerta ?? "").Trim().ToUpperInvariant())
            {
               case "V": // vigente
                  sql += " AND u.fecha_renovacion IS NOT NULL AND DATEDIFF(day, CAST(GETDATE() AS DATE), u.fecha_renovacion) > @diasAlerta";
                  cmd.Parameters.AddWithValue("@diasAlerta", DIAS_ALERTA_RENOVACION);
                  break;
               case "P": // por renovar
                  sql += " AND DATEDIFF(day, CAST(GETDATE() AS DATE), u.fecha_renovacion) BETWEEN 0 AND @diasAlerta";
                  cmd.Parameters.AddWithValue("@diasAlerta", DIAS_ALERTA_RENOVACION);
                  break;
               case "X": // vencido
                  sql += " AND DATEDIFF(day, CAST(GETDATE() AS DATE), u.fecha_renovacion) < 0";
                  break;
            }
         }

         sql += " ORDER BY u.fecha_entrega DESC, u.entrega_uniforme_id DESC";
         cmd.CommandText = sql;

         using var r = cmd.ExecuteReader();
         while (r.Read())
         {
            int dias = Convert.ToInt32(r["dias_para_renovacion"]);
            list.Add(new EntregaEppItem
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
               DiasParaRenovacion = dias,
               RequiereRenovacion = dias <= DIAS_ALERTA_RENOVACION,
               Observaciones = r["observaciones"]?.ToString() ?? ""
            });
         }

         return list;
      }

      public static byte[] GenerarExcel(string connStr, int? sedeId, EntregaEppFiltro f)
      {
         OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
         string filtro = f?.Texto;
         var items = Listar(connStr, sedeId, filtro, f);

         using var package = new OfficeOpenXml.ExcelPackage();
         var ws = package.Workbook.Worksheets.Add("EPPs y Uniformes");

         string[] headers = { "Código", "Sede", "Colaborador", "DNI", "Cargo", "Tipo", "Artículo / Descripción", "Talla", "Cant.",
                              "Fecha Entrega", "Próx. Renovación", "Días p/ renovar", "Estado", "Observaciones" };
         int ncols = headers.Length;

         ws.Cells[1, 1, 1, ncols].Merge = true;
         ws.Cells[1, 1].Value = "ENTREGA DE EPPs Y UNIFORMES";
         ws.Cells[1, 1].Style.Font.Bold = true;
         ws.Cells[1, 1].Style.Font.Size = 13;
         ws.Cells[1, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

         ws.Cells[2, 1, 2, ncols].Merge = true;
         ws.Cells[2, 1].Value = $"Total registros: {items.Count}" +
            (string.IsNullOrWhiteSpace(filtro) ? "" : $" | Búsqueda: {filtro.Trim()}") +
            DescribirFiltros(f) +
            $" | Generado: {DateTime.Now:dd/MM/yyyy HH:mm}";
         ws.Cells[2, 1].Style.Font.Italic = true;
         ws.Cells[2, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

         const int filaCab = 4;
         for (int i = 0; i < ncols; i++)
            ws.Cells[filaCab, i + 1].Value = headers[i];
         using (var rng = ws.Cells[filaCab, 1, filaCab, ncols])
         {
            rng.Style.Font.Bold = true;
            rng.Style.Font.Color.SetColor(System.Drawing.Color.White);
            rng.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            rng.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(0, 51, 102));
            rng.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
         }

         int fila = filaCab + 1;
         foreach (var u in items)
         {
            ws.Cells[fila, 1].Value = u.Codigo;
            ws.Cells[fila, 2].Value = u.SedeNombre;
            ws.Cells[fila, 3].Value = u.ColaboradorNombre;
            ws.Cells[fila, 4].Value = u.ColaboradorDoc == "-" ? "" : u.ColaboradorDoc;
            ws.Cells[fila, 5].Value = u.Cargo == "-" ? "" : u.Cargo;
            ws.Cells[fila, 6].Value = u.TipoArticulo;
            ws.Cells[fila, 7].Value = u.DescripcionArticulo;
            ws.Cells[fila, 8].Value = u.Talla;
            ws.Cells[fila, 9].Value = u.Cantidad;
            if (DateTime.TryParse(u.FechaEntregaIso, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fe))
               ws.Cells[fila, 10].Value = fe;
            if (DateTime.TryParse(u.FechaRenovacionIso, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fr))
               ws.Cells[fila, 11].Value = fr;
            bool sinFecha = u.DiasParaRenovacion == 999;
            if (!sinFecha) ws.Cells[fila, 12].Value = u.DiasParaRenovacion;
            ws.Cells[fila, 13].Value = sinFecha ? "Sin fecha"
               : (u.DiasParaRenovacion < 0 ? "Vencido" : (u.RequiereRenovacion ? "Por renovar" : "Vigente"));
            ws.Cells[fila, 14].Value = u.Observaciones;
            fila++;
         }

         ws.Cells[filaCab + 1, 10, fila, 11].Style.Numberformat.Format = "dd/MM/yyyy";
         ws.Cells[filaCab + 1, 8, fila, 13].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
         if (items.Count > 0)
         {
            using var rngDatos = ws.Cells[filaCab, 1, fila - 1, ncols];
            rngDatos.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            rngDatos.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            rngDatos.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            rngDatos.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            ws.Cells[filaCab, 1, fila - 1, ncols].AutoFilter = true;
         }
         ws.View.FreezePanes(filaCab + 1, 1);
         ws.Cells[filaCab, 1, Math.Max(fila - 1, filaCab), ncols].AutoFitColumns();

         return package.GetAsByteArray();
      }

      private static string DescribirFiltros(EntregaEppFiltro f)
      {
         if (f == null) return "";
         string s = "";
         bool hayDesde = TryParseFecha(f.Desde, out var d), hayHasta = TryParseFecha(f.Hasta, out var h);
         if (hayDesde || hayHasta)
         {
            string campo = string.Equals(f.CampoFecha, "R", StringComparison.OrdinalIgnoreCase) ? "Renovación" : "Entrega";
            s += $" | {campo}: {(hayDesde ? d.ToString("dd/MM/yyyy") : "...")} al {(hayHasta ? h.ToString("dd/MM/yyyy") : "...")}";
         }
         if (!string.IsNullOrWhiteSpace(f.Tipo)) s += $" | Tipo: {f.Tipo.Trim()}";
         switch ((f.Alerta ?? "").Trim().ToUpperInvariant())
         {
            case "V": s += " | Alerta: Vigente"; break;
            case "P": s += " | Alerta: Por renovar"; break;
            case "X": s += " | Alerta: Vencido"; break;
         }
         return s;
      }

      private static bool TryParseFecha(string raw, out DateTime result)
      {
         result = DateTime.Today;
         if (string.IsNullOrWhiteSpace(raw)) return false;
         string[] formats = { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy" };
         return DateTime.TryParseExact(raw.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out result)
            || DateTime.TryParse(raw.Trim(), new CultureInfo("es-PE"), DateTimeStyles.None, out result);
      }

      public static (bool Success, string Message, string Codigo) Guardar(string connStr, EntregaEppItem item, int usuarioId, int sedeDefecto)
      {
         DateTime fechaEntrega = TryParseFecha(item.FechaEntrega, out var fe) ? fe : DateTime.Today;
         DateTime fechaRenovacion = TryParseFecha(item.FechaRenovacion, out var fr) ? fr : fechaEntrega.AddMonths(6);
         if (fechaRenovacion < fechaEntrega)
            return (false, "La fecha de renovación no puede ser anterior a la fecha de entrega.", null);

         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var tx = conn.BeginTransaction();

         try
         {
            string codigo = item.Codigo;
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;

            if (item.EntregaUniformeId <= 0)
            {
               if (string.IsNullOrWhiteSpace(codigo))
               {
                  int anio = fechaEntrega.Year;
                  using var cmdCode = conn.CreateCommand();
                  cmdCode.Transaction = tx;
                  // UPDLOCK + HOLDLOCK dentro de la transacción: dos registros simultáneos no repiten el correlativo.
                  cmdCode.CommandText = @"
                     SELECT ISNULL(MAX(CAST(RIGHT(codigo, 4) AS INT)), 0) + 1
                     FROM dbo.entrega_uniforme_epp WITH (UPDLOCK, HOLDLOCK)
                     WHERE codigo LIKE 'UNI-' + CAST(@anio AS VARCHAR(4)) + '-%'";
                  cmdCode.Parameters.AddWithValue("@anio", anio);
                  int correl = Convert.ToInt32(cmdCode.ExecuteScalar());
                  codigo = $"UNI-{anio}-{correl:D4}";
               }

               cmd.CommandText = @"
                  INSERT INTO dbo.entrega_uniforme_epp (
                     codigo, empresa_sede_id, personal_id, colaborador_nombre, colaborador_doc, cargo,
                     tipo_articulo, descripcion_articulo, talla, cantidad, fecha_entrega, fecha_renovacion,
                     estado_entrega_id, observaciones, usuario_creacion_id, fecha_creacion
                  ) VALUES (
                     @codigo, @sedeId, @personalId, @colaboradorNombre, @colaboradorDoc, @cargo,
                     @tipoArticulo, @descArticulo, @talla, @cantidad, @fechaEntrega, @fechaRenovacion,
                     @entregado, @obs, @usr, GETDATE()
                  )";
               cmd.Parameters.AddWithValue("@codigo", codigo);
               cmd.Parameters.AddWithValue("@sedeId", item.EmpresaSedeId > 0 ? item.EmpresaSedeId : (sedeDefecto > 0 ? sedeDefecto : 1));
               cmd.Parameters.AddWithValue("@entregado", ESTADO_ENTREGADO);
            }
            else
            {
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
                  WHERE entrega_uniforme_id = @id AND estado_entrega_id <> @anulado";
               cmd.Parameters.AddWithValue("@id", item.EntregaUniformeId);
               cmd.Parameters.AddWithValue("@anulado", ESTADO_ANULADO);
            }

            cmd.Parameters.AddWithValue("@personalId", (object)item.PersonalId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@colaboradorNombre", Recortar(item.ColaboradorNombre, 250) ?? "");
            cmd.Parameters.AddWithValue("@colaboradorDoc", (object)Recortar(item.ColaboradorDoc, 20) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@cargo", (object)Recortar(item.Cargo, 150) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@tipoArticulo", Recortar(item.TipoArticulo, 50) ?? "Uniforme");
            cmd.Parameters.AddWithValue("@descArticulo", Recortar(item.DescripcionArticulo, 250) ?? "");
            cmd.Parameters.AddWithValue("@talla", Recortar(item.Talla, 20) ?? "M");
            cmd.Parameters.AddWithValue("@cantidad", item.Cantidad > 0 ? item.Cantidad : 1);
            cmd.Parameters.AddWithValue("@fechaEntrega", fechaEntrega);
            cmd.Parameters.AddWithValue("@fechaRenovacion", fechaRenovacion);
            cmd.Parameters.AddWithValue("@obs", (object)Recortar(item.Observaciones, 500) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@usr", usuarioId);

            int filas = cmd.ExecuteNonQuery();
            if (filas == 0)
            {
               tx.Rollback();
               return (false, "El registro no existe o ya fue anulado.", null);
            }
            tx.Commit();

            return item.EntregaUniformeId <= 0
               ? (true, $"Entrega de EPP/uniforme registrada correctamente ({codigo}).", codigo)
               : (true, "Registro de EPP/uniforme actualizado correctamente.", codigo);
         }
         catch (Exception ex)
         {
            try { tx.Rollback(); } catch { }
            return (false, "Error al guardar la entrega de EPP/uniforme: " + ex.Message, null);
         }
      }

      public static (bool Success, string Message) Anular(string connStr, int entregaUniformeId, int usuarioId)
      {
         if (entregaUniformeId <= 0) return (false, "ID de registro inválido.");
         try
         {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
               UPDATE dbo.entrega_uniforme_epp
               SET estado_entrega_id = @anulado,
                   usuario_modifica_id = @usr,
                   fecha_modifica = GETDATE()
               WHERE entrega_uniforme_id = @id AND estado_entrega_id <> @anulado";
            cmd.Parameters.AddWithValue("@id", entregaUniformeId);
            cmd.Parameters.AddWithValue("@usr", usuarioId);
            cmd.Parameters.AddWithValue("@anulado", ESTADO_ANULADO);
            int filas = cmd.ExecuteNonQuery();
            return filas > 0
               ? (true, "Registro de EPP/uniforme anulado correctamente.")
               : (false, "El registro no existe o ya estaba anulado.");
         }
         catch (Exception ex)
         {
            return (false, "Error al anular el registro de EPP/uniforme: " + ex.Message);
         }
      }

      // Personal activo (Capital Humano > Registro de Personal) para el buscador del formulario.
      public static List<object> BuscarColaboradores(string connStr, string term)
      {
         var list = new List<object>();
         string q = (term ?? "").Trim();

         using var conn = new SqlConnection(connStr);
         conn.Open();

         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            SELECT TOP 25
               per.personal_id,
               p.razon_social,
               ISNULL(p.num_doc_iden, '') AS num_doc,
               ISNULL(per.num_fotocheck, '') AS fotocheck,
               ISNULL(cp.nombre, '') AS cargo_nombre
            FROM dbo.personal per
            INNER JOIN dbo.proveedor p ON p.proveedor_id = per.proveedor_id
            LEFT JOIN dbo.cargo_perso cp ON cp.cargo_perso_id = per.cargo_perso_id
            WHERE per.estado = 'A' AND (
               @term = '%%' OR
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

      private static string Recortar(string valor, int max)
      {
         if (valor == null) return null;
         string v = valor.Trim();
         return v.Length > max ? v.Substring(0, max) : v;
      }
   }
}
