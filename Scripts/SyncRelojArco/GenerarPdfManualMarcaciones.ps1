# ==============================================================================
# Generador de Informe Ejecutivo y Manual Funcional en PDF: Módulo de Marcaciones
# ERP Arco / SIGANET - Capital Humano
# ==============================================================================

$ErrorActionPreference = "Stop"

$workspaceRoot = "d:\DevArco\erp_arco\ERP-Arco n5"
$outputPdf1 = Join-Path $workspaceRoot "Documentos\Manual_Funcional_Modulo_Marcaciones_RRHH.pdf"
$outputPdf2 = "d:\DevArco\erp_arco\Documentos\Manual_Funcional_Modulo_Marcaciones_RRHH.pdf"
$tempHtml = Join-Path $env:TEMP "Informe_Modulo_Marcaciones.html"
$chromeUserData = Join-Path $env:TEMP "chrome_pdf_profile"

$imgPath = "C:\Users\TIA1\.gemini\antigravity\brain\51a2ceb3-2d0c-4ea0-8c24-8a09f167cc39\.user_uploaded\media_1795027444034_9f5640b0.jpg"
$imgBase64 = ""
if (Test-Path $imgPath) {
    $bytes = [System.IO.File]::ReadAllBytes($imgPath)
    $imgBase64 = "data:image/jpeg;base64," + [System.Convert]::ToBase64String($bytes)
}

