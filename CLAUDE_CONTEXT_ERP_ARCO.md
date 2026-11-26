# DOCUMENTO MAESTRO DE CONTEXTO TÉCNICO Y FUNCIONAL PARA CLAUDE
# PROYECTO: ERP-Arco (SIGANET 6 / ERP-Arco n5)
> **Fecha de Actualización:** 24 de Noviembre de 2026  
> **Destinatario:** Claude (Asistente de Desarrollo y Arquitectura)  
> **Propósito:** Transferencia completa del contexto operativo, técnico, arquitectónico y del estado actual ("dónde vamos") para continuar el desarrollo del sistema sin fricción.

---

## 1. RESUMEN EJECUTIVO Y DOMINIO DEL NEGOCIO

### ¿Qué es ERP-Arco?
**ERP-Arco** (identificado técnicamente como `ERP-Arco n5` o comercialmente `SIGANET 6`) es el sistema ERP central y misional de la empresa **Arco S.A.C.**, corporación líder en el sur del Perú (sedes en Tacna, Ilo, Moquegua) dedicada a:
- La importación, distribución y venta minorista/mayorista de **tableros de melamina** (marcas líderes: Pelíkano, Vesto, Masisa), madera, tapacantos, ferretería para muebles, drywall, techos y acabados de construcción.
- Servicios industriales complementarios: **corte computarizado de melamina**, enchape/pegado de tapacanto, perforación de bisagras y ranurado.
- Innovación comercial: Espacios experienciales **Moodboard & Showroom**, talleres de diseño para arquitectos/diseñadores y fidelización de clientes B2B/B2C mediante entrega estratégica de catálogos y muestrarios.

### Módulos Principales del ERP:
1. **Comercial y Ventas (`Areas/VT`):** Cotizaciones, pedidos, facturación en punto de venta (POS), vendedores, comisiones.
2. **Facturación Electrónica SUNAT (`Areas/FE`):** Emisión y comunicación de Boletas, Facturas, Notas de Crédito, Notas de Débito y Guías de Remisión Electrónicas (UBL 2.1).
3. **Inventarios y Almacenes (`Areas/IV`):** Gestión multialmacén, control de stock físico y valorizado, traslados entre sedes, Kardex físico y permanente.
4. **Almacenes Internos & Merchandising (`Areas/MK` y `Areas/IV`):** Control logístico de materiales no comerciales (catálogos, muestrarios, uniformes de personal, herramientas y merchandising).
5. **Compras y Logística (`Areas/CM`):** Órdenes de compra nacionales e internacionales, proveedores, importaciones.
6. **Tesorería y Créditos (`Areas/TS`):** Cajas chicas, flujo bancario, cuentas por cobrar, cuentas por pagar y letras.
7. **Recursos Humanos / Capital Humano (`Areas/RH`):** Gestión de personal, áreas organizacionales, cargos laborales y sincronización automática de marcaciones de reloj biométrico (asistencia, horas extras, tardanzas).
8. **Marketing & Prospección Comercial (`Areas/MK`):** Módulo nuevo y estratégico para captación de leads, visitas guiadas a showroom, workshops, reglas de fidelización y Business Intelligence (BI).
9. **Producción (`Areas/PD`):** Planificación de corte y optimización de tableros de melamina.
10. **Asistente Virtual IA ("Bowie Copilot"):** Widget interactivo integrado en el layout para consultas inteligentes conectado vía Google Gemini API.

---

## 2. ARQUITECTURA TÉCNICA Y STACK TECNOLÓGICO

### Backend & Framework
- **Lenguaje:** C# 9.0
- **Framework Base:** **.NET 5.0** (`net5.0`)
- **Arquitectura de Software:** N-Tier / Clean Architecture orientada a servicios y proxies tipados:
  ```
  [ESD.ERP.Web.v6] (ASP.NET Core 5 MVC + Razor + Runtime Compilation)
          │
          ▼
  [ESD.ERP.WebApiProxy.v6] (Proxies cliente fuertemente tipados)
          │  (HTTP / REST)
          ▼
  [ESD.ERP.WebApi.v6] (ASP.NET Core 5 Web API)
          │
          ▼
  [ESD.ERP.Business.v6] (Lógica de Negocios: validaciones, reglas, transacciones)
          │
          ▼
  [ESD.ERP.Repository.v6] (Acceso a Datos: Dapper / ADO.NET / Stored Procedures / SqlClient)
          │
          ▼
  [SQL Server] (Bases de datos: esderp_v6 en Desarrollo / esderp_v6_prod en Producción)
  ```
