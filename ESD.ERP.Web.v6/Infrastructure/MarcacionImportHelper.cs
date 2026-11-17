using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using OfficeOpenXml;

namespace ESD.ERP.Web.Infrastructure
{
   public class MarcacionImportResult
   {
      public bool Success { get; set; }
      public string Message { get; set; }
      public int TotalFilasLeidas { get; set; }
      public int TotalEmpleadosProcesados { get; set; }
      public int TotalMarcacionesInsertadas { get; set; }
      public DateTime? FechaDesde { get; set; }
      public DateTime? FechaHasta { get; set; }
      public List<string> NoEncontrados { get; set; } = new List<string>();
   }

   public class MarcacionFilaImport
   {
      public string Dni { get; set; }
      public string Nombre { get; set; }
      public string Departamento { get; set; }
      public DateTime Fecha { get; set; }
      public string HoraTexto { get; set; }
      public List<TimeSpan> Horas { get; set; } = new List<TimeSpan>();
      public bool EsFalta { get; set; }
   }

   public static class MarcacionImportHelper
   {
      public static MarcacionImportResult ProcesarArchivo(
         Stream stream,
         string fileName,
         int empresaId,
         int usuarioId,
         string connectionString)
      {
         MarcacionImportResult result = new MarcacionImportResult();

         try
         {
            byte[] fileBytes;
            using (MemoryStream ms = new MemoryStream())
            {
               stream.CopyTo(ms);
               fileBytes = ms.ToArray();
            }

            if (fileBytes.Length == 0)
            {
               result.Success = false;
               result.Message = "El archivo enviado está vacío.";
               return result;
            }

            // 1. Extraer filas del archivo (.xls o .xlsx)
            List<MarcacionFilaImport> filas = ExtraerFilas(fileBytes, fileName);
            result.TotalFilasLeidas = filas.Count;

            if (filas.Count == 0)
            {
               result.Success = false;
               result.Message = "No se encontraron filas con datos de marcación válidos en el archivo.";
               return result;
            }

            // 2. Conectar a BD y cargar diccionario de personal activo por DNI
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
               conn.Open();

               Dictionary<string, int> dniToPersonalId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
               Dictionary<int, string> personalToName = new Dictionary<int, string>();

               using (SqlCommand cmd = new SqlCommand(@"
                  SELECT p.personal_id, pr.num_doc_iden, pr.razon_social, p.personal
                  FROM dbo.personal p
                  INNER JOIN dbo.proveedor pr ON p.proveedor_id = pr.proveedor_id
                  WHERE p.estado = 'A'", conn))
               {
                  using (SqlDataReader reader = cmd.ExecuteReader())
                  {
                     while (reader.Read())
                     {
                        int pid = reader.GetInt32(0);
                        string dni = reader.IsDBNull(1) ? string.Empty : reader.GetString(1).Trim();
                        string nombre = reader.IsDBNull(2) ? string.Empty : reader.GetString(2).Trim();

                        if (!string.IsNullOrEmpty(dni))
                        {
                           string cleanDni = dni.TrimStart('0');
                           string norm8 = cleanDni.PadLeft(8, '0');

                           dniToPersonalId[dni] = pid;
                           dniToPersonalId[cleanDni] = pid;
                           dniToPersonalId[norm8] = pid;
                        }
                        personalToName[pid] = nombre;
                     }
                  }
               }

               // Cargar relojes existentes
               int relojAsesorId = 1;
               int relojSurgeId = 2;
               using (SqlCommand cmd = new SqlCommand("SELECT reloj_id, nombre FROM dbo.reloj WHERE estado = 'A'", conn))
               {
                  using (SqlDataReader reader = cmd.ExecuteReader())
                  {
                     while (reader.Read())
                     {
                        int rid = reader.GetInt32(0);
                        string rnombre = reader.GetString(1).ToUpperInvariant();
                        if (rnombre.Contains("SURGE")) relojSurgeId = rid;
                        else if (rnombre.Contains("ASESOR")) relojAsesorId = rid;
                     }
                  }
               }

               // 3. Procesar e insertar en reloj_marca
               HashSet<int> empleadosProcesados = new HashSet<int>();
               HashSet<string> unicosNoEncontrados = new HashSet<string>();
               int totalMarcaciones = 0;
               DateTime minFecha = DateTime.MaxValue;
               DateTime maxFecha = DateTime.MinValue;

               foreach (var fila in filas)
               {
                  if (string.IsNullOrWhiteSpace(fila.Dni)) continue;

                  string cleanDni = fila.Dni.Trim().TrimStart('0');
                  string norm8 = cleanDni.PadLeft(8, '0');

                  int personalId = 0;
                  if (dniToPersonalId.ContainsKey(cleanDni)) personalId = dniToPersonalId[cleanDni];
                  else if (dniToPersonalId.ContainsKey(norm8)) personalId = dniToPersonalId[norm8];
                  else if (dniToPersonalId.ContainsKey(fila.Dni.Trim())) personalId = dniToPersonalId[fila.Dni.Trim()];

                  if (personalId == 0)
                  {
                     unicosNoEncontrados.Add($"DNI {fila.Dni} - {fila.Nombre} ({fila.Departamento})");
                     continue;
                  }

                  empleadosProcesados.Add(personalId);

                  if (fila.Fecha < minFecha) minFecha = fila.Fecha;
                  if (fila.Fecha > maxFecha) maxFecha = fila.Fecha;

                  int relojDestino = (fila.Departamento != null && fila.Departamento.ToUpperInvariant().Contains("SURGE"))
                     ? relojSurgeId
                     : relojAsesorId;

                  // Insertar cada estampa de tiempo en reloj_marca
                  foreach (var hora in fila.Horas)
                  {
                     DateTime fechaFinal = fila.Fecha.Date.Add(hora);

                     using (SqlCommand cmd = new SqlCommand(@"
                        IF NOT EXISTS (SELECT 1 FROM dbo.reloj_marca WHERE personal_id = @personalId AND fecha_final = @fechaFinal)
                        BEGIN
                           INSERT INTO dbo.reloj_marca 
                              (reloj_marca_id, reloj_id, personal_id, fecha, fecha_orig, fecha_final, observa, estado)
                           VALUES 
                              (NEXT VALUE FOR reloj_marca_seq, @relojId, @personalId, @fecha, @fechaFinal, @fechaFinal, 'IMPORTADO XLS', 'A');
                        END", conn))
                     {
                        cmd.Parameters.AddWithValue("@relojId", relojDestino);
                        cmd.Parameters.AddWithValue("@personalId", personalId);
                        cmd.Parameters.AddWithValue("@fecha", fila.Fecha.Date);
                        cmd.Parameters.AddWithValue("@fechaFinal", fechaFinal);
                        cmd.ExecuteNonQuery();
                     }

                     totalMarcaciones++;
                  }
               }

               result.TotalEmpleadosProcesados = empleadosProcesados.Count;
               result.TotalMarcacionesInsertadas = totalMarcaciones;
               result.NoEncontrados = unicosNoEncontrados.Take(30).ToList();

               if (minFecha != DateTime.MaxValue)
               {
                  result.FechaDesde = minFecha;
                  result.FechaHasta = maxFecha;

                  // 4. Sincronizar mediante el procedimiento de cálculo diario
                  using (SqlCommand cmdSync = new SqlCommand("dbo.sp_perso_marca_sincronizarMarcacion", conn))
                  {
                     cmdSync.CommandType = CommandType.StoredProcedure;
                     cmdSync.CommandTimeout = 180;
                     cmdSync.Parameters.AddWithValue("@empresaId", empresaId);
                     cmdSync.Parameters.AddWithValue("@personalId", DBNull.Value);
                     cmdSync.Parameters.AddWithValue("@fechaDesde", minFecha);
                     cmdSync.Parameters.AddWithValue("@fechaHasta", maxFecha.AddHours(23).AddMinutes(59).AddSeconds(59));
                     cmdSync.Parameters.AddWithValue("@usuarioAccionId", usuarioId);
                     cmdSync.ExecuteNonQuery();
                  }

                  // 5. Ajuste de exceso de almuerzo (Refrigerio > 60 min)
                  // Cuando un trabajador tiene 4 marcaciones, si (retorno - salida_ref) > 60 min,
                  // el excedente se suma a HTARDA (descuento por minutos tarde de almuerzo).
                  AplicarDescuentoExcesoAlmuerzo(conn, empresaId, minFecha, maxFecha);
               }

               result.Success = true;
               result.Message = $"Se importaron y sincronizaron exitosamente {totalMarcaciones} marcaciones para {empleadosProcesados.Count} empleados del periodo {minFecha:dd/MM/yyyy} al {maxFecha:dd/MM/yyyy}.";
            }
         }
         catch (Exception ex)
         {
            result.Success = false;
            result.Message = "Error al procesar el archivo: " + ex.Message;
         }

         return result;
      }

      private static void AplicarDescuentoExcesoAlmuerzo(SqlConnection conn, int empresaId, DateTime fechaDesde, DateTime fechaHasta)
      {
         try
         {
            // Obtener perso_marca que tienen 4 o más marcaciones
            using (SqlCommand cmd = new SqlCommand(@"
               SELECT pm.perso_marca_id, pm.personal_id, pm.fecha, pm.hora_minuto
               FROM dbo.perso_marca pm
               INNER JOIN dbo.personal p ON p.personal_id = pm.personal_id
               INNER JOIN dbo.empresa_sede es ON es.empresa_sede_id = p.empresa_sede_id
               WHERE es.empresa_id = @empresaId
                 AND pm.fecha BETWEEN @fechaDesde AND @fechaHasta
                 AND pm.hora_minuto IS NOT NULL
                 AND pm.es_falta = 'N'", conn))
            {
               cmd.Parameters.AddWithValue("@empresaId", empresaId);
               cmd.Parameters.AddWithValue("@fechaDesde", fechaDesde);
               cmd.Parameters.AddWithValue("@fechaHasta", fechaHasta);

               List<(int persoMarcaId, int excesoMinutos, bool esNoche)> ajustes = new List<(int, int, bool)>();

               using (SqlDataReader rdr = cmd.ExecuteReader())
               {
                  while (rdr.Read())
                  {
                     int id = rdr.GetInt32(0);
                     string marcasStr = rdr.GetString(3).Trim();
                     string[] partes = marcasStr.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                     if (partes.Length >= 4)
                     {
                        if (TimeSpan.TryParse(partes[1], out TimeSpan tSalidaRef) &&
                            TimeSpan.TryParse(partes[2], out TimeSpan tRetornoRef))
                        {
                           double minutosAlmuerzo = (tRetornoRef - tSalidaRef).TotalMinutes;
                           if (minutosAlmuerzo > 60)
                           {
                              int exceso = (int)(minutosAlmuerzo - 60);
                              bool esNoche = false;
                              if (TimeSpan.TryParse(partes[partes.Length - 1], out TimeSpan tSalidaFinal))
                              {
                                 esNoche = tSalidaFinal.Hours >= 20;
                              }
                              ajustes.Add((id, exceso, esNoche));
                           }
                        }
                     }
                  }
               }

               // Buscar hora_rem_id para HTARDA ('005')
               int horaTardaId = 0;
               using (SqlCommand cmdHt = new SqlCommand("SELECT hora_rem_id FROM dbo.hora_rem WHERE hora_rem = '005' AND empresa_id = @empresaId", conn))
               {
                  cmdHt.Parameters.AddWithValue("@empresaId", empresaId);
                  object obj = cmdHt.ExecuteScalar();
                  if (obj != null && obj != DBNull.Value) horaTardaId = Convert.ToInt32(obj);
               }

               if (horaTardaId > 0)
               {
                  foreach (var (persoMarcaId, excesoMinutos, esNoche) in ajustes)
                  {
                     decimal decimalExceso = (excesoMinutos / 60) + ((decimal)(excesoMinutos % 60) / 100m);

                     using (SqlCommand cmdUpd = new SqlCommand(@"
                        IF EXISTS (SELECT 1 FROM dbo.perso_m_hora WHERE perso_marca_id = @pmId AND hora_rem_id = @hrId)
                        BEGIN
                           UPDATE dbo.perso_m_hora
                           SET cantidad = cantidad + @exceso
                           WHERE perso_marca_id = @pmId AND hora_rem_id = @hrId;
                        END
                        ELSE
                        BEGIN
                           INSERT INTO dbo.perso_m_hora (perso_m_hora_id, perso_marca_id, hora_rem_id, cantidad, estado, fecha_creacion)
                           VALUES (NEXT VALUE FOR perso_m_hora_seq, @pmId, @hrId, @exceso, 'A', GETDATE());
                        END", conn))
                     {
                        cmdUpd.Parameters.AddWithValue("@pmId", persoMarcaId);
                        cmdUpd.Parameters.AddWithValue("@hrId", horaTardaId);
                        cmdUpd.Parameters.AddWithValue("@exceso", decimalExceso);
                        cmdUpd.ExecuteNonQuery();
                     }
                  }
               }
            }
         }
         catch
         {
            // El ajuste de exceso de almuerzo es una mejora progresiva; si falla no tumba la sincronización
         }
      }

      private static List<MarcacionFilaImport> ExtraerFilas(byte[] bytes, string fileName)
      {
         string ext = Path.GetExtension(fileName).ToLowerInvariant();

         if (ext == ".xlsx")
         {
            return ExtraerFilasXlsx(bytes);
         }
         else
         {
            // .xls binario BIFF8 u OLE2
            return ExtraerFilasBiff8(bytes);
         }
      }

      private static List<MarcacionFilaImport> ExtraerFilasXlsx(byte[] bytes)
      {
         List<MarcacionFilaImport> filas = new List<MarcacionFilaImport>();
         ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

         using (MemoryStream ms = new MemoryStream(bytes))
         using (ExcelPackage package = new ExcelPackage(ms))
         {
            foreach (var worksheet in package.Workbook.Worksheets)
            {
               int totalRows = worksheet.Dimension?.Rows ?? 0;
               int totalCols = worksheet.Dimension?.Columns ?? 0;
               if (totalRows < 2) continue;

               int colDni = -1, colNombre = -1, colDept = -1, colFecha = -1, colHora = -1;

               for (int r = 1; r <= Math.Min(10, totalRows); r++)
               {
                  for (int c = 1; c <= totalCols; c++)
                  {
                     string val = worksheet.Cells[r, c].Text?.Trim().ToUpperInvariant() ?? "";
                     if (val.Contains("EQUIPO") || val.Contains("DNI") || val.Contains("N° DE EQUIPO")) colDni = c;
                     else if (val.Contains("NOMBRE") || val.Contains("APELLIDOS")) colNombre = c;
                     else if (val.Contains("DEPARTAMENTO") || val.Contains("DEPTO")) colDept = c;
                     else if (val.Contains("FECHA")) colFecha = c;
                     else if (val.Contains("HORA") || val.Contains("HORARIO")) colHora = c;
                  }
                  if (colDni > 0 && (colHora > 0 || colFecha > 0)) break;
               }

               if (colDni < 0) { colDni = 1; colNombre = 2; colDept = 3; colFecha = 4; colHora = 5; }

               for (int r = 2; r <= totalRows; r++)
               {
                  string dni = worksheet.Cells[r, colDni].Text?.Trim() ?? "";
                  if (string.IsNullOrEmpty(dni) || dni.ToUpperInvariant().Contains("EQUIPO")) continue;

                  string nombre = colNombre > 0 ? worksheet.Cells[r, colNombre].Text?.Trim() : "";
                  string dept = colDept > 0 ? worksheet.Cells[r, colDept].Text?.Trim() : "";
                  string fechaStr = colFecha > 0 ? worksheet.Cells[r, colFecha].Text?.Trim() : "";
                  string horaStr = colHora > 0 ? worksheet.Cells[r, colHora].Text?.Trim() : "";

                  DateTime fecha;
                  if (!DateTime.TryParse(fechaStr, out fecha))
                  {
                     object rawDate = worksheet.Cells[r, colFecha].Value;
                     if (rawDate is DateTime dt) fecha = dt;
                     else fecha = DateTime.Today;
                  }

                  MarcacionFilaImport fila = ParsearFila(dni, nombre, dept, fecha, horaStr);
                  if (fila != null) filas.Add(fila);
               }
            }
         }

         return filas;
      }

      private static List<MarcacionFilaImport> ExtraerFilasBiff8(byte[] bytes)
      {
         List<MarcacionFilaImport> filas = new List<MarcacionFilaImport>();

         // Verificar OLE2
         if (bytes.Length < 512 || bytes[0] != 0xD0 || bytes[1] != 0xCF || bytes[2] != 0x11 || bytes[3] != 0xE0)
         {
            return filas;
         }

         ushort uSectorSize = BitConverter.ToUInt16(bytes, 0x1E);
         int sectorSize = 1 << uSectorSize;
         uint firstDirSector = BitConverter.ToUInt32(bytes, 0x30);

         uint[] fat = new uint[bytes.Length / 4];
         int fatCount = Math.Min(128, (bytes.Length - 512) / 4);
         for (int i = 0; i < fatCount; i++)
         {
            fat[i] = BitConverter.ToUInt32(bytes, 512 + (i * 4));
         }

         int dirOffset = (int)(firstDirSector + 1) * sectorSize;
         uint wbStartSector = 0;

         for (int i = 0; i < 20; i++)
         {
            int entryOffset = dirOffset + (i * 128);
            if (entryOffset + 128 > bytes.Length) break;
            ushort nameLen = BitConverter.ToUInt16(bytes, entryOffset + 64);
            if (nameLen > 0 && nameLen <= 64)
            {
               string name = Encoding.Unicode.GetString(bytes, entryOffset, nameLen - 2);
               if (name == "Workbook" || name == "Book")
               {
                  wbStartSector = BitConverter.ToUInt32(bytes, entryOffset + 116);
                  break;
               }
            }
         }

         if (wbStartSector == 0) return filas;

         List<byte> wbStream = new List<byte>();
         uint curr = wbStartSector;
         while (curr != 0xFFFFFFFE && curr != 0xFFFFFFFF && curr < fat.Length)
         {
            int offset = (int)(curr + 1) * sectorSize;
            for (int b = 0; b < sectorSize; b++)
            {
               if (offset + b < bytes.Length) wbStream.Add(bytes[offset + b]);
            }
            curr = fat[curr];
         }

         byte[] wbData = wbStream.ToArray();
         int ptr = 0;
         List<string> sst = new List<string>();
         Dictionary<string, string> cellData = new Dictionary<string, string>();

         while (ptr + 4 <= wbData.Length)
         {
            ushort recType = BitConverter.ToUInt16(wbData, ptr);
            ushort recLen = BitConverter.ToUInt16(wbData, ptr + 2);
            ptr += 4;
            if (ptr + recLen > wbData.Length) break;

            if (recType == 0x00FC) // SST
            {
               int sPtr = ptr + 8;
               uint unique = BitConverter.ToUInt32(wbData, ptr + 4);
               while (sPtr + 3 <= ptr + recLen && sst.Count < unique)
               {
                  ushort cch = BitConverter.ToUInt16(wbData, sPtr);
                  byte grbit = wbData[sPtr + 2];
                  sPtr += 3;
                  bool isUni = (grbit & 1) != 0;
                  if (isUni)
                  {
                     int byteLen = cch * 2;
                     if (sPtr + byteLen <= ptr + recLen)
                     {
                        sst.Add(Encoding.Unicode.GetString(wbData, sPtr, byteLen));
                        sPtr += byteLen;
                     }
                     else break;
                  }
                  else
                  {
                     int byteLen = cch;
                     if (sPtr + byteLen <= ptr + recLen)
                     {
                        sst.Add(Encoding.Default.GetString(wbData, sPtr, byteLen));
                        sPtr += byteLen;
                     }
                     else break;
                  }
               }
            }
            else if (recType == 0x00FD) // LABELSST
            {
               ushort rw = BitConverter.ToUInt16(wbData, ptr);
               ushort col = BitConverter.ToUInt16(wbData, ptr + 2);
               uint idx = BitConverter.ToUInt32(wbData, ptr + 6);
               if (idx < sst.Count) cellData[rw + "," + col] = sst[(int)idx];
            }
            else if (recType == 0x0204) // LABEL
            {
               ushort rw = BitConverter.ToUInt16(wbData, ptr);
               ushort col = BitConverter.ToUInt16(wbData, ptr + 2);
               ushort cch = BitConverter.ToUInt16(wbData, ptr + 6);
               cellData[rw + "," + col] = Encoding.Default.GetString(wbData, ptr + 8, Math.Min((int)cch, recLen - 8));
            }
            else if (recType == 0x0203) // NUMBER
            {
               ushort rw = BitConverter.ToUInt16(wbData, ptr);
               ushort col = BitConverter.ToUInt16(wbData, ptr + 2);
               cellData[rw + "," + col] = BitConverter.ToDouble(wbData, ptr + 6).ToString();
            }
            else if (recType == 0x027E) // RK
            {
               ushort rw = BitConverter.ToUInt16(wbData, ptr);
               ushort col = BitConverter.ToUInt16(wbData, ptr + 2);
               uint rk = BitConverter.ToUInt32(wbData, ptr + 6);
               double val = 0;
               if ((rk & 2) != 0) val = (int)(rk >> 2);
               if ((rk & 1) != 0) val /= 100.0;
               cellData[rw + "," + col] = val.ToString();
            }
            ptr += recLen;
         }

         int maxRow = 0;
         foreach (var k in cellData.Keys)
         {
            int r = int.Parse(k.Split(',')[0]);
            if (r > maxRow) maxRow = r;
         }

         // Detectar cabeceras en primeras filas
         int colDni = 0, colNombre = 1, colDept = 2, colFecha = 3, colHora = 4;
         for (int r = 0; r <= Math.Min(5, maxRow); r++)
         {
            for (int c = 0; c <= 15; c++)
            {
               string key = r + "," + c;
               if (cellData.ContainsKey(key))
               {
                  string txt = cellData[key].Trim().ToUpperInvariant();
                  if (txt.Contains("EQUIPO") || txt.Contains("DNI")) colDni = c;
                  else if (txt.Contains("NOMBRE") || txt.Contains("APELLIDOS")) colNombre = c;
                  else if (txt.Contains("DEPARTAMENTO")) colDept = c;
                  else if (txt.Contains("FECHA")) colFecha = c;
                  else if (txt.Contains("HORA") || txt.Contains("HORARIO")) colHora = c;
               }
            }
         }

         for (int r = 1; r <= maxRow; r++)
         {
            string keyDni = r + "," + colDni;
            if (!cellData.ContainsKey(keyDni)) continue;

            string dni = cellData[keyDni].Trim();
            if (string.IsNullOrEmpty(dni) || dni.ToUpperInvariant().Contains("EQUIPO")) continue;

            string nombre = cellData.ContainsKey(r + "," + colNombre) ? cellData[r + "," + colNombre].Trim() : "";
            string dept = cellData.ContainsKey(r + "," + colDept) ? cellData[r + "," + colDept].Trim() : "";
            string fechaStr = cellData.ContainsKey(r + "," + colFecha) ? cellData[r + "," + colFecha].Trim() : "";
            string horaStr = cellData.ContainsKey(r + "," + colHora) ? cellData[r + "," + colHora].Trim() : "";

            DateTime fecha;
            if (!DateTime.TryParse(fechaStr, out fecha))
            {
               fecha = DateTime.Today;
            }

            MarcacionFilaImport fila = ParsearFila(dni, nombre, dept, fecha, horaStr);
            if (fila != null) filas.Add(fila);
         }

         return filas;
      }

      private static MarcacionFilaImport ParsearFila(string rawDni, string nombre, string dept, DateTime fecha, string horaStr)
      {
         string dni = rawDni.Split('.')[0].Trim();
         if (string.IsNullOrEmpty(dni)) return null;

         MarcacionFilaImport fila = new MarcacionFilaImport()
         {
            Dni = dni,
            Nombre = nombre,
            Departamento = dept,
            Fecha = fecha,
            HoraTexto = horaStr
         };

         if (string.IsNullOrWhiteSpace(horaStr) || horaStr.ToUpperInvariant().Contains("FALTA"))
         {
            fila.EsFalta = true;
            return fila;
         }

         var matches = Regex.Matches(horaStr, @"\b(\d{1,2}):(\d{2})\b");
         foreach (Match m in matches)
         {
            if (TimeSpan.TryParse(m.Value, out TimeSpan ts))
            {
               fila.Horas.Add(ts);
            }
         }

         return fila;
      }
   }
}

