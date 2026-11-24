# ==============================================================================
# Generador de Informe Ejecutivo y Propuesta Técnica en PDF: Módulo de Leads y Visitas
# ERP Arco / SIGANET - Marketing & Tecnología
# ==============================================================================

$ErrorActionPreference = "Stop"

$workspaceRoot = "d:\DevArco\erp_arco\ERP-Arco n5"
$outputPdf1 = Join-Path $workspaceRoot "Documentos\Propuesta_Tecnica_Modulo_Leads_Visitas_Marketing_ERP_Arco.pdf"
$outputPdf2 = "d:\DevArco\erp_arco\Documentos\Propuesta_Tecnica_Modulo_Leads_Visitas_Marketing_ERP_Arco.pdf"
$tempHtml = Join-Path $env:TEMP "Propuesta_Marketing_Leads_Visitas.html"
$chromeUserData = Join-Path $env:TEMP "chrome_pdf_profile_mk"

$html = @"
<!DOCTYPE html>
<html lang="es">
<head>
<meta charset="UTF-8">
<title>Propuesta Técnica - Módulo de Leads, Visitas y Segmentación en ERP-Arco</title>
<style>
    @page {
        size: A4 portrait;
        margin: 12mm 14mm 12mm 14mm;
    }
    * {
        box-sizing: border-box;
    }
    body {
        font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, Helvetica, Arial, sans-serif;
        color: #1e293b;
        background-color: #ffffff;
        font-size: 9pt;
        line-height: 1.45;
        margin: 0;
        padding: 0;
    }
    .page {
        page-break-after: always;
        padding-bottom: 5px;
    }
    .page:last-child {
        page-break-after: avoid;
    }
    .no-break {
        page-break-inside: avoid;
    }

    /* HEADER BANNER */
    .header-banner {
        border-bottom: 2.5px solid #0284c7;
        padding-bottom: 8px;
        margin-bottom: 12px;
        display: flex;
        justify-content: space-between;
        align-items: flex-end;
    }
    .company-title {
        font-size: 14pt;
        font-weight: 800;
        color: #0f172a;
        letter-spacing: -0.3px;
        margin: 0;
    }
    .company-sub {
        font-size: 8pt;
        font-weight: 600;
        color: #0284c7;
        text-transform: uppercase;
        letter-spacing: 0.5px;
        margin: 2px 0 0 0;
    }
    .doc-meta {
        text-align: right;
        font-size: 7.8pt;
        color: #64748b;
        line-height: 1.35;
    }

    /* TITULOS */
    h1.doc-title {
        font-size: 15pt;
        font-weight: 800;
        color: #0f172a;
        margin: 0 0 4px 0;
        letter-spacing: -0.4px;
        line-height: 1.25;
    }
    .doc-subtitle {
        font-size: 9pt;
        color: #475569;
        margin: 0 0 12px 0;
        font-weight: 500;
    }
    h2 {
        font-size: 10.5pt;
        font-weight: 700;
        color: #0369a1;
        border-bottom: 1px solid #e2e8f0;
        padding-bottom: 3px;
        margin: 12px 0 6px 0;
        text-transform: uppercase;
        letter-spacing: 0.4px;
    }
    h3 {
        font-size: 9.2pt;
        font-weight: 700;
        color: #0f172a;
        margin: 8px 0 3px 0;
    }

    /* TARJETAS EJECUTIVAS */
    .exec-card {
        background: #f8fafc;
        border: 1px solid #cbd5e1;
        border-left: 4px solid #0284c7;
        border-radius: 5px;
        padding: 9px 12px;
        margin-bottom: 10px;
    }
    .exec-card-title {
        font-weight: 700;
        color: #0f172a;
        font-size: 9pt;
        margin-bottom: 3px;
    }

    .grid-2 {
        display: grid;
        grid-template-columns: 1fr 1fr;
        gap: 10px;
        margin-bottom: 10px;
    }
    .grid-3 {
        display: grid;
        grid-template-columns: 1fr 1fr 1fr;
        gap: 8px;
        margin-bottom: 10px;
    }

    .info-card {
        background: #ffffff;
        border: 1px solid #e2e8f0;
        border-radius: 5px;
        padding: 8px 10px;
    }
    .info-card.alert {
        border-left: 3.5px solid #dc2626;
        background: #fffafa;
    }
    .info-card.success {
        border-left: 3.5px solid #16a34a;
        background: #f0fdf4;
    }
    .info-card.primary {
        border-left: 3.5px solid #0284c7;
        background: #f0f9ff;
    }
    .card-label {
        font-size: 7.2pt;
        font-weight: 700;
        text-transform: uppercase;
        letter-spacing: 0.5px;
        color: #64748b;
        margin-bottom: 2px;
    }
    .card-val {
        font-size: 9pt;
        font-weight: 700;
        color: #0f172a;
    }

    /* TABLAS */
    table.data-table {
        width: 100%;
        border-collapse: collapse;
        margin: 6px 0 10px 0;
        font-size: 8.2pt;
    }
    table.data-table th {
        background-color: #0f172a;
        color: #ffffff;
        font-weight: 700;
        text-align: left;
        padding: 5px 8px;
        border: 1px solid #0f172a;
    }
    table.data-table td {
        padding: 4.5px 8px;
        border: 1px solid #cbd5e1;
        vertical-align: top;
    }
    table.data-table tr:nth-child(even) {
        background-color: #f8fafc;
    }

    /* BADGES */
    .badge {
        display: inline-block;
        padding: 1.5px 6px;
        border-radius: 3px;
        font-size: 7pt;
        font-weight: 700;
        text-transform: uppercase;
    }
    .badge-primary { background: #e0f2fe; color: #0369a1; border: 1px solid #bae6fd; }
    .badge-success { background: #dcfce7; color: #15803d; border: 1px solid #bbf7d0; }
    .badge-warning { background: #fef3c7; color: #b45309; border: 1px solid #fde68a; }
    .badge-danger  { background: #fee2e2; color: #b91c1c; border: 1px solid #fecaca; }

    /* LISTAS */
    ul {
        margin: 3px 0 6px 0;
        padding-left: 18px;
    }
    li {
        margin-bottom: 3px;
    }

    /* CALLOUT BOX */
    .callout {
        padding: 8px 11px;
        border-radius: 4px;
        font-size: 8.3pt;
        margin: 8px 0;
    }
    .callout-blue {
        background-color: #f0f9ff;
        border-left: 3px solid #0284c7;
        color: #0369a1;
    }
    .callout-green {
        background-color: #f0fdf4;
        border-left: 3px solid #16a34a;
        color: #166534;
    }

    /* DIAGRAMA / PASOS */
    .flow-steps {
        display: flex;
        align-items: center;
        justify-content: space-between;
        margin: 8px 0 12px 0;
        gap: 6px;
    }
    .step-box {
        flex: 1;
        background: #f8fafc;
        border: 1px solid #cbd5e1;
        border-top: 3px solid #0284c7;
        border-radius: 4px;
        padding: 6px 8px;
        text-align: center;
    }
    .step-box.highlight {
        background: #eff6ff;
        border-top-color: #2563eb;
        border-color: #bfdbfe;
    }
    .step-num {
        font-size: 7pt;
        font-weight: 700;
        color: #0284c7;
        text-transform: uppercase;
    }
    .step-title {
        font-size: 8pt;
        font-weight: 700;
        color: #0f172a;
        margin: 2px 0;
    }
    .step-desc {
        font-size: 7pt;
        color: #64748b;
        line-height: 1.25;
    }
    .step-arrow {
        color: #94a3b8;
        font-weight: 900;
        font-size: 11pt;
    }

    /* FOOTER */
    .footer {
        border-top: 1px solid #e2e8f0;
        padding-top: 6px;
        margin-top: 10px;
        font-size: 7.5pt;
        color: #64748b;
        display: flex;
        justify-content: space-between;
    }
</style>
</head>
<body>

<!-- ========================================================================= -->
<!-- PÁGINA 1: RESUMEN EJECUTIVO, DIAGNÓSTICO Y ENTIDAD DE LEADS               -->
<!-- ========================================================================= -->
<div class="page">
    <div class="header-banner">
        <div>
            <div class="company-title">GRUPO ARCO · ERP-ARCO (SIGANET 6)</div>
            <div class="company-sub">PROPUESTA TÉCNICA · MARKETING & TECNOLOGÍA</div>
        </div>
        <div class="doc-meta">
            <strong>DOCUMENTO:</strong> PROP-TI-MK-2026-01<br/>
            <strong>FECHA:</strong> 19 de Noviembre de 2026<br/>
            <strong>DESTINO:</strong> Gerencia General / Jefatura TI
        </div>
    </div>

    <h1 class="doc-title">Módulo de Leads, Visitas Moodboard y Segmentación Comercial</h1>
    <div class="doc-subtitle">Estrategia integral de centralización de prospectos, trazabilidad de visitas y vinculación automática con facturación</div>

    <div class="exec-card">
        <div class="exec-card-title">🎯 OBJETIVO DE LA PROPUESTA</div>
        Eliminar la dispersión de prospectos en hojas de cálculo aisladas y WhatsApp personales, canalizando los contactos de capacitaciones, web y <strong>visitas guiadas a espacios de materiales (Moodboard)</strong> hacia el ERP, conectándolos automáticamente con el maestro de facturación comercial (DNI/RUC/SUNAT) para medir la conversión real a ventas y habilitar segmentación comercial dinámica.
    </div>

    <h2>1. Diagnóstico de la Situación Actual (Puntos de Fuga Identificados)</h2>
    <div class="grid-2">
        <div class="info-card alert">
            <div class="card-label">FUGA 1: CAPTACIÓN DISPERSA</div>
            <div class="card-val" style="font-size: 8.5pt;">Excels Aislados y WhatsApps Personales</div>
            <p style="margin: 3px 0 0 0; font-size: 7.8pt; color: #475569;">
                Los asistentes a talleres técnicos y eventos quedan en archivos de cálculo locales. Los prospectos de campañas digitales permanecen en los teléfonos de los asesores sin historial corporativo.
            </p>
        </div>
        <div class="info-card alert">
            <div class="card-label">FUGA 2: VISITAS GUÍADAS SIN TRAZABILIDAD</div>
            <div class="card-val" style="font-size: 8.5pt;">Pérdida del Recorrido Moodboard</div>
            <p style="margin: 3px 0 0 0; font-size: 7.8pt; color: #475569;">
                Arquitectos y clientes asisten a visitas guiadas y asesorías de materiales, pero el seguimiento a cotización se hace informalmente; no se sabe qué visitas cierran y cuáles se enfrían.
            </p>
        </div>
        <div class="info-card alert">
            <div class="card-label">FUGA 3: DESCONEXIÓN CON FACTURACIÓN</div>
            <div class="card-val" style="font-size: 8.5pt;">Venta sin Atribución de Origen</div>
            <p style="margin: 3px 0 0 0; font-size: 7.8pt; color: #475569;">
                Al emitirse la Factura o Boleta, el ERP registra el dinero pero no vincula la compra con la capacitación a la que asistió el cliente ni con el asesor que lo guió semanas antes.
            </p>
        </div>
        <div class="info-card alert">
            <div class="card-label">FUGA 4: SEGMENTACIÓN LIMITADA</div>
            <div class="card-val" style="font-size: 8.5pt;">Carencia de Filtros Dinámicos</div>
            <p style="margin: 3px 0 0 0; font-size: 7.8pt; color: #475569;">
                Separar clientes por rubro (arquitecto vs contratista vs ferretería) o volumen de compra requiere cruces manuales lentos, impidiendo campañas de reactivación ágiles.
            </p>
        </div>
    </div>

    <h2>2. Solución Funcional en ERP-Arco (Arquitectura a Medida)</h2>

    <h3>A. Entidad de Prospectos (Leads) y Motor Anti-Duplicados</h3>
    <ul>
        <li><strong>Entidad Independiente de Prospección:</strong> Creación de la entidad <code>mk_lead</code> en <code>Areas/MK</code>, manteniendo limpios los maestros contables y de crédito hasta que el prospecto solicite cotización o primera compra.</li>
        <li><strong>Llave Tripartita de Unicidad:</strong> Validación obligatoria por <strong>Teléfono Móvil</strong> (estandarizado en formato nacional <code>519XXXXXXXX</code>), <strong>Correo Electrónico</strong> y <strong>Documento</strong> (DNI / RUC).</li>
        <li><strong>Consolidación Automática en Background:</strong> Al registrar un comprobante en <code>dbo.comprobante</code>, el sistema buscará el DNI/RUC en la tabla de Leads y unificará automáticamente el historial comercial sin detener ni ralentizar la caja de ventas.</li>
        <li><strong>Consulta y Enriquecimiento SUNAT:</strong> Aprovechamiento del servicio existente <code>IIntegrationApiProxy</code> para autocompletar Razón Social, Dirección, Ubigeo y CIIU al digitar el RUC.</li>
    </ul>

    <div class="flow-steps">
        <div class="step-box">
            <div class="step-num">Paso 1: Captación</div>
            <div class="step-title">Nuevo Lead</div>
            <div class="step-desc">Web, WhatsApp o Evento con RUC/DNI y Celular</div>
        </div>
        <div class="step-arrow">➔</div>
        <div class="step-box highlight">
            <div class="step-num">Paso 2: Experiencia</div>
            <div class="step-title">Visita Moodboard</div>
            <div class="step-desc">Asesoría de materiales agendada y calificada</div>
        </div>
        <div class="step-arrow">➔</div>
        <div class="step-box">
            <div class="step-num">Paso 3: Venta</div>
            <div class="step-title">Cotización / Factura</div>
            <div class="step-desc">Cierre comercial y vinculación automática</div>
        </div>
        <div class="step-arrow">➔</div>
        <div class="step-box">
            <div class="step-num">Paso 4: Fidelización</div>
            <div class="step-title">Segmentación 3D</div>
            <div class="step-desc">Tiers, catálogos y campañas dirigidas</div>
        </div>
    </div>

    <div class="footer">
        <span>ERP-Arco v6 · Módulo de Leads y Visitas</span>
        <span>Página 1 de 3</span>
    </div>
</div>

<!-- ========================================================================= -->
<!-- PÁGINA 2: CLASIFICACIÓN ESTANDARIZADA, VISITAS Y SEGMENTACIÓN 3D           -->
<!-- ========================================================================= -->
<div class="page">
    <div class="header-banner">
        <div>
            <div class="company-title">GRUPO ARCO · ERP-ARCO (SIGANET 6)</div>
            <div class="company-sub">PROPUESTA TÉCNICA · MARKETING & TECNOLOGÍA</div>
        </div>
        <div class="doc-meta">
            <strong>DOCUMENTO:</strong> PROP-TI-MK-2026-01<br/>
            <strong>PÁGINA:</strong> 2 de 3
        </div>
    </div>

    <h2>B. Campos Obligatorios de Clasificación (Listas Cerradas Estandarizadas)</h2>
    <p style="margin: 0 0 6px 0; font-size: 8.2pt; color: #475569;">Para garantizar la confiabilidad estadística y evitar textos libres inconsistentes, se implementarán catálogos normalizados:</p>

    <table class="data-table">
        <thead>
            <tr>
                <th style="width: 22%;">Campo Maestro</th>
                <th style="width: 48%;">Opciones / Formato Estandarizado</th>
                <th style="width: 30%;">Propósito Comercial</th>
            </tr>
        </thead>
        <tbody>
            <tr>
                <td><strong>Línea / Unidad de Negocio</strong></td>
                <td><span class="badge badge-primary">Distribución B2B</span> &nbsp; <span class="badge badge-success">Proyectos / Venta Directa</span></td>
                <td>Separar carteras de ventas mayoristas de ventas directas a obras y proyectos.</td>
            </tr>
            <tr>
                <td><strong>Perfil / Rubro</strong></td>
                <td>
                    <code>Distribuidor / Ferretería</code> &bull; <code>Arquitecto / Diseñador</code><br/>
                    <code>Constructor / Contratista</code> &bull; <code>Cliente Final</code>
                </td>
                <td>Diferenciar prescriptores de canales y compradores directos.</td>
            </tr>
            <tr>
                <td><strong>Canal de Origen</strong></td>
                <td>
                    <code>Formulario Capacitación</code> &bull; <code>WhatsApp Web / Redes</code><br/>
                    <code>Visita Moodboard</code> &bull; <code>Showroom / Tienda</code> &bull; <code>Prospección</code>
                </td>
                <td>Medir el ROI y costo de adquisición de cada canal publicitario.</td>
            </tr>
            <tr>
                <td><strong>Código de Campaña</strong></td>
                <td>Código alfanumérico único por taller o campaña (ej. <code>CAP-2026-11</code>, <code>FERIA-CONSTR-01</code>)</td>
                <td>Trazar qué talleres o eventos generan facturación a 30, 60 y 90 días.</td>
            </tr>
            <tr>
                <td><strong>Zona / Ubicación</strong></td>
                <td>Departamento, provincia y distrito (apoyado en <strong>Ubigeo SUNAT</strong>)</td>
                <td>Planificación de visitas comerciales y convocatorias geolocalizadas.</td>
            </tr>
        </tbody>
    </table>

    <h2>C. Módulo de Registro de Visitas Guiadas y Conversión</h2>
    <div class="grid-2">
        <div class="info-card primary">
            <div class="card-label">GESTIÓN OPERATIVA DE VISITAS</div>
            <ul style="font-size: 8pt; margin-top: 4px;">
                <li><strong>Registro de Cita:</strong> Lead o Cliente, Fecha/Hora, Asesor responsable y Notas clave.</li>
                <li><strong>Tipo de Recorrido:</strong> Espacios de Materiales / Moodboard o Asesoría Técnica de Producto.</li>
                <li><strong>Estados Operativos:</strong> <span class="badge badge-primary">Agendada</span> <span class="badge badge-success">Realizada</span> <span class="badge badge-danger">No asistió</span> <span class="badge badge-warning">Reprogramada</span>.</li>
            </ul>
        </div>
        <div class="info-card success">
            <div class="card-label">SEGUIMIENTO COMERCIAL Y EMBUDO</div>
            <ul style="font-size: 8pt; margin-top: 4px;">
                <li><strong>Estado Comercial Posterior:</strong> Vinculación directa con el ciclo de venta:<br/>
                    <span class="badge badge-warning">Sin cotizar</span> ➔ <span class="badge badge-primary">Cotización enviada</span> ➔ <span class="badge badge-success">Ganada / Facturada</span> o <span class="badge badge-danger">Perdida</span>.
                </li>
                <li><strong>Importador Masivo (Excel/CSV):</strong> Herramienta para subir listas de 100+ asistentes a charlas en segundos con control de duplicados.</li>
            </ul>
        </div>
    </div>

    <h2>D. Motor de Segmentación Dinámica (Filtros Cruzados en Tiempo Real)</h2>
    <p style="margin: 0 0 6px 0; font-size: 8.2pt; color: #475569;">El módulo entregará una vista interactiva de segmentación comercial basada en 3 dimensiones cruzadas:</p>

    <div class="grid-3">
        <div class="info-card">
            <div class="card-label">DIMENSIÓN 1: COMPORTAMIENTO</div>
            <div class="card-val" style="font-size: 8.2pt; color: #0284c7;">Historial de Compra</div>
            <ul style="font-size: 7.6pt; padding-left: 14px; margin-top: 4px;">
                <li>Fecha de última compra</li>
                <li>Frecuencia de compra anual</li>
                <li>Monto acumulado (Ticket)</li>
                <li>Tier de fidelización alcanzado</li>
            </ul>
        </div>
        <div class="info-card">
            <div class="card-label">DIMENSIÓN 2: PERFIL Y ZONA</div>
            <div class="card-val" style="font-size: 8.2pt; color: #0284c7;">Atributos de Cartera</div>
            <ul style="font-size: 7.6pt; padding-left: 14px; margin-top: 4px;">
                <li>Unidad (B2B vs Proyectos)</li>
                <li>Perfil (Arquitecto, Ferretero...)</li>
                <li>Distrito o zona comercial</li>
                <li>Actividad económica SUNAT</li>
            </ul>
        </div>
        <div class="info-card">
            <div class="card-label">DIMENSIÓN 3: INTERACCIÓN</div>
            <div class="card-val" style="font-size: 8.2pt; color: #0284c7;">Experiencia y Embudo</div>
            <ul style="font-size: 7.6pt; padding-left: 14px; margin-top: 4px;">
                <li>Asistió a capacitaciones</li>
                <li>Visitas guiadas realizadas</li>
                <li>Cotizaciones activas abiertas</li>
                <li>Motivo de visitas perdidas</li>
            </ul>
        </div>
    </div>

    <div class="callout callout-blue">
        <strong>Ejemplo de Segmentación Rápida:</strong> "Mostrar todos los <em>Arquitectos</em> de la zona de <em>Surco/Miraflores</em> que visitaron el <em>Moodboard</em> en los últimos 45 días, tienen cotizaciones abiertas pero aún no han facturado" ➔ Permite a los asesores contactarlos con promociones específicas.
    </div>

    <div class="footer">
        <span>ERP-Arco v6 · Módulo de Leads y Visitas</span>
        <span>Página 2 de 3</span>
    </div>
</div>

<!-- ========================================================================= -->
<!-- PÁGINA 3: RESPUESTAS PARA REUNIÓN CON TI, ROADMAP Y CONCLUSIÓN            -->
<!-- ========================================================================= -->
<div class="page">
    <div class="header-banner">
        <div>
            <div class="company-title">GRUPO ARCO · ERP-ARCO (SIGANET 6)</div>
            <div class="company-sub">PROPUESTA TÉCNICA · MARKETING & TECNOLOGÍA</div>
        </div>
        <div class="doc-meta">
            <strong>DOCUMENTO:</strong> PROP-TI-MK-2026-01<br/>
            <strong>PÁGINA:</strong> 3 de 3
        </div>
    </div>

    <h2>3. Respuestas Técnicas a los Puntos de la Reunión con TI</h2>
    <p style="margin: 0 0 6px 0; font-size: 8.2pt; color: #475569;">Recomendaciones técnicas fundamentadas para los 3 puntos de debate propuestos por Gerencia:</p>

    <div class="exec-card" style="border-left-color: #0284c7; margin-bottom: 8px;">
        <div class="exec-card-title">PUNTO 1: ¿Qué campos y validaciones implementar sin frenar la facturación en caja?</div>
        <p style="margin: 2px 0 0 0; font-size: 8pt; color: #334155;">
            <strong>Solución Recomendada:</strong> <u>Cero campos adicionales obligatorios en la caja de ventas</u>. La emisión de boleta/factura debe mantenerse ágil. En su lugar, el sistema ejecutará un proceso en segundo plano (evento de guardado) que buscará automáticamente si el DNI o RUC del comprobante figura en la tabla de Leads. Si coincide, vincula la venta al Lead y a su asesor de visita de forma 100% transparente.
        </p>
    </div>

    <div class="exec-card" style="border-left-color: #16a34a; margin-bottom: 8px;">
        <div class="exec-card-title">PUNTO 2: ¿Cómo centralizar el registro diario de visitas para evitar doble digitación?</div>
        <p style="margin: 2px 0 0 0; font-size: 8pt; color: #334155;">
            <strong>Solución Recomendada:</strong> Estrategia en 2 etapas:
            <br/>1. <em>Inmediato:</em> Pantalla express dentro del ERP en <code>Areas/MK/VisitaGuiada</code> con selector de Lead y fecha/hora (formulario de 4 campos).
            <br/>2. <em>Automatización:</em> Exponer un <strong>Endpoint API REST</strong> en el ERP para que los formularios web de agendamiento o el bot de WhatsApp registren la cita automáticamente en la base de datos sin digitación humana.
        </p>
    </div>

    <div class="exec-card" style="border-left-color: #8b5cf6; margin-bottom: 8px;">
        <div class="exec-card-title">PUNTO 3: ¿Qué reportes base de conversión habilitar en la primera versión (MVP)?</div>
        <p style="margin: 2px 0 0 0; font-size: 8pt; color: #334155;">
            <strong>Solución Recomendada:</strong> 3 reportes ejecutivos de alto impacto inicial:
            <br/>&bull; <strong>Embudo de Visitas Moodboard:</strong> Total Agendadas ➔ Realizadas ➔ Cotizadas ➔ Facturadas (Tasa de conversión % y monto total).
            <br/>&bull; <strong>Ventas por Canal de Captación:</strong> Facturación acumulada por Canal (WhatsApp, Talleres, Moodboard) para justificar inversión.
            <br/>&bull; <strong>Bandeja de Visitas por Cerrar:</strong> Listado de clientes que visitaron el showroom hace más de 7 días sin cotización emitida.
        </p>
    </div>

    <h2>4. Cronograma y Entregables por Etapas (Roadmap de Ejecución)</h2>
    <table class="data-table">
        <thead>
            <tr>
                <th style="width: 15%;">Etapa</th>
                <th style="width: 45%;">Entregables Técnicos</th>
                <th style="width: 40%;">Impacto en el Negocio</th>
            </tr>
        </thead>
        <tbody>
            <tr>
                <td><strong>Etapa 1<br/><span class="badge badge-primary">Base y Visitas</span></strong></td>
                <td>
                    &bull; Tabla <code>mk_lead</code> y campos normalizados.<br/>
                    &bull; Submódulo de Visitas Guiadas / Moodboard.<br/>
                    &bull; Vinculador automático con Comprobantes SUNAT.<br/>
                    &bull; Consulta en línea de RUC mediante <code>IntegrationApi</code>.
                </td>
                <td>
                    <strong>Cierra de inmediato la fuga diaria</strong> de prospectos de WhatsApp y visitas a tiendas. Se empieza a medir qué asesor convierte más.
                </td>
            </tr>
            <tr>
                <td><strong>Etapa 2<br/><span class="badge badge-success">Carga Masiva</span></strong></td>
                <td>
                    &bull; Módulo de Importación Excel/CSV (EPPlus).<br/>
                    &bull; Validador anti-duplicados por DNI/RUC/Celular.<br/>
                    &bull; Saneamiento y homologación de clientes existentes.
                </td>
                <td>
                    Permite volcar de golpe las listas históricas de eventos pasados y comenzar a cotizar a la base acumulada.
                </td>
            </tr>
            <tr>
                <td><strong>Etapa 3<br/><span class="badge badge-warning">Segmentación & IA</span></strong></td>
                <td>
                    &bull; Panel de Segmentación Dinámica (Filtros 3D).<br/>
                    &bull; Tablero de Control de Conversión comercial.<br/>
                    &bull; Integración con el Asistente Inteligente (Bowie).
                </td>
                <td>
                    Campañas de marketing ultra-dirigidas y consultas en lenguaje natural (ej. <em>"Bowie, dime qué arquitectos no compran hace 2 meses"</em>).
                </td>
            </tr>
        </tbody>
    </table>

    <div class="callout callout-green" style="margin-top: 8px;">
        <strong>Conclusión Ejecutiva:</strong> La infraestructura actual de <strong>ERP-Arco (SIGANET 6)</strong> ya cuenta con las bases técnicas y los proxies necesarios en <code>Areas/MK</code>. La implementación de esta propuesta resolverá la fuga de prospectos sin alterar la velocidad de facturación ni generar sobrecostos de licenciamiento externo.
    </div>

    <div class="footer">
        <span>ERP-Arco v6 · Módulo de Leads y Visitas</span>
        <span>Página 3 de 3</span>
    </div>
</div>

</body>
</html>
"@

[System.IO.File]::WriteAllText($tempHtml, $html, [System.Text.Encoding]::UTF8)

# Buscar Chrome
$chromePath = "C:\Program Files\Google\Chrome\Application\chrome.exe"
if (-not (Test-Path $chromePath)) {
    $chromePath = "C:\Program Files (x86)\Google\Chrome\Application\chrome.exe"
}
if (-not (Test-Path $chromePath)) {
    $chromePath = "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
}

Write-Host "Generando PDF con Chrome Headless desde $tempHtml ..."
if (-not (Test-Path $chromeUserData)) {
    New-Item -ItemType Directory -Path $chromeUserData -Force | Out-Null
}

& $chromePath --headless=new --disable-gpu --no-sandbox --user-data-dir=$chromeUserData --print-to-pdf=$outputPdf1 $tempHtml

Start-Sleep -Seconds 2

if (Test-Path $outputPdf1) {
    Copy-Item $outputPdf1 $outputPdf2 -Force -ErrorAction SilentlyContinue
    $sizeKb = [Math]::Round(((Get-Item $outputPdf1).Length / 1024), 1)
    Write-Host "PDF generado exitosamente en:"
    Write-Host " - $outputPdf1 ($sizeKb KB)"
    Write-Host " - $outputPdf2 ($sizeKb KB)"
} else {
    Write-Error "Fallo la generación del PDF con Chrome."
}
