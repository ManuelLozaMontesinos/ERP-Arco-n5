param (
    [string]$Server = "localhost",
    [string]$Database = "esderp_v6_prod"
)

Write-Host "==========================================================================" -ForegroundColor Cyan
Write-Host " ERP-ARCO v6 - EJECUTOR DE MIGRACIÓN PARA BASE DE DATOS DE PRODUCCIÓN   " -ForegroundColor Cyan
Write-Host "==========================================================================" -ForegroundColor Cyan
Write-Host " Servidor Destino : $Server" -ForegroundColor Yellow
Write-Host " Base de Datos    : $Database" -ForegroundColor Yellow
Write-Host " Fecha y Hora     : $(Get-Date -Format 'dd/MM/yyyy HH:mm:ss')" -ForegroundColor Yellow
Write-Host "==========================================================================" -ForegroundColor Cyan

# 1. Verificar Conexión
Add-Type -AssemblyName System.Data
$connStr = "Server=$Server;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)

try {
    $conn.Open()
    Write-Host "[OK] Conexión establecida exitosamente con [$Server].[$Database]" -ForegroundColor Green
    $conn.Close()
} catch {
    Write-Error "Error de conexión a la base de datos: $_"
    exit 1
}

# 2. Backup previo de Procedimientos Almacenados en Producción
$backupFile = "Backup_SPs_Produccion_PrevioMigracion_$(Get-Date -Format 'yyyyMMdd_HHmmss').sql"
Write-Host ""
Write-Host "[1/3] Generando backup de seguridad de procedimientos almacenados..." -ForegroundColor Cyan

$procNames = @(
    "sp_pedido_co_buscarPor",
    "sp_orden_co_buscarPor",
    "sp_orden_c_comp_buscarPor",
    "sp_mov_almacen_buscarPorEmpresa",
    "sp_mov_almacen_buscarPor",
    "sp_guia_remision_buscarPor",
    "sp_mov_reclasi_buscarPor",
    "sp_cotiza_buscarPor",
    "sp_cotiza_autoriza_buscarPor",
    "sp_comprobante_buscarPor",
    "sp_comprobante_buscarPorEmpresaSede",
    "sp_comprob_autoriza_buscarPor",
    "sp_comprobante_buscarDespacho",
    "sp_orden_pro_buscarPor",
    "sp_nota_credito_buscarPor",
    "sp_perso_sol_acc_buscarPor",
    "sp_plan_p_hora_actualizarDesdeMarcacion"
)

try {
    $conn.Open()
    $sb = [System.Text.StringBuilder]::new()
    $sb.AppendLine("-- BACKUP PREVIO A MIGRACION - $Database - $(Get-Date)") | Out-Null
    $sb.AppendLine("USE [$Database];`r`nGO") | Out-Null

    foreach ($p in $procNames) {
        $cmd = $conn.CreateCommand()
        $cmd.CommandText = "SELECT OBJECT_DEFINITION(OBJECT_ID('$p'))"
        $def = [string]$cmd.ExecuteScalar()
        if (-not [string]::IsNullOrWhiteSpace($def)) {
            $def = $def -replace '(?i)^\s*CREATE\s+PROCEDURE', 'ALTER PROCEDURE'
            $sb.AppendLine("-- SP: $p`r`n$($def.Trim())`r`nGO") | Out-Null
        }
    }
    $conn.Close()

    [System.IO.File]::WriteAllText((Join-Path (Get-Location) $backupFile), $sb.ToString(), [System.Text.Encoding]::UTF8)
    Write-Host "  [OK] Backup guardado en: $backupFile" -ForegroundColor Green
} catch {
    Write-Warning "No se pudo completar el backup previo de SPs: $_"
}

# 3. Ejecutar Migración Consolidada
$candidates = @(
    (Join-Path $PSScriptRoot "..\Migraciones_SQL\Pase_Maestro_Produccion_Consolidado.sql"),
    (Join-Path $PSScriptRoot "Pase_Maestro_Produccion_Consolidado.sql"),
    "Pase_Maestro_Produccion_Consolidado.sql"
)
$scriptPath = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $scriptPath) {
    $scriptPath = Join-Path $PSScriptRoot "..\Migraciones_SQL\Pase_Maestro_Produccion_Consolidado.sql"
}
Write-Host ""
Write-Host "[2/3] Ejecutando Script de Migración Consolidada..." -ForegroundColor Cyan
Write-Host "  Archivo SQL: $scriptPath" -ForegroundColor Gray

& sqlcmd.exe -S $Server -E -d $Database -i $scriptPath -b

if ($LASTEXITCODE -eq 0) {
    Write-Host ""
    Write-Host "[3/3] Migración ejecutada exitosamente en [$Server].[$Database]!" -ForegroundColor Green
    Write-Host "==========================================================================" -ForegroundColor Cyan
    Write-Host " Todos los módulos, tablas, vistas, SPs y menús fueron sincronizados." -ForegroundColor White
    Write-Host "==========================================================================" -ForegroundColor Cyan
} else {
    Write-Error "La ejecución de la migración retornó un código de error: $LASTEXITCODE"
    exit $LASTEXITCODE
}
