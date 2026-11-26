using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace ESD.ERP.Web.Infrastructure
{
   /// <summary>
   /// Generador profesional de reportes en Excel para el Módulo de Marcaciones (Capital Humano).
   /// Produce un libro corporativo con:
   ///  1. Detalle Diario de Asistencias y Horas (con alertas visuales, cálculo sexagesimal y filtros).
   ///  2. Resumen Consolidado de Planilla por Empleado (acumulado de horas regulares, extras, tardanzas y auditoría).
   ///  3. Alertas e Incidencias Pendientes (marcas incompletas, faltas y registros sin verificar).
   /// </summary>
   public static class MarcacionExcelExporter
   {
      static MarcacionExcelExporter()
      {
         ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
      }

      public static int ParseHoraAMinutos(string val)
      {
         if (string.IsNullOrWhiteSpace(val)) return 0;
         val = val.Trim().Replace(":", ".");
         var parts = val.Split('.');
         if (!int.TryParse(parts[0], out int h)) return 0;
         int m = 0;
         if (parts.Length > 1)
         {
            string mStr = parts[1].Length == 1 ? parts[1] + "0" : parts[1].Substring(0, Math.Min(2, parts[1].Length));
            int.TryParse(mStr, out m);
         }
         return (h * 60) + m;
      }

      public static string FormatMinutosAHora(int totalMin)
      {
         if (totalMin <= 0) return "00:00";
         int h = totalMin / 60;
         int m = totalMin % 60;
         return $"{h:D2}:{m:D2}";
      }

      /// <summary>
      /// Asigna un valor de tiempo a una celda de Excel usando el formato numérico sexagesimal nativo [hh]:mm.
      /// En Excel, 1 día = 1.0, por lo que M minutos = M / 1440.0.
      /// Esto permite que fórmulas como =D50+E50 o =SUMA() sumen en base 60 exactamente.
      /// </summary>
      public static void SetHoraCell(ExcelRange cell, int minutos, Color? textColor = null, bool bold = false)
      {
         if (minutos <= 0)
         {
            cell.Value = 0.0;
         }
         else
         {
            cell.Value = (double)minutos / 1440.0;
         }
         cell.Style.Numberformat.Format = "[hh]:mm";
         cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
         if (bold) cell.Style.Font.Bold = true;
         if (textColor.HasValue && minutos > 0)
         {
            cell.Style.Font.Color.SetColor(textColor.Value);
         }
      }

      /// <summary>Celda con una cantidad entera (Marc. HE: 0, 1 o 2), centrada y resaltada si es mayor a 0.</summary>
      public static void SetCantidadCell(ExcelRange cell, int cantidad, Color textColor)
      {
         cell.Value = cantidad;
         cell.Style.Numberformat.Format = "0";
         cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
         if (cantidad > 0)
         {
            cell.Style.Font.Bold = true;
            cell.Style.Font.Color.SetColor(textColor);
         }
      }

      /// <summary>Celda de total (suma) para una columna de cantidad entera.</summary>
      public static void SetTotalCantidadCell(ExcelRange cell, string colLetra, int filaIni, int filaFin, Color totalBg, Color textColor)
      {
         if (filaFin >= filaIni)
            cell.Formula = $"SUM({colLetra}{filaIni}:{colLetra}{filaFin})";
         else
            cell.Value = 0;
         cell.Style.Numberformat.Format = "0";
         cell.Style.Font.Bold = true;
         cell.Style.Font.Size = 9;
         cell.Style.Font.Color.SetColor(textColor);
         cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
         cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
         cell.Style.Fill.BackgroundColor.SetColor(totalBg);
         cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, ColorTranslator.FromHtml("#94A3B8"));
      }

      public class MarcacionFilaExcel
      {
         public string TipoDoc { get; set; } = "";
         public string NumDocIden { get; set; } = "";
         public string RazonSocial { get; set; } = "";
         public string Sede { get; set; } = "";
         public string Cargo { get; set; } = "";
         public DateTime Fecha { get; set; }
         public string DiaSemana { get; set; } = "";
         public string Marcacion { get; set; } = "";
         public int CantMarcas { get; set; }
         public bool EsIncompleta { get; set; }
         public bool EsFalta { get; set; }
         public bool EsRemunera { get; set; }
         public bool Verificado { get; set; }
         public int MinHn { get; set; }
         public int MinHen { get; set; }
         public int MinHe15 { get; set; }
         public int MinHe20 { get; set; }
         public int MinHtard { get; set; }
         public int MinHrefri { get; set; }
         /// <summary>Marc. HE: cantidad de marcaciones de horas extra del día (0, 1 o 2).</summary>
         public int CantMarcHe { get; set; }
         /// <summary>Día sin marcaciones y sin registro en perso_marca (fila calculada al exportar).</summary>
         public bool SinRegistro { get; set; }
      }

      /// <summary>
      /// Reparte el tiempo extra del día entre HEN y HE15 (regla vigente desde 26-11-2026):
      /// hasta 2 h (120 min) todo va a HEN; si pasa de 2 h, HEN queda en 0 y todo el tiempo va a HE15.
      /// </summary>
      public static (int MinHen, int MinHe15) RepartirHenHe15(int minExtra)
      {
         if (minExtra <= 0) return (0, 0);
         return minExtra > 120 ? (0, minExtra) : (minExtra, 0);
      }

      /// <summary>
      /// Clasifica un token horario individual ("HH:mm") y devuelve su color representativo y categoría:
      ///  - Naranja: Horas Extra Madrugada (05:00 a 07:30 / 07:35)
      ///  - Verde: Horario Normal / Break (07:36 a 17:30)
      ///  - Morado: Horas Extra Noche (17:31 a 22:00 / 23:00)
      /// </summary>
      public static (Color ColorTexto, string Categoria) ObtenerColorMarca(string token)
      {
         if (string.IsNullOrWhiteSpace(token)) return (Color.Black, "Normal");
         var parts = token.Trim().Split(':');
         if (parts.Length < 2 || !int.TryParse(parts[0], out int h) || !int.TryParse(parts[1], out int m))
            return (Color.Black, "Normal");

         int min = (h * 60) + m;

         // 1. Horas Extra Madrugada: 05:00 am (300 min) a 07:30 am (450 min) - tolerancia hasta 07:35 (455 min)
         if (min >= 300 && min <= 455)
         {
            return (ColorTranslator.FromHtml("#EA580C"), "Madrugada"); // Naranja
         }

         // 3. Horas Extra Noche: 17:31 pm (1051 min) a 22:00 pm (1320 min) - hasta 23:00 (1380 min)
         if (min >= 1051 && min <= 1380)
         {
            return (ColorTranslator.FromHtml("#7C3AED"), "Noche"); // Morado
         }

         // 2. Horario Normal (incluye break): 07:36 am a 17:30 pm
         return (ColorTranslator.FromHtml("#16A34A"), "Normal"); // Verde
      }

      /// <summary>
      /// Desglosa los minutos de horas extra entre Madrugada (05:00 a 07:30 am) y Noche (17:31 a 22:00 pm).
      /// Reglas de negocio:
      ///  - Madrugada: Se computa entre las 05:00 am (300 min) y tope máximo hasta las 07:30 am (450 min).
      ///  - Noche: Se computa después de las 17:30 pm (1050 min lun-vie) o 13:30 pm (810 min sáb) hasta las 22:00 pm (1320 min).
      ///    Tolerancia: Salidas ordinarias de hasta 30 min tras la jornada (<= 18:00 lun-vie o <= 14:00 sáb)
      ///    no generan horas extras; superado ese umbral, se liquida el tiempo completo adicional.
      /// </summary>
      public static (int MinMadrugada, int MinNoche) CalcularHe15MadrugadaYNoche(MarcacionFilaExcel fila)
      {
         if (fila == null || string.IsNullOrWhiteSpace(fila.Marcacion))
            return (0, 0);

         var tokens = fila.Marcacion.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
         var marcasEnMinutos = new List<int>();
         foreach (var t in tokens)
         {
            var parts = t.Trim().Split(':');
            if (parts.Length == 2 && int.TryParse(parts[0], out int h) && int.TryParse(parts[1], out int m))
            {
               marcasEnMinutos.Add(h * 60 + m);
            }
         }
         if (marcasEnMinutos.Count == 0) return (0, fila.MinHe15);

         marcasEnMinutos.Sort();

         int minInicioMad = 300; // 05:00 am
         int minFinMad = 450;    // 07:30 am (tope máximo de horas extra en madrugada)
         int ultimoMin = marcasEnMinutos.Count > 0 ? marcasEnMinutos.Last() : 0;
         bool esSabadoDiaCompleto = (fila.Fecha.DayOfWeek == DayOfWeek.Saturday && ultimoMin >= 990); // Salida 16:30 en adelante
         int horaSalidaJornada = (fila.Fecha.DayOfWeek == DayOfWeek.Saturday && !esSabadoDiaCompleto) ? 810 : 1050; // 13:30 si es medio día, 17:30 lun-vie o sábado completo
         int minFinNoche = 1320; // 22:00 pm (10:00 pm)

         // 1. Marcas en ventana de madrugada (04:30 a 07:40)
         var marcasMad = marcasEnMinutos.Where(m => m >= 270 && m <= 460).ToList();
         int madMinutos = 0;
         if (marcasMad.Count >= 2)
         {
            int inMad = Math.Max(minInicioMad, marcasMad.First());
            int outMad = Math.Min(minFinMad, marcasMad.Last());
            if (outMad > inMad) madMinutos = outMad - inMad;
         }
         else if (marcasMad.Count == 1)
         {
            int m = marcasMad[0];
            if (m >= minInicioMad && m < minFinMad)
            {
               madMinutos = minFinMad - m;
            }
         }

         // 2. Marcas en ventana de noche (después de 17:30 / 13:30 hasta 22:00)
         // Opción A: Liquidación estricta desde 17:31 (sin tolerancia de 30 min)
         var marcasNoc = marcasEnMinutos.Where(m => m > horaSalidaJornada).ToList();
         int nocheMinutos = 0;
         if (marcasNoc.Count >= 2)
         {
            int inNoc = Math.Max(horaSalidaJornada, marcasNoc.First());
            int outNoc = Math.Min(minFinNoche, marcasNoc.Last());
            int diff = outNoc - inNoc;
            if (diff > 0)
            {
               nocheMinutos = diff;
            }
         }
         else if (marcasNoc.Count == 1)
         {
            int outNoc = Math.Min(minFinNoche, marcasNoc[0]);
            int diff = outNoc - horaSalidaJornada;
            if (diff > 0)
            {
               nocheMinutos = diff;
            }
         }

         // Si se identificaron minutos específicos en los tramos
         if (madMinutos > 0 || nocheMinutos > 0)
         {
            return (madMinutos, nocheMinutos);
         }

         // Fallback si la fila traía MinHe15 en BD pero con marcas continuas
         if (fila.MinHe15 > 0)
         {
            int minIngreso = marcasEnMinutos.First();
            int minSalida = marcasEnMinutos.Last();
            int madEst = (minIngreso < 480) ? Math.Max(0, minFinMad - Math.Max(minInicioMad, minIngreso)) : 0;
            int nocheEst = (minSalida > horaSalidaJornada + 30) ? Math.Max(0, Math.Min(minFinNoche, minSalida) - horaSalidaJornada) : 0;

            if (madEst > 0 && nocheEst > 0)
            {
               int madAsignado = Math.Min(madEst, fila.MinHe15);
               int nocheAsignado = fila.MinHe15 - madAsignado;
               return (madAsignado, nocheAsignado);
            }
            else if (madEst > 0)
            {
               return (fila.MinHe15, 0);
            }
            else if (nocheEst > 0)
            {
               return (0, fila.MinHe15);
            }
         }

         return (0, 0);
      }

      public static byte[] GenerarResumenHorasEmpleadoExcel(string connStr, int empresaId, DateTime fechaDesde, DateTime fechaHasta, int sedeId = SedeLaboralHelper.Todas)
      {
         var filas = CargarDatosMarcaciones(connStr, empresaId, fechaDesde, fechaHasta, sedeId);

         using var package = new ExcelPackage();

         // Colores corporativos ARCO
         Color navyHeader = ColorTranslator.FromHtml("#0F172A");
         Color navySubHeader = ColorTranslator.FromHtml("#1E293B");
         Color lightZebra = ColorTranslator.FromHtml("#F8FAFC");
         Color borderGray = ColorTranslator.FromHtml("#E2E8F0");
         Color headerBorder = ColorTranslator.FromHtml("#334155");
         Color tardanzaTxt = ColorTranslator.FromHtml("#DC2626");
         Color hextraTxt = ColorTranslator.FromHtml("#0891B2");
         Color heMadTxt = ColorTranslator.FromHtml("#EA580C");   // Naranja Horas Extra Madrugada
         Color heNocheTxt = ColorTranslator.FromHtml("#7C3AED"); // Morado Horas Extra Noche
         Color hnTxt = ColorTranslator.FromHtml("#16A34A");      // Verde Horario Normal
         Color heMarcTxt = ColorTranslator.FromHtml("#7C3AED");  // Marc. HE (cantidad de marcaciones de horas extra)
         Color totalBg = ColorTranslator.FromHtml("#E2E8F0");

         var ws = package.Workbook.Worksheets.Add("Resumen de Horas");
         ws.View.ShowGridLines = true;

         // Agrupar por colaborador
         var agrupados = filas
            .GroupBy(x => new { x.NumDocIden, x.RazonSocial, x.TipoDoc })
            .OrderBy(g => g.Key.RazonSocial)
            .ToList();

         // Banner Superior (Centrado continuo sin Merge para no bloquear ordenamiento en Excel)
         ws.Cells["A1"].Value = "RESUMEN DE HORAS TRABAJADAS POR COLABORADOR";
         ws.Cells["A1:M1"].Style.Font.Size = 13;
         ws.Cells["A1:M1"].Style.Font.Bold = true;
         ws.Cells["A1:M1"].Style.Font.Color.SetColor(Color.White);
         ws.Cells["A1:M1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
         ws.Cells["A1:M1"].Style.Fill.BackgroundColor.SetColor(navyHeader);
         ws.Cells["A1:M1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.CenterContinuous;
         ws.Cells["A1:M1"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
         ws.Row(1).Height = 24;

         ws.Cells["A2"].Value = $"Periodo: {fechaDesde:dd/MM/yyyy} al {fechaHasta:dd/MM/yyyy}   |   Generado el: {DateTime.Now:dd/MM/yyyy HH:mm:ss}   |   Total Colaboradores: {agrupados.Count}";
         ws.Cells["A2:M2"].Style.Font.Size = 9;
         ws.Cells["A2:M2"].Style.Font.Color.SetColor(ColorTranslator.FromHtml("#CBD5E1"));
         ws.Cells["A2:M2"].Style.Fill.PatternType = ExcelFillStyle.Solid;
         ws.Cells["A2:M2"].Style.Fill.BackgroundColor.SetColor(navySubHeader);
         ws.Cells["A2:M2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.CenterContinuous;
         ws.Cells["A2:M2"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
         ws.Row(2).Height = 18;

         // Encabezados de Columna
         string[] cabeceras = {
            "Tipo Doc.", "N° Documento", "Apellidos y Nombres",
            "H.EXT MAD", "H.EXT.NOCHE",
            "Total HN", "Total HEN", "Total HE15", "Total HE20",
            "Total Horas Trabajadas", "Total HTARD", "Total HREFRI", "Total Marc. HE"
         };

         int r = 4;
         for (int i = 0; i < cabeceras.Length; i++)
         {
            var cell = ws.Cells[r, i + 1];
            cell.Value = cabeceras[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.Size = 9;
            cell.Style.Font.Color.SetColor(Color.White);
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(navyHeader);
            cell.Style.HorizontalAlignment = (i >= 3) ? ExcelHorizontalAlignment.Right : (i == 0 || i == 1 ? ExcelHorizontalAlignment.Center : ExcelHorizontalAlignment.Left);
            cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, headerBorder);
         }
         ws.Row(r).Height = 22;

         int idx = 1;
         int totGralHeMad = 0, totGralHeNoche = 0;
         int totGralHn = 0, totGralHen = 0, totGralHe15 = 0, totGralHe20 = 0, totGralTrabajadas = 0, totGralHtard = 0, totGralHrefri = 0;

         foreach (var g in agrupados)
         {
            r++;
            bool zebra = (idx % 2 == 0);
            Color rowBg = zebra ? lightZebra : Color.White;

            int empHeMad = 0;
            int empHeNoche = 0;
            int empHn = 0;
            int empHen = 0;
            int empHe15 = 0;

            foreach (var dia in g)
            {
               int ultimoMinDia = 0;
               var tokDia = (dia.Marcacion ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
               if (tokDia.Length > 0 && tokDia.Last().Contains(':'))
               {
                  var p = tokDia.Last().Split(':');
                  if (p.Length == 2 && int.TryParse(p[0], out int h) && int.TryParse(p[1], out int m))
                     ultimoMinDia = h * 60 + m;
               }
               int hnDia = dia.MinHn;
               if (dia.Fecha.DayOfWeek == DayOfWeek.Saturday && ultimoMinDia >= 990 && hnDia == 330)
                  hnDia = 510;
               empHn += hnDia;

               var (mad, noc) = CalcularHe15MadrugadaYNoche(dia);
               empHeMad += mad;
               empHeNoche += noc;

               int extraDia = mad + noc;
               if (extraDia > 0)
               {
                  var (henDia, he15Dia) = RepartirHenHe15(extraDia);
                  empHen += henDia;
                  empHe15 += he15Dia;
               }
               else
               {
                  empHen += dia.MinHen;
                  empHe15 += dia.MinHe15;
               }
            }

            int empHe20 = g.Sum(x => x.MinHe20);
            int empMarcHe = g.Sum(x => x.CantMarcHe);
            int empTrabajadas = empHn + empHen + empHe15 + empHe20;
            int empHtard = g.Sum(x => x.MinHtard);
            int empHrefri = g.Sum(x => x.MinHrefri);

            totGralHeMad += empHeMad;
            totGralHeNoche += empHeNoche;
            totGralHn += empHn;
            totGralHen += empHen;
            totGralHe15 += empHe15;
            totGralHe20 += empHe20;
            totGralTrabajadas += empTrabajadas;
            totGralHtard += empHtard;
            totGralHrefri += empHrefri;

            // Col 1: Tipo Doc.
            ws.Cells[r, 1].Value = g.Key.TipoDoc;
            ws.Cells[r, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            // Col 2: N° Documento
            ws.Cells[r, 2].Value = g.Key.NumDocIden;
            ws.Cells[r, 2].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            // Col 3: Apellidos y Nombres
            ws.Cells[r, 3].Value = g.Key.RazonSocial;

            // Col 4: H.EXT MAD (Naranja - Tiempo sexagesimal nativo [hh]:mm)
            SetHoraCell(ws.Cells[r, 4], empHeMad, empHeMad > 0 ? (Color?)heMadTxt : null, empHeMad > 0);

            // Col 5: H.EXT.NOCHE (Morado - Tiempo sexagesimal nativo [hh]:mm)
            SetHoraCell(ws.Cells[r, 5], empHeNoche, empHeNoche > 0 ? (Color?)heNocheTxt : null, empHeNoche > 0);

            // Col 6: Total HN (Verde)
            SetHoraCell(ws.Cells[r, 6], empHn, empHn > 0 ? (Color?)hnTxt : null, false);

            // Col 7: Total HEN
            SetHoraCell(ws.Cells[r, 7], empHen, empHen > 0 ? (Color?)hextraTxt : null, empHen > 0);

            // Col 8: Total HE15
            SetHoraCell(ws.Cells[r, 8], empHe15, empHe15 > 0 ? (Color?)hextraTxt : null, empHe15 > 0);

            // Col 9: Total HE20
            SetHoraCell(ws.Cells[r, 9], empHe20, empHe20 > 0 ? (Color?)hextraTxt : null, empHe20 > 0);

            // Col 10: Total Horas Trabajadas (Fórmula Excel interactiva: =F{r}+G{r}+H{r}+I{r})
            ws.Cells[r, 10].Formula = $"F{r}+G{r}+H{r}+I{r}";
            ws.Cells[r, 10].Style.Numberformat.Format = "[hh]:mm";
            ws.Cells[r, 10].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
            ws.Cells[r, 10].Style.Font.Bold = true;

            // Col 11: Total HTARD
            SetHoraCell(ws.Cells[r, 11], empHtard, empHtard > 0 ? (Color?)tardanzaTxt : null, empHtard > 0);

            // Col 12: Total HREFRI
            SetHoraCell(ws.Cells[r, 12], empHrefri, null, false);

            // Col 13: Total Marc. HE (cantidad de marcaciones de horas extra en el periodo)
            SetCantidadCell(ws.Cells[r, 13], empMarcHe, heMarcTxt);

            for (int c = 1; c <= 13; c++)
            {
               var cell = ws.Cells[r, c];
               cell.Style.Font.Size = 9;
               cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
               cell.Style.Fill.BackgroundColor.SetColor(rowBg);
               cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, borderGray);
            }

            idx++;
         }

         // Fila de TOTALES GENERALES (Centrado continuo en 1..3 sin Merge para no bloquear ordenamiento en Excel)
         r++;
         ws.Cells[r, 1].Value = $"TOTALES GENERALES ({agrupados.Count} colaboradores)";
         ws.Cells[r, 1, r, 3].Style.HorizontalAlignment = ExcelHorizontalAlignment.CenterContinuous;
         ws.Cells[r, 1].Style.Font.Bold = true;

         int filaIni = 5;
         int filaFin = r - 1;
         string[] colLetras = { "D", "E", "F", "G", "H", "I", "J", "K", "L" };
         for (int c = 4; c <= 12; c++)
         {
            string let = colLetras[c - 4];
            var cell = ws.Cells[r, c];
            if (filaFin >= filaIni)
            {
               cell.Formula = $"SUM({let}{filaIni}:{let}{filaFin})";
            }
            else
            {
               cell.Value = 0.0;
            }
            cell.Style.Numberformat.Format = "[hh]:mm";
            cell.Style.Font.Bold = true;
            cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(totalBg);
            cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, ColorTranslator.FromHtml("#94A3B8"));
            if (c == 4 && totGralHeMad > 0) cell.Style.Font.Color.SetColor(heMadTxt);
            else if (c == 5 && totGralHeNoche > 0) cell.Style.Font.Color.SetColor(heNocheTxt);
            else if (c == 6 && totGralHn > 0) cell.Style.Font.Color.SetColor(hnTxt);
            else if ((c == 7 || c == 8 || c == 9) && (totGralHen > 0 || totGralHe15 > 0 || totGralHe20 > 0)) cell.Style.Font.Color.SetColor(hextraTxt);
         }

         for (int c = 1; c <= 13; c++)
         {
            var cell = ws.Cells[r, c];
            cell.Style.Font.Bold = true;
            cell.Style.Font.Size = 9;
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(totalBg);
            cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, ColorTranslator.FromHtml("#94A3B8"));
            if (c >= 4) cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
         }
         SetTotalCantidadCell(ws.Cells[r, 13], "M", filaIni, filaFin, totalBg, heMarcTxt);
         ws.Row(r).Height = 20;

         // Auto-filtro y anchos
         if (r > 4)
         {
            ws.Cells[4, 1, r - 1, 13].AutoFilter = true;
            ws.Cells[4, 1, r - 1, 13].AutoFitColumns();
         }
         else
         {
            ws.Cells[4, 1, 4, 13].AutoFitColumns();
         }

         ws.Column(1).Width = 11; // Tipo Doc.
         ws.Column(2).Width = 14; // N° Documento
         ws.Column(3).Width = 36; // Apellidos y Nombres
         ws.Column(4).Width = 14; // H.EXT MAD
         ws.Column(5).Width = 14; // H.EXT.NOCHE
         for (int c = 6; c <= 12; c++)
         {
            if (ws.Column(c).Width < 14) ws.Column(c).Width = 14;
         }

         package.Workbook.Calculate();
         return package.GetAsByteArray();
      }

      public static byte[] GenerarReporteExcel(string connStr, int empresaId, DateTime fechaDesde, DateTime fechaHasta, int sedeId = SedeLaboralHelper.Todas)
      {
         var filas = CargarDatosMarcaciones(connStr, empresaId, fechaDesde, fechaHasta, sedeId);
         AgregarDiasSinMarcacion(filas, connStr, empresaId, fechaDesde, fechaHasta, sedeId);

         using var package = new ExcelPackage();

         // Colores corporativos ARCO
         Color navyHeader = ColorTranslator.FromHtml("#0F172A");
         Color navySubHeader = ColorTranslator.FromHtml("#1E293B");
         Color lightZebra = ColorTranslator.FromHtml("#F8FAFC");
         Color borderGray = ColorTranslator.FromHtml("#E2E8F0");
         Color headerBorder = ColorTranslator.FromHtml("#334155");
         Color warningBg = ColorTranslator.FromHtml("#FEF3C7");
         Color warningTxt = ColorTranslator.FromHtml("#B45309");
         Color tardanzaTxt = ColorTranslator.FromHtml("#DC2626");
         Color hextraTxt = ColorTranslator.FromHtml("#0891B2");
         Color hnTxt = ColorTranslator.FromHtml("#16A34A");
         Color heMarcTxt = ColorTranslator.FromHtml("#7C3AED");   // Marc. HE (cantidad de marcaciones de horas extra)
         Color totalBg = ColorTranslator.FromHtml("#E2E8F0");

         // =========================================================================================
         // HOJA 1: DETALLE DE ASISTENCIAS Y HORAS
         // =========================================================================================
         var ws1 = package.Workbook.Worksheets.Add("Detalle de Asistencias");
         ws1.View.ShowGridLines = true;

         // Banner Superior (Centrado continuo sin celdas combinadas para permitir ordenamiento y filtrado)
         ws1.Cells["A1"].Value = "REPORTE DETALLADO DE ASISTENCIAS Y MARCACIONES BIOMÉTRICAS";
         ws1.Cells["A1:T1"].Style.Font.Size = 13;
         ws1.Cells["A1:T1"].Style.Font.Bold = true;
         ws1.Cells["A1:T1"].Style.Font.Color.SetColor(Color.White);
         ws1.Cells["A1:T1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
         ws1.Cells["A1:T1"].Style.Fill.BackgroundColor.SetColor(navyHeader);
         ws1.Cells["A1:T1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.CenterContinuous;
         ws1.Cells["A1:T1"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
         ws1.Row(1).Height = 24;

         ws1.Cells["A2"].Value = $"Periodo: {fechaDesde:dd/MM/yyyy} al {fechaHasta:dd/MM/yyyy}   |   Generado el: {DateTime.Now:dd/MM/yyyy HH:mm:ss}   |   Total Registros: {filas.Count}";
         ws1.Cells["A2:T2"].Style.Font.Size = 9;
         ws1.Cells["A2:T2"].Style.Font.Color.SetColor(ColorTranslator.FromHtml("#CBD5E1"));
         ws1.Cells["A2:T2"].Style.Fill.PatternType = ExcelFillStyle.Solid;
         ws1.Cells["A2:T2"].Style.Fill.BackgroundColor.SetColor(navySubHeader);
         ws1.Cells["A2:T2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.CenterContinuous;
         ws1.Cells["A2:T2"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
         ws1.Row(2).Height = 18;

         // Encabezados de Columna
         string[] cabeceras1 = {
            "N°", "Tipo Doc.", "N° Documento", "Apellidos y Nombres", "Sede", "Cargo",
            "Fecha", "Día", "Marcaciones del Reloj", "Estado Marca", "Falta", "Remun.", "Verif.",
            "HN", "HEN", "HE15", "HE20", "HTARD", "HREFRI", "Marc. HE"
         };

         int r = 4;
         for (int i = 0; i < cabeceras1.Length; i++)
         {
            var cell = ws1.Cells[r, i + 1];
            cell.Value = cabeceras1[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.Size = 9;
            cell.Style.Font.Color.SetColor(Color.White);
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(navyHeader);
            cell.Style.HorizontalAlignment = (i >= 13) ? ExcelHorizontalAlignment.Right : (i >= 6 && i <= 12 || i == 0 ? ExcelHorizontalAlignment.Center : ExcelHorizontalAlignment.Left);
            cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, headerBorder);
         }
         ws1.Row(r).Height = 22;

         int sumMinHn = 0, sumMinHen = 0, sumMinHe15 = 0, sumMinHe20 = 0, sumMinHtard = 0, sumMinHrefri = 0;

         int idx = 1;
         foreach (var f in filas)
         {
            r++;
            bool zebra = (idx % 2 == 0);
            Color rowBg = zebra ? lightZebra : Color.White;

            ws1.Cells[r, 1].Value = idx;
            ws1.Cells[r, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws1.Cells[r, 2].Value = f.TipoDoc;
            ws1.Cells[r, 2].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws1.Cells[r, 3].Value = f.NumDocIden;
            ws1.Cells[r, 3].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws1.Cells[r, 4].Value = f.RazonSocial;

            ws1.Cells[r, 5].Value = f.Sede;
            ws1.Cells[r, 6].Value = f.Cargo;

            ws1.Cells[r, 7].Value = f.Fecha.ToString("dd/MM/yyyy");
            ws1.Cells[r, 7].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws1.Cells[r, 8].Value = f.DiaSemana;
            ws1.Cells[r, 8].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            // Col 9: Marcación (Pintada con RichText según tramo: Naranja Madrugada, Verde Normal, Morado Noche)
            var cellMarca = ws1.Cells[r, 9];
            var tokensMarca = (f.Marcacion ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokensMarca.Length > 0)
            {
               cellMarca.RichText.Clear();
               for (int t = 0; t < tokensMarca.Length; t++)
               {
                  string tk = tokensMarca[t].Trim();
                  var (colTk, _) = ObtenerColorMarca(tk);
                  var rt = cellMarca.RichText.Add(tk);
                  rt.Color = colTk;
                  rt.Bold = true;
                  if (t < tokensMarca.Length - 1)
                  {
                     var sep = cellMarca.RichText.Add("  ");
                     sep.Color = Color.FromArgb(148, 163, 184);
                     sep.Bold = false;
                  }
               }
            }
            else
            {
               cellMarca.Value = "-";
            }

            // Estado Marca
            string estMarca = f.EsFalta ? "FALTA" : (f.EsIncompleta ? $"INCOMPLETA ({f.CantMarcas}m)" : (f.CantMarcas > 0 ? "COMPLETA" : "SIN MARCAS"));
            ws1.Cells[r, 10].Value = estMarca;
            ws1.Cells[r, 10].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            if (f.EsIncompleta)
            {
               ws1.Cells[r, 10].Style.Fill.PatternType = ExcelFillStyle.Solid;
               ws1.Cells[r, 10].Style.Fill.BackgroundColor.SetColor(warningBg);
               ws1.Cells[r, 10].Style.Font.Color.SetColor(warningTxt);
               ws1.Cells[r, 10].Style.Font.Bold = true;
            }

            ws1.Cells[r, 11].Value = f.EsFalta ? "S" : "N";
            ws1.Cells[r, 11].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            if (f.EsFalta) ws1.Cells[r, 11].Style.Font.Color.SetColor(tardanzaTxt);

            ws1.Cells[r, 12].Value = f.SinRegistro ? "-" : (f.EsRemunera ? "S" : "N");
            ws1.Cells[r, 12].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws1.Cells[r, 13].Value = f.SinRegistro ? "-" : (f.Verificado ? "S" : "N");
            ws1.Cells[r, 13].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            if (f.Verificado) ws1.Cells[r, 13].Style.Font.Color.SetColor(ColorTranslator.FromHtml("#15803D"));

            // Horas (Formato de tiempo sexagesimal nativo [hh]:mm)
            // Sábado día completo (>= 16:30): Jornada normal 08:30 (510 min)
            int ultimoMinFila = 0;
            var tokensFila = (f.Marcacion ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokensFila.Length > 0 && tokensFila.Last().Contains(':'))
            {
               var p = tokensFila.Last().Split(':');
               if (p.Length == 2 && int.TryParse(p[0], out int h) && int.TryParse(p[1], out int m))
                  ultimoMinFila = h * 60 + m;
            }
            if (f.Fecha.DayOfWeek == DayOfWeek.Saturday && ultimoMinFila >= 990 && f.MinHn == 330)
            {
               f.MinHn = 510;
            }

            var (madDia, nocDia) = CalcularHe15MadrugadaYNoche(f);
            int totalExtraDia = madDia + nocDia;
            if (totalExtraDia > 0)
            {
               var (henDia, he15Dia) = RepartirHenHe15(totalExtraDia);
               f.MinHen = henDia;
               f.MinHe15 = he15Dia;
            }

            sumMinHn += f.MinHn;
            sumMinHen += f.MinHen;
            sumMinHe15 += f.MinHe15;
            sumMinHe20 += f.MinHe20;
            sumMinHtard += f.MinHtard;
            sumMinHrefri += f.MinHrefri;

            SetHoraCell(ws1.Cells[r, 14], f.MinHn, f.MinHn > 0 ? (Color?)hnTxt : null, false);
            SetHoraCell(ws1.Cells[r, 15], f.MinHen, f.MinHen > 0 ? (Color?)hextraTxt : null, f.MinHen > 0);
            SetHoraCell(ws1.Cells[r, 16], f.MinHe15, f.MinHe15 > 0 ? (Color?)hextraTxt : null, f.MinHe15 > 0);
            SetHoraCell(ws1.Cells[r, 17], f.MinHe20, f.MinHe20 > 0 ? (Color?)hextraTxt : null, f.MinHe20 > 0);
            SetHoraCell(ws1.Cells[r, 18], f.MinHtard, f.MinHtard > 0 ? (Color?)tardanzaTxt : null, f.MinHtard > 0);
            SetHoraCell(ws1.Cells[r, 19], f.MinHrefri, null, false);
            SetCantidadCell(ws1.Cells[r, 20], f.CantMarcHe, heMarcTxt);

            // Bordes y fondo
            for (int c = 1; c <= 20; c++)
            {
               var cell = ws1.Cells[r, c];
               cell.Style.Font.Size = 9;
               if (!f.EsIncompleta || c != 10)
               {
                  cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                  cell.Style.Fill.BackgroundColor.SetColor(rowBg);
               }
               cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, borderGray);
            }

            idx++;
         }

         // Fila de TOTALES GENERALES (Centrado continuo en 1..13 sin Merge para no bloquear ordenamiento en Excel)
         r++;
         ws1.Cells[r, 1].Value = $"TOTALES GENERALES ({filas.Count} registros)";
         ws1.Cells[r, 1, r, 13].Style.HorizontalAlignment = ExcelHorizontalAlignment.CenterContinuous;
         ws1.Cells[r, 1].Style.Font.Bold = true;

         int filaIni1 = 5;
         int filaFin1 = r - 1;
         string[] colLetras1 = { "N", "O", "P", "Q", "R", "S" };
         for (int c = 14; c <= 19; c++)
         {
            string let = colLetras1[c - 14];
            var cell = ws1.Cells[r, c];
            if (filaFin1 >= filaIni1)
            {
               cell.Formula = $"SUM({let}{filaIni1}:{let}{filaFin1})";
            }
            else
            {
               cell.Value = 0.0;
            }
            cell.Style.Numberformat.Format = "[hh]:mm";
            cell.Style.Font.Bold = true;
            cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(totalBg);
            cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, ColorTranslator.FromHtml("#94A3B8"));
            if (c == 14 && sumMinHn > 0) cell.Style.Font.Color.SetColor(hnTxt);
            else if ((c == 15 || c == 16 || c == 17) && (sumMinHen > 0 || sumMinHe15 > 0 || sumMinHe20 > 0)) cell.Style.Font.Color.SetColor(hextraTxt);
            else if (c == 18 && sumMinHtard > 0) cell.Style.Font.Color.SetColor(tardanzaTxt);
         }
         SetTotalCantidadCell(ws1.Cells[r, 20], "T", filaIni1, filaFin1, totalBg, heMarcTxt);
         ws1.Row(r).Height = 20;

         // Auto-filtro y anchos
         if (r > 4)
         {
            ws1.Cells[4, 1, r - 1, 20].AutoFilter = true;
            ws1.Cells[4, 1, r - 1, 20].AutoFitColumns();
         }
         else
         {
            ws1.Cells[4, 1, 4, 20].AutoFitColumns();
         }

         ws1.Column(1).Width = 7;  // N° (compacto)
         ws1.Column(2).Width = 11; // Tipo Doc.
         ws1.Column(3).Width = 14; // N° Documento
         ws1.Column(4).Width = 32; // RazonSocial
         ws1.Column(9).Width = 26; // Marcacion
         ws1.Column(10).Width = 16; // Estado Marca
         for (int c = 14; c <= 19; c++)
         {
            if (ws1.Column(c).Width < 11) ws1.Column(c).Width = 11;
         }

         // =========================================================================================
         // HOJA 2: RESUMEN CONSOLIDADO POR EMPLEADO (PARA NÓMINAS)
         // =========================================================================================
         var ws2 = package.Workbook.Worksheets.Add("Resumen por Empleado");
         ws2.View.ShowGridLines = true;

         // Banner Superior (Centrado continuo sin celdas combinadas)
         ws2.Cells["A1"].Value = "CONSOLIDADO DE ASISTENCIA Y HORAS POR TRABAJADOR (CIERRE DE PLANILLA)";
         ws2.Cells["A1:Q1"].Style.Font.Size = 13;
         ws2.Cells["A1:Q1"].Style.Font.Bold = true;
         ws2.Cells["A1:Q1"].Style.Font.Color.SetColor(Color.White);
         ws2.Cells["A1:Q1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
         ws2.Cells["A1:Q1"].Style.Fill.BackgroundColor.SetColor(navyHeader);
         ws2.Cells["A1:Q1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.CenterContinuous;
         ws2.Cells["A1:Q1"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
         ws2.Row(1).Height = 24;

         ws2.Cells["A2"].Value = $"Periodo: {fechaDesde:dd/MM/yyyy} al {fechaHasta:dd/MM/yyyy}   |   Generado el: {DateTime.Now:dd/MM/yyyy HH:mm:ss}";
         ws2.Cells["A2:Q2"].Style.Font.Size = 9;
         ws2.Cells["A2:Q2"].Style.Font.Color.SetColor(ColorTranslator.FromHtml("#CBD5E1"));
         ws2.Cells["A2:Q2"].Style.Fill.PatternType = ExcelFillStyle.Solid;
         ws2.Cells["A2:Q2"].Style.Fill.BackgroundColor.SetColor(navySubHeader);
         ws2.Cells["A2:Q2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.CenterContinuous;
         ws2.Cells["A2:Q2"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
         ws2.Row(2).Height = 18;

         string[] cabeceras2 = {
            "N°", "Tipo Doc.", "N° Documento", "Apellidos y Nombres", "Sede", "Cargo",
            "Días Asist.", "Faltas", "Incompletas", "Total HN", "Total HEN", "Total HE15",
            "Total HE20", "Total HTARD", "Total HREFRI", "Total Marc. HE", "Estado Auditoría"
         };

         r = 4;
         for (int i = 0; i < cabeceras2.Length; i++)
         {
            var cell = ws2.Cells[r, i + 1];
            cell.Value = cabeceras2[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.Size = 9;
            cell.Style.Font.Color.SetColor(Color.White);
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(navyHeader);
            cell.Style.HorizontalAlignment = (i >= 6 && i <= 14) ? ExcelHorizontalAlignment.Right : (i == 0 || i == 1 || i == 2 || i == 15 || i == 16 ? ExcelHorizontalAlignment.Center : ExcelHorizontalAlignment.Left);
            cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, headerBorder);
         }
         ws2.Row(r).Height = 22;

         var agrupados = filas
            .GroupBy(x => new { x.NumDocIden, x.RazonSocial, x.TipoDoc, x.Sede, x.Cargo })
            .OrderBy(g => g.Key.RazonSocial)
            .ToList();

         int idxEmp = 1;
         int totConsHn = 0, totConsHen = 0, totConsHe15 = 0, totConsHe20 = 0, totConsHtard = 0, totConsHrefri = 0;
         int totDiasAsist = 0, totDiasFalta = 0, totIncomp = 0;

         foreach (var g in agrupados)
         {
            r++;
            bool zebra = (idxEmp % 2 == 0);
            Color rowBg = zebra ? lightZebra : Color.White;

            int diasAsist = g.Count(x => !x.EsFalta && x.CantMarcas > 0);
            int diasFalta = g.Count(x => x.EsFalta);
            int incompletas = g.Count(x => x.EsIncompleta);
            int sinVerif = g.Count(x => !x.Verificado && !x.SinRegistro);

            int empHn = 0;
            int empHen = 0;
            int empHe15 = 0;
            foreach (var dia in g)
            {
               int ultimoMinDia = 0;
               var tokDia = (dia.Marcacion ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
               if (tokDia.Length > 0 && tokDia.Last().Contains(':'))
               {
                  var p = tokDia.Last().Split(':');
                  if (p.Length == 2 && int.TryParse(p[0], out int h) && int.TryParse(p[1], out int m))
                     ultimoMinDia = h * 60 + m;
               }
               int hnDia = dia.MinHn;
               if (dia.Fecha.DayOfWeek == DayOfWeek.Saturday && ultimoMinDia >= 990 && hnDia == 330)
                  hnDia = 510;
               empHn += hnDia;

               var (mad, noc) = CalcularHe15MadrugadaYNoche(dia);
               int extraDia = mad + noc;
               if (extraDia > 0)
               {
                  var (henDia, he15Dia) = RepartirHenHe15(extraDia);
                  empHen += henDia;
                  empHe15 += he15Dia;
               }
               else
               {
                  empHen += dia.MinHen;
                  empHe15 += dia.MinHe15;
               }
            }
            int empHe20 = g.Sum(x => x.MinHe20);
            int empHtard = g.Sum(x => x.MinHtard);
            int empHrefri = g.Sum(x => x.MinHrefri);

            totDiasAsist += diasAsist;
            totDiasFalta += diasFalta;
            totIncomp += incompletas;
            totConsHn += empHn;
            totConsHen += empHen;
            totConsHe15 += empHe15;
            totConsHe20 += empHe20;
            totConsHtard += empHtard;
            totConsHrefri += empHrefri;

            ws2.Cells[r, 1].Value = idxEmp;
            ws2.Cells[r, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws2.Cells[r, 2].Value = g.Key.TipoDoc;
            ws2.Cells[r, 2].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws2.Cells[r, 3].Value = g.Key.NumDocIden;
            ws2.Cells[r, 3].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws2.Cells[r, 4].Value = g.Key.RazonSocial;
            ws2.Cells[r, 5].Value = g.Key.Sede;
            ws2.Cells[r, 6].Value = g.Key.Cargo;

            ws2.Cells[r, 7].Value = diasAsist;
            ws2.Cells[r, 7].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

            ws2.Cells[r, 8].Value = diasFalta;
            ws2.Cells[r, 8].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
            if (diasFalta > 0) ws2.Cells[r, 8].Style.Font.Color.SetColor(tardanzaTxt);

            ws2.Cells[r, 9].Value = incompletas;
            ws2.Cells[r, 9].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
            if (incompletas > 0) { ws2.Cells[r, 9].Style.Font.Color.SetColor(warningTxt); ws2.Cells[r, 9].Style.Font.Bold = true; }

            // Horas sexagesimales [hh]:mm
            SetHoraCell(ws2.Cells[r, 10], empHn, empHn > 0 ? (Color?)hnTxt : null, false);
            SetHoraCell(ws2.Cells[r, 11], empHen, empHen > 0 ? (Color?)hextraTxt : null, empHen > 0);
            SetHoraCell(ws2.Cells[r, 12], empHe15, empHe15 > 0 ? (Color?)hextraTxt : null, empHe15 > 0);
            SetHoraCell(ws2.Cells[r, 13], empHe20, empHe20 > 0 ? (Color?)hextraTxt : null, empHe20 > 0);
            SetHoraCell(ws2.Cells[r, 14], empHtard, empHtard > 0 ? (Color?)tardanzaTxt : null, empHtard > 0);
            SetHoraCell(ws2.Cells[r, 15], empHrefri, null, false);
            SetCantidadCell(ws2.Cells[r, 16], g.Sum(x => x.CantMarcHe), heMarcTxt);

            string estadoAuditoria = g.All(x => x.SinRegistro) ? "Sin marcaciones" : (sinVerif == 0 ? "100% Verificado" : $"{sinVerif} Pendiente(s)");
            ws2.Cells[r, 17].Value = estadoAuditoria;
            ws2.Cells[r, 17].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws2.Cells[r, 17].Style.Font.Color.SetColor(sinVerif == 0 ? ColorTranslator.FromHtml("#15803D") : ColorTranslator.FromHtml("#D97706"));

            for (int c = 1; c <= 17; c++)
            {
               var cell = ws2.Cells[r, c];
               cell.Style.Font.Size = 9;
               cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
               cell.Style.Fill.BackgroundColor.SetColor(rowBg);
               cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, borderGray);
            }

            idxEmp++;
         }

         // Fila de TOTALES CONSOLIDADA (Centrado continuo en 1..6 sin Merge)
         r++;
         ws2.Cells[r, 1].Value = $"TOTALES CONSOLIDADOS ({agrupados.Count} colaboradores)";
         ws2.Cells[r, 1, r, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.CenterContinuous;
         ws2.Cells[r, 1].Style.Font.Bold = true;

         ws2.Cells[r, 7].Value = totDiasAsist;
         ws2.Cells[r, 8].Value = totDiasFalta;
         ws2.Cells[r, 9].Value = totIncomp;

         int filaIni2 = 5;
         int filaFin2 = r - 1;
         string[] colLetras2 = { "J", "K", "L", "M", "N", "O" };
         for (int c = 10; c <= 15; c++)
         {
            string let = colLetras2[c - 10];
            var cell = ws2.Cells[r, c];
            if (filaFin2 >= filaIni2)
            {
               cell.Formula = $"SUM({let}{filaIni2}:{let}{filaFin2})";
            }
            else
            {
               cell.Value = 0.0;
            }
            cell.Style.Numberformat.Format = "[hh]:mm";
            cell.Style.Font.Bold = true;
            cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(totalBg);
            cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, ColorTranslator.FromHtml("#94A3B8"));
            if (c == 10 && totConsHn > 0) cell.Style.Font.Color.SetColor(hnTxt);
            else if ((c == 11 || c == 12 || c == 13) && (totConsHen > 0 || totConsHe15 > 0 || totConsHe20 > 0)) cell.Style.Font.Color.SetColor(hextraTxt);
            else if (c == 14 && totConsHtard > 0) cell.Style.Font.Color.SetColor(tardanzaTxt);
         }
         SetTotalCantidadCell(ws2.Cells[r, 16], "P", filaIni2, filaFin2, totalBg, heMarcTxt);
         ws2.Cells[r, 17].Value = "-";

         for (int c = 1; c <= 17; c++)
         {
            var cell = ws2.Cells[r, c];
            cell.Style.Font.Bold = true;
            cell.Style.Font.Size = 9;
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(totalBg);
            cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, ColorTranslator.FromHtml("#94A3B8"));
            if (c >= 7 && c <= 15) cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
         }
         ws2.Row(r).Height = 20;

         if (r > 4)
         {
            ws2.Cells[4, 1, r - 1, 17].AutoFilter = true;
            ws2.Cells[4, 1, r - 1, 17].AutoFitColumns();
         }
         else
         {
            ws2.Cells[4, 1, 4, 17].AutoFitColumns();
         }

         ws2.Column(1).Width = 7;  // N° (compacto)
         ws2.Column(2).Width = 11; // Tipo Doc.
         ws2.Column(3).Width = 14; // N° Documento
         ws2.Column(4).Width = 32;
         for (int c = 10; c <= 15; c++)
         {
            if (ws2.Column(c).Width < 13) ws2.Column(c).Width = 13;
         }

         // =========================================================================================
         // HOJA 3: ALERTAS E INCIDENCIAS PENDIENTES
         // =========================================================================================
         var incidencias = filas.Where(x => x.EsIncompleta || x.EsFalta || x.MinHtard > 0 || !x.Verificado).ToList();
         if (incidencias.Count > 0)
         {
            var ws3 = package.Workbook.Worksheets.Add("Incidencias Pendientes");
            ws3.View.ShowGridLines = true;

            // Banner Superior (Centrado continuo sin celdas combinadas)
            ws3.Cells["A1"].Value = "ALERTAS E INCIDENCIAS PENDIENTES DE REVISIÓN";
            ws3.Cells["A1:I1"].Style.Font.Size = 13;
            ws3.Cells["A1:I1"].Style.Font.Bold = true;
            ws3.Cells["A1:I1"].Style.Font.Color.SetColor(Color.White);
            ws3.Cells["A1:I1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws3.Cells["A1:I1"].Style.Fill.BackgroundColor.SetColor(ColorTranslator.FromHtml("#B45309"));
            ws3.Cells["A1:I1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.CenterContinuous;
            ws3.Cells["A1:I1"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            ws3.Row(1).Height = 24;

            ws3.Cells["A2"].Value = $"Periodo: {fechaDesde:dd/MM/yyyy} al {fechaHasta:dd/MM/yyyy}   |   Total Incidencias Detectadas: {incidencias.Count}";
            ws3.Cells["A2:I2"].Style.Font.Size = 9;
            ws3.Cells["A2:I2"].Style.Font.Color.SetColor(ColorTranslator.FromHtml("#FEF3C7"));
            ws3.Cells["A2:I2"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws3.Cells["A2:I2"].Style.Fill.BackgroundColor.SetColor(ColorTranslator.FromHtml("#78350F"));
            ws3.Cells["A2:I2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.CenterContinuous;
            ws3.Cells["A2:I2"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            ws3.Row(2).Height = 18;

            string[] cabeceras3 = { "N°", "Tipo Doc.", "N° Documento", "Colaborador", "Fecha", "Marcaciones", "Tipo de Alerta / Incidencia", "Tardanza", "Verif." };
            r = 4;
            for (int i = 0; i < cabeceras3.Length; i++)
            {
               var cell = ws3.Cells[r, i + 1];
               cell.Value = cabeceras3[i];
               cell.Style.Font.Bold = true;
               cell.Style.Font.Size = 9;
               cell.Style.Font.Color.SetColor(Color.White);
               cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
               cell.Style.Fill.BackgroundColor.SetColor(navySubHeader);
               cell.Style.HorizontalAlignment = (i == 0 || i == 1 || i == 2 || i == 4 || i == 8) ? ExcelHorizontalAlignment.Center : (i == 7 ? ExcelHorizontalAlignment.Right : ExcelHorizontalAlignment.Left);
               cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
               cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, headerBorder);
            }
            ws3.Row(r).Height = 22;

            int idxInc = 1;
            foreach (var inc in incidencias)
            {
               r++;
               var tags = new List<string>();
               if (inc.EsIncompleta) tags.Add($"Marca Incompleta ({inc.CantMarcas}m)");
               if (inc.EsFalta) tags.Add("Falta");
               if (inc.MinHtard > 0) tags.Add($"Tardanza ({FormatMinutosAHora(inc.MinHtard)})");
               if (inc.SinRegistro) tags.Add("Sin Marcaciones");
               else if (!inc.Verificado) tags.Add("Sin Verificar");

               ws3.Cells[r, 1].Value = idxInc;
               ws3.Cells[r, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
               ws3.Cells[r, 2].Value = inc.TipoDoc;
               ws3.Cells[r, 2].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
               ws3.Cells[r, 3].Value = inc.NumDocIden;
               ws3.Cells[r, 3].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
               ws3.Cells[r, 4].Value = inc.RazonSocial;
               ws3.Cells[r, 5].Value = inc.Fecha.ToString("dd/MM/yyyy");
               ws3.Cells[r, 5].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

               // Col 6: Marcación (Pintada con RichText según tramo)
               var cellMarca3 = ws3.Cells[r, 6];
               var tokensMarca3 = (inc.Marcacion ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
               if (tokensMarca3.Length > 0)
               {
                  cellMarca3.RichText.Clear();
                  for (int t = 0; t < tokensMarca3.Length; t++)
                  {
                     string tk = tokensMarca3[t].Trim();
                     var (colTk, _) = ObtenerColorMarca(tk);
                     var rt = cellMarca3.RichText.Add(tk);
                     rt.Color = colTk;
                     rt.Bold = true;
                     if (t < tokensMarca3.Length - 1)
                     {
                        var sep = cellMarca3.RichText.Add("  ");
                        sep.Color = Color.FromArgb(148, 163, 184);
                        sep.Bold = false;
                     }
                  }
               }
               else
               {
                  cellMarca3.Value = "-";
               }

               ws3.Cells[r, 7].Value = string.Join(" | ", tags);
               SetHoraCell(ws3.Cells[r, 8], inc.MinHtard, inc.MinHtard > 0 ? (Color?)tardanzaTxt : null, inc.MinHtard > 0);
               ws3.Cells[r, 9].Value = inc.SinRegistro ? "-" : (inc.Verificado ? "S" : "N");
               ws3.Cells[r, 9].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

               for (int c = 1; c <= 9; c++)
               {
                  var cell = ws3.Cells[r, c];
                  cell.Style.Font.Size = 9;
                  cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, borderGray);
               }
               idxInc++;
            }

            if (r > 4)
            {
               ws3.Cells[4, 1, r, 9].AutoFilter = true;
               ws3.Cells[4, 1, r, 9].AutoFitColumns();
            }
            else
            {
               ws3.Cells[4, 1, 4, 9].AutoFitColumns();
            }

            ws3.Column(1).Width = 7; // N° (compacto)
            ws3.Column(2).Width = 11; // Tipo Doc.
            ws3.Column(3).Width = 14; // N° Documento
            ws3.Column(4).Width = 32;
            ws3.Column(6).Width = 24;
            ws3.Column(7).Width = 32;
         }

         package.Workbook.Calculate();
         return package.GetAsByteArray();
      }

      /// <summary>
      /// Agrega las filas de quienes no marcaron (mismas reglas que la grilla, ver MarcacionAusenciaHelper)
      /// y deja todo ordenado por colaborador y fecha. No suman horas.
      /// </summary>
      private static void AgregarDiasSinMarcacion(List<MarcacionFilaExcel> filas, string connStr, int empresaId, DateTime fechaDesde, DateTime fechaHasta, int sedeId)
      {
         var ausencias = MarcacionAusenciaHelper.Listar(connStr, empresaId, fechaDesde, fechaHasta, null, sedeId);
         if (ausencias.Count == 0) return;

         var cultureEs = new CultureInfo("es-PE");
         foreach (var a in ausencias)
         {
            string dia = cultureEs.DateTimeFormat.GetDayName(a.Fecha.DayOfWeek);
            filas.Add(new MarcacionFilaExcel
            {
               TipoDoc = a.TipoDoc,
               NumDocIden = a.NumDocIden,
               RazonSocial = a.RazonSocial,
               Sede = a.Sede,
               Cargo = a.Cargo,
               Fecha = a.Fecha,
               DiaSemana = string.IsNullOrEmpty(dia) ? "" : char.ToUpper(dia[0]) + dia.Substring(1),
               SinRegistro = true
            });
         }

         var ordenadas = filas
            .OrderBy(x => x.RazonSocial, StringComparer.Create(cultureEs, true))
            .ThenBy(x => x.Fecha)
            .ToList();
         filas.Clear();
         filas.AddRange(ordenadas);
      }

      private static List<MarcacionFilaExcel> CargarDatosMarcaciones(string connStr, int empresaId, DateTime fechaDesde, DateTime fechaHasta, int sedeId)
      {
         var filas = new List<MarcacionFilaExcel>();

         using var conn = new SqlConnection(connStr);
         conn.Open();

         string sql = @"
            SELECT
               ISNULL(td.abrev, 'DNI') AS tipo_doc,
               ISNULL(pr.num_doc_iden, '') AS num_doc_iden,
               ISNULL(pr.razon_social, '') AS razon_social,
               ISNULL(sl.nombre, 'Sin asignar') AS sede,
               ISNULL(cp.nombre, '-') AS cargo,
               pm.fecha,
               DATENAME(dw, pm.fecha) AS dia_semana,
               ISNULL(pm.hora_minuto, '') AS marcacion,
               ISNULL(pm.es_falta, 'N') AS es_falta,
               ISNULL(pm.es_remunera, 'S') AS es_remunera,
               ISNULL(pm.verificado, 'N') AS verificado,
               ISNULL(piv.HN, '00.00') AS hn,
               ISNULL(piv.HEN, '00.00') AS hen,
               ISNULL(piv.HE15, '00.00') AS he15,
               ISNULL(piv.HE20, '00.00') AS he20,
               ISNULL(piv.HTARDA, '00.00') AS htard,
               ISNULL(piv.HREFRI, '00.00') AS hrefri,
               ISNULL(piv.MARCHE, 0) AS marche
            FROM dbo.perso_marca pm
            INNER JOIN dbo.personal p ON pm.personal_id = p.personal_id
            INNER JOIN dbo.proveedor pr ON p.proveedor_id = pr.proveedor_id
            LEFT JOIN dbo.tipo_doc_iden td ON pr.tipo_doc_iden_id = td.tipo_doc_iden_id
            LEFT JOIN dbo.empresa_sede es ON p.empresa_sede_id = es.empresa_sede_id
            LEFT JOIN dbo.cargo_perso cp ON p.cargo_perso_id = cp.cargo_perso_id
            LEFT JOIN dbo.sede_laboral sl ON sl.sede_laboral_id = p.sede_laboral_id
            LEFT JOIN (
               SELECT perso_marca_id,
                      FORMAT(ISNULL([HN], 0), '00.00') AS HN,
                      FORMAT(ISNULL([HEN], 0), '00.00') AS HEN,
                      FORMAT(ISNULL([HE15], 0), '00.00') AS HE15,
                      FORMAT(ISNULL([HE20], 0), '00.00') AS HE20,
                      FORMAT(ISNULL([HTARDA], 0), '00.00') AS HTARDA,
                      FORMAT(ISNULL([HREFRI], 0), '00.00') AS HREFRI,
                      CONVERT(INT, ISNULL([MARCHE], 0)) AS MARCHE
               FROM (
                  SELECT pmh.perso_marca_id, pmh.cantidad, vc.var_calc
                  FROM dbo.perso_m_hora pmh
                  INNER JOIN dbo.hora_rem hr ON pmh.hora_rem_id = hr.hora_rem_id
                  INNER JOIN dbo.var_calc vc ON hr.var_calc_id = vc.var_calc_id
               ) src
               PIVOT (
                  SUM(cantidad) FOR var_calc IN ([HN], [HEN], [HE15], [HE20], [HTARDA], [HREFRI], [MARCHE])
               ) pvt
            ) piv ON pm.perso_marca_id = piv.perso_marca_id
            WHERE pm.fecha >= @fDesde AND pm.fecha <= @fHasta
              AND (@empresaId <= 0 OR es.empresa_id = @empresaId)
              AND (@sedeId < 0 OR ISNULL(p.sede_laboral_id, 0) = @sedeId)
            ORDER BY pr.razon_social, pm.fecha;";

         using var cmd = new SqlCommand(sql, conn);
         cmd.Parameters.AddWithValue("@fDesde", fechaDesde.Date);
         cmd.Parameters.AddWithValue("@fHasta", fechaHasta.Date);
         cmd.Parameters.AddWithValue("@empresaId", empresaId > 0 ? empresaId : 1);
         cmd.Parameters.AddWithValue("@sedeId", sedeId);
         cmd.CommandTimeout = 90;

         var cultureEs = new CultureInfo("es-PE");

         using var r = cmd.ExecuteReader();
         while (r.Read())
         {
            DateTime f = r.GetDateTime(5);
            string txtMarca = r.IsDBNull(7) ? "" : r.GetString(7).Trim();
            string esFaltaStr = r.IsDBNull(8) ? "N" : r.GetString(8).Trim();
            string esRemuStr = r.IsDBNull(9) ? "S" : r.GetString(9).Trim();
            string verifStr = r.IsDBNull(10) ? "N" : r.GetString(10).Trim();

            int cantMarcas = string.IsNullOrWhiteSpace(txtMarca) ? 0 : txtMarca.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
            bool esFalta = esFaltaStr.Equals("S", StringComparison.OrdinalIgnoreCase) || esFaltaStr == "1";
            bool esIncompleta = !esFalta && (cantMarcas == 1 || (cantMarcas > 0 && cantMarcas % 2 != 0));

            string dia = cultureEs.DateTimeFormat.GetDayName(f.DayOfWeek);
            if (!string.IsNullOrEmpty(dia)) dia = char.ToUpper(dia[0]) + dia.Substring(1);

            filas.Add(new MarcacionFilaExcel
            {
               TipoDoc = r.IsDBNull(0) ? "DNI" : r.GetString(0).Trim(),
               NumDocIden = r.IsDBNull(1) ? "" : r.GetString(1).Trim(),
               RazonSocial = r.IsDBNull(2) ? "" : r.GetString(2).Trim(),
               Sede = r.IsDBNull(3) ? SedeLaboralHelper.NombreSinAsignar : r.GetString(3).Trim(),
               Cargo = r.IsDBNull(4) ? "-" : r.GetString(4).Trim(),
               Fecha = f,
               DiaSemana = dia,
               Marcacion = txtMarca,
               CantMarcas = cantMarcas,
               EsIncompleta = esIncompleta,
               EsFalta = esFalta,
               EsRemunera = esRemuStr.Equals("S", StringComparison.OrdinalIgnoreCase) || esRemuStr == "1",
               Verificado = verifStr.Equals("S", StringComparison.OrdinalIgnoreCase) || verifStr == "1",
               MinHn = ParseHoraAMinutos(r.IsDBNull(11) ? "00.00" : r.GetString(11)),
               MinHen = ParseHoraAMinutos(r.IsDBNull(12) ? "00.00" : r.GetString(12)),
               MinHe15 = ParseHoraAMinutos(r.IsDBNull(13) ? "00.00" : r.GetString(13)),
               MinHe20 = ParseHoraAMinutos(r.IsDBNull(14) ? "00.00" : r.GetString(14)),
               MinHtard = ParseHoraAMinutos(r.IsDBNull(15) ? "00.00" : r.GetString(15)),
               MinHrefri = ParseHoraAMinutos(r.IsDBNull(16) ? "00.00" : r.GetString(16)),
               CantMarcHe = r.IsDBNull(17) ? 0 : Convert.ToInt32(r.GetValue(17))
            });
         }

         return filas;
      }
   }
}
