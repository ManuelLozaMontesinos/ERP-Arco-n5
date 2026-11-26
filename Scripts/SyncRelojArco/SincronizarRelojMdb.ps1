<#
.SYNOPSIS
   Sincroniza marcaciones desde ATT2000.MDB (ZKTeco) hacia SQL Server (esderp_v6)
   e invoca dbo.sp_perso_marca_sincronizarMarcacion.
.DESCRIPTION
   - Se relanza automaticamente en PowerShell 32-bit (SysWOW64) si corre en 64-bit,
     para garantizar compatibilidad con Microsoft Access Driver (*.mdb, *.accdb) 32-bit.
   - Copia ATT2000.MDB a un archivo temporal en modo compartido (FileShare.ReadWrite)
     para NO bloquear ni interferir con ATT2000.ldb / RRHH / StarSoft.
   - Evita duplicados en dbo.reloj_marca y escribe log diario en C:\Logs\SyncRelojArco.
#>
param(
   [string]$SqlServer       = "localhost",
   [string]$Database        = "esderp_v6",
   [string]$SqlUser         = "",
   [string]$SqlPassword     = "",
   [int]$EmpresaId          = 1,
   [int]$UsuarioAccionId    = 1,
   [int]$DiasAtras          = 7,
   [string]$MdbPath         = "",
   [string]$LogDir          = "C:\Logs\SyncRelojArco",
   [switch]$Internal32Bit
)

$ErrorActionPreference = "Stop"

