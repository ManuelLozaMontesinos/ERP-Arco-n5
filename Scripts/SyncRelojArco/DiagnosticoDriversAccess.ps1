# Diagnostico SOLO LECTURA de drivers de Access (32 bits) para la sincronizacion del reloj.
# No escribe en ninguna base de datos. Copia cada MDB a %TEMP%, lo lee y borra la copia.
#
# Uso (en el servidor de produccion):
#   C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\DiagnosticoDriversAccess.ps1 -Rutas '\\192.168.1.2\StarSoft GE\datareloj\ATT2000.MDB','\\surge01\ZKTeco\ATT2000.MDB'
# Si se lanza con el PowerShell normal (64 bits) se relanza solo en 32 bits.

param(
   [string[]]$Rutas = @()
)

if ([IntPtr]::Size -ne 4) {
   $ps32 = Join-Path $env:WINDIR 'SysWOW64\WindowsPowerShell\v1.0\powershell.exe'
   Write-Host "Relanzando en PowerShell de 32 bits: $ps32"
   $args32 = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $PSCommandPath)
   if ($Rutas.Count -gt 0) { $args32 += '-Rutas'; $args32 += ($Rutas -join ',') }
   & $ps32 @args32
   exit $LASTEXITCODE
}
if ($Rutas.Count -eq 1 -and $Rutas[0] -like '*,*') { $Rutas = $Rutas[0] -split ',' }

Write-Host "=== Equipo: $env:COMPUTERNAME | Usuario: $([Security.Principal.WindowsIdentity]::GetCurrent().Name) | Proceso: $([IntPtr]::Size * 8)-bit"

Write-Host "`n=== Proveedores OLE DB registrados (32 bits)"
try {
   $tabla = (New-Object System.Data.OleDb.OleDbEnumerator).GetElements()
   $tabla | Where-Object { $_.SOURCES_NAME -match 'Jet|ACE' } | ForEach-Object { Write-Host "  $($_.SOURCES_NAME)" }
} catch { Write-Host "  No se pudo enumerar: $($_.Exception.Message)" }

Write-Host "`n=== Drivers ODBC de 32 bits con 'Access'"
try {
   $odbc = Get-ItemProperty 'HKLM:\SOFTWARE\WOW6432Node\ODBC\ODBCINST.INI\ODBC Drivers' -ErrorAction Stop
   $odbc.PSObject.Properties | Where-Object { $_.Name -match 'Access' } | ForEach-Object { Write-Host "  $($_.Name) = $($_.Value)" }
} catch { Write-Host "  No se pudo leer el registro: $($_.Exception.Message)" }

if ($Rutas.Count -eq 0) {
   Write-Host "`n(No se indicaron rutas -Rutas; solo se listaron drivers.)"
   exit 0
}

foreach ($ruta in $Rutas) {
   Write-Host "`n=== $ruta"
   if (-not (Test-Path -LiteralPath $ruta)) { Write-Host "  NO ACCESIBLE para este usuario (revise permisos de la carpeta compartida)"; continue }
   $copia = Join-Path ([IO.Path]::GetTempPath()) ("diag_reloj_{0}.mdb" -f ([Guid]::NewGuid().ToString('N')))
   try {
      $src = [IO.File]::Open($ruta, 'Open', 'Read', 'ReadWrite')
      $dst = [IO.File]::Create($copia)
      try { $src.CopyTo($dst) } finally { $dst.Close(); $src.Close() }
      Write-Host "  Copia OK -> $copia"
   } catch { Write-Host "  No se pudo copiar: $($_.Exception.Message)"; continue }

   $intentos = @(
      @{ Tipo = 'Odbc';  Cs = "Driver={Microsoft Access Driver (*.mdb, *.accdb)};Dbq=$copia;ReadOnly=1;" },
      @{ Tipo = 'OleDb'; Cs = "Provider=Microsoft.Jet.OLEDB.4.0;Data Source=$copia;Mode=Read;" },
      @{ Tipo = 'Odbc';  Cs = "Driver={Microsoft Access Driver (*.mdb)};Dbq=$copia;ReadOnly=1;" },
      @{ Tipo = 'OleDb'; Cs = "Provider=Microsoft.ACE.OLEDB.16.0;Data Source=$copia;Mode=Read;" },
      @{ Tipo = 'OleDb'; Cs = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=$copia;Mode=Read;" }
   )
   foreach ($it in $intentos) {
      $desc = ($it.Cs -replace '(Dbq|Data Source)=[^;]*;', '')
      try {
         if ($it.Tipo -eq 'OleDb') { $c = New-Object System.Data.OleDb.OleDbConnection($it.Cs) }
         else { $c = New-Object System.Data.Odbc.OdbcConnection($it.Cs) }
         $c.Open()
         $cmd = $c.CreateCommand(); $cmd.CommandText = 'SELECT COUNT(*) FROM CHECKINOUT'
         $n = $cmd.ExecuteScalar(); $c.Close()
         Write-Host "  OK    $($it.Tipo) [$desc] -> CHECKINOUT=$n"
      } catch {
         Write-Host "  FALLA $($it.Tipo) [$desc] -> $($_.Exception.Message)"
      }
   }
   Remove-Item -LiteralPath $copia -Force -ErrorAction SilentlyContinue
}