$html = @"
<!DOCTYPE html>
<html lang="es">
<head>
<meta charset="UTF-8">
<title>Manual Funcional - Módulo de Marcaciones y Asistencia</title>
<style>
    @page {
        size: A4 portrait;
        margin: 12mm 14mm 12mm 14mm;
        @bottom-right {
            content: "Página " counter(page);
        }
    }
    * {
        box-sizing: border-box;
    }
    body {
        font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, Helvetica, Arial, sans-serif;
        color: #1e293b;
        background-color: #ffffff;
        font-size: 9.5pt;
        line-height: 1.45;
        margin: 0;
        padding: 0;
    }
    .page {
        page-break-after: always;
    }
    .page:last-child {
        page-break-after: avoid;
    }
    .no-break {
        page-break-inside: avoid;
    }

    /* HEADER */
    .header-banner {
        border-bottom: 2.5px solid #0284c7;
        padding-bottom: 10px;
        margin-bottom: 14px;
        display: flex;
        justify-content: space-between;
        align-items: flex-end;
    }
    .header-left h1 {
        font-size: 17pt;
        color: #0f172a;
        margin: 0 0 3px 0;
        font-weight: 800;
        letter-spacing: -0.3px;
    }
    .header-left h2 {
        font-size: 10.5pt;
        color: #0284c7;
        margin: 0;
        font-weight: 600;
        text-transform: uppercase;
        letter-spacing: 0.5px;
    }
    .header-right {
        text-align: right;
        font-size: 8pt;
        color: #64748b;
        line-height: 1.3;
    }
    .header-right strong {
        color: #1e293b;
    }

    /* RESUMEN EJECUTIVO */
    .exec-summary {
        background: linear-gradient(135deg, #f0f9ff 0%, #e0f2fe 100%);
        border-left: 4px solid #0284c7;
        padding: 10px 14px;
        border-radius: 0 6px 6px 0;
        margin-bottom: 14px;
    }
    .exec-summary h3 {
        margin: 0 0 5px 0;
        color: #0369a1;
        font-size: 11pt;
        font-weight: 700;
    }
    .exec-summary p {
        margin: 0;
        font-size: 9pt;
        color: #334155;
    }

    /* SECCIONES */
    .section-title {
        font-size: 12pt;
        color: #0f172a;
        font-weight: 700;
        border-bottom: 1px solid #cbd5e1;
        padding-bottom: 4px;
        margin: 14px 0 8px 0;
        display: flex;
        align-items: center;
    }
    .section-title .num-badge {
        background-color: #0284c7;
        color: #ffffff;
        font-size: 8.5pt;
        font-weight: 700;
        padding: 2px 7px;
        border-radius: 4px;
        margin-right: 8px;
    }

    /* CARDS & GRIDS */
    .feature-grid {
        display: grid;
        grid-template-columns: 1fr 1fr;
        gap: 10px;
        margin-bottom: 12px;
    }
    .feature-card {
        background-color: #f8fafc;
        border: 1px solid #e2e8f0;
        border-radius: 6px;
        padding: 9px 12px;
    }
    .feature-card h4 {
        margin: 0 0 4px 0;
        font-size: 9.5pt;
        color: #0f172a;
        font-weight: 700;
        display: flex;
        align-items: center;
        gap: 6px;
    }
    .feature-card p {
        margin: 0;
        font-size: 8.5pt;
        color: #475569;
        line-height: 1.35;
    }
    .feature-card strong {
        color: #0f172a;
    }

    /* BADGES */
    .badge {
        display: inline-block;
        padding: 2px 6px;
        font-size: 7.5pt;
        font-weight: 700;
        border-radius: 3px;
        text-transform: uppercase;
    }
    .badge-blue { background-color: #e0f2fe; color: #0369a1; border: 1px solid #bae6fd; }
    .badge-green { background-color: #dcfce7; color: #15803d; border: 1px solid #bbf7d0; }
    .badge-amber { background-color: #fef3c7; color: #b45309; border: 1px solid #fde68a; }
    .badge-red { background-color: #fee2e2; color: #b91c1c; border: 1px solid #fecaca; }
    .badge-slate { background-color: #f1f5f9; color: #475569; border: 1px solid #cbd5e1; }

    /* SCREENSHOT BOX */
    .screenshot-container {
        border: 1px solid #cbd5e1;
        border-radius: 6px;
        padding: 5px;
        background-color: #f1f5f9;
        margin: 10px 0 12px 0;
        text-align: center;
    }
    .screenshot-container img {
        width: 100%;
        max-height: 290px;
        object-fit: contain;
        border-radius: 4px;
        box-shadow: 0 2px 4px rgba(0,0,0,0.08);
    }
    .screenshot-caption {
        font-size: 7.5pt;
        color: #64748b;
        margin-top: 4px;
        font-style: italic;
    }

    /* TABLAS */
    table.data-table {
        width: 100%;
        border-collapse: collapse;
        font-size: 8.5pt;
        margin: 8px 0 12px 0;
    }
    table.data-table th {
        background-color: #0f172a;
        color: #ffffff;
        text-align: left;
        padding: 5px 8px;
        font-weight: 600;
        font-size: 8pt;
    }
    table.data-table td {
        padding: 5px 8px;
        border-bottom: 1px solid #e2e8f0;
        color: #334155;
    }
    table.data-table tr:nth-child(even) td {
        background-color: #f8fafc;
    }
    table.data-table tr:hover td {
        background-color: #f1f5f9;
    }

    /* CALLOUT ALERT */
    .callout {
        border-left: 3px solid;
        padding: 7px 11px;
        border-radius: 0 4px 4px 0;
        margin: 8px 0;
        font-size: 8.5pt;
    }
    .callout-info { border-color: #0284c7; background-color: #f0f9ff; color: #0369a1; }
    .callout-success { border-color: #16a34a; background-color: #f0fdf4; color: #15803d; }
    .callout-warning { border-color: #d97706; background-color: #fffbeb; color: #b45309; }

    /* FOOTER */
    .doc-footer {
        margin-top: 15px;
        border-top: 1px solid #e2e8f0;
        padding-top: 6px;
        display: flex;
        justify-content: space-between;
        font-size: 7.5pt;
        color: #94a3b8;
    }
</style>
</head>
<body>

<!-- ==================== PÁGINA 1 ==================== -->
<div class="page">
    <div class="header-banner">
        <div class="header-left">
            <h1>Manual Funcional del Módulo de Marcaciones</h1>
            <h2>Control Integral de Asistencias y Automatización Biométrica</h2>
        </div>
        <div class="header-right">
            <strong>ERP Arco / SIGANET v6</strong><br>
            Módulo: Capital Humano &rarr; Marcaciones<br>
            Fecha: Noviembre 2026 | Versión: 2.0
        </div>
    </div>

    <div class="exec-summary">
        <h3>Resumen Ejecutivo para la Dirección</h3>
        <p>
            El módulo de <strong>Marcaciones</strong> centraliza y automatiza el registro diario de asistencia laboral de la empresa. 
            Elimina por completo el trasvase manual de datos desde los relojes biométricos hacia hojas de cálculo, previene errores de 
            digitación en horas extras o tardanzas, y dota a la Jefatura de Recursos Humanos de herramientas visuales instantáneas para auditar, 
            aprobar y calcular la nómina con exactitud matemática y respaldo legal.
        </p>
    </div>

    <div class="section-title">
        <span class="num-badge">1</span>
        Automatización Operativa: ¿Cómo funciona sin intervención humana?
    </div>
    <div class="feature-grid">
        <div class="feature-card">
            <h4><span class="badge badge-green">Automático</span> Sincronización 2 Veces al Día</h4>
            <p>
                Una tarea programada en el servidor corre todos los días a las <strong>08:00 AM</strong> y a las <strong>12:00 PM</strong>. 
                Lee en segundo plano el archivo biométrico <code>ATT2000.MDB</code> del reloj central, detecta las marcas recientes y las 
                registra en el ERP automáticamente.
            </p>
        </div>
        <div class="feature-card">
            <h4><span class="badge badge-blue">Cero Bloqueo</span> Seguridad Multiusuario</h4>
            <p>
                El proceso crea una copia segura en memoria/temporal antes de leer. Esto garantiza que <strong>el reloj biométrico jamás 
                se cuelgue ni se bloquee</strong> para las computadoras de RRHH que utilizan el software de fábrica en paralelo.
            </p>
        </div>
        <div class="feature-card">
            <h4><span class="badge badge-amber">Inteligente</span> Emparejamiento por DNI</h4>
            <p>
                El sistema homologa automáticamente el número de carné/DNI del reloj con la ficha del trabajador activo en el ERP. 
                Si un nuevo empleado marca en el reloj pero aún no fue dado de alta en el sistema, <strong>se emite una alerta preventiva</strong>.
            </p>
        </div>
        <div class="feature-card">
            <h4><span class="badge badge-slate">Exactitud</span> Cálculo Matemático de Horas</h4>
            <p>
                Convierte cada intervalo a minutos reales y calcula en formato sexagesimal (horas y minutos reales <code>HH.MM</code>) 
                la jornada normal, el refrigerio, las tardanzas y los sobretiempos, eliminando inconsistencias decimales.
            </p>
        </div>
    </div>

    <div class="section-title">
        <span class="num-badge">2</span>
        Vista General de la Interfaz Operativa
    </div>
    <div class="screenshot-container">
        <img src="$imgBase64" alt="Captura de Pantalla del Módulo de Marcaciones">
        <div class="screenshot-caption">Figura 1. Pantalla principal del Módulo de Marcaciones con filtros de incidencias, semáforo biométrico y grilla auditable.</div>
    </div>

    <div class="doc-footer">
        <span>ERP SIGANET - Manual de Usuario y Control Operativo</span>
        <span>Página 1 de 3</span>
    </div>
</div>

<!-- ==================== PÁGINA 2 ==================== -->
<div class="page">
    <div class="header-banner">
        <div class="header-left">
            <h1 style="font-size: 14pt;">Guía Funcional de Botones y Controles</h1>
            <h2>Detalle de Operación Paso a Paso</h2>
        </div>
        <div class="header-right">
            <strong>ERP Arco / SIGANET v6</strong><br>
            Área: Capital Humano / Planillas
        </div>
    </div>

    <div class="section-title">
        <span class="num-badge">3</span>
        Barra Superior de Acciones Principales
    </div>
    <table class="data-table">
        <thead>
            <tr>
                <th style="width: 25%;">Botón / Control</th>
                <th style="width: 20%;">¿Cuándo se usa?</th>
                <th style="width: 55%;">¿Qué hace exactamente en el sistema?</th>
            </tr>
        </thead>
        <tbody>
            <tr>
                <td><strong>Sincronizar Reloj (MDB)</strong><br><span class="badge badge-blue">Manual</span></td>
                <td>En cualquier momento que se necesite ver marcas inmediatas sin esperar las 08:00 o 12:00.</td>
                <td>Abre una ventana para elegir fechas. Lee de inmediato las huellas del archivo <code>ATT2000.MDB</code>, las guarda en el ERP y recalcula las horas de todos los trabajadores sin interrumpir el reloj.</td>
            </tr>
            <tr>
                <td><strong>Recalcular Horas</strong><br><span class="badge badge-slate">Proceso</span></td>
                <td>Cuando se cambió el horario, tolerancia o turno de un empleado.</td>
                <td>Re-ejecuta las fórmulas de cálculo de horas, tardanzas y sobretiempos sobre las marcas que ya están en el sistema, sin necesidad de volver a leer el reloj biométrico.</td>
            </tr>
            <tr>
                <td><strong>Importar Excel (.xls)</strong><br><span class="badge badge-amber">Contingencia</span></td>
                <td>Sedes remotas sin red local o contingencias técnicas.</td>
                <td>Permite cargar masivamente un archivo Excel con marcaciones para integrarlo a la planilla con las mismas validaciones que el reloj físico.</td>
            </tr>
            <tr>
                <td><strong>Exportar solo Datos (XLS)</strong><br><span class="badge badge-green">Descarga</span></td>
                <td>Para cierres de planilla quincenal/mensual o auditorías.</td>
                <td>Descarga a un archivo Excel limpio y ordenado todas las marcaciones, asistencias y horas calculadas del periodo seleccionado.</td>
            </tr>
        </tbody>
    </table>

    <div class="section-title">
        <span class="num-badge">4</span>
        Panel de Búsqueda y Filtros de Gestión
    </div>
    <div class="feature-grid">
        <div class="feature-card">
            <h4>Desde / Hasta (Rango de Fechas)</h4>
            <p>
                Permite delimitar el periodo a supervisar (por defecto la última semana). Al presionar <strong>Enter</strong> o seleccionar un día en el calendario, la tabla se actualiza de inmediato.
            </p>
        </div>
        <div class="feature-card">
            <h4>Buscador de Personal (En vivo)</h4>
            <p>
                Escriba parte del apellido o nombre (ej. <em>"ACHO"</em> o <em>"DIAZ"</em>) y la grilla se filtra instantáneamente mientras teclea, sin tener que recargar toda la página.
            </p>
        </div>
        <div class="feature-card">
            <h4>Filtro de "Incidencia"</h4>
            <p>
                Permite auditar por excepción: <strong>Marcas Incompletas</strong> (olvidos de marcar), <strong>Con Tardanza</strong>, <strong>Con Horas Extras</strong>, <strong>Sin Verificar</strong> (pendientes de visto bueno) o <strong>Faltas</strong>.
            </p>
        </div>
        <div class="feature-card">
            <h4>Botones Consultar y Limpiar</h4>
            <p>
                <strong>Consultar:</strong> refresca la información al instante. <strong>Limpiar (borrador):</strong> restablece los filtros al rango estándar de los últimos 7 días con un solo clic.
            </p>
        </div>
    </div>

    <div class="section-title">
        <span class="num-badge">5</span>
        Barra de Estado en Tiempo Real y Acciones Rápidas
    </div>
    <table class="data-table">
        <thead>
            <tr>
                <th style="width: 25%;">Elemento</th>
                <th style="width: 25%;">Indicador Visual</th>
                <th style="width: 50%;">Utilidad para la Jefatura</th>
            </tr>
        </thead>
        <tbody>
            <tr>
                <td><strong>Estado del Reloj</strong></td>
                <td><span class="badge badge-green">Última marca: 18/11 12:00</span></td>
                <td>Semáforo en tiempo real. Si está verde, confirma que el reloj está comunicándose y cuántas marcas se hicieron hoy. Si se desconecta la red, avisa en rojo de inmediato.</td>
            </tr>
            <tr>
                <td><strong>Pastillas de Incidencias</strong></td>
                <td><span class="badge badge-amber">Incompletas: 110</span> <span class="badge badge-red">Tardanzas: 45</span></td>
                <td>Pastillas interactivas que muestran el conteo total. Al hacer clic sobre cualquiera de ellas, filtra la grilla al instante hacia ese grupo de problemas.</td>
            </tr>
            <tr>
                <td><strong>DNIs sin emparejar</strong></td>
                <td><span class="badge badge-amber">Botón con Alerta</span></td>
                <td>Analiza los últimos 30 días y lista quiénes están marcando en el reloj físico pero no figuran en la lista de personal activo. Evita trabajadores no registrados o no contratados.</td>
            </tr>
            <tr>
                <td><strong>Verificar visibles</strong></td>
                <td><span class="badge badge-green">Botón Doble Check</span></td>
                <td>Aprueba y da visto bueno en lote a todos los registros visibles en la pantalla con un solo clic, ahorrando horas de marcado individual antes de cerrar planilla.</td>
            </tr>
        </tbody>
    </table>

    <div class="doc-footer">
        <span>ERP SIGANET - Manual de Usuario y Control Operativo</span>
        <span>Página 2 de 3</span>
    </div>
</div>

<!-- ==================== PÁGINA 3 ==================== -->
<div class="page">
    <div class="header-banner">
        <div class="header-left">
            <h1 style="font-size: 14pt;">Grilla de Asistencias, Auditoría y Beneficios</h1>
            <h2>Control Detallado por Trabajador</h2>
        </div>
        <div class="header-right">
            <strong>ERP Arco / SIGANET v6</strong><br>
            Área: Capital Humano / Planillas
        </div>
    </div>

    <div class="section-title">
        <span class="num-badge">6</span>
        Columnas de la Tabla y Alertas Inteligentes
    </div>
    <table class="data-table">
        <thead>
            <tr>
                <th style="width: 20%;">Columna / Control</th>
                <th style="width: 25%;">Apariencia / Indicador</th>
                <th style="width: 55%;">Significado y Función Operativa</th>
            </tr>
        </thead>
        <tbody>
            <tr>
                <td><strong>Marcacion</strong></td>
                <td><code>07:58 12:48 13:49 17:39</code><br><span class="badge badge-amber">&Delta; 1m / 3m</span></td>
                <td>Muestra todas las horas marcadas en el día. Si el trabajador tiene un número impar (ej. marcó entrada a las 07:21 pero olvidó la salida), muestra una <strong>alerta amarilla visible</strong>.</td>
            </tr>
            <tr>
                <td><strong>Checks Operativos</strong></td>
                <td><code>Sin Tol.</code> | <code>Falta</code> | <code>Rem.</code> | <code>Verif.</code></td>
                <td>Permite gestionar si se anula la tolerancia, si el día es Falta, si es Remunerado (con goce) y marcar el visto bueno de Verificado para el pase a nómina.</td>
            </tr>
            <tr>
                <td><strong>Horas Normales (HN)</strong></td>
                <td><code>08.30</code></td>
                <td>Horas ordinarias trabajadas según la jornada asignada al colaborador.</td>
            </tr>
            <tr>
                <td><strong>Horas Extras (HEN/HE15/HE20)</strong></td>
                <td><strong style="color: #0891b2;">01.30</strong> (Texto azul cian)</td>
                <td>Sobretiempos calculados automáticamente por encima del horario. Se destacan en <strong>color azul cian en negrita</strong> para control de costos.</td>
            </tr>
            <tr>
                <td><strong>Tardanza (HTARD)</strong></td>
                <td><strong style="color: #dc2626;">00.15</strong> (Texto rojo)</td>
                <td>Minutos acumulados de tardanza respecto a la hora de ingreso oficial. Se destacan en <strong>color rojo en negrita</strong> para identificar reincidencias.</td>
            </tr>
            <tr>
                <td><strong>Inspector de Marcación</strong></td>
                <td>Botón con ícono <span class="badge badge-slate">&#128100;&#9200;</span></td>
                <td>Abre el historial del día: muestra el golpe bruto del reloj contra el golpe corregido, permitiendo justificar olvidos con observaciones auditables.</td>
            </tr>
            <tr>
                <td><strong>Pie de Totales (Footer)</strong></td>
                <td><code>TOTALES: 3223.16 HN | 521.33 HE</code></td>
                <td>Fila inferior que calcula la sumatoria sexagesimal exacta en horas y minutos (evita que 40 min + 30 min se sumen erróneamente como 70).</td>
            </tr>
        </tbody>
    </table>

    <div class="section-title">
        <span class="num-badge">7</span>
        Impacto y Beneficios Cuantificables para la Empresa
    </div>
    <div class="feature-grid">
        <div class="feature-card" style="border-left: 3px solid #16a34a;">
            <h4 style="color: #15803d;">Reducción de Tiempos</h4>
            <p>
                El personal de RRHH pasa de dedicar <strong>días enteros exportando y cuadrando archivos de Excel</strong> a revisar y aprobar asistencias en pocos minutos mediante filtros directos.
            </p>
        </div>
        <div class="feature-card" style="border-left: 3px solid #0284c7;">
            <h4 style="color: #0369a1;">Eliminación de Pagos Erróneos</h4>
            <p>
                Se eliminan las horas extras falsas por olvidos de salida o errores humanos de digitación. <strong>Se paga estrictamente lo trabajado</strong> según la jornada configurada.
            </p>
        </div>
        <div class="feature-card" style="border-left: 3px solid #d97706;">
            <h4 style="color: #b45309;">Auditoría y Respaldo Legal</h4>
            <p>
                Cada corrección manual exige justificación y mantiene visible la marcación física original del reloj. Proporciona sustento sólido ante inspecciones de SUNAFIL o auditorías internas.
            </p>
        </div>
        <div class="feature-card" style="border-left: 3px solid #475569;">
            <h4 style="color: #334155;">Control de Sobretiempos y Tardanzas</h4>
            <p>
                Permite a los jefes de área y gerencia monitorear el sobretiempo acumulado a mitad de mes, evitando sorpresas presupuestales en el cierre de planilla.
            </p>
        </div>
    </div>

    <div class="callout callout-success" style="margin-top: 10px;">
        <strong>Conclusión Ejecutiva:</strong> El sistema se encuentra 100% desarrollado, probado localmente con datos reales del reloj biométrico y listo para su puesta en producción sin costo adicional en licencias ni infraestructura.
    </div>

    <div class="doc-footer">
        <span>ERP SIGANET - Manual de Usuario y Control Operativo</span>
        <span>Página 3 de 3</span>
    </div>
</div>

</body>
</html>
"@

$html | Set-Content -Path $tempHtml -Encoding UTF8

Write-Host "Generando PDF con Google Chrome headless..."
if (-not (Test-Path $chromeUserData)) {
    New-Item -ItemType Directory -Path $chromeUserData -Force | Out-Null
}

$chromePath = "C:\Program Files\Google\Chrome\Application\chrome.exe"

& $chromePath --headless=new --disable-gpu --no-sandbox --user-data-dir=$chromeUserData --print-to-pdf=$outputPdf1 $tempHtml

Start-Sleep -Seconds 2

if (Test-Path $outputPdf1) {
    Copy-Item $outputPdf1 $outputPdf2 -Force
    $sizeKb = [Math]::Round(((Get-Item $outputPdf1).Length / 1024), 1)
    Write-Host "PDF generado exitosamente en:"
    Write-Host " - $outputPdf1 ($sizeKb KB)"
    Write-Host " - $outputPdf2 ($sizeKb KB)"
} else {
    Write-Error "No se pudo generar el archivo PDF."
}
