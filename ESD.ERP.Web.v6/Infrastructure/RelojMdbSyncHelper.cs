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
      /// <summary>Días sin que el archivo cambie a partir de los cuales se avisa que está desactualizado.</summary>
      public const int DiasArchivoAntiguo = 7;
      public bool ArchivoAntiguo => ArchivoExiste && UltimaModificacion.HasValue
         && UltimaModificacion.Value < DateTime.Now.AddDays(-DiasArchivoAntiguo);
   }

   public class RelojEstadoSyncInfo
   {
      public int TotalRelojes { get; set; }
      public int RelojesAccesibles { get; set; }
      public string Detalle { get; set; }
      public List<string> RelojesConAviso { get; set; } = new List<string>();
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
      public List<RelojSyncDetalle> Relojes { get; set; } = new List<RelojSyncDetalle>();
   }

   /// <summary>Resultado de la sincronización para un reloj.</summary>
   public class RelojSyncDetalle
   {
      public int RelojId { get; set; }
      public string Nombre { get; set; }
      public string RutaArchivo { get; set; }
      public string UltimaModArchivo { get; set; }
      public bool ArchivoAntiguo { get; set; }
      public bool Leido { get; set; }
      public string Error { get; set; }
      public int TotalLeidas { get; set; }
      public int Insertadas { get; set; }
      public int YaExistian { get; set; }
      public int MarcasSinEmparejar { get; set; }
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

      /// <summary>
      /// Relojes activos de dbo.reloj (Asesor, Surge, Ilo...), primero el central, con el estado de su archivo .mdb.
      /// </summary>
      public static List<RelojConfigInfo> ObtenerRelojesActivos(string connStr, int empresaId)
      {
         var relojes = new List<RelojConfigInfo>();

         using (var conn = new SqlConnection(connStr))
         {
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
               SELECT reloj_id, nombre, ruta_archivo
               FROM dbo.reloj
               WHERE estado = 'A' AND (empresa_id = @empId OR @empId <= 0)
               ORDER BY CASE WHEN es_central = 'S' THEN 0 ELSE 1 END, reloj_id ASC";
            cmd.Parameters.AddWithValue("@empId", empresaId);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
               relojes.Add(new RelojConfigInfo
               {
                  RelojId = Convert.ToInt32(r["reloj_id"]),
                  Nombre = r["nombre"]?.ToString()?.Trim() ?? "RELOJ BIOMÉTRICO",
                  RutaArchivo = r["ruta_archivo"]?.ToString()?.Trim() ?? ""
               });
            }
         }

         // En paralelo: un equipo apagado puede tardar varios segundos en responder por la red.
         System.Threading.Tasks.Parallel.ForEach(relojes, info =>
         {
            try
            {
               if (!string.IsNullOrWhiteSpace(info.RutaArchivo) && File.Exists(info.RutaArchivo))
               {
                  var fi = new FileInfo(info.RutaArchivo);
                  info.ArchivoExiste = true;
                  info.UltimaModificacion = fi.LastWriteTime;
                  info.TamanoBytes = fi.Length;
               }
            }
            catch (Exception)
            {
               info.ArchivoExiste = false;
            }
         });

         return relojes;
      }

      /// <summary>
      /// Lee las marcaciones del rango desde el .mdb de un reloj, sobre una copia temporal
      /// (no bloquea el ATT2000.ldb). Lanza una excepción si no se puede leer.
      /// </summary>
      private static List<MdbPunchRow> LeerMarcacionesReloj(RelojConfigInfo reloj, DateTime fechaDesde, DateTime fechaHasta)
      {
         if (string.IsNullOrWhiteSpace(reloj.RutaArchivo))
            throw new InvalidOperationException("No tiene ruta de archivo configurada en dbo.reloj.");
         if (!File.Exists(reloj.RutaArchivo))
            throw new FileNotFoundException($"No se encontró o no hay acceso al archivo: {reloj.RutaArchivo}");

         string uniqueTag = Guid.NewGuid().ToString("N");
         string tempMdbPath = Path.Combine(Path.GetTempPath(), $"erp_arco_att_{uniqueTag}.mdb");
         string tempJsonPath = Path.Combine(Path.GetTempPath(), $"erp_arco_att_{uniqueTag}.json");
         try
         {
            using (var sourceStream = new FileStream(reloj.RutaArchivo, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var destStream = new FileStream(tempMdbPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
               sourceStream.CopyTo(destStream);
            }

            // CHECKINOUT + USERINFO + Machines con PowerShell 32-bit (ODBC Microsoft Access Driver)
            return ExtraerMarcacionesMdbViaOdbc32(tempMdbPath, tempJsonPath, fechaDesde, fechaHasta);
         }
         finally
         {
            try { if (File.Exists(tempMdbPath)) File.Delete(tempMdbPath); } catch { }
            try { if (File.Exists(tempJsonPath)) File.Delete(tempJsonPath); } catch { }
         }
      }

      public static RelojEstadoSyncInfo ObtenerEstadoSync(string connStr, int empresaId)
      {
         var relojes = ObtenerRelojesActivos(connStr, empresaId);
         var estado = new RelojEstadoSyncInfo
         {
            TotalRelojes = relojes.Count,
            RelojesAccesibles = relojes.Count(x => x.ArchivoExiste),
            Detalle = string.Join("\n", relojes.Select(x => x.ArchivoExiste
               ? $"{x.Nombre}: archivo del {x.UltimaModificacion:dd/MM/yyyy HH:mm}{(x.ArchivoAntiguo ? " (SIN ACTUALIZAR)" : "")}"
               : $"{x.Nombre}: NO ACCESIBLE ({x.RutaArchivo})")),
            RelojesConAviso = relojes.Where(x => !x.ArchivoExiste || x.ArchivoAntiguo).Select(x => x.Nombre).ToList()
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

         try
         {
            var relojes = ObtenerRelojesActivos(connStr, empresaId);
            DateTime fHasta = DateTime.Today;
            DateTime fDesde = fHasta.AddDays(-Math.Abs(diasAtras));

            var lecturas = new List<(string Reloj, List<MdbPunchRow> Filas)>();
            var fallos = new List<string>();
            foreach (var reloj in relojes)
            {
               try { lecturas.Add((reloj.Nombre, LeerMarcacionesReloj(reloj, fDesde, fHasta))); }
               catch (Exception ex) { fallos.Add($"{reloj.Nombre}: {ex.Message}"); }
            }

            if (lecturas.Count == 0)
               return (false, "No se pudo leer ningún reloj. " + string.Join(" | ", fallos), items);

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

            var grouped = new Dictionary<string, (string Nombre, DateTime Ultima, int Cant, HashSet<string> Relojes)>(StringComparer.OrdinalIgnoreCase);
            foreach (var (nombreReloj, filas) in lecturas)
            {
               foreach (var row in filas)
               {
                  if (ResolverPersonalId(dniMap, row.ssn, row.badge) > 0) continue;

                  string doc = !string.IsNullOrWhiteSpace(row.ssn) ? row.ssn.Trim() : (row.badge ?? "").Trim();
                  if (string.IsNullOrWhiteSpace(doc)) continue;

                  string nom = (row.name ?? "").Trim();
                  DateTime.TryParse(row.checkTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt);

                  if (!grouped.TryGetValue(doc, out var cur))
                     cur = (nom, dt, 0, new HashSet<string>());
                  cur.Relojes.Add(nombreReloj);
                  grouped[doc] = (
                     string.IsNullOrWhiteSpace(cur.Nombre) || cur.Nombre == doc ? nom : cur.Nombre,
                     dt > cur.Ultima ? dt : cur.Ultima,
                     cur.Cant + 1,
                     cur.Relojes
                  );
               }
            }

            items = grouped.Select(kv => new RelojDniNoEmparejadoItem
            {
               Documento = kv.Key,
               NombreReloj = (string.IsNullOrWhiteSpace(kv.Value.Nombre) ? "-" : kv.Value.Nombre)
                  + $" ({string.Join(", ", kv.Value.Relojes.OrderBy(x => x))})",
               UltimaMarca = kv.Value.Ultima > DateTime.MinValue ? kv.Value.Ultima.ToString("dd/MM/yyyy HH:mm") : "-",
               CantidadMarcas = kv.Value.Cant
            }).OrderByDescending(x => x.CantidadMarcas).ThenBy(x => x.Documento).ToList();

            string aviso = fallos.Count == 0 ? "" : " No se pudo leer: " + string.Join(" | ", fallos);
            return (true, $"Consulta completada ({diasAtras} días, {lecturas.Count} de {relojes.Count} relojes)." + aviso, items);
         }
         catch (Exception ex)
         {
            return (false, "Error al consultar DNIs del reloj: " + ex.Message, items);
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

      /// <summary>
      /// Importa las marcaciones del rango desde TODOS los relojes activos y recalcula las horas.
      /// Si un reloj no se puede leer, se informa y se continúa con los demás.
      /// soloSimular = true hace todo dentro de la transacción y al final la revierte (para pruebas).
      /// </summary>
      public static RelojMdbSyncResult SincronizarDesdeMdb(
         string connStr,
         int empresaId,
         int usuarioId,
         DateTime fechaDesde,
         DateTime fechaHasta,
         bool soloSimular = false)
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

         try
         {
            var relojes = ObtenerRelojesActivos(connStr, empresaId);
            if (relojes.Count == 0)
            {
               result.Success = false;
               result.Message = "No hay relojes activos configurados en dbo.reloj.";
               return result;
            }

            // 1. Leer cada reloj antes de abrir la transacción (no bloquear tablas mientras se copia por red).
            var lecturas = new List<(RelojSyncDetalle Detalle, List<MdbPunchRow> Filas)>();
            foreach (var reloj in relojes)
            {
               var detalle = new RelojSyncDetalle
               {
                  RelojId = reloj.RelojId,
                  Nombre = reloj.Nombre,
                  RutaArchivo = reloj.RutaArchivo,
                  UltimaModArchivo = reloj.UltimaModificacion?.ToString("dd/MM/yyyy HH:mm") ?? "-",
                  ArchivoAntiguo = reloj.ArchivoAntiguo
               };
               result.Relojes.Add(detalle);

               try
               {
                  var filas = LeerMarcacionesReloj(reloj, result.FechaDesde, result.FechaHasta);
                  detalle.Leido = true;
                  detalle.TotalLeidas = filas.Count;
                  lecturas.Add((detalle, filas));
               }
               catch (Exception ex)
               {
                  detalle.Error = ex.Message;
               }
            }

            if (lecturas.Count == 0)
            {
               result.Success = false;
               result.Message = "No se pudo leer ningún reloj. " + string.Join(" | ", result.Relojes.Select(x => $"{x.Nombre}: {x.Error}"));
               return result;
            }

            result.RutaArchivo = string.Join(" ; ", lecturas.Select(x => x.Detalle.RutaArchivo));
            result.TotalLeidasMdb = lecturas.Sum(x => x.Filas.Count);
            var noLeidos = result.Relojes.Where(x => !x.Leido).Select(x => x.Nombre).ToList();
            string avisoFallos = noLeidos.Count == 0 ? "" : $" ATENCIÓN: no se pudo leer {string.Join(", ", noLeidos)}.";

            if (result.TotalLeidasMdb == 0)
            {
               result.Success = true;
               result.Message = $"Se leyeron {lecturas.Count} de {relojes.Count} relojes, pero no hay marcaciones entre {result.FechaDesde:dd/MM/yyyy} y {result.FechaHasta:dd/MM/yyyy}." + avisoFallos;
               return result;
            }

            // 2. Conectar a SQL Server, cruzar por DNI, insertar nuevas marcas en reloj_marca y ejecutar SP
            using var conn = new SqlConnection(connStr);
            conn.Open();

            // 2a. Mapa DNI -> personal_id (personal activo)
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

            var empleadosProcesados = new HashSet<int>();
            var noEncontradosSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var equiposSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            using (var tran = conn.BeginTransaction())
            {
               try
               {
                  // 2b. Marcas ya existentes en el rango (de cualquier reloj) para no duplicar
                  var existentes = new HashSet<string>();
                  using (var cmdEx = new SqlCommand(@"
                     SELECT personal_id, fecha_final
                     FROM dbo.reloj_marca
                     WHERE fecha >= @fDesde AND fecha <= @fHasta AND estado = 'A'", conn, tran))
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

                  foreach (var (detalle, filasMdb) in lecturas)
                  {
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
                           noEncontradosSet.Add((string.IsNullOrWhiteSpace(nomMostrar) || nomMostrar == docMostrar
                              ? $"DNI {docMostrar}"
                              : $"DNI {docMostrar} - {nomMostrar}") + $" ({detalle.Nombre})");
                           detalle.MarcasSinEmparejar++;
                           continue;
                        }

                        empleadosProcesados.Add(personalId);

                        string key = $"{personalId}|{checkDt:yyyy-MM-dd HH:mm:ss}";
                        if (existentes.Contains(key))
                        {
                           detalle.YaExistian++;
                           continue;
                        }

                        string obs = $"SYNC MDB - {alias}";
                        if (obs.Length > 100) obs = obs.Substring(0, 100);

                        pReloj.Value = detalle.RelojId;
                        pPersonal.Value = personalId;
                        pFecha.Value = checkDt.Date;
                        pFechaFinal.Value = checkDt;
                        pObserva.Value = obs;

                        cmdIns.ExecuteNonQuery();
                        existentes.Add(key);
                        detalle.Insertadas++;
                     }
                  }

                  // 3. Recalcular asistencia, tardanzas y horas extras (una sola vez, con todos los relojes ya cargados)
                  using (var cmdSync = new SqlCommand("dbo.sp_perso_marca_sincronizarMarcacion", conn, tran))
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

                  if (soloSimular) tran.Rollback();
                  else tran.Commit();
               }
               catch
               {
                  tran.Rollback();
                  throw;
               }
            }

            result.TotalInsertadas = result.Relojes.Sum(x => x.Insertadas);
            result.TotalYaExistian = result.Relojes.Sum(x => x.YaExistian);
            result.TotalEmpleadosProcesados = empleadosProcesados.Count;
            result.EquiposDetectados = equiposSet.OrderBy(x => x).ToList();
            result.NoEncontrados = noEncontradosSet.OrderBy(x => x).Take(50).ToList();
            result.Success = true;
            result.Message = $"Sincronización completada ({result.FechaDesde:dd/MM/yyyy} al {result.FechaHasta:dd/MM/yyyy}, {lecturas.Count} de {relojes.Count} relojes): " +
                             $"{result.TotalInsertadas} marcaciones nuevas insertadas, {result.TotalYaExistian} ya registradas, {empleadosProcesados.Count} empleados procesados." + avisoFallos;
         }
         catch (Exception ex)
         {
            result.Success = false;
            result.Message = "Error al sincronizar desde los relojes: " + ex.Message;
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
$ProgressPreference = 'SilentlyContinue'
try {{
$ruta = '{safeMdb}'
$intentos = @(
   @{{ Tipo = 'Odbc';  Cs = ""Driver={{Microsoft Access Driver (*.mdb, *.accdb)}};Dbq=$ruta;ReadOnly=1;"" }},
   @{{ Tipo = 'OleDb'; Cs = ""Provider=Microsoft.Jet.OLEDB.4.0;Data Source=$ruta;Mode=Read;"" }},
   @{{ Tipo = 'Odbc';  Cs = ""Driver={{Microsoft Access Driver (*.mdb)}};Dbq=$ruta;ReadOnly=1;"" }},
   @{{ Tipo = 'OleDb'; Cs = ""Provider=Microsoft.ACE.OLEDB.16.0;Data Source=$ruta;Mode=Read;"" }},
   @{{ Tipo = 'OleDb'; Cs = ""Provider=Microsoft.ACE.OLEDB.12.0;Data Source=$ruta;Mode=Read;"" }}
)
$conn = $null
$fallos = New-Object System.Collections.Generic.List[string]
foreach ($it in $intentos) {{
   try {{
      if ($it.Tipo -eq 'OleDb') {{ $c = New-Object System.Data.OleDb.OleDbConnection($it.Cs) }}
      else {{ $c = New-Object System.Data.Odbc.OdbcConnection($it.Cs) }}
      $c.Open()
      $conn = $c
      break
   }} catch {{
      $desc = ($it.Cs -replace '(Dbq|Data Source)=[^;]*;', '')
      $fallos.Add(""$($it.Tipo) [$desc]: $($_.Exception.Message)"")
   }}
}}
if ($null -eq $conn) {{
   throw ('No hay un driver de Access de 32 bits disponible en el servidor. Instale ""Microsoft Access Database Engine 2016 Redistributable"" (AccessDatabaseEngine.exe, version x86 / 32 bits). Intentos: ' + ($fallos -join ' | '))
}}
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
}} catch {{
   $msg = $_.Exception.Message
   if ($_.Exception.InnerException) {{ $msg = $msg + ' ' + $_.Exception.InnerException.Message }}
   [Console]::Error.WriteLine($msg)
   exit 1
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
            throw new InvalidOperationException($"Error leyendo ATT2000.MDB (32-bit): {LimpiarSalidaPowerShell(stderr)} {LimpiarSalidaPowerShell(stdout)}".Trim());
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

      private static string LimpiarSalidaPowerShell(string texto)
      {
         if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
         string t = texto.Trim();
         if (t.StartsWith("#< CLIXML"))
         {
            var partes = System.Text.RegularExpressions.Regex.Matches(t, "<S S=\"Error\">(.*?)</S>", System.Text.RegularExpressions.RegexOptions.Singleline)
               .Cast<System.Text.RegularExpressions.Match>()
               .Select(m => m.Groups[1].Value);
            t = string.Join(" ", partes);
         }
         t = System.Net.WebUtility.HtmlDecode(t)
            .Replace("_x000D_", string.Empty)
            .Replace("_x000A_", " ");
         return System.Text.RegularExpressions.Regex.Replace(t, @"\s+", " ").Trim();
      }
   }
}