- **Proyectos de Soporte y Dominio:**
  - `ESD.ERP.Domain.v6`: Entidades puras del dominio empresarial.
  - `ESD.ERP.DTO.v6`: Data Transfer Objects para serialización entre capas.
  - `ESD.ERP.Common.v6`: Clases utilitarias, constantes y enumeraciones.
  - `ESD.Core.*` (`ESD.Core.v1`, `ESD.Core.Data.v1`, `ESD.Core.Service.v1`, `ESD.Core.Web.v1`): Framework base reutilizable corporativo.
- **Inyección de Dependencias:** **Unity** (`Unity.Microsoft.DependencyInjection 5.11.5`).
- **Logging:** NLog 5.2.8.
- **Librerías de Procesamiento de Documentos:**
  - **EPPlus 7.0.10** (`LicenseContext = NonCommercial`): Lectura, parsing y exportación masiva de hojas Excel (.xlsx).
  - **iText 7 (8.0.3)** con `bouncy-castle-adapter`: Generación dinámica de cargos de recepción, comprobantes y reportes en PDF.

---

## 3. FRONTEND, UI/UX Y REGLAS DE DISEÑO

### Plantilla y Componentes
- **Plantilla Base:** **AdminLTE 3** montada sobre **Bootstrap 4.6**.
- **Modos Visuales Soportados:** **Modo Claro** y **Modo Oscuro nativo** (`dark-mode` en etiqueta `body`).
- **Iconografía:** FontAwesome 5 y 6 Free.
- **Librerías JavaScript:**
  - `jQuery 3.x`: Manipulación DOM y llamadas AJAX asíncronas.
  - `DataTables.net`: Tablas interactivas con ordenamiento, paginación server-side o client-side, búsqueda rápida y exportación.
  - `Select2`: Combos con autocompletado y búsqueda remota.
  - `SweetAlert2` y `Toastr`: Diálogos modales interactivos y alertas flotantes.
  - `Chart.js`: Gráficos de barras, líneas y donas en los dashboards de Marketing.
  - `Interact.js`: Habilita arrastre libre (drag & drop) y fijación persistente del widget flotante de Bowie.

### ⚠️ REGLAS DE ORO DE UI/UX PARA CLAUDE (MUY IMPORTANTE)
1. **Soporte Estricto de Tema Oscuro (`dark-mode`):**
   - **NUNCA** coloques estilos en línea con colores claros fijos como `style="background: #fff;"` o `style="background-color: #f8f9fa;"` en contenedores, tarjetas o paneles. En tema oscuro, esto produce "cajas blancas deslumbrantes" ilegibles.
   - Si creas un contenedor con fondo personalizado, utiliza siempre selectores contextuales para modo oscuro:
     ```css
     .mi-panel { background-color: #f8f9fa; color: #212529; }
     body.dark-mode .mi-panel { background-color: #343a40 !important; color: #f8f9fa !important; border-color: #4b545c !important; }
     ```
   - En tablas DataTables, no fuerces estilos de borde o fondo que rompan el estilo `.table-dark` de AdminLTE.
2. **Manejo de Multisesión (`cid`):**
   - El sistema opera con URLs con querystring `cid` (ej: `/Home?cid=pT7RY...`). Este token encapsula la sesión del usuario, la empresa activa y la sede seleccionada.
   - En llamadas AJAX o redirecciones dentro de Razor, respeta la variable global `AppHelper` o la construcción de URLs de la aplicación para no perder la sede ni el periodo contable activo.
3. **Estructura de Retorno de Controladores MVC/Ajax:**
   - Para llamadas asíncronas (POST/GET), los métodos en los controladores deben retornar:
     ```csharp
     return Json(new { success = true, message = "Operación exitosa.", data = resultado });
     // O en caso de error:
     return Json(new { success = false, message = "Detalle del error..." });
     ```

---

## 4. BASE DE DATOS Y SQL SERVER

### Entornos y Conexión
- **Motor:** Microsoft SQL Server 2017 / 2019 / 2022.
- **Base de Datos de Desarrollo:** `esderp_v6` en servidor local (`localhost`).
- **Base de Datos de Producción:** Servidor oficial de producción (con copia espejo local `esderp_v6_prod` para validaciones comparativas).
- **Collation:** `Modern_Spanish_CI_AS`.

