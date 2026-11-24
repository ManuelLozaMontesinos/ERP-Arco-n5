using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace ESD.ERP.Web.Infrastructure
{
   public class RelojConfigInfo
   {
      public int RelojId { get; set; }
      public string Nombre { get; set; }
      public string RutaArchivo { get; set; }
      public bool ArchivoExiste { get; set; }
      public DateTime? UltimaModificacion { get; set; }
      public long TamanoBytes { get; set; }
   }

   public class RelojEstadoSyncInfo
   {
      public string NombreReloj { get; set; }
      public string RutaArchivo { get; set; }
      public bool ArchivoExiste { get; set; }
      public string UltimaModArchivo { get; set; }
      public string UltimaMarcaSincronizada { get; set; }
      public int TotalMarcasHoy { get; set; }
   }

   public class RelojDniNoEmparejadoItem
   {
      public string Documento { get; set; }
      public string NombreReloj { get; set; }
      public string UltimaMarca { get; set; }
      public int CantidadMarcas { get; set; }
   }

   public class RelojMdbSyncResult
   {
      public bool Success { get; set; }
      public string Message { get; set; }
      public string RutaArchivo { get; set; }
      public DateTime FechaDesde { get; set; }
      public DateTime FechaHasta { get; set; }
      public int TotalLeidasMdb { get; set; }
      public int TotalInsertadas { get; set; }
      public int TotalYaExistian { get; set; }
      public int TotalEmpleadosProcesados { get; set; }
      public List<string> EquiposDetectados { get; set; } = new List<string>();
      public List<string> NoEncontrados { get; set; } = new List<string>();
   }

   public static class RelojMdbSyncHelper
   {
      private class MdbPunchRow
      {
         public string badge { get; set; }
         public string ssn { get; set; }
         public string name { get; set; }
         public string checkTime { get; set; }
         public string sensorId { get; set; }
         public string machineAlias { get; set; }
      }

      public static RelojConfigInfo ObtenerRelojActivo(string connStr, int empresaId)
      {
         var info = new RelojConfigInfo();

         using (var conn = new SqlConnection(connStr))
         {
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
               SELECT TOP 1 reloj_id, nombre, ruta_archivo
               FROM dbo.reloj
               WHERE estado = 'A' AND (empresa_id = @empId OR @empId <= 0)
               ORDER BY CASE WHEN es_central = 'S' THEN 0 ELSE 1 END, reloj_id ASC";
            cmd.Parameters.AddWithValue("@empId", empresaId);

            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
               info.RelojId = Convert.ToInt32(r["reloj_id"]);
               info.Nombre = r["nombre"]?.ToString()?.Trim() ?? "RELOJ BIOMÉTRICO";
               info.RutaArchivo = r["ruta_archivo"]?.ToString()?.Trim() ?? "";
            }
         }

         if (!string.IsNullOrWhiteSpace(info.RutaArchivo) && File.Exists(info.RutaArchivo))
         {
            var fi = new FileInfo(info.RutaArchivo);
            info.ArchivoExiste = true;
            info.UltimaModificacion = fi.LastWriteTime;
            info.TamanoBytes = fi.Length;
         }

         return info;
      }

      public static RelojEstadoSyncInfo ObtenerEstadoSync(string connStr, int empresaId)
      {
         var cfg = ObtenerRelojActivo(connStr, empresaId);
         var estado = new RelojEstadoSyncInfo
         {
            NombreReloj = cfg.Nombre,
            RutaArchivo = cfg.RutaArchivo,
            ArchivoExiste = cfg.ArchivoExiste,
            UltimaModArchivo = cfg.UltimaModificacion.HasValue ? cfg.UltimaModificacion.Value.ToString("dd/MM/yyyy HH:mm") : "-"
         };

         using var conn = new SqlConnection(connStr);
         conn.Open();

         using (var cmd = conn.CreateCommand())
         {
            cmd.CommandText = @"
               SELECT
                  MAX(fecha_final) AS ultima_marca,
                  SUM(CASE WHEN fecha = CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END) AS total_hoy
               FROM dbo.reloj_marca
               WHERE estado = 'A' AND observa LIKE 'SYNC MDB%'";
            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
               if (!r.IsDBNull(0))
                  estado.UltimaMarcaSincronizada = r.GetDateTime(0).ToString("dd/MM/yyyy HH:mm");
               if (!r.IsDBNull(1))
                  estado.TotalMarcasHoy = Convert.ToInt32(r[1]);
            }
         }

         return estado;
      }

      public static (bool Success, string Message, List<RelojDniNoEmparejadoItem> Items) ConsultarDnisSinEmparejar(string connStr, int empresaId, int diasAtras = 30)
      {
         var items = new List<RelojDniNoEmparejadoItem>();
         string tempMdbPath = null;
         string tempJsonPath = null;

         try
         {
            var cfg = ObtenerRelojActivo(connStr, empresaId);
            if (string.IsNullOrWhiteSpace(cfg.RutaArchivo) || !File.Exists(cfg.RutaArchivo))
               return (false, "No se encontró o no hay acceso al archivo ATT2000.MDB configurado.", items);

            string uniqueTag = Guid.NewGuid().ToString("N");
            tempMdbPath = Path.Combine(Path.GetTempPath(), $"erp_arco_dnis_{uniqueTag}.mdb");
            tempJsonPath = Path.Combine(Path.GetTempPath(), $"erp_arco_dnis_{uniqueTag}.json");

            using (var src = new FileStream(cfg.RutaArchivo, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var dst = new FileStream(tempMdbPath, FileMode.Create, FileAccess.Write, FileShare.None))
               src.CopyTo(dst);

            DateTime fHasta = DateTime.Today;
            DateTime fDesde = fHasta.AddDays(-Math.Abs(diasAtras));
            var filasMdb = ExtraerMarcacionesMdbViaOdbc32(tempMdbPath, tempJsonPath, fDesde, fHasta);

            var dniMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            using (var conn = new SqlConnection(connStr))
            {
               conn.Open();
               using var cmd = new SqlCommand(@"
                  SELECT p.personal_id, pr.num_doc_iden
                  FROM dbo.personal p
                  INNER JOIN dbo.proveedor pr ON p.proveedor_id = pr.proveedor_id
                  WHERE p.estado = 'A'", conn);
               using var r = cmd.ExecuteReader();
               while (r.Read())
               {
                  int pid = r.GetInt32(0);
                  string dni = r.IsDBNull(1) ? "" : r.GetString(1).Trim();
                  if (string.IsNullOrEmpty(dni)) continue;
                  string clean = dni.TrimStart('0');
                  string norm8 = clean.PadLeft(8, '0');
                  dniMap[dni] = pid;
                  if (!string.IsNullOrEmpty(clean)) dniMap[clean] = pid;
                  dniMap[norm8] = pid;
               }
            }

            var grouped = new Dictionary<string, (string Nombre, DateTime Ultima, int Cant)>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in filasMdb)
            {
               int pid = ResolverPersonalId(dniMap, row.ssn, row.badge);
               if (pid > 0) continue;

               string doc = !string.IsNullOrWhiteSpace(row.ssn) ? row.ssn.Trim() : (row.badge ?? "").Trim();
               if (string.IsNullOrWhiteSpace(doc)) continue;

               string nom = (row.name ?? "").Trim();
               DateTime.TryParse(row.checkTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt);

               if (grouped.TryGetValue(doc, out var cur))
               {
                  grouped[doc] = (
                     string.IsNullOrWhiteSpace(cur.Nombre) || cur.Nombre == doc ? nom : cur.Nombre,
                     dt > cur.Ultima ? dt : cur.Ultima,
                     cur.Cant + 1
                  );
               }
               else
               {
                  grouped[doc] = (nom, dt, 1);
               }
            }

            items = grouped.Select(kv => new RelojDniNoEmparejadoItem
            {
               Documento = kv.Key,
               NombreReloj = string.IsNullOrWhiteSpace(kv.Value.Nombre) ? "-" : kv.Value.Nombre,
               UltimaMarca = kv.Value.Ultima > DateTime.MinValue ? kv.Value.Ultima.ToString("dd/MM/yyyy HH:mm") : "-",
               CantidadMarcas = kv.Value.Cant
            }).OrderByDescending(x => x.CantidadMarcas).ThenBy(x => x.Documento).ToList();

            return (true, $"Consulta completada ({diasAtras} días).", items);
         }
         catch (Exception ex)
         {
            return (false, "Error al consultar DNIs del reloj: " + ex.Message, items);
         }
         finally
         {
            try { if (!string.IsNullOrEmpty(tempMdbPath) && File.Exists(tempMdbPath)) File.Delete(tempMdbPath); } catch { }
            try { if (!string.IsNullOrEmpty(tempJsonPath) && File.Exists(tempJsonPath)) File.Delete(tempJsonPath); } catch { }
         }
      }

      public static (bool Success, string Message, int Actualizados) VerificarMarcacionesEnLote(string connStr, List<int> ids, bool verificado, int usuarioId)
      {
         if (ids == null || ids.Count == 0)
            return (false, "No hay registros para actualizar.", 0);

         var unicos = ids.Where(x => x > 0).Distinct().ToList();
         if (unicos.Count == 0)
            return (false, "No se encontraron IDs válidos de marcación.", 0);

         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var tran = conn.BeginTransaction();
         try
         {
            int total = 0;
            using var cmd = new SqlCommand(@"
               UPDATE dbo.perso_marca
               SET verificado = @verif,
                   usuario_modifica_id = @usr,
                   fecha_modifica = GETDATE()
               WHERE perso_marca_id = @id AND estado = 'A'", conn, tran);

            var pVerif = cmd.Parameters.Add("@verif", SqlDbType.Char, 1);
            var pUsr = cmd.Parameters.Add("@usr", SqlDbType.Int);
            var pId = cmd.Parameters.Add("@id", SqlDbType.Int);
            pVerif.Value = verificado ? "S" : "N";
            pUsr.Value = usuarioId > 0 ? usuarioId : 1;

            foreach (int id in unicos)
            {
               pId.Value = id;
               total += cmd.ExecuteNonQuery();
            }

            tran.Commit();
            string accion = verificado ? "verificados" : "desmarcados";
            return (true, $"Se actualizaron correctamente {total} registros ({accion}).", total);
         }
         catch (Exception ex)
         {
            tran.Rollback();
            return (false, "Error al verificar en lote: " + ex.Message, 0);
         }
      }

      public static RelojMdbSyncResult SincronizarDesdeMdb(
         string connStr,
         int empresaId,
         int usuarioId,
         DateTime fechaDesde,
         DateTime fechaHasta,
         string rutaOverride = null)
      {
         var result = new RelojMdbSyncResult
         {
            FechaDesde = fechaDesde.Date,
            FechaHasta = fechaHasta.Date
         };

         if (result.FechaHasta < result.FechaDesde)
         {
            result.Success = false;
            result.Message = "La fecha Hasta no puede ser menor a la fecha Desde.";
            return result;
         }

         string tempMdbPath = null;
         string tempJsonPath = null;

         try
         {
            var relojInfo = ObtenerRelojActivo(connStr, empresaId);
            int relojId = relojInfo.RelojId > 0 ? relojInfo.RelojId : 1;
            string rutaMdb = !string.IsNullOrWhiteSpace(rutaOverride) ? rutaOverride.Trim() : relojInfo.RutaArchivo;
            result.RutaArchivo = rutaMdb;

            if (string.IsNullOrWhiteSpace(rutaMdb))
            {
               result.Success = false;
               result.Message = "No hay una ruta de archivo ATT2000.MDB configurada en dbo.reloj.";
               return result;
            }

            if (!File.Exists(rutaMdb))
            {
               result.Success = false;
               result.Message = $"No se encontró o no hay acceso al archivo del reloj: {rutaMdb}";
               return result;
            }

            // 1. Copia temporal en modo compartido (FileShare.ReadWrite) para NO bloquear ATT2000.ldb
            string uniqueTag = Guid.NewGuid().ToString("N");
            tempMdbPath = Path.Combine(Path.GetTempPath(), $"erp_arco_att_{uniqueTag}.mdb");
            tempJsonPath = Path.Combine(Path.GetTempPath(), $"erp_arco_att_{uniqueTag}.json");

            using (var sourceStream = new FileStream(rutaMdb, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var destStream = new FileStream(tempMdbPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
               sourceStream.CopyTo(destStream);
            }

            // 2. Leer CHECKINOUT + USERINFO + Machines con PowerShell 32-bit (ODBC Microsoft Access Driver)
            List<MdbPunchRow> filasMdb = ExtraerMarcacionesMdbViaOdbc32(tempMdbPath, tempJsonPath, result.FechaDesde, result.FechaHasta);
            result.TotalLeidasMdb = filasMdb.Count;

            if (filasMdb.Count == 0)
            {
               result.Success = true;
               result.Message = $"Conexión exitosa a {Path.GetFileName(rutaMdb)}, pero no se encontraron marcaciones entre {result.FechaDesde:dd/MM/yyyy} y {result.FechaHasta:dd/MM/yyyy}.";
               return result;
            }

            // 3. Conectar a SQL Server, cruzar por DNI, insertar nuevas marcas en reloj_marca y ejecutar SP
            using var conn = new SqlConnection(connStr);
            conn.Open();

            // 3a. Mapa DNI -> personal_id (personal activo)
            var dniToPersonalId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            using (var cmdPers = new SqlCommand(@"
               SELECT p.personal_id, pr.num_doc_iden
               FROM dbo.personal p
               INNER JOIN dbo.proveedor pr ON p.proveedor_id = pr.proveedor_id
               WHERE p.estado = 'A'", conn))
            using (var r = cmdPers.ExecuteReader())
            {
               while (r.Read())
               {
                  int pid = r.GetInt32(0);
                  string dni = r.IsDBNull(1) ? "" : r.GetString(1).Trim();
                  if (string.IsNullOrEmpty(dni)) continue;

                  string cleanDni = dni.TrimStart('0');
                  string norm8 = cleanDni.PadLeft(8, '0');
                  dniToPersonalId[dni] = pid;
                  if (!string.IsNullOrEmpty(cleanDni)) dniToPersonalId[cleanDni] = pid;
                  dniToPersonalId[norm8] = pid;
               }
            }

            // 3b. Cargar marcas ya existentes en el rango para evitar duplicados rápido y exacto
            var existentes = new HashSet<string>();
            using (var cmdEx = new SqlCommand(@"
               SELECT personal_id, fecha_final
               FROM dbo.reloj_marca
               WHERE fecha >= @fDesde AND fecha <= @fHasta AND estado = 'A'", conn))
            {
               cmdEx.Parameters.AddWithValue("@fDesde", result.FechaDesde);
               cmdEx.Parameters.AddWithValue("@fHasta", result.FechaHasta);
               using var rEx = cmdEx.ExecuteReader();
               while (rEx.Read())
               {
                  int pid = rEx.GetInt32(0);
                  DateTime ff = rEx.GetDateTime(1);
                  existentes.Add($"{pid}|{ff:yyyy-MM-dd HH:mm:ss}");
               }
            }

            var empleadosProcesados = new HashSet<int>();
            var noEncontradosSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var equiposSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int insertadas = 0;
            int yaExistian = 0;

            using (var tran = conn.BeginTransaction())
            {
               try
               {
                  using var cmdIns = new SqlCommand(@"
                     INSERT INTO dbo.reloj_marca
                        (reloj_marca_id, reloj_id, personal_id, fecha, fecha_orig, fecha_final, observa, estado)
                     VALUES
                        (NEXT VALUE FOR dbo.reloj_marca_seq, @relojId, @personalId, @fecha, @fechaFinal, @fechaFinal, @observa, 'A');", conn, tran);

                  var pReloj = cmdIns.Parameters.Add("@relojId", SqlDbType.Int);
                  var pPersonal = cmdIns.Parameters.Add("@personalId", SqlDbType.Int);
                  var pFecha = cmdIns.Parameters.Add("@fecha", SqlDbType.DateTime);
                  var pFechaFinal = cmdIns.Parameters.Add("@fechaFinal", SqlDbType.DateTime);
                  var pObserva = cmdIns.Parameters.Add("@observa", SqlDbType.VarChar, 100);

                  foreach (var row in filasMdb)
                  {
                     if (!DateTime.TryParseExact(row.checkTime, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime checkDt))
                     {
                        if (!DateTime.TryParse(row.checkTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out checkDt))
                           continue;
                     }

                     string alias = string.IsNullOrWhiteSpace(row.machineAlias)
                        ? (string.IsNullOrWhiteSpace(row.sensorId) ? "RELOJ" : $"SENSOR {row.sensorId}")
                        : row.machineAlias.Trim();
                     equiposSet.Add(alias);

                     int personalId = ResolverPersonalId(dniToPersonalId, row.ssn, row.badge);
                     if (personalId <= 0)
                     {
                        string docMostrar = !string.IsNullOrWhiteSpace(row.ssn) ? row.ssn.Trim() : (row.badge ?? "").Trim();
                        string nomMostrar = (row.name ?? "").Trim();
                        noEncontradosSet.Add(string.IsNullOrWhiteSpace(nomMostrar) || nomMostrar == docMostrar
                           ? $"DNI {docMostrar}"
                           : $"DNI {docMostrar} - {nomMostrar}");
                        continue;
                     }

                     empleadosProcesados.Add(personalId);

                     string key = $"{personalId}|{checkDt:yyyy-MM-dd HH:mm:ss}";
                     if (existentes.Contains(key))
                     {
                        yaExistian++;
                        continue;
                     }

                     string obs = $"SYNC MDB - {alias}";
                     if (obs.Length > 100) obs = obs.Substring(0, 100);

                     pReloj.Value = relojId;
                     pPersonal.Value = personalId;
                     pFecha.Value = checkDt.Date;
                     pFechaFinal.Value = checkDt;
                     pObserva.Value = obs;

                     cmdIns.ExecuteNonQuery();
                     existentes.Add(key);
                     insertadas++;
                  }

                  tran.Commit();
               }
               catch
               {
                  tran.Rollback();
                  throw;
               }
            }

            // 4. Recalcular asistencia, tardanzas y horas extras en perso_marca y perso_m_hora
            using (var cmdSync = new SqlCommand("dbo.sp_perso_marca_sincronizarMarcacion", conn))
            {
               cmdSync.CommandType = CommandType.StoredProcedure;
               cmdSync.CommandTimeout = 180;
               cmdSync.Parameters.AddWithValue("@empresaId", empresaId > 0 ? empresaId : 1);
               cmdSync.Parameters.AddWithValue("@personalId", 0);
               cmdSync.Parameters.AddWithValue("@fechaDesde", result.FechaDesde);
               cmdSync.Parameters.AddWithValue("@fechaHasta", result.FechaHasta.AddHours(23).AddMinutes(59).AddSeconds(59));
               cmdSync.Parameters.AddWithValue("@usuarioAccionId", usuarioId > 0 ? usuarioId : 1);
               cmdSync.ExecuteNonQuery();
            }

            result.TotalInsertadas = insertadas;
            result.TotalYaExistian = yaExistian;
            result.TotalEmpleadosProcesados = empleadosProcesados.Count;
            result.EquiposDetectados = equiposSet.OrderBy(x => x).ToList();
            result.NoEncontrados = noEncontradosSet.OrderBy(x => x).Take(50).ToList();
            result.Success = true;
            result.Message = $"Sincronización completada ({result.FechaDesde:dd/MM/yyyy} al {result.FechaHasta:dd/MM/yyyy}): " +
                             $"{insertadas} marcaciones nuevas insertadas, {yaExistian} ya registradas, {empleadosProcesados.Count} empleados procesados.";
         }
         catch (Exception ex)
         {
            result.Success = false;
            result.Message = "Error al sincronizar desde ATT2000.MDB: " + ex.Message;
         }
         finally
         {
            try { if (!string.IsNullOrEmpty(tempMdbPath) && File.Exists(tempMdbPath)) File.Delete(tempMdbPath); } catch { }
            try { if (!string.IsNullOrEmpty(tempJsonPath) && File.Exists(tempJsonPath)) File.Delete(tempJsonPath); } catch { }
         }

         return result;
      }

      private static int ResolverPersonalId(Dictionary<string, int> map, string ssn, string badge)
      {
         foreach (string raw in new[] { ssn, badge })
         {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string doc = raw.Trim();
            if (map.TryGetValue(doc, out int id)) return id;

            string clean = doc.TrimStart('0');
            if (!string.IsNullOrEmpty(clean) && map.TryGetValue(clean, out id)) return id;

            string norm8 = clean.PadLeft(8, '0');
            if (map.TryGetValue(norm8, out id)) return id;
         }
         return 0;
      }

      private static List<MdbPunchRow> ExtraerMarcacionesMdbViaOdbc32(string mdbPath, string outputJsonPath, DateTime fechaDesde, DateTime fechaHasta)
      {
         string ps32 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"SysWOW64\WindowsPowerShell\v1.0\powershell.exe");
         if (!File.Exists(ps32))
         {
            ps32 = "powershell.exe";
         }

         string safeMdb = mdbPath.Replace("'", "''");
         string safeJson = outputJsonPath.Replace("'", "''");
         string fDesde = fechaDesde.ToString("yyyy-MM-dd 00:00:00", CultureInfo.InvariantCulture);
         string fHasta = fechaHasta.ToString("yyyy-MM-dd 23:59:59", CultureInfo.InvariantCulture);

         string script = $@"
$ErrorActionPreference = 'Stop'
$cs = 'Driver={{Microsoft Access Driver (*.mdb, *.accdb)}};Dbq={safeMdb};ReadOnly=1;'
$conn = New-Object System.Data.Odbc.OdbcConnection($cs)
$conn.Open()
try {{
   $machines = @{{}}
   try {{
      $cmdM = $conn.CreateCommand()
      $cmdM.CommandText = 'SELECT MachineNumber, MachineAlias FROM Machines'
      $rM = $cmdM.ExecuteReader()
      while ($rM.Read()) {{
         $num = if ($rM.IsDBNull(0)) {{ '' }} else {{ $rM.GetValue(0).ToString().Trim() }}
         $ali = if ($rM.IsDBNull(1)) {{ '' }} else {{ $rM.GetValue(1).ToString().Trim() }}
         if ($num -ne '') {{ $machines[$num] = $ali }}
      }}
      $rM.Close()
   }} catch {{ }}

   $cmd = $conn.CreateCommand()
   $cmd.CommandText = 'SELECT u.Badgenumber, u.SSN, u.Name, c.CHECKTIME, c.SENSORID FROM CHECKINOUT c INNER JOIN USERINFO u ON c.USERID = u.USERID WHERE c.CHECKTIME >= #{fDesde}# AND c.CHECKTIME <= #{fHasta}# ORDER BY c.CHECKTIME ASC'
   $r = $cmd.ExecuteReader()
   $rows = New-Object System.Collections.Generic.List[object]
   while ($r.Read()) {{
      $badge = if ($r.IsDBNull(0)) {{ '' }} else {{ $r.GetValue(0).ToString().Trim() }}
      $ssn   = if ($r.IsDBNull(1)) {{ '' }} else {{ $r.GetValue(1).ToString().Trim() }}
      $name  = if ($r.IsDBNull(2)) {{ '' }} else {{ $r.GetValue(2).ToString().Trim() }}
      $dt    = if ($r.IsDBNull(3)) {{ $null }} else {{ [DateTime]$r.GetValue(3) }}
      $sid   = if ($r.IsDBNull(4)) {{ '' }} else {{ $r.GetValue(4).ToString().Trim() }}
      if ($null -ne $dt) {{
         $alias = if ($machines.ContainsKey($sid)) {{ $machines[$sid] }} else {{ '' }}
         $rows.Add([PSCustomObject]@{{
            badge = $badge
            ssn = $ssn
            name = $name
            checkTime = $dt.ToString('yyyy-MM-dd HH:mm:ss')
            sensorId = $sid
            machineAlias = $alias
         }})
      }}
   }}
   $r.Close()
   $json = if ($rows.Count -eq 0) {{ '[]' }} else {{ ConvertTo-Json -InputObject $rows.ToArray() -Compress }}
   [System.IO.File]::WriteAllText('{safeJson}', $json, [System.Text.Encoding]::UTF8)
}} finally {{
   $conn.Close()
}}
";

         string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
         var psi = new ProcessStartInfo
         {
            FileName = ps32,
            Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
         };

         using var proc = Process.Start(psi);
         string stderr = proc.StandardError.ReadToEnd();
         string stdout = proc.StandardOutput.ReadToEnd();
         if (!proc.WaitForExit(120000))
         {
            try { proc.Kill(); } catch { }
            throw new TimeoutException("Tiempo de espera agotado al leer el archivo ATT2000.MDB.");
         }

         if (proc.ExitCode != 0)
         {
            throw new InvalidOperationException($"Error leyendo ATT2000.MDB (ODBC 32-bit): {stderr} {stdout}".Trim());
         }

         if (!File.Exists(outputJsonPath))
            return new List<MdbPunchRow>();

         string jsonText = File.ReadAllText(outputJsonPath, Encoding.UTF8).Trim();
         if (string.IsNullOrEmpty(jsonText) || jsonText == "[]")
            return new List<MdbPunchRow>();

         if (jsonText.StartsWith("{"))
            jsonText = "[" + jsonText + "]";

         var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
         return JsonSerializer.Deserialize<List<MdbPunchRow>>(jsonText, options) ?? new List<MdbPunchRow>();
      }
   }
}
