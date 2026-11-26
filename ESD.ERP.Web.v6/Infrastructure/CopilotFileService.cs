using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security;
using System.Text;
using Newtonsoft.Json;
using iText.Kernel.Colors;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Borders;
using iText.Layout.Element;
using iText.Layout.Properties;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace ESD.ERP.Web.Infrastructure
{
    public class CopilotArchivoItem
    {
        public string FileId { get; set; }
        public string NombreArchivo { get; set; }
        public string Extension { get; set; }
        public string TipoDoc { get; set; } // "EXCEL", "PDF", "WORD"
        public string TipoMime { get; set; }
        public int SolicitanteUsuarioId { get; set; }
        public byte[] Bytes { get; set; }
        public DateTime FechaCreacion { get; set; } = DateTime.Now;
    }

    internal class CopilotArchivoMetadata
    {
        public string FileId { get; set; }
        public string NombreArchivo { get; set; }
        public string Extension { get; set; }
        public string TipoDoc { get; set; }
        public string TipoMime { get; set; }
        public int SolicitanteUsuarioId { get; set; }
        public DateTime FechaCreacion { get; set; }
    }

    public static class CopilotFileService
    {
        private static readonly ConcurrentDictionary<string, CopilotArchivoItem> _archivos = new();
        private static readonly string _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ErpArcoBowieFiles");

        static CopilotFileService()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        public static CopilotArchivoItem ObtenerArchivo(string fileId)
        {
            if (string.IsNullOrWhiteSpace(fileId) || !Guid.TryParseExact(fileId.Trim(), "N", out _))
            {
                return null;
            }

            string cleanId = fileId.Trim().ToLowerInvariant();
            LimpiarArchivosExpirados();

            if (_archivos.TryGetValue(cleanId, out var item))
            {
                return item;
            }

            // Respaldo en disco para sobrevivir reciclados del AppPool de IIS dentro de la ventana de 2 horas
            try
            {
                string metaPath = System.IO.Path.Combine(_tempDir, $"{cleanId}.json");
                string binPath = System.IO.Path.Combine(_tempDir, $"{cleanId}.bin");
                if (File.Exists(metaPath) && File.Exists(binPath))
                {
                    var meta = JsonConvert.DeserializeObject<CopilotArchivoMetadata>(File.ReadAllText(metaPath, Encoding.UTF8));
                    if (meta != null && meta.FechaCreacion >= DateTime.Now.AddHours(-2))
                    {
                        var restored = new CopilotArchivoItem
                        {
                            FileId = meta.FileId,
                            NombreArchivo = meta.NombreArchivo,
                            Extension = meta.Extension,
                            TipoDoc = meta.TipoDoc,
                            TipoMime = meta.TipoMime,
                            SolicitanteUsuarioId = meta.SolicitanteUsuarioId,
                            FechaCreacion = meta.FechaCreacion,
                            Bytes = File.ReadAllBytes(binPath)
                        };
                        _archivos[cleanId] = restored;
                        return restored;
                    }
                }
            }
            catch { }

            return null;
        }

        private static void LimpiarArchivosExpirados()
        {
            try
            {
                var limite = DateTime.Now.AddHours(-2);
                foreach (var kvp in _archivos)
                {
                    if (kvp.Value.FechaCreacion < limite)
                    {
                        _archivos.TryRemove(kvp.Key, out _);
                    }
                }

                if (Directory.Exists(_tempDir))
                {
                    foreach (var file in Directory.GetFiles(_tempDir))
                    {
                        try
                        {
                            if (File.GetLastWriteTime(file) < limite)
                            {
                                File.Delete(file);
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        public static CopilotArchivoDescarga GenerarYGuardarArchivo(
            string tipoFormato,
            string nombreSugerido,
            string titulo,
            string subtitulo,
            List<string> columnas,
            List<List<string>> filas,
            string contenidoTexto,
            string usuarioNombre,
            int solicitanteUsuarioId = 0)
        {
            string tipo = (tipoFormato ?? "EXCEL").Trim().ToUpperInvariant();
            byte[] bytes;
            string extension;
            string mimeType;

            // Sanitizar nombre
            string safeNombre = SanitizarNombreArchivo(nombreSugerido, titulo);

            if (tipo == "PDF")
            {
                bytes = GenerarPdf(titulo, subtitulo, columnas, filas, contenidoTexto, usuarioNombre);
                extension = ".pdf";
                mimeType = "application/pdf";
            }
            else if (tipo == "WORD" || tipo == "DOCX" || tipo == "DOC")
            {
                bytes = GenerarWordDocx(titulo, subtitulo, columnas, filas, contenidoTexto, usuarioNombre);
                extension = ".docx";
                mimeType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                tipo = "WORD";
            }
            else
            {
                // Por defecto EXCEL
                bytes = GenerarExcel(titulo, subtitulo, columnas, filas, usuarioNombre);
                extension = ".xlsx";
                mimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                tipo = "EXCEL";
            }

            string nombreCompleto = safeNombre.EndsWith(extension, StringComparison.OrdinalIgnoreCase)
                ? safeNombre
                : safeNombre + extension;

            string fileId = Guid.NewGuid().ToString("N");
            DateTime ahora = DateTime.Now;

            var item = new CopilotArchivoItem
            {
                FileId = fileId,
                NombreArchivo = nombreCompleto,
                Extension = extension,
                TipoDoc = tipo,
                TipoMime = mimeType,
                SolicitanteUsuarioId = solicitanteUsuarioId,
                Bytes = bytes,
                FechaCreacion = ahora
            };

            _archivos[fileId] = item;

            // Respaldo en disco temporal para sobrevivir reciclados de AppPool
            try
            {
                Directory.CreateDirectory(_tempDir);
                File.WriteAllBytes(System.IO.Path.Combine(_tempDir, $"{fileId}.bin"), bytes);
                var meta = new CopilotArchivoMetadata
                {
                    FileId = fileId,
                    NombreArchivo = nombreCompleto,
                    Extension = extension,
                    TipoDoc = tipo,
                    TipoMime = mimeType,
                    SolicitanteUsuarioId = solicitanteUsuarioId,
                    FechaCreacion = ahora
                };
                File.WriteAllText(System.IO.Path.Combine(_tempDir, $"{fileId}.json"), JsonConvert.SerializeObject(meta), Encoding.UTF8);
            }
            catch { }

            return new CopilotArchivoDescarga
            {
                FileId = fileId,
                Nombre = nombreCompleto,
                Extension = extension,
                Tipo = tipo,
                TamanoBytes = bytes.Length,
                TamanoFormateado = FormatearTamano(bytes.Length),
                UrlDescarga = $"AiAssistant/DescargarArchivo?fileId={fileId}"
            };
        }

        #region Generador de Excel (.xlsx con EPPlus)

        public static byte[] GenerarExcel(string titulo, string subtitulo, List<string> columnas, List<List<string>> filas, string usuarioNombre)
        {
            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("Reporte");
            ws.View.ShowGridLines = true;

            int colCount = (columnas != null && columnas.Count > 0) ? columnas.Count : 4;
            if (colCount < 2) colCount = 2;

            var navyHeader = System.Drawing.ColorTranslator.FromHtml("#0F172A");
            var navySub = System.Drawing.ColorTranslator.FromHtml("#1E293B");
            var lightZebra = System.Drawing.ColorTranslator.FromHtml("#F8FAFC");
            var borderGray = System.Drawing.ColorTranslator.FromHtml("#E2E8F0");
            var headerBorder = System.Drawing.ColorTranslator.FromHtml("#334155");

            // Banner Título (Centrado continuo, sin celdas combinadas)
            ws.Cells[1, 1].Value = string.IsNullOrWhiteSpace(titulo) ? "REPORTE GENERADO - ERP ARCO" : titulo.ToUpperInvariant();
            ws.Cells[1, 1, 1, colCount].Style.Font.Size = 12;
            ws.Cells[1, 1, 1, colCount].Style.Font.Bold = true;
            ws.Cells[1, 1, 1, colCount].Style.Font.Color.SetColor(System.Drawing.Color.White);
            ws.Cells[1, 1, 1, colCount].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells[1, 1, 1, colCount].Style.Fill.BackgroundColor.SetColor(navyHeader);
            ws.Cells[1, 1, 1, colCount].Style.HorizontalAlignment = ExcelHorizontalAlignment.CenterContinuous;
            ws.Cells[1, 1, 1, colCount].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            ws.Row(1).Height = 24;

            // Subtítulo
            string subText = string.IsNullOrWhiteSpace(subtitulo)
                ? $"Generado por Bowie (IA) para: {usuarioNombre ?? "Usuario"}   |   Fecha: {DateTime.Now:dd/MM/yyyy HH:mm:ss}"
                : $"{subtitulo}   |   Generado el: {DateTime.Now:dd/MM/yyyy HH:mm:ss}";

            ws.Cells[2, 1].Value = subText;
            ws.Cells[2, 1, 2, colCount].Style.Font.Size = 9;
            ws.Cells[2, 1, 2, colCount].Style.Font.Color.SetColor(System.Drawing.ColorTranslator.FromHtml("#CBD5E1"));
            ws.Cells[2, 1, 2, colCount].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells[2, 1, 2, colCount].Style.Fill.BackgroundColor.SetColor(navySub);
            ws.Cells[2, 1, 2, colCount].Style.HorizontalAlignment = ExcelHorizontalAlignment.CenterContinuous;
            ws.Cells[2, 1, 2, colCount].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            ws.Row(2).Height = 18;

            int startRow = 4;

            // Encabezados de Columna
            if (columnas != null && columnas.Count > 0)
            {
                for (int i = 0; i < columnas.Count; i++)
                {
                    var cell = ws.Cells[startRow, i + 1];
                    cell.Value = columnas[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Font.Size = 9;
                    cell.Style.Font.Color.SetColor(System.Drawing.Color.White);
                    cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    cell.Style.Fill.BackgroundColor.SetColor(navyHeader);
                    cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, headerBorder);
                }
                ws.Row(startRow).Height = 22;
            }

            int r = startRow;
            if (filas != null && filas.Count > 0)
            {
                int idx = 1;
                foreach (var fila in filas)
                {
                    r++;
                    bool zebra = (idx % 2 == 0);
                    var rowBg = zebra ? lightZebra : System.Drawing.Color.White;

                    for (int c = 0; c < colCount; c++)
                    {
                        var cell = ws.Cells[r, c + 1];
                        string val = (c < fila.Count && fila[c] != null) ? fila[c] : "";
                        string colHeader = (columnas != null && c < columnas.Count && columnas[c] != null) ? columnas[c].ToLowerInvariant() : "";
                        string valTrim = val.Trim();
                        bool colEsNumerica = colHeader.Contains("monto") || colHeader.Contains("total") || colHeader.Contains("saldo")
                            || colHeader.Contains("precio") || colHeader.Contains("costo") || colHeader.Contains("margen")
                            || colHeader.Contains("igv") || colHeader.Contains("bruto") || colHeader.Contains("neto")
                            || colHeader.Contains("venta") || colHeader.Contains("stock") || colHeader.Contains("cantidad")
                            || colHeader.Contains("ticket") || colHeader.Contains("hora") || colHeader.Contains("dia")
                            || colHeader.Contains("%") || colHeader.Contains("pct") || colHeader.Contains("pen") || colHeader.Contains("usd");

                        bool pareceCodigo = string.IsNullOrEmpty(valTrim)
                            || ((valTrim.StartsWith("0") && valTrim.Length > 1 && !valTrim.StartsWith("0.")) && !colEsNumerica)
                            || (valTrim.Length >= 8 && !valTrim.Contains(".") && !colEsNumerica && (colHeader.Contains("ruc") || colHeader.Contains("dni") || colHeader.Contains("doc") || colHeader.Contains("cod") || colHeader.Contains("serie") || colHeader.Contains("num")));

                        if (!pareceCodigo && (colEsNumerica || valTrim.Contains("."))
                            && decimal.TryParse(valTrim.Replace(",", ""), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out decimal numVal))
                        {
                            cell.Value = numVal;
                            cell.Style.Numberformat.Format = colHeader.Contains("%") || colHeader.Contains("pct") ? "0.00" : "#,##0.00";
                            cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                        }
                        else
                        {
                            cell.Value = val;
                            if (c == 0 && (val == idx.ToString() || val.Length <= 4))
                            {
                                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                            }
                        }

                        cell.Style.Font.Size = 9;
                        cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        cell.Style.Fill.BackgroundColor.SetColor(rowBg);
                        cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, borderGray);
                    }
                    idx++;
                }
            }

            if (r >= startRow)
            {
                ws.Cells[startRow, 1, r, colCount].AutoFilter = true;
                ws.Cells[startRow, 1, r, colCount].AutoFitColumns();
            }

            if (colCount >= 1 && ws.Column(1).Width < 7) ws.Column(1).Width = 7;

            return package.GetAsByteArray();
        }

        #endregion

        #region Generador de PDF (.pdf con iText 7)

        public static byte[] GenerarPdf(string titulo, string subtitulo, List<string> columnas, List<List<string>> filas, string contenidoTexto, string usuarioNombre)
        {
            using var ms = new MemoryStream();
            using (var writer = new PdfWriter(ms))
            using (var pdfDoc = new PdfDocument(writer))
            using (var doc = new Document(pdfDoc, PageSize.A4))
            {
                doc.SetMargins(28, 30, 28, 30);

                var darkNavy = new DeviceRgb(15, 23, 42);
                var primaryBlue = new DeviceRgb(30, 58, 138);
                var lightBg = new DeviceRgb(241, 245, 249);
                var borderGray = new DeviceRgb(203, 213, 225);

                // Cabecera Corporativa
                Table headerTbl = new Table(UnitValue.CreatePercentArray(new float[] { 65, 35 })).UseAllAvailableWidth();
                Cell leftHdr = new Cell()
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                    .Add(new Paragraph("GRUPO ARCO").SetFontSize(14).SetBold().SetFontColor(darkNavy))
                    .Add(new Paragraph("ERP SIGANET 6 - GESTIÓN EMPRESARIAL").SetFontSize(8).SetFontColor(ColorConstants.GRAY))
                    .Add(new Paragraph(string.IsNullOrWhiteSpace(titulo) ? "INFORME EJECUTIVO" : titulo).SetFontSize(11).SetBold().SetFontColor(primaryBlue));

                Cell rightHdr = new Cell()
                    .SetBorder(new SolidBorder(primaryBlue, 1f))
                    .SetBackgroundColor(lightBg)
                    .SetPadding(6)
                    .SetTextAlignment(TextAlignment.CENTER)
                    .Add(new Paragraph("DOCUMENTO GENERADO").SetFontSize(8).SetBold().SetFontColor(primaryBlue))
                    .Add(new Paragraph($"Fecha: {DateTime.Now:dd/MM/yyyy HH:mm}").SetFontSize(8.5f).SetFontColor(darkNavy))
                    .Add(new Paragraph($"Solicitante: {usuarioNombre ?? "Usuario ERP"}").SetFontSize(7.5f).SetFontColor(ColorConstants.DARK_GRAY));

                headerTbl.AddCell(leftHdr);
                headerTbl.AddCell(rightHdr);
                doc.Add(headerTbl);

                doc.Add(new Paragraph(" ").SetFontSize(6));

                // Subtítulo si existe
                if (!string.IsNullOrWhiteSpace(subtitulo))
                {
                    doc.Add(new Paragraph(subtitulo).SetFontSize(9.5f).SetItalic().SetFontColor(ColorConstants.DARK_GRAY));
                    doc.Add(new Paragraph(" ").SetFontSize(4));
                }

                // Contenido narrativo / texto si existe
                if (!string.IsNullOrWhiteSpace(contenidoTexto))
                {
                    var lineas = contenidoTexto.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
                    foreach (var linea in lineas)
                    {
                        if (string.IsNullOrWhiteSpace(linea))
                        {
                            doc.Add(new Paragraph(" ").SetFontSize(4));
                        }
                        else if (linea.TrimStart().StartsWith("#") || linea.TrimStart().StartsWith("MEMORANDO") || linea.TrimStart().StartsWith("ASUNTO:"))
                        {
                            doc.Add(new Paragraph(linea.TrimStart('#', ' ')).SetFontSize(10).SetBold().SetFontColor(darkNavy));
                        }
                        else
                        {
                            doc.Add(new Paragraph(linea).SetFontSize(9).SetFontColor(darkNavy).SetMultipliedLeading(1.2f));
                        }
                    }
                    doc.Add(new Paragraph(" ").SetFontSize(6));
                }

                // Tabla si hay columnas y filas
                if (columnas != null && columnas.Count > 0 && filas != null && filas.Count > 0)
                {
                    float[] widths = new float[columnas.Count];
                    for (int i = 0; i < columnas.Count; i++) widths[i] = 100f / columnas.Count;

                    Table dataTable = new Table(UnitValue.CreatePercentArray(widths)).UseAllAvailableWidth();

                    // Encabezados
                    foreach (var col in columnas)
                    {
                        dataTable.AddHeaderCell(new Cell()
                            .SetBackgroundColor(darkNavy)
                            .SetBorder(new SolidBorder(ColorConstants.BLACK, 0.5f))
                            .SetPadding(4)
                            .Add(new Paragraph(col).SetFontSize(8.5f).SetBold().SetFontColor(ColorConstants.WHITE).SetTextAlignment(TextAlignment.CENTER)));
                    }

                    // Filas
                    int rowIdx = 0;
                    foreach (var fila in filas)
                    {
                        var bg = (rowIdx % 2 == 0) ? ColorConstants.WHITE : lightBg;
                        for (int c = 0; c < columnas.Count; c++)
                        {
                            string val = (c < fila.Count) ? fila[c] : "";
                            dataTable.AddCell(new Cell()
                                .SetBackgroundColor(bg)
                                .SetBorder(new SolidBorder(borderGray, 0.5f))
                                .SetPadding(3.5f)
                                .Add(new Paragraph(val).SetFontSize(8).SetFontColor(darkNavy)));
                        }
                        rowIdx++;
                    }

                    doc.Add(dataTable);
                }

                // Pie de página
                doc.Add(new Paragraph(" ").SetFontSize(12));
                doc.Add(new Paragraph("Este documento fue generado automáticamente por Bowie, asistente inteligente de ERP-Arco. Para consultas o validaciones formales, contactar al área de administración o TI.")
                    .SetFontSize(7.5f)
                    .SetItalic()
                    .SetFontColor(ColorConstants.GRAY)
                    .SetTextAlignment(TextAlignment.CENTER));
            }

            return ms.ToArray();
        }

        #endregion

        #region Generador de Word (.docx OpenXML nativo)

        public static byte[] GenerarWordDocx(string titulo, string subtitulo, List<string> columnas, List<List<string>> filas, string contenidoTexto, string usuarioNombre)
        {
            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                // 1. [Content_Types].xml
                var ctEntry = zip.CreateEntry("[Content_Types].xml");
                using (var sw = new StreamWriter(ctEntry.Open(), Encoding.UTF8))
                {
                    sw.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                        "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                        "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                        "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                        "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
                        "</Types>");
                }

                // 2. _rels/.rels
                var relEntry = zip.CreateEntry("_rels/.rels");
                using (var sw = new StreamWriter(relEntry.Open(), Encoding.UTF8))
                {
                    sw.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                        "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                        "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/>" +
                        "</Relationships>");
                }

                // 3. word/document.xml
                var docEntry = zip.CreateEntry("word/document.xml");
                using (var sw = new StreamWriter(docEntry.Open(), Encoding.UTF8))
                {
                    var sb = new StringBuilder();
                    sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
                    sb.Append("<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\">");
                    sb.Append("<w:body>");

                    // Título
                    string escTitulo = SecurityElement.Escape(string.IsNullOrWhiteSpace(titulo) ? "DOCUMENTO OFICIAL - GRUPO ARCO" : titulo);
                    sb.Append("<w:p><w:pPr><w:jc w:val=\"center\"/><w:spacing w:after=\"120\"/></w:pPr>");
                    sb.Append("<w:r><w:rPr><w:b/><w:sz w:val=\"32\"/><w:color w:val=\"0F172A\"/><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\"/></w:rPr>");
                    sb.Append("<w:t>" + escTitulo + "</w:t></w:r></w:p>");

                    // Subtítulo
                    string sub = string.IsNullOrWhiteSpace(subtitulo)
                        ? $"ERP SIGANET 6  |  Fecha: {DateTime.Now:dd/MM/yyyy HH:mm}  |  Solicitado por: {usuarioNombre ?? "Usuario"}"
                        : $"{subtitulo}  |  {DateTime.Now:dd/MM/yyyy}";
                    string escSub = SecurityElement.Escape(sub);
                    sb.Append("<w:p><w:pPr><w:jc w:val=\"center\"/><w:spacing w:after=\"240\"/></w:pPr>");
                    sb.Append("<w:r><w:rPr><w:i/><w:sz w:val=\"18\"/><w:color w:val=\"64748B\"/><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\"/></w:rPr>");
                    sb.Append("<w:t>" + escSub + "</w:t></w:r></w:p>");

                    // Contenido de texto / párrafos
                    if (!string.IsNullOrWhiteSpace(contenidoTexto))
                    {
                        var lineas = contenidoTexto.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
                        foreach (var linea in lineas)
                        {
                            string escLinea = SecurityElement.Escape(linea);
                            if (string.IsNullOrWhiteSpace(linea))
                            {
                                sb.Append("<w:p><w:pPr><w:spacing w:after=\"80\"/></w:pPr></w:p>");
                            }
                            else if (linea.TrimStart().StartsWith("#") || linea.TrimStart().StartsWith("MEMORANDO") || linea.TrimStart().StartsWith("DE:") || linea.TrimStart().StartsWith("PARA:"))
                            {
                                sb.Append("<w:p><w:pPr><w:spacing w:before=\"120\" w:after=\"80\"/></w:pPr>");
                                sb.Append("<w:r><w:rPr><w:b/><w:sz w:val=\"22\"/><w:color w:val=\"0F172A\"/><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\"/></w:rPr>");
                                sb.Append("<w:t>" + escLinea.TrimStart('#', ' ') + "</w:t></w:r></w:p>");
                            }
                            else
                            {
                                sb.Append("<w:p><w:pPr><w:spacing w:after=\"120\"/><w:ind w:left=\"0\"/></w:pPr>");
                                sb.Append("<w:r><w:rPr><w:sz w:val=\"20\"/><w:color w:val=\"1E293B\"/><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\"/></w:rPr>");
                                sb.Append("<w:t>" + escLinea + "</w:t></w:r></w:p>");
                            }
                        }
                    }

                    // Tabla de datos si existe
                    if (columnas != null && columnas.Count > 0 && filas != null && filas.Count > 0)
                    {
                        sb.Append("<w:tbl>");
                        sb.Append("<w:tblPr><w:tblW w:w=\"5000\" w:type=\"pct\"/><w:tblBorders>");
                        sb.Append("<w:top w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"CBD5E1\"/>");
                        sb.Append("<w:left w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"CBD5E1\"/>");
                        sb.Append("<w:bottom w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"CBD5E1\"/>");
                        sb.Append("<w:right w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"CBD5E1\"/>");
                        sb.Append("<w:insideH w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"E2E8F0\"/>");
                        sb.Append("<w:insideV w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"E2E8F0\"/>");
                        sb.Append("</w:tblBorders></w:tblPr>");

                        // Fila de encabezados
                        sb.Append("<w:tr>");
                        foreach (var col in columnas)
                        {
                            string escCol = SecurityElement.Escape(col);
                            sb.Append("<w:tc>");
                            sb.Append("<w:tcPr><w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"0F172A\"/></w:tcPr>");
                            sb.Append("<w:p><w:pPr><w:jc w:val=\"center\"/><w:spacing w:before=\"60\" w:after=\"60\"/></w:pPr>");
                            sb.Append("<w:r><w:rPr><w:b/><w:sz w:val=\"18\"/><w:color w:val=\"FFFFFF\"/><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\"/></w:rPr>");
                            sb.Append("<w:t>" + escCol + "</w:t></w:r></w:p>");
                            sb.Append("</w:tc>");
                        }
                        sb.Append("</w:tr>");

                        // Filas de datos
                        int rowIdx = 0;
                        foreach (var fila in filas)
                        {
                            string rowBg = (rowIdx % 2 == 0) ? "FFFFFF" : "F8FAFC";
                            sb.Append("<w:tr>");
                            for (int c = 0; c < columnas.Count; c++)
                            {
                                string val = (c < fila.Count) ? fila[c] : "";
                                string escVal = SecurityElement.Escape(val);
                                sb.Append("<w:tc>");
                                sb.Append("<w:tcPr><w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"" + rowBg + "\"/></w:tcPr>");
                                sb.Append("<w:p><w:pPr><w:spacing w:before=\"40\" w:after=\"40\"/></w:pPr>");
                                sb.Append("<w:r><w:rPr><w:sz w:val=\"18\"/><w:color w:val=\"1E293B\"/><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\"/></w:rPr>");
                                sb.Append("<w:t>" + escVal + "</w:t></w:r></w:p>");
                                sb.Append("</w:tc>");
                            }
                            sb.Append("</w:tr>");
                            rowIdx++;
                        }
                        sb.Append("</w:tbl>");
                    }

                    // Pie institucional
                    sb.Append("<w:p><w:pPr><w:spacing w:before=\"300\" w:after=\"60\"/><w:jc w:val=\"center\"/></w:pPr>");
                    sb.Append("<w:r><w:rPr><w:i/><w:sz w:val=\"16\"/><w:color w:val=\"94A3B8\"/><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\"/></w:rPr>");
                    sb.Append("<w:t>Generado automáticamente por Bowie (IA) - Grupo Arco</w:t></w:r></w:p>");

                    sb.Append("</w:body></w:document>");
                    sw.Write(sb.ToString());
                }
            }

            return ms.ToArray();
        }

        #endregion

        #region Utilidades

        private static string SanitizarNombreArchivo(string nombre, string titulo)
        {
            string baseNombre = !string.IsNullOrWhiteSpace(nombre) ? nombre : (!string.IsNullOrWhiteSpace(titulo) ? titulo : "Reporte_ERP_Arco");
            baseNombre = baseNombre.Trim();

            // Reemplazar caracteres no permitidos
            char[] invalidChars = System.IO.Path.GetInvalidFileNameChars();
            foreach (var c in invalidChars)
            {
                baseNombre = baseNombre.Replace(c, '_');
            }
            baseNombre = baseNombre.Replace(" ", "_");

            if (baseNombre.Length > 60)
            {
                baseNombre = baseNombre.Substring(0, 60);
            }

            return baseNombre;
        }

        private static string FormatearTamano(long bytes)
        {
            if (bytes <= 0) return "0 KB";
            if (bytes < 1024) return $"{bytes} bytes";
            double kb = bytes / 1024.0;
            if (kb < 1024) return $"{kb:F1} KB";
            double mb = kb / 1024.0;
            return $"{mb:F1} MB";
        }

        #endregion
    }
}
