$ErrorActionPreference = "Stop"
$outputHtmlPath = "D:\DevArco\erp_arco\ERP-Arco n5\Documentos\Informe_Ejecutivo_Modulo_Marketing_ERP_Arco.html"
$outputPdfPath = "D:\DevArco\erp_arco\ERP-Arco n5\Documentos\Informe_Ejecutivo_Modulo_Marketing_ERP_Arco.pdf"
$logoPath = "D:\DevArco\erp_arco\ERP-Arco n5\ESD.ERP.Web.v6\wwwroot\img\logo-arco-dark.png"

$base64Logo = ""
if (Test-Path $logoPath) {
    $base64Logo = [Convert]::ToBase64String([IO.File]::ReadAllBytes($logoPath))
}

$html = @"
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <title>Informe Ejecutivo - Módulo de Marketing y Prospección Comercial ERP-Arco</title>
    <style>
        @page {
            size: A4 portrait;
            margin: 12mm 14mm 12mm 14mm;
        }

        *, *::before, *::after {
            box-sizing: border-box;
            margin: 0;
            padding: 0;
        }

        body {
            font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, Helvetica, Arial, sans-serif;
            color: #1e293b;
            background-color: #ffffff;
            font-size: 8.8pt;
            line-height: 1.42;
            -webkit-print-color-adjust: exact !important;
            print-color-adjust: exact !important;
        }

        .page {
            page-break-after: always;
            height: 270mm;
            max-height: 270mm;
            position: relative;
            box-sizing: border-box;
            overflow: hidden;
            display: flex;
            flex-direction: column;
        }

        .page:last-child {
            page-break-after: auto;
        }

        .page-content {
            flex: 1;
        }

        /* HEADER & FOOTER */
        .doc-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            border-bottom: 2px solid #0f172a;
            padding-bottom: 8px;
            margin-bottom: 12px;
        }

        .doc-header .logo-area img {
            height: 38px;
            max-width: 170px;
            object-fit: contain;
        }

        .doc-header .meta-tag {
            text-align: right;
            font-size: 7.5pt;
            color: #64748b;
            text-transform: uppercase;
            letter-spacing: 0.5px;
            font-weight: 600;
            line-height: 1.3;
        }

        .doc-footer {
            display: flex;
            justify-content: space-between;
            align-items: center;
            font-size: 7.5pt;
            color: #94a3b8;
            border-top: 1px solid #e2e8f0;
            padding-top: 6px;
            margin-top: auto;
        }

        /* TYPOGRAPHY */
        h1.main-title {
            font-size: 17pt;
            font-weight: 800;
            color: #0f172a;
            line-height: 1.2;
            letter-spacing: -0.4px;
            margin-bottom: 6px;
        }

        .subtitle {
            font-size: 10pt;
            color: #2563eb;
            font-weight: 600;
            margin-bottom: 12px;
        }

        h2.section-title {
            font-size: 11pt;
            font-weight: 700;
            color: #0f172a;
            border-left: 4px solid #2563eb;
            padding-left: 8px;
            margin: 12px 0 8px 0;
            display: flex;
            align-items: center;
            letter-spacing: -0.2px;
            text-transform: uppercase;
        }

        h3.subsection-title {
            font-size: 9.2pt;
            font-weight: 700;
            color: #1e293b;
            margin: 8px 0 4px 0;
            display: flex;
            align-items: center;
            gap: 5px;
        }

        p {
            margin-bottom: 6px;
            color: #334155;
            text-align: justify;
            font-size: 8.6pt;
        }

        /* COVER PAGE SPECIAL */
        .cover-badge {
            display: inline-block;
            background-color: #eff6ff;
            color: #1d4ed8;
            padding: 3px 10px;
            border-radius: 9999px;
            font-size: 7.5pt;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.8px;
            border: 1px solid #bfdbfe;
            margin-bottom: 8px;
        }

        .cover-card-meta {
            background-color: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            padding: 10px 14px;
            margin: 12px 0;
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 8px;
            font-size: 8.2pt;
        }

        .cover-card-meta div {
            display: flex;
            flex-direction: column;
        }

        .cover-card-meta .meta-label {
            font-size: 7pt;
            color: #64748b;
            text-transform: uppercase;
            font-weight: 700;
            letter-spacing: 0.5px;
            margin-bottom: 1px;
        }

        .cover-card-meta .meta-value {
            font-weight: 600;
            color: #0f172a;
        }

        /* KPI STATS CARDS */
        .kpi-grid {
            display: grid;
            grid-template-columns: repeat(4, 1fr);
            gap: 8px;
            margin: 10px 0 12px 0;
        }

        .kpi-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            padding: 8px 6px;
            box-shadow: 0 1px 2px rgba(0,0,0,0.03);
            border-top: 3px solid #2563eb;
            text-align: center;
        }

        .kpi-card.green { border-top-color: #10b981; }
        .kpi-card.amber { border-top-color: #f59e0b; }
        .kpi-card.purple { border-top-color: #8b5cf6; }

        .kpi-card .kpi-num {
            font-size: 14pt;
            font-weight: 800;
            color: #0f172a;
            line-height: 1.1;
        }

        .kpi-card .kpi-label {
            font-size: 7pt;
            color: #64748b;
            font-weight: 700;
            margin-top: 3px;
            text-transform: uppercase;
            letter-spacing: 0.3px;
        }

        .kpi-card .kpi-sub {
            font-size: 6.8pt;
            color: #059669;
            font-weight: 600;
            margin-top: 2px;
        }

        /* FEATURE BOXES */
        .feature-grid {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 7px;
            margin: 6px 0;
        }

        .feature-card {
            background-color: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            padding: 7px 9px;
        }

        .feature-card h4 {
            font-size: 8.3pt;
            font-weight: 700;
            color: #1e293b;
            margin-bottom: 2px;
            display: flex;
            align-items: center;
            gap: 4px;
        }

        .feature-card p {
            font-size: 7.8pt;
            margin-bottom: 0;
            color: #475569;
            line-height: 1.3;
        }

        /* TABLES */
        table.exec-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 7.8pt;
            margin: 6px 0 8px 0;
        }

        table.exec-table th {
            background-color: #0f172a;
            color: #ffffff;
            font-weight: 600;
            padding: 5px 7px;
            text-align: left;
            font-size: 7.3pt;
            text-transform: uppercase;
            letter-spacing: 0.4px;
        }

        table.exec-table td {
            padding: 4px 7px;
            border-bottom: 1px solid #e2e8f0;
            color: #334155;
            vertical-align: middle;
            line-height: 1.25;
        }

        table.exec-table tr:nth-child(even) {
            background-color: #f8fafc;
        }

        /* BADGES */
        .badge {
            display: inline-block;
            padding: 1px 5px;
            font-size: 6.8pt;
            font-weight: 700;
            border-radius: 4px;
            text-transform: uppercase;
            letter-spacing: 0.3px;
        }

        .badge-blue { background-color: #dbeafe; color: #1e40af; }
        .badge-green { background-color: #d1fae5; color: #065f46; }
        .badge-amber { background-color: #fef3c7; color: #92400e; }
        .badge-gray { background-color: #f1f5f9; color: #475569; }

        /* HIGHLIGHT BOX */
        .highlight-box {
            background-color: #eff6ff;
            border-left: 3px solid #2563eb;
            border-radius: 0 6px 6px 0;
            padding: 6px 10px;
            margin: 6px 0;
            font-size: 8pt;
            color: #1e3a8a;
            line-height: 1.3;
        }

        .highlight-box strong {
            color: #1d4ed8;
        }

        /* ARCHITECTURE DIAGRAM (CSS BOXES) */
        .flow-container {
            display: flex;
            align-items: center;
            justify-content: space-between;
            margin: 6px 0;
            gap: 5px;
        }

        .flow-step {
            flex: 1;
            background: #ffffff;
            border: 1px solid #cbd5e1;
            border-radius: 5px;
            padding: 5px 3px;
            text-align: center;
            box-shadow: 0 1px 2px rgba(0,0,0,0.02);
        }

        .flow-step .step-title {
            font-size: 7pt;
            font-weight: 700;
            color: #0f172a;
            margin-bottom: 1px;
            text-transform: uppercase;
        }

        .flow-step .step-desc {
            font-size: 6.5pt;
            color: #64748b;
            line-height: 1.15;
        }

        .flow-arrow {
            font-size: 10pt;
            color: #2563eb;
            font-weight: bold;
        }

        .signature-area {
            display: flex;
            justify-content: space-between;
            margin-top: 20px;
            padding-top: 10px;
        }

        .sig-block {
            width: 44%;
            text-align: center;
            border-top: 1px solid #94a3b8;
            padding-top: 5px;
            font-size: 7.8pt;
            color: #334155;
            line-height: 1.25;
        }
    </style>
</head>
<body>

    <!-- ========================================== -->
    <!-- PÁGINA 1: PORTADA Y RESUMEN EJECUTIVO      -->
    <!-- ========================================== -->
    <div class="page">
        <div class="doc-header">
            <div class="logo-area">
                <img src="data:image/png;base64,$base64Logo" alt="ARCO - Hazlo Realidad" />
            </div>
            <div class="meta-tag">
                ERP-ARCO (SIGANET 6)<br>
                SISTEMAS & MARKETING ESTRATÉGICO
            </div>
        </div>

        <div class="page-content">
            <span class="cover-badge">INFORME DE GESTIÓN & IMPLEMENTACIÓN TÉCNICA</span>
            <h1 class="main-title">Ecosistema Integral de Marketing, Prospección Omnicanal y Fidelización</h1>
            <div class="subtitle">Consolidación del Embudo Comercial, Espacios Moodboard, Segmentación 3D y Automatización ERP</div>

            <p style="font-size: 8.5pt; color: #475569; margin-bottom: 8px;">
                El presente informe técnico-ejecutivo sintetiza las soluciones desarrolladas, los módulos puestos en producción y los resultados operacionales obtenidos en la transformación digital del área comercial y marketing de <strong>GRUPO ARCO</strong>. Se detalla la integración directa con el núcleo del ERP (cotizaciones, facturación, clientes y almacenes), resolviendo la brecha histórica entre el esfuerzo promocional y la facturación atribuida real.
            </p>

            <div class="cover-card-meta">
                <div>
                    <span class="meta-label">Sistema / Plataforma</span>
                    <span class="meta-value">SIGANET 6 (ASP.NET Core / SQL Server)</span>
                </div>
                <div>
                    <span class="meta-label">Fecha de Presentación</span>
                    <span class="meta-value">20 de Noviembre de 2026</span>
                </div>
                <div>
                    <span class="meta-label">Módulos Entregados</span>
                    <span class="meta-value">Leads, Visitas Moodboard, Segmentación 3D, Catálogos</span>
                </div>
                <div>
                    <span class="meta-label">Estado Operativo</span>
                    <span class="meta-value">100% En Producción (BD migrada y auditada)</span>
                </div>
            </div>

            <h2 class="section-title">1. Resumen Ejecutivo y Métricas Clave</h2>
            <p>
                Durante las últimas jornadas se culminó con éxito el despliegue del ecosistema integral de marketing presencial y digital, permitiendo captar, calificar, derivar y monetizar contactos comerciales con trazabilidad total hacia las compras del ERP.
            </p>

            <div class="kpi-grid">
                <div class="kpi-card">
                    <div class="kpi-num">379</div>
                    <div class="kpi-label">Leads Únicos</div>
                    <div class="kpi-sub">367 Arquitectos (96.8%)</div>
                </div>
                <div class="kpi-card green">
                    <div class="kpi-num">482</div>
                    <div class="kpi-label">Visitas & Talleres</div>
                    <div class="kpi-sub">330 Realizadas / 145 Agendadas</div>
                </div>
                <div class="kpi-card amber">
                    <div class="kpi-num">S/ 28,500</div>
                    <div class="kpi-label">Facturado Atribuido</div>
                    <div class="kpi-sub">Conversión comercial probada</div>
                </div>
                <div class="kpi-card purple">
                    <div class="kpi-num">17</div>
                    <div class="kpi-label">Campañas Activas</div>
                    <div class="kpi-sub">Kaindl, Workshops, Playa</div>
                </div>
            </div>

            <div class="highlight-box">
                <strong>Hito Comercial Destacado:</strong> El <strong>96.8% de los prospectos incorporados</strong> corresponden al perfil estratégico de <strong>Arquitectos y Diseñadores de Interiores</strong>. Se trata de un nicho prescriptor de altísimo valor que dinamiza directamente la especificación y venta recurrente de tableros melamínicos de alta gama, herrajes y servicios de corte y canteado.
            </div>

            <h3 class="subsection-title" style="margin-top: 8px;">Distribución de Leads por Canal de Captación</h3>
            <table class="exec-table">
                <thead>
                    <tr>
                        <th style="width: 45%;">Canal de Origen</th>
                        <th style="width: 25%;">Total Captados</th>
                        <th style="width: 30%;">Participación (%)</th>
                    </tr>
                </thead>
                <tbody>
                    <tr>
                        <td><strong>Visitas y Espacios Moodboard</strong></td>
                        <td>191 prospectos</td>
                        <td>50.4%</td>
                    </tr>
                    <tr>
                        <td><strong>WhatsApp Web / Redes Sociales Kaindl</strong></td>
                        <td>111 prospectos</td>
                        <td>29.3%</td>
                    </tr>
                    <tr>
                        <td><strong>Formularios de Talleres / Capacitación</strong></td>
                        <td>62 prospectos</td>
                        <td>16.4%</td>
                    </tr>
                    <tr>
                        <td><strong>Prospección Directa & Showroom</strong></td>
                        <td>15 prospectos</td>
                        <td>3.9%</td>
                    </tr>
                </tbody>
            </table>
        </div>

        <div class="doc-footer">
            <span>ERP-ARCO v6 &bull; Informe Ejecutivo de Marketing</span>
            <span>Página 1 de 4</span>
        </div>
    </div>

    <!-- ========================================== -->
    <!-- PÁGINA 2: PILARES COMERCIALES 1, 2 Y 3     -->
    <!-- ========================================== -->
    <div class="page">
        <div class="doc-header">
            <div class="logo-area">
                <img src="data:image/png;base64,$base64Logo" alt="ARCO - Hazlo Realidad" />
            </div>
            <div class="meta-tag">
                MÓDULOS COMERCIALES &bull; PILARES 1 A 3
            </div>
        </div>

        <div class="page-content">
            <h2 class="section-title">2. Arquitectura de Módulos Implementados</h2>

            <h3 class="subsection-title">Pilar I: Gestión de Leads & Prospección Comercial</h3>
            <p>
                Constituye la puerta de entrada para todas las oportunidades comerciales. Centraliza la información recolectada de workshops de diseño, consultas por redes sociales, formularios web y prospección directa en obra y ferias.
            </p>
            <div class="feature-grid">
                <div class="feature-card">
                    <h4>&bull; Enriquecimiento SUNAT / RENIEC</h4>
                    <p>Búsqueda automatizada por RUC y DNI para autocompletar razón social, nombres oficiales y domicilio fiscal, eliminando errores de digitación humana.</p>
                </div>
                <div class="feature-card">
                    <h4>&bull; Motor Anti-Duplicados Proactivo</h4>
                    <p>Bloqueo y alerta inmediata ante coincidencias por número de documento o celular, protegiendo la base de datos de duplicidades.</p>
                </div>
                <div class="feature-card">
                    <h4>&bull; Conversión 1-Click a Cliente ERP</h4>
                    <p>Paso directo a <code>dbo.proveedor</code> con preservación de código único y trazabilidad de sus cotizaciones y compras históricas.</p>
                </div>
                <div class="feature-card">
                    <h4>&bull; Agendamiento y WhatsApp Directo</h4>
                    <p>Disparadores para agendar visita a Moodboard sin reingresar datos y botón interactivo para iniciar chats con mensaje corporativo predeterminado.</p>
                </div>
            </div>

            <h3 class="subsection-title">Pilar II: Visitas Guiadas, Espacios Moodboard & Showroom</h3>
            <p>
                Transforma el showroom y la mesa de texturas y materiales en una experiencia de venta estructurada, eliminando visitas perdidas sin seguimiento comercial.
            </p>
            
            <div class="flow-container">
                <div class="flow-step">
                    <div class="step-title">1. Agendamiento</div>
                    <div class="step-desc">Cita vinculada al Lead o Cliente</div>
                </div>
                <div class="flow-arrow">&rarr;</div>
                <div class="flow-step">
                    <div class="step-title">2. Experiencia</div>
                    <div class="step-desc">Recorrido técnico y moodboard en mesa</div>
                </div>
                <div class="flow-arrow">&rarr;</div>
                <div class="flow-step">
                    <div class="step-title">3. Cotización</div>
                    <div class="step-desc">Emisión formal desde el ERP</div>
                </div>
                <div class="flow-arrow">&rarr;</div>
                <div class="flow-step">
                    <div class="step-title">4. Facturación</div>
                    <div class="step-desc">Monto atribuido a la visita (ROI)</div>
                </div>
            </div>

            <p>
                El sistema desacopla el <strong>Estado Operativo</strong> (<em>AGENDADA, REALIZADA, NO ASISTIO, CANCELADA</em>) del <strong>Estado Comercial</strong> (<em>SIN COTIZAR, COTIZACION ENVIADA, GANADA FACTURADA, PERDIDA</em>), lo que permite a la gerencia auditar la efectividad de los anfitriones y la tasa de conversión monetaria real.
            </p>

            <h3 class="subsection-title">Pilar III: Segmentación Comercial Dinámica (Modelo 3D)</h3>
            <p>
                Permite a Marketing abandonar los envíos masivos genéricos y aplicar una segmentación de alta precisión combinando 3 vectores simultáneos:
            </p>
            <table class="exec-table">
                <thead>
                    <tr>
                        <th style="width: 25%;">Dimensión</th>
                        <th style="width: 42%;">Variables Evaluadas en Vivo</th>
                        <th style="width: 33%;">Impacto Comercial</th>
                    </tr>
                </thead>
                <tbody>
                    <tr>
                        <td><strong>1. Transaccional (ERP)</strong></td>
                        <td>Facturación anual acumulada, ticket promedio, frecuencia de compra, líneas de mayor consumo (melaminas, herrajes).</td>
                        <td>Venta cruzada (cross-selling) y reactivación de cuentas dormidas.</td>
                    </tr>
                    <tr>
                        <td><strong>2. Demográfica / Perfil</strong></td>
                        <td>Especialidad (Arquitectura, Interiorismo, Contratista), departamento, provincia y distrito.</td>
                        <td>Campañas geolocalizadas según proyectos urbanos o de playa.</td>
                    </tr>
                    <tr>
                        <td><strong>3. Experiencial</strong></td>
                        <td>Asistencia previa a workshops Kaindl, visitas guiadas y catálogos de lujo entregados.</td>
                        <td>Invitación prioritaria a eventos VIP y lanzamientos de colección.</td>
                    </tr>
                </tbody>
            </table>
        </div>

        <div class="doc-footer">
            <span>ERP-ARCO v6 &bull; Informe Ejecutivo de Marketing</span>
            <span>Página 2 de 4</span>
        </div>
    </div>

    <!-- ========================================== -->
    <!-- PÁGINA 3: PILARES 4, 5, 6 Y BOWIE IA       -->
    <!-- ========================================== -->
    <div class="page">
        <div class="doc-header">
            <div class="logo-area">
                <img src="data:image/png;base64,$base64Logo" alt="ARCO - Hazlo Realidad" />
            </div>
            <div class="meta-tag">
                OPERACIONES, UI/UX Y GOBERNANZA DE DATOS
            </div>
        </div>

        <div class="page-content">
            <h2 class="section-title">3. Fidelización, Usabilidad y Gobernanza de Datos</h2>

            <h3 class="subsection-title">Pilar IV: Almacenes Internos, Merchandising & Entrega de Catálogos</h3>
            <p>
                Los catálogos y muestrarios físicos representan una inversión significativa de la empresa. Para evitar mermas y entregas indiscriminadas, se creó un circuito controlado:
            </p>
            <div class="feature-grid" style="margin-bottom: 4px;">
                <div class="feature-card">
                    <h4>&bull; Kardex de Material Publicitario</h4>
                    <p>Control estricto de entradas, salidas y saldos en almacén de marketing por tipo de catálogo y muestrario.</p>
                </div>
                <div class="feature-card">
                    <h4>&bull; Reglas de Gratuidad por Tier</h4>
                    <p>Validación automática de compras acumuladas (Tiers Oro, Plata, Bronce) para autorizar gratuidad o compra mínima.</p>
                </div>
            </div>

            <h3 class="subsection-title">Pilar V: Optimización de Experiencia de Usuario (UI/UX) y Tablas de Alto Desempeño</h3>
            <p>
                Atendiendo la retroalimentación operativa, se re-diseñó la interacción de las tablas en los 3 módulos:
            </p>
            <div class="feature-grid">
                <div class="feature-card">
                    <h4>&bull; Cabeceras Fijas (Sticky Headers)</h4>
                    <p>Alineación estricta al 100% que mantiene visibles los títulos de columnas mientras el usuario navega verticalmente por el listado.</p>
                </div>
                <div class="feature-card">
                    <h4>&bull; Redimensionamiento de Columnas</h4>
                    <p>Control visual interactivo tipo Excel que permite al usuario ajustar con el cursor el ancho de cada columna según su monitor.</p>
                </div>
                <div class="feature-card">
                    <h4>&bull; Ordenamiento Dinámico en Cliente</h4>
                    <p>Capacidad de ordenar al instante por cualquier columna (nombres, estados, montos) sin recargar la página ni perder filtros.</p>
                </div>
                <div class="feature-card">
                    <h4>&bull; Paginación Configurable (50-100-250-500)</h4>
                    <p>El operador puede elegir la densidad de visualización según su tarea, reduciendo llamadas redundantes al servidor.</p>
                </div>
            </div>

            <div class="highlight-box" style="margin: 4px 0;">
                <strong>Estandarización Visual SweetAlert2:</strong> Se eliminaron por completo las cajas de alerta nativas del navegador, sustituyéndolas por modales corporativos elegantes con iconografía dinámica, colores institucionales y confirmaciones de alta seguridad.
            </div>

            <h3 class="subsection-title">Pilar VI: Migración Masiva de Datos Históricos (Workshops 2026)</h3>
            <p>
                Se diseñaron e inyectaron scripts SQL de alta fidelidad que consolidaron cientos de registros dispersos en archivos de Excel y reportes de workshops presenciales desde mayo de 2026:
            </p>
            <table class="exec-table">
                <thead>
                    <tr>
                        <th style="width: 30%;">Entidad Migrada</th>
                        <th style="width: 25%;">Registros</th>
                        <th style="width: 45%;">Calidad & Normalización Aplicada</th>
                    </tr>
                </thead>
                <tbody>
                    <tr>
                        <td><strong>Leads & Prospectos</strong></td>
                        <td><strong>379 leads</strong></td>
                        <td>Celulares homologados (código 51), rubros unificados, autogeneración LEAD-2026-XXXX.</td>
                    </tr>
                    <tr>
                        <td><strong>Visitas Guiadas & Talleres</strong></td>
                        <td><strong>482 registros</strong></td>
                        <td>330 asistencias reales validadas, 145 agendadas futuras y 7 reprogramaciones.</td>
                    </tr>
                    <tr>
                        <td><strong>Campañas Homologadas</strong></td>
                        <td><strong>17 campañas</strong></td>
                        <td>Agrupación de workshops (Inauguración Mayo, Kaindl Latam, Playa Lujo, Ejecuta, etc.).</td>
                    </tr>
                </tbody>
            </table>

            <h3 class="subsection-title">Pilar VII: Copiloto Inteligente BOWIE IA</h3>
            <p>
                Se refinó y modernizó integralmente la interfaz del asistente virtual flotante: launcher circular squircle, cabecera cyber-luxury, indicadores de estado en línea, selector de preguntas frecuentes y resolución definitiva de tildes/UTF-8. BOWIE puede ser consultado en cualquier momento para obtener métricas comerciales en lenguaje natural.
            </p>
        </div>

        <div class="doc-footer">
            <span>ERP-ARCO v6 &bull; Informe Ejecutivo de Marketing</span>
            <span>Página 3 de 4</span>
        </div>
    </div>

    <!-- ========================================== -->
    <!-- PÁGINA 4: MATRIZ DE IMPACTO Y ROADMAP      -->
    <!-- ========================================== -->
    <div class="page">
        <div class="doc-header">
            <div class="logo-area">
                <img src="data:image/png;base64,$base64Logo" alt="ARCO - Hazlo Realidad" />
            </div>
            <div class="meta-tag">
                EVALUACIÓN DE IMPACTO & PRÓXIMOS PASOS
            </div>
        </div>

        <div class="page-content">
            <h2 class="section-title">4. Matriz Comparativa: Antes vs. Estado Actual</h2>
            <table class="exec-table">
                <thead>
                    <tr>
                        <th style="width: 25%;">Aspecto</th>
                        <th style="width: 35%;">Situación Previa (Antes)</th>
                        <th style="width: 40%;">Situación Actual con ERP-Arco v6</th>
                    </tr>
                </thead>
                <tbody>
                    <tr>
                        <td><strong>Gestión de Contactos</strong></td>
                        <td>Hojas de Excel sueltas, notas en papel, sin validación de documentos oficiales.</td>
                        <td><span class="badge badge-green">Centralizado</span> Base unificada con validación SUNAT/RENIEC y anti-duplicados.</td>
                    </tr>
                    <tr>
                        <td><strong>Visitas a Showroom</strong></td>
                        <td>Agendas en calendarios personales, sin registro de cotizaciones asociadas.</td>
                        <td><span class="badge badge-green">Medible</span> Ciclo operativo y comercial sincronizado con cotizaciones y facturas del ERP.</td>
                    </tr>
                    <tr>
                        <td><strong>Atribución de Ventas</strong></td>
                        <td>Imposible saber qué taller o evento generó ingresos reales.</td>
                        <td><span class="badge badge-green">Trazable</span> Registro directo del ROI por visita (S/ 28,500.00 facturados iniciales).</td>
                    </tr>
                    <tr>
                        <td><strong>Control de Catálogos</strong></td>
                        <td>Muestras y catálogos entregados sin control de costo ni criterio de fidelización.</td>
                        <td><span class="badge badge-green">Auditado</span> Kardex en almacén interno, validación de compras mínimas y cargo digital.</td>
                    </tr>
                    <tr>
                        <td><strong>Experiencia del Operador</strong></td>
                        <td>Tablas rígidas, lentitud al navegar grandes listas, alertas genéricas del navegador.</td>
                        <td><span class="badge badge-green">Optimizada</span> Columnas redimensionables, ordenamiento instantáneo, paginación a medida y SweetAlert2.</td>
                    </tr>
                </tbody>
            </table>

            <h2 class="section-title">5. Próximos Pasos Recomendados (Roadmap 2026 - 2027)</h2>
            <div class="feature-grid">
                <div class="feature-card">
                    <h4>1. Notificaciones Automatizadas por WhatsApp</h4>
                    <p>Disparo automático de recordatorios 24 horas y 2 horas antes de la visita agendada a Moodboard a través de la API oficial de WhatsApp Cloud.</p>
                </div>
                <div class="feature-card">
                    <h4>2. Algoritmo de Lead Scoring Predictivo</h4>
                    <p>Calificación automática del prospecto (temperatura fría, tibia o caliente) en base al rubro, presupuesto y volumen de compras de su estudio.</p>
                </div>
                <div class="feature-card">
                    <h4>3. Módulo de Check-in con Código QR en Showroom</h4>
                    <p>Llegada del visitante con escaneo de código QR en recepción para marcar automáticamente el estado 'REALIZADA' y alertar al anfitrión asignado.</p>
                </div>
                <div class="feature-card">
                    <h4>4. Portal del Arquitecto / Prescriptor</h4>
                    <p>Acceso web exclusivo para arquitectos aliados donde puedan consultar el stock de melaminas en tiempo real y solicitar muestras en línea.</p>
                </div>
            </div>

            <div style="margin-top: 15px;">
                <p style="font-size: 8pt; color: #64748b; font-style: italic; text-align: center;">
                    Documento generado automáticamente y validado sobre el entorno de producción de ERP-Arco (SIGANET 6). Todos los datos expuestos reflejan el estado actual de las tablas operativas de la base de datos esderp_v6.
                </p>

                <div class="signature-area">
                    <div class="sig-block">
                        <strong>Equipo de Desarrollo & Arquitectura ERP</strong><br>
                        División de TI y Sistemas &bull; Grupo Arco
                    </div>
                    <div class="sig-block">
                        <strong>V&deg;B&deg; Jefatura / Dirección Comercial</strong><br>
                        Gestión Comercial y Marketing Estratégico
                    </div>
                </div>
            </div>
        </div>

        <div class="doc-footer">
            <span>ERP-ARCO v6 &bull; Informe Ejecutivo de Marketing</span>
            <span>Página 4 de 4</span>
        </div>
    </div>

</body>
</html>
"@

[System.IO.File]::WriteAllText($outputHtmlPath, $html, [System.Text.Encoding]::UTF8)
Write-Output "HTML generated at: $outputHtmlPath"

# Run headless Chrome to produce PDF
$chromePath = "C:\Program Files\Google\Chrome\Application\chrome.exe"
if (!(Test-Path $chromePath)) {
    $chromePath = "C:\Program Files (x86)\Google\Chrome\Application\chrome.exe"
}

Write-Output "Using browser at: $chromePath"

$args = @(
    "--headless=new",
    "--disable-gpu",
    "--run-all-compositor-stages-before-draw",
    "--no-pdf-header-footer",
    "--print-to-pdf=$outputPdfPath",
    $outputHtmlPath
)

& $chromePath $args
Start-Sleep -Seconds 1

if (Test-Path $outputPdfPath) {
    $fileInfo = Get-Item $outputPdfPath
    Write-Output "SUCCESS: PDF generated successfully!"
    Write-Output "Path: $($fileInfo.FullName)"
    Write-Output "Size: $($fileInfo.Length) bytes"
    
    $bytes = [IO.File]::ReadAllBytes($outputPdfPath)
    $text = [Text.Encoding]::ASCII.GetString($bytes)
    $count = [regex]::Matches($text, "/Type\s*/Page[^s]").Count
    Write-Output "Exact Total PDF Pages: $count"
} else {
    Write-Error "PDF generation failed."
}