### ⚠️ REGLAS CRÍTICAS DE BASE DE DATOS (EVITAR BUGS GRAVES)
1. **Tablas con Claves Primarias No-Identity y Secuencias SQL Server:**
   - La mayoría de tablas transaccionales centrales (como `dbo.mov_almacen` y `dbo.mov_alm_prod`) **NO son IDENTITY**.
   - En su lugar, el sistema genera las claves primarias mediante **Secuencias de SQL Server** (`mov_almacen_seq`, `mov_alm_prod_seq`, etc.) o mediante `ISNULL(MAX(id), 0) + 1`.
   - **CANDADO OBLIGATORIO:** Siempre que ejecutes un script masivo o inserción directa que incremente los IDs de estas tablas, **DEBES realinear inmediatamente la secuencia SQL correspondiente al `MAX(id) + 1`**:
     ```sql
     DECLARE @max_prod_id BIGINT;
     SELECT @max_prod_id = ISNULL(MAX(mov_alm_prod_id), 0) FROM dbo.mov_alm_prod;
     DECLARE @sql NVARCHAR(MAX) = N'ALTER SEQUENCE mov_alm_prod_seq RESTART WITH ' + CAST(@max_prod_id + 1 AS NVARCHAR(30));
     EXEC sp_executesql @sql;
     ```
     *Si omites este paso, los usuarios en la web recibirán errores de "Clave duplicada / Primary Key Violation" al intentar registrar nuevas ventas o movimientos de almacén.*
2. **Campo `descripcion` en Detalles de Almacén (`dbo.mov_alm_prod`):**
   - En la tabla de detalles de movimiento de almacén, el campo `descripcion` **DEBE ser una cadena vacía `''`** (o NULL), **NO el nombre del producto ni palabras inventadas como 'CARGA'**.
   - *Razón:* El ERP realiza un `JOIN` dinámico con la tabla `dbo.producto` para mostrar el nombre oficial del producto. Si se escribe en `descripcion`, la interfaz concatena o duplica innecesariamente el texto en pantalla.
3. **Estructura Multi-Sede y Multi-Periodo:**
   - `empresa_id = 1`: ARCO S.A.C.
   - `periodo_emp_sede_id`: Identifica conjuntamente la empresa, sede física y año contable (ej. `11` = Sede Central Tacna 2026; `12` = Sede 2 Ilo 2026).
   - `almacen_id`: Identifica el almacén físico (ej. `1` = Principal Tacna, `2` = Tienda Bolognesi, `3` = Almacén Ilo).
   - `dbo.mov_alm_corre`: Tabla que gobierna los números correlativos de movimientos por sede y almacén (`tipo_mov_alma_id`: 1 = Ingreso, 2 = Salida).
4. **Uso de Tablas Temporales en Scripts SQL:**
   - Siempre define campos de texto temporales con `COLLATE DATABASE_DEFAULT` para evitar errores de colisión de intercalación entre la base temporal `tempdb` y la base de datos operativa.

---

## 5. DETALLE DE MÓDULOS RECIENTES Y FUNCIONALIDADES CLAVE

### A. Módulo de Marketing y Gestión de Leads & Visitas (`Areas/MK`)
Desarrollado integralmente para profesionalizar la captación y seguimiento comercial:
1. **Gestión de Leads & Prospección (`LeadController.cs`, `Views/Lead/Index.cshtml`):**
   - Captación omnicanal: Formularios de Capacitación, WhatsApp Web, Redes Sociales, Visitas Moodboard, Showroom/Tienda y Prospección Directa.
   - Estados del Lead: `NUEVO`, `CONTACTADO`, `CALIFICADO`, `COTIZANDO`, `CONVERTIDO_CLIENTE`, `DESCARTADO`.
   - Botón directo de **WhatsApp integrado**: genera enlace con mensaje predefinido para apertura en WhatsApp Web / Desktop.
   - Validación anti-duplicados por número de documento (DNI/RUC) y celular.
   - Importación masiva desde Excel con mapeo dinámico de columnas y validaciones.
2. **Visitas Guiadas, Moodboard & Showroom (`VisitaMoodboardController.cs`, `Views/VisitaMoodboard/Index.cshtml`):**
   - Agenda comercial y registro de talleres ("Workshop Pelíkano", "Workshop Playa Lujo").
   - Ciclo de vida: `AGENDADA` -> `REALIZADA` -> `COTIZACION ENVIADA` -> `GANADA FACTURADA` o `NO ASISTIO / PERDIDA`.
   - Atribución comercial automática: Stored procedure `dbo.sp_mk_vincular_comprobante_lead` que rastrea cotizaciones y comprobantes emitidos en el ERP para atribuir la venta generada a la visita correspondiente.
