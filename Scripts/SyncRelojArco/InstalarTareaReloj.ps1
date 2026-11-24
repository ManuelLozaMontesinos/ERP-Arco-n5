<#
.SYNOPSIS
   Registra o actualiza la Tarea Programada de Windows para sincronizar
   marcaciones desde ATT2000.MDB hacia esderp_v6 a las 08:00 AM y 12:00 PM.
.EXAMPLE
   # Instalacion local (pruebas en esta PC, usuario actual):
   .\InstalarTareaReloj.ps1

   # Instalacion en servidor de produccion:
   .\InstalarTareaReloj.ps1 -SqlServer "SERVIDOR_SQL" -Database "esderp_v6" -DiasAtras 7

   # Desinstalar tarea:
   .\InstalarTareaReloj.ps1 -Desinstalar
#>
param(
   [string]$TaskName        = "ERP-Arco_SyncRelojMarcaciones",
   [string]$SqlServer       = "localhost",
   [string]$Database        = "esderp_v6",
   [int]$DiasAtras          = 7,
   [string]$MdbPath         = "",
   [string[]]$HorasDiarias  = @("08:00", "12:00"),
   [switch]$Desinstalar
)

$ErrorActionPreference = "Stop"

if ($Desinstalar) {
   if (Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue) {
      Unregister-ScheduledTask -TaskName $TaskName -Confirm:$false
      Write-Host "[OK] Tarea '$TaskName' eliminada correctamente." -ForegroundColor Green
   } else {
      Write-Host "[INFO] La tarea '$TaskName' no existe." -ForegroundColor Yellow
   }
   exit 0
}

$scriptPath = Join-Path $PSScriptRoot "SincronizarRelojMdb.ps1"
if (-not (Test-Path -LiteralPath $scriptPath)) {
   throw "No se encontro el script principal en: $scriptPath"
}

$ps32 = Join-Path $env:WINDIR "SysWOW64\WindowsPowerShell\v1.0\powershell.exe"
if (-not (Test-Path $ps32)) { $ps32 = "powershell.exe" }

$argStr = "-NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$scriptPath`" -SqlServer `"$SqlServer`" -Database `"$Database`" -DiasAtras $DiasAtras -Internal32Bit"
if (-not [string]::IsNullOrWhiteSpace($MdbPath)) {
   $argStr += " -MdbPath `"$MdbPath`""
}

$action = New-ScheduledTaskAction -Execute $ps32 -Argument $argStr -WorkingDirectory $PSScriptRoot

$triggers = @()
foreach ($h in $HorasDiarias) {
   $triggers += New-ScheduledTaskTrigger -Daily -At $h
}

$settings = New-ScheduledTaskSettingsSet `
   -AllowStartIfOnBatteries `
   -DontStopIfGoingOnBatteries `
   -StartWhenAvailable `
   -MultipleInstances IgnoreNew `
   -ExecutionTimeLimit (New-TimeSpan -Minutes 15)

$principal = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType Interactive -RunLevel Limited

Register-ScheduledTask `
   -TaskName $TaskName `
   -Action $action `
   -Trigger $triggers `
   -Settings $settings `
   -Principal $principal `
   -Description "Sincronizacion automatica de marcaciones ZKTeco (ATT2000.MDB) hacia ERP-Arco (esderp_v6). Horarios: $($HorasDiarias -join ', ')." `
   -Force | Out-Null

Write-Host "[OK] Tarea programada '$TaskName' registrada exitosamente." -ForegroundColor Green
Write-Host "     Horarios diarios : $($HorasDiarias -join ' y ')"
Write-Host "     Script           : $scriptPath"
Write-Host "     SQL Server / BD  : $SqlServer / $Database"
Write-Host "     Logs             : C:\Logs\SyncRelojArco\"
Get-ScheduledTask -TaskName $TaskName | Get-ScheduledTaskInfo | Format-List TaskName, NextRunTime, LastRunTime, LastTaskResult
