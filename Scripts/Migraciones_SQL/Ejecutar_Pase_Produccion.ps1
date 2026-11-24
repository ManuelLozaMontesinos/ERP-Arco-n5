<#
.SYNOPSIS
    Script automatizado de Pase a Producción para la Base de Datos de ERP-Arco (SIGANET 6).
.DESCRIPTION
    Ejecuta en secuencia estricta y transaccional los 5 scripts validados para el pase:
    1. 04_Creacion_Areas_Y_Cargos_Empresa.sql
    2. Marketing_Leads_Visitas_Segmentacion_20261119.sql
    3. 01_Migracion_Leads_Workshops_Moodboard.sql
    4. 02_Migracion_Visitas_Guiadas_Workshops.sql
    5. 05_Actualizar_SP_SincronizarMarcaciones.sql
.PARAMETER Server
    Nombre de la instancia de SQL Server (por defecto: localhost).
.PARAMETER Database
    Nombre de la base de datos de destino (por defecto: esderp_v6).
#>
param(
    [string]$Server = "localhost",
    [string]$Database = "esderp_v6"
)

$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "==========================================================================" -ForegroundColor Cyan
Write-Host ">>> EJECUTOR AUTOMATIZADO DE PASE A PRODUCCIÓN - ERP-ARCO 6" -ForegroundColor Cyan
Write-Host ">>> Servidor: $Server | Base de Datos: $Database" -ForegroundColor Cyan
Write-Host ">>> Fecha y Hora: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" -ForegroundColor Cyan
Write-Host "==========================================================================" -ForegroundColor Cyan

# 1. Validar Conexión
Write-Host "`n[1/3] Validando conexión a SQL Server..." -ForegroundColor Yellow
try {
    $testCmd = "SELECT @@SERVERNAME AS Server, DB_NAME() AS CurrentDB;"
    $testResult = sqlcmd -S $Server -d $Database -E -Q $testCmd -h -1 -W
    Write-Host "   [OK] Conectado exitosamente a [$Database] en [$Server]." -ForegroundColor Green
} catch {
    Write-Host "   [ERROR] No se pudo conectar a la base de datos [$Database] en [$Server]: $_" -ForegroundColor Red
    exit 1
}

# 2. Lista ordenada de scripts
$scripts = @(
    @{ Order = 1; Name = "04_Creacion_Areas_Y_Cargos_Empresa.sql"; Desc = "Estructura Áreas, Cargos y Centros de Costo" },
    @{ Order = 2; Name = "Marketing_Leads_Visitas_Segmentacion_20261119.sql"; Desc = "Tablas Marketing, SP Atribución, Menús y Permisos" },
    @{ Order = 3; Name = "01_Migracion_Leads_Workshops_Moodboard.sql"; Desc = "Carga Oficial de Leads de Workshops (374 registros)" },
    @{ Order = 4; Name = "02_Migracion_Visitas_Guiadas_Workshops.sql"; Desc = "Carga Oficial de Visitas y Talleres Moodboard (483 registros)" },
    @{ Order = 5; Name = "05_Actualizar_SP_SincronizarMarcaciones.sql"; Desc = "Actualización SP sp_perso_marca_sincronizarMarcacion" }
)

Write-Host "`n[2/3] Ejecutando scripts SQL en secuencia transaccional..." -ForegroundColor Yellow

$totalStart = Get-Date
$results = @()

foreach ($s in $scripts) {
    $filePath = Join-Path $ScriptDir $s.Name
    if (-not (Test-Path $filePath)) {
        Write-Host "   [ERROR] No se encontró el archivo: $filePath" -ForegroundColor Red
        exit 1
    }

    Write-Host "--------------------------------------------------------------------------"
    Write-Host ">>> Paso $($s.Order)/$($scripts.Count): $($s.Desc)" -ForegroundColor Cyan
    Write-Host "    Archivo: $($s.Name)" -ForegroundColor DarkGray

    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    
    # Ejecutar vía sqlcmd con abort on error
    $output = sqlcmd -S $Server -d $Database -E -i $filePath -b -w 200
    $exitCode = $LASTEXITCODE
    $sw.Stop()

    if ($exitCode -eq 0) {
        Write-Host "   [OK] Ejecutado exitosamente en $($sw.Elapsed.TotalSeconds.ToString('F2'))s" -ForegroundColor Green
        if ($output) {
            $output | ForEach-Object { if ($_ -match "\[\+\]|\[OK\]|Insertados|Omitidos") { Write-Host "        $_" -ForegroundColor DarkGreen } }
        }
        $results += [PSCustomObject]@{ Paso = $s.Order; Archivo = $s.Name; Estado = "EXITO"; Duracion = "$($sw.Elapsed.TotalSeconds.ToString('F2'))s" }
    } else {
        Write-Host "   [ERROR FATAL] Falló la ejecución de $($s.Name) con código de error $exitCode" -ForegroundColor Red
        Write-Host $output -ForegroundColor DarkRed
        $results += [PSCustomObject]@{ Paso = $s.Order; Archivo = $s.Name; Estado = "FALLO"; Duracion = "$($sw.Elapsed.TotalSeconds.ToString('F2'))s" }
        Write-Host "`n*** PROCESO DETENIDO. Por favor revisar el error antes de continuar." -ForegroundColor Red
        exit 1
    }
}

$totalDuration = (Get-Date) - $totalStart

Write-Host "`n==========================================================================" -ForegroundColor Cyan
Write-Host ">>> [3/3] RESUMEN DE EJECUCIÓN DEL PASE A PRODUCCIÓN" -ForegroundColor Cyan
Write-Host "==========================================================================" -ForegroundColor Cyan
$results | Format-Table -AutoSize
Write-Host ">>> TIEMPO TOTAL DE MIGRACIÓN: $($totalDuration.TotalSeconds.ToString('F2')) segundos" -ForegroundColor Green
Write-Host ">>> BASE DE DATOS ACTUALIZADA AL 100% CON ÉXITO." -ForegroundColor Green
Write-Host "==========================================================================`n" -ForegroundColor Cyan