3. **Entrega de Catálogos y Muestrarios (`EntregaCatalogoController.cs`, `Views/EntregaCatalogo/`):**
   - Flujo logístico y de fidelización comercial de 4 fases completadas.
   - **Evaluación Automática de Reglas de Fidelización (Gerencia):** Analiza automáticamente las compras de los últimos 12 meses y la recurrencia mensual del cliente. Si el cliente supera el umbral (ej. S/ 8,000 anuales), califica para entrega bonificada/obsequio. Si no lo cumple, el sistema exige justificación comercial como "Excepción" o cambio a "Venta Directa".
   - **Integración con Almacenes Internos:** Al registrar la entrega, descuenta automáticamente las unidades del almacén interno (`almacen_interno_id = 1`); al anular, repone el stock.
   - Emisión de cargo de entrega en PDF y comprobante de entrega.
4. **Segmentación Comercial Dinámica 3D (`SegmentacionController.cs`, `Views/Segmentacion/Index.cshtml`):**
   - Cruce multidimensional en tiempo real:
     - Dimensión 1: Comportamiento de Compra (monto histórico, recurrencia, sin compras).
     - Dimensión 2: Perfil y Rubro (Arquitectos, Diseñadores, Carpinteros, Distribuidores, Público General) y Ubicación Geográfica (Distrito/Zona).
     - Dimensión 3: Interacción Moodboard & Talleres y Canales de Origen.
   - Generación de audiencias exportables a Excel para campañas de WhatsApp masivo y correos.
5. **Dashboard Marketing BI (`DashboardMarketingController.cs`, `Views/DashboardMarketing/Index.cshtml`):**
   - Centro de Inteligencia Comercial & Marketing.
   - **Embudo de Conversión (Funnel):** Barras dinámicas con porcentajes de Asistencia efectiva, Cotizaciones formales y Cierres facturados.
   - Gráficos mensuales de evolución de leads por canal (Chart.js).
   - Ranking de rendimiento por Asesor Comercial anfitrión del Showroom.
   - Métricas de ventas atribuidas y valor monetario de fidelización.

### B. Almacenes Internos & Merchandising
- Control de stock de artículos que no se comercializan como mercadería regular pero representan valor para la empresa: catálogos, muestras de melamina, gorros, polos, uniformes de personal, herramientas de trabajo.
- **Kardex de Unidades:** Cuenta con selector múltiple de productos (`ProductoListPopup.cshtml`) con checkboxes, selección masiva y contador dinámico.

### C. Estructura Organizacional & Asistencia Biométrica (RH)
- Creación de tabla maestra `dbo.area` con las 8 áreas oficiales de la empresa.
- Asignación de los 39 cargos laborales oficiales mapeados en `dbo.cargo_perso` con llaves foráneas a `area_id`.
- Sincronización de marcaciones biométricas (`dbo.sp_perso_marca_sincronizarMarcacion`): Algoritmo que procesa entradas, salidas, cálculo de refrigerio, tolerancia, horas extras y soporte específico para jornadas reducidas de sábados.

---

## 6. DÓNDE ESTAMOS HOY ("DÓNDE VAMOS")

### Estado Actual del Proyecto (Noviembre 2026)
Nos encontramos en la fase inmediata del **Pase a Producción Mayor de Noviembre 2026**. Hacía tiempo que no se realizaba un pase general a producción, por lo que se consolidaron todas las migraciones y ajustes pendientes:

1. **Migraciones SQL Consolidadas (`Scripts/Migraciones_SQL/`):**
   - `00_Pase_A_Produccion_Consolidado_20261121.sql`: Script consolidado con chequeos de pre-existencia.
   - `04_Creacion_Areas_Y_Cargos_Empresa.sql`: Crea `dbo.area`, adecúa `cargo_perso` y `personal`, e inserta las 8 áreas y 39 cargos laborales.
   - `Marketing_Leads_Visitas_Segmentacion_20261119.sql`: Crea tablas de marketing (`mk_lead`, `mk_visita_guiada`), índices, SPs y menús del sistema (195 al 199).
   - `01_Migracion_Leads_Workshops_Moodboard.sql`: Carga oficial de **374 prospectos/leads** históricos oficiales.
   - `02_Migracion_Visitas_Guiadas_Workshops.sql`: Carga oficial de **483 visitas guiadas** oficiales.
   - `05_Actualizar_SP_SincronizarMarcaciones.sql`: Actualización del procedimiento de marcaciones de reloj.
   - `Ejecutar_Pase_Produccion.ps1`: Script automatizador en PowerShell para ejecutar el pase secuencialmente con validación de transacciones y cálculo de tiempos.