# Si se ejecuta en 64-bit, relanzar en PowerShell 32-bit (SysWOW64) para usar driver ODBC Access 32-bit
if ([IntPtr]::Size -eq 8 -and -not $Internal32Bit) {
   $ps32 = Join-Path $env:WINDIR "SysWOW64\WindowsPowerShell\v1.0\powershell.exe"
   if (Test-Path $ps32) {
      $argsList = @(
         "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass",
         "-File", "`"$PSCommandPath`"",
         "-SqlServer", "`"$SqlServer`"",
         "-Database", "`"$Database`"",
         "-EmpresaId", $EmpresaId,
         "-UsuarioAccionId", $UsuarioAccionId,
         "-DiasAtras", $DiasAtras,
         "-LogDir", "`"$LogDir`"",
         "-Internal32Bit"
      )
      if (-not [string]::IsNullOrWhiteSpace($SqlUser))     { $argsList += @("-SqlUser", "`"$SqlUser`"") }
      if (-not [string]::IsNullOrWhiteSpace($SqlPassword)) { $argsList += @("-SqlPassword", "`"$SqlPassword`"") }
      if (-not [string]::IsNullOrWhiteSpace($MdbPath))     { $argsList += @("-MdbPath", "`"$MdbPath`"") }

      & $ps32 @argsList
      exit $LASTEXITCODE
   }
}

# Preparar archivo de log diario
if (-not (Test-Path $LogDir)) {
   New-Item -ItemType Directory -Path $LogDir -Force | Out-Null
}
$logFile = Join-Path $LogDir ("sync_{0:yyyyMMdd}.log" -f (Get-Date))

function Write-Log {
   param([string]$Level, [string]$Message)
   $line = "[{0:yyyy-MM-dd HH:mm:ss}] [{1}] {2}" -f (Get-Date), $Level, $Message
   Add-Content -Path $logFile -Value $line -Encoding UTF8
   Write-Host $line
}

$tempMdb = $null
$sqlConn = $null
$mdbConn = $null

try {
   Write-Log "INFO" "===== INICIO SINCRONIZACION RELOJ BIOMETRICO (ATT2000.MDB) ====="
   Write-Log "INFO" "SQL: $SqlServer / BD: $Database | EmpresaId: $EmpresaId | DiasAtras: $DiasAtras | Proceso: $([IntPtr]::Size * 8)-bit"

   # 1. Conectar a SQL Server
   if ([string]::IsNullOrWhiteSpace($SqlUser)) {
      $sqlCs = "Server=$SqlServer;Database=$Database;Integrated Security=True;TrustServerCertificate=True;"
   } else {
      $sqlCs = "Server=$SqlServer;Database=$Database;User Id=$SqlUser;Password=$SqlPassword;TrustServerCertificate=True;"
   }
   $sqlConn = New-Object System.Data.SqlClient.SqlConnection($sqlCs)
   $sqlConn.Open()

   # 2. Resolver ruta del archivo MDB y reloj_id desde dbo.reloj
   $relojId = 1
   $rutaConfig = $MdbPath
   $cmdReloj = $sqlConn.CreateCommand()
   $cmdReloj.CommandText = @"
SELECT TOP 1 reloj_id, nombre, ruta_archivo
FROM dbo.reloj
WHERE estado = 'A' AND (empresa_id = @empId OR @empId <= 0)
ORDER BY CASE WHEN es_central = 'S' THEN 0 ELSE 1 END, reloj_id ASC
"@
   [void]$cmdReloj.Parameters.AddWithValue("@empId", $EmpresaId)
   $rReloj = $cmdReloj.ExecuteReader()
   if ($rReloj.Read()) {
      $relojId = [int]$rReloj["reloj_id"]
      $relojNombre = "$($rReloj['nombre'])".Trim()
      if ([string]::IsNullOrWhiteSpace($rutaConfig)) {
         $rutaConfig = "$($rReloj['ruta_archivo'])".Trim()
      }
      Write-Log "INFO" "Reloj activo: ID=$relojId ($relojNombre) | Ruta: $rutaConfig"
   }
   $rReloj.Close()

   if ([string]::IsNullOrWhiteSpace($rutaConfig)) {
      throw "No existe una ruta de ATT2000.MDB configurada en dbo.reloj ni enviada por parametro -MdbPath."
   }
   if (-not (Test-Path -LiteralPath $rutaConfig)) {
      throw "No se encontro o no hay acceso de lectura al archivo: $rutaConfig"
   }

   # 3. Copiar ATT2000.MDB a %TEMP% en modo compartido (NO bloquea ATT2000.ldb)
   $tempMdb = Join-Path ([System.IO.Path]::GetTempPath()) ("erp_arco_sync_{0}.mdb" -f ([Guid]::NewGuid().ToString("N")))
   $srcFs = [System.IO.File]::Open($rutaConfig, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, ([System.IO.FileShare]::ReadWrite -bor [System.IO.FileShare]::Delete))
   try {
      $dstFs = [System.IO.File]::Create($tempMdb)
      try {
         $srcFs.CopyTo($dstFs)
      } finally {
         $dstFs.Close()
      }
   } finally {
      $srcFs.Close()
   }
   Write-Log "INFO" "Copia temporal creada sin bloqueo: $tempMdb"

   # 4. Rango de fechas a sincronizar
   $fechaHasta = (Get-Date).Date
   $fechaDesde = $fechaHasta.AddDays(-[Math]::Abs($DiasAtras))
   $fDesdeJet = $fechaDesde.ToString("yyyy-MM-dd 00:00:00")
   $fHastaJet = $fechaHasta.ToString("yyyy-MM-dd 23:59:59")
   Write-Log "INFO" "Rango de consulta: $($fechaDesde.ToString('dd/MM/yyyy')) al $($fechaHasta.ToString('dd/MM/yyyy'))"

   # 5. Leer CHECKINOUT + USERINFO + Machines desde la copia temporal MDB
   #    Se prueban varios proveedores de Access de 32 bits (el primero que abra se usa)
   $intentosMdb = @(
      @{ Tipo = 'Odbc';  Cs = "Driver={Microsoft Access Driver (*.mdb, *.accdb)};Dbq=$tempMdb;ReadOnly=1;" },
      @{ Tipo = 'OleDb'; Cs = "Provider=Microsoft.Jet.OLEDB.4.0;Data Source=$tempMdb;Mode=Read;" },
      @{ Tipo = 'Odbc';  Cs = "Driver={Microsoft Access Driver (*.mdb)};Dbq=$tempMdb;ReadOnly=1;" },
      @{ Tipo = 'OleDb'; Cs = "Provider=Microsoft.ACE.OLEDB.16.0;Data Source=$tempMdb;Mode=Read;" },
      @{ Tipo = 'OleDb'; Cs = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=$tempMdb;Mode=Read;" }
   )
   $fallosMdb = New-Object System.Collections.Generic.List[string]
   foreach ($it in $intentosMdb) {
      $desc = ($it.Cs -replace '(Dbq|Data Source)=[^;]*;', '')
      try {
         if ($it.Tipo -eq 'OleDb') { $c = New-Object System.Data.OleDb.OleDbConnection($it.Cs) }
         else { $c = New-Object System.Data.Odbc.OdbcConnection($it.Cs) }
         $c.Open()
         $mdbConn = $c
         Write-Log "INFO" "MDB abierto con proveedor: $($it.Tipo) [$desc]"
         break
      } catch {
         $fallosMdb.Add("$($it.Tipo) [$desc]: $($_.Exception.Message)")
      }
   }
   if ($null -eq $mdbConn) {
      throw ('No hay un driver de Access de 32 bits disponible en el servidor. Instale "Microsoft Access Database Engine 2016 Redistributable" (AccessDatabaseEngine.exe, version x86 / 32 bits). Intentos: ' + ($fallosMdb -join ' | '))
   }

   $machinesMap = @{}
   try {
      $cmdM = $mdbConn.CreateCommand()
      $cmdM.CommandText = "SELECT MachineNumber, MachineAlias FROM Machines"
      $rM = $cmdM.ExecuteReader()
      while ($rM.Read()) {
         $num = if ($rM.IsDBNull(0)) { "" } else { $rM.GetValue(0).ToString().Trim() }
         $ali = if ($rM.IsDBNull(1)) { "" } else { $rM.GetValue(1).ToString().Trim() }
         if ($num -ne "") { $machinesMap[$num] = $ali }
      }
      $rM.Close()
   } catch {
      Write-Log "WARN" "No se pudo leer tabla Machines: $($_.Exception.Message)"
   }

   $cmdChk = $mdbConn.CreateCommand()
   $cmdChk.CommandText = "SELECT u.Badgenumber, u.SSN, u.Name, c.CHECKTIME, c.SENSORID FROM CHECKINOUT c INNER JOIN USERINFO u ON c.USERID = u.USERID WHERE c.CHECKTIME >= #$fDesdeJet# AND c.CHECKTIME <= #$fHastaJet# ORDER BY c.CHECKTIME ASC"
   $rChk = $cmdChk.ExecuteReader()
   $filas = New-Object System.Collections.Generic.List[object]
   while ($rChk.Read()) {
      if ($rChk.IsDBNull(3)) { continue }
      $badge = if ($rChk.IsDBNull(0)) { "" } else { $rChk.GetValue(0).ToString().Trim() }
      $ssn   = if ($rChk.IsDBNull(1)) { "" } else { $rChk.GetValue(1).ToString().Trim() }
      $name  = if ($rChk.IsDBNull(2)) { "" } else { $rChk.GetValue(2).ToString().Trim() }
      $dt    = [DateTime]$rChk.GetValue(3)
      $sid   = if ($rChk.IsDBNull(4)) { "" } else { $rChk.GetValue(4).ToString().Trim() }
      $alias = if ($machinesMap.ContainsKey($sid)) { $machinesMap[$sid] } elseif ($sid -ne "") { "SENSOR $sid" } else { "RELOJ" }
      $filas.Add([PSCustomObject]@{ Badge=$badge; Ssn=$ssn; Name=$name; CheckTime=$dt; Alias=$alias })
   }
   $rChk.Close()
   $mdbConn.Close()
   $mdbConn = $null

   Write-Log "INFO" "Marcaciones leidas desde ATT2000.MDB: $($filas.Count)"

   if ($filas.Count -eq 0) {
      Write-Log "INFO" "Sin marcaciones en el rango indicado. Finalizado."
      exit 0
   }

   # 6. Cargar mapa DNI -> personal_id (personal activo)
   $dniMap = @{}
   $cmdPers = $sqlConn.CreateCommand()
   $cmdPers.CommandText = "SELECT p.personal_id, pr.num_doc_iden FROM dbo.personal p INNER JOIN dbo.proveedor pr ON p.proveedor_id = pr.proveedor_id WHERE p.estado = 'A'"
   $rPers = $cmdPers.ExecuteReader()
   while ($rPers.Read()) {
      $persId = $rPers.GetInt32(0)
      $dni = if ($rPers.IsDBNull(1)) { "" } else { $rPers.GetString(1).Trim() }
      if ($dni -eq "") { continue }
      $clean = $dni.TrimStart('0')
      $norm8 = $clean.PadLeft(8, '0')
      $dniMap[$dni] = $persId
      if ($clean -ne "") { $dniMap[$clean] = $persId }
      $dniMap[$norm8] = $persId
   }
   $rPers.Close()

   # 7. Cargar existentes en dbo.reloj_marca en el rango para evitar duplicados
   $existentes = New-Object 'System.Collections.Generic.HashSet[string]'
   $cmdEx = $sqlConn.CreateCommand()
   $cmdEx.CommandText = "SELECT personal_id, fecha_final FROM dbo.reloj_marca WHERE fecha >= @fDesde AND fecha <= @fHasta AND estado = 'A'"
   [void]$cmdEx.Parameters.AddWithValue("@fDesde", $fechaDesde)
   [void]$cmdEx.Parameters.AddWithValue("@fHasta", $fechaHasta)
   $rEx = $cmdEx.ExecuteReader()
   while ($rEx.Read()) {
      $k = "{0}|{1:yyyy-MM-dd HH:mm:ss}" -f $rEx.GetInt32(0), $rEx.GetDateTime(1)
      [void]$existentes.Add($k)
   }
   $rEx.Close()

   # 8. Insertar nuevas marcaciones en transaccion
   $empleadosSet = New-Object 'System.Collections.Generic.HashSet[int]'
   $noEncontrados = New-Object 'System.Collections.Generic.HashSet[string]'
   $insertadas = 0
   $yaExistian = 0

   $tran = $sqlConn.BeginTransaction()
   try {
      $cmdIns = $sqlConn.CreateCommand()
      $cmdIns.Transaction = $tran
      $cmdIns.CommandText = @"
INSERT INTO dbo.reloj_marca
   (reloj_marca_id, reloj_id, personal_id, fecha, fecha_orig, fecha_final, observa, estado)
VALUES
   (NEXT VALUE FOR dbo.reloj_marca_seq, @relojId, @personalId, @fecha, @fechaFinal, @fechaFinal, @observa, 'A');
"@
      $pReloj      = $cmdIns.Parameters.Add("@relojId", [System.Data.SqlDbType]::Int)
      $pPersonal   = $cmdIns.Parameters.Add("@personalId", [System.Data.SqlDbType]::Int)
      $pFecha      = $cmdIns.Parameters.Add("@fecha", [System.Data.SqlDbType]::DateTime)
      $pFechaFinal = $cmdIns.Parameters.Add("@fechaFinal", [System.Data.SqlDbType]::DateTime)
      $pObserva    = $cmdIns.Parameters.Add("@observa", [System.Data.SqlDbType]::VarChar, 100)

      foreach ($f in $filas) {
         $persId = 0
         foreach ($cand in @($f.Ssn, $f.Badge)) {
            if ([string]::IsNullOrWhiteSpace($cand)) { continue }
            $d = $cand.Trim()
            if ($dniMap.ContainsKey($d)) { $persId = $dniMap[$d]; break }
            $c = $d.TrimStart('0')
            if ($c -ne "" -and $dniMap.ContainsKey($c)) { $persId = $dniMap[$c]; break }
            $n8 = $c.PadLeft(8, '0')
            if ($dniMap.ContainsKey($n8)) { $persId = $dniMap[$n8]; break }
         }

         if ($persId -le 0) {
            $docM = if ($f.Ssn -ne "") { $f.Ssn } else { $f.Badge }
            [void]$noEncontrados.Add("DNI $docM - $($f.Name)")
            continue
         }

         [void]$empleadosSet.Add($persId)
         $key = "{0}|{1:yyyy-MM-dd HH:mm:ss}" -f $persId, $f.CheckTime
         if ($existentes.Contains($key)) {
            $yaExistian++
            continue
         }

         $obs = "SYNC MDB - $($f.Alias)"
         if ($obs.Length -gt 100) { $obs = $obs.Substring(0, 100) }

         $pReloj.Value      = $relojId
         $pPersonal.Value   = $persId
         $pFecha.Value      = $f.CheckTime.Date
         $pFechaFinal.Value = $f.CheckTime
         $pObserva.Value    = $obs
         [void]$cmdIns.ExecuteNonQuery()

         [void]$existentes.Add($key)
         $insertadas++
      }

      $tran.Commit()
   } catch {
      $tran.Rollback()
      throw
   }

   # 9. Ejecutar SP de sincronizacion de asistencia y horas
   $cmdSync = $sqlConn.CreateCommand()
   $cmdSync.CommandType = [System.Data.CommandType]::StoredProcedure
   $cmdSync.CommandText = "dbo.sp_perso_marca_sincronizarMarcacion"
   $cmdSync.CommandTimeout = 180
   [void]$cmdSync.Parameters.AddWithValue("@empresaId", $EmpresaId)
   [void]$cmdSync.Parameters.AddWithValue("@personalId", 0)
   [void]$cmdSync.Parameters.AddWithValue("@fechaDesde", $fechaDesde)
   [void]$cmdSync.Parameters.AddWithValue("@fechaHasta", $fechaHasta.AddHours(23).AddMinutes(59).AddSeconds(59))
   [void]$cmdSync.Parameters.AddWithValue("@usuarioAccionId", $UsuarioAccionId)
   [void]$cmdSync.ExecuteNonQuery()

   Write-Log "INFO" "EXITO: Insertadas=$insertadas | YaExistian=$yaExistian | Empleados=$($empleadosSet.Count) | NoEncontrados=$($noEncontrados.Count)"
   if ($noEncontrados.Count -gt 0) {
      Write-Log "WARN" ("DNIs no encontrados en dbo.personal: " + (($noEncontrados | Sort-Object) -join "; "))
   }
   Write-Log "INFO" "===== FIN SINCRONIZACION ====="
   exit 0
}
catch {
   Write-Log "ERROR" $_.Exception.Message
   exit 1
}
finally {
   if ($mdbConn) { try { $mdbConn.Close() } catch {} }
   if ($sqlConn) { try { $sqlConn.Close() } catch {} }
   if ($tempMdb -and (Test-Path -LiteralPath $tempMdb)) {
      try { Remove-Item -LiteralPath $tempMdb -Force } catch {}
   }
}