2. **Ajustes de Inventario Almacén Ilo (`Ajustes_inv.xlsx`):**
   - El área de almacén proporcionó un Excel con diferencias físicas en Almacén Ilo (`almacen_id = 3`, `periodo_emp_sede_id = 12`):
     - Ingreso `I000000416`: 473 ítems (17,275 unidades).
     - Salida `S000014356`: 426 ítems (8,380 unidades).
     - Total: 899 productos verificados al 100% en la base de datos.
   - El script definitivo inserta cabeceras si no existen, genera detalles con `descripcion = ''`, actualiza correlativos en `dbo.mov_alm_corre` (a 416 y 14356) y **reajusta las secuencias SQL Server al MAX real + 1**.
3. **Afinamiento Reciente de UI/UX:**
   - Corrección de contrastes en **Tema Oscuro** en todas las vistas de Marketing y Entrega de Catálogos (eliminación de recuadros blancos fijos, badges con contraste optimizado).
   - Corrección del desborde de texto en el widget de **Embudo de Conversión (Funnel)** en Dashboard Marketing (`white-space: nowrap; min-width: fit-content;`).
   - Ajuste de espaciado visual en los botones rápidos de filtro de fecha (debajo del input "Desde") en Entrega de Catálogos.
   - Verificación de compilación limpia de la solución en .NET 5 (0 errores).

---

## 7. GUÍA RÁPIDA DE COMANDOS Y DESPLIEGUE

### Compilación Local
Para verificar que el proyecto compila sin errores en cualquier momento:
```powershell
dotnet build "ESD.ERP.Web.v6\ESD.ERP.Web.v6.csproj"
```

### Publicación a Servidor de Archivos (Ruta Oficial de Pase)
En Visual Studio, se utiliza el perfil `FolderProfile` que publica directamente en las carpetas compartidas de red:
- **Aplicación Web:** `\\192.168.1.5\FileServer\TI\ERP-Arco n5\pase-21.11.2026\webv6`
- **WebApi:** `\\192.168.1.5\FileServer\TI\ERP-Arco n5\pase-21.11.2026\webapiv6`

O mediante línea de comandos:
```powershell
dotnet publish "ESD.ERP.Web.v6\ESD.ERP.Web.v6.csproj" -c Release -o "\\192.168.1.5\FileServer\TI\ERP-Arco n5\pase-21.11.2026\webv6"
dotnet publish "ESD.ERP.WebApi.v6\ESD.ERP.WebApi.v6.csproj" -c Release -o "\\192.168.1.5\FileServer\TI\ERP-Arco n5\pase-21.11.2026\webapiv6"
```

### Ejecución de Migraciones SQL en PowerShell
```powershell
cd "d:\DevArco\erp_arco\ERP-Arco n5\Scripts\Migraciones_SQL"
.\Ejecutar_Pase_Produccion.ps1 -Server "localhost" -Database "esderp_v6"
```

---

## 8. MAPA DE ARCHIVOS CLAVE PARA REFERENCIA RÁPIDA

| Ruta Relativa | Propósito / Contenido |
| :--- | :--- |
| `ESD.ERP.Web.v6/Areas/MK/Controllers/` | Controladores de Marketing (`DashboardMarketingController`, `LeadController`, `VisitaMoodboardController`, `EntregaCatalogoController`, `SegmentacionController`, `AlmacenInternoController`). |
| `ESD.ERP.Web.v6/Areas/MK/Views/` | Vistas Razor (.cshtml) con soporte tema claro/oscuro para todos los submódulos de Marketing. |
| `ESD.ERP.Web.v6/Infrastructure/MarketingLeadsHelper.cs` | Helper de alto rendimiento con consultas SQL y DTOs para Leads, Visitas y Dashboard. |
| `ESD.ERP.Web.v6/Infrastructure/DatabaseConnectionHelper.cs` | Resuelve la cadena de conexión activa con fallbacks transparentes. |
| `ESD.ERP.Web.v6/Infrastructure/DataController.cs` | Controlador base con inyección de proxies, manejo de `cid` y contexto de sesión. |
| `Scripts/Migraciones_SQL/` | Scripts SQL oficiales de pase a producción, migraciones de datos y automatizadores. |
| `Documentos/` | Informes ejecutivos, manuales y reportes en HTML/PDF. |

---

> **Mensaje para Claude:**  
> Ahora tienes todo el panorama conceptual, arquitectónico y operativo del ERP-Arco. Cualquier desarrollo, consulta o ajuste debe respetar la compatibilidad con .NET 5, el soporte estricto de Tema Oscuro de AdminLTE 3, la alineación de secuencias SQL Server y las reglas de negocio aquí detalladas.
