-- =============================================================================
-- PROPUESTA TÉCNICA MARKETING & TECNOLOGÍA: ERP-ARCO (SIGANET 6)
-- MÓDULO DE LEADS, VISITAS MOODBOARD Y SEGMENTACIÓN COMERCIAL
-- Migración SQL: Creación de tablas, índices, menús, permisos y SP de atribución
-- Fecha: 19 de Noviembre de 2026
-- =============================================================================

-- USE esderp_v6; -- Seleccionar base de datos de producción antes de ejecutar
GO

-- 1. TABLA mk_lead (Entidad Independiente de Prospección con Llave Tripartita)
IF NOT EXISTS (
    SELECT *
    FROM INFORMATION_SCHEMA.TABLES
    WHERE
        TABLE_NAME = 'mk_lead'
) BEGIN
CREATE TABLE dbo.mk_lead (
    lead_id INT IDENTITY (1, 1) PRIMARY KEY,
    codigo VARCHAR(20) NOT NULL, -- Ej: LEAD-2026-0001
    tipo_documento_id INT NOT NULL DEFAULT 1, -- 1: DNI, 2: RUC, 3: CE
    num_documento VARCHAR(20) NOT NULL,
    nombres VARCHAR(150) NULL,
    apellidos VARCHAR(150) NULL,
    razon_social VARCHAR(250) NULL,
    nombre_comercial VARCHAR(250) NULL,
    celular VARCHAR(30) NULL, -- Formato estandarizado nacional 519XXXXXXXX
    telefono_fijo VARCHAR(30) NULL,
    correo VARCHAR(150) NULL,
    linea_negocio VARCHAR(50) NOT NULL DEFAULT 'DISTRIBUCIÓN B2B', -- DISTRIBUCIÓN B2B | PROYECTOS / VENTA DIRECTA
    rubro_perfil VARCHAR(80) NOT NULL DEFAULT 'Arquitecto / Diseñador', -- Distribuidor / Ferretería, Arquitecto / Diseñador, Constructor / Contratista, Cliente Final
    canal_origen VARCHAR(80) NOT NULL DEFAULT 'WhatsApp Web / Redes', -- Formulario Capacitación, WhatsApp Web / Redes, Visita Moodboard, Showroom / Tienda, Prospección
    codigo_campana VARCHAR(50) NULL, -- Ej: CAP-2026-11, FERIA-CONSTR-01
    departamento_id INT NULL,
    provincia_id INT NULL,
    distrito_id INT NULL,
    ubigeo VARCHAR(10) NULL,
    direccion VARCHAR(250) NULL,
    ciiu VARCHAR(20) NULL,
    asesor_usuario_id INT NULL,
    empresa_sede_id INT NOT NULL DEFAULT 1, -- 1: Central, 2: Ilo
    estado_lead VARCHAR(30) NOT NULL DEFAULT 'NUEVO', -- NUEVO, CONTACTADO, CALIFICADO, COTIZANDO, CONVERTIDO_CLIENTE, DESCARTADO
    cliente_id INT NULL, -- FK a dbo.proveedor(proveedor_id)
    total_cotizado DECIMAL(14, 2) NOT NULL DEFAULT 0.00,
    total_facturado DECIMAL(14, 2) NOT NULL DEFAULT 0.00,
    fecha_primera_compra DATETIME NULL,
    fecha_ultima_compra DATETIME NULL,
    notas VARCHAR(500) NULL,
    estado CHAR(1) NOT NULL DEFAULT 'A',
    usuario_creacion_id INT NULL,
    fecha_creacion DATETIME NOT NULL DEFAULT GETDATE (),
    usuario_modifica_id INT NULL,
    fecha_modifica DATETIME NULL
);

CREATE NONCLUSTERED INDEX IX_mk_lead_documento ON dbo.mk_lead (num_documento);

CREATE NONCLUSTERED INDEX IX_mk_lead_celular ON dbo.mk_lead (celular);

CREATE NONCLUSTERED INDEX IX_mk_lead_correo ON dbo.mk_lead (correo);

CREATE NONCLUSTERED INDEX IX_mk_lead_cliente_id ON dbo.mk_lead (cliente_id);

CREATE NONCLUSTERED INDEX IX_mk_lead_rubro ON dbo.mk_lead (rubro_perfil);

CREATE NONCLUSTERED INDEX IX_mk_lead_canal ON dbo.mk_lead (canal_origen);

PRINT 'Tabla dbo.mk_lead creada exitosamente.';

END
GO

-- 2. TABLA mk_visita_guiada (Seguimiento de Recorrido Moodboard y Embudo Comercial)
IF NOT EXISTS (
    SELECT *
    FROM INFORMATION_SCHEMA.TABLES
    WHERE
        TABLE_NAME = 'mk_visita_guiada'
) BEGIN
CREATE TABLE dbo.mk_visita_guiada (
    visita_id INT IDENTITY (1, 1) PRIMARY KEY,
    codigo VARCHAR(20) NOT NULL, -- Ej: VIS-2026-0001
    empresa_sede_id INT NOT NULL DEFAULT 1,
    lead_id INT NULL, -- FK mk_lead
    cliente_id INT NULL, -- FK proveedor
    nombre_contacto VARCHAR(200) NOT NULL,
    tipo_documento_id INT NOT NULL DEFAULT 1,
    num_documento VARCHAR(20) NULL,
    celular VARCHAR(30) NULL,
    correo VARCHAR(150) NULL,
    fecha_hora_visita DATETIME NOT NULL,
    tipo_recorrido VARCHAR(80) NOT NULL DEFAULT 'Espacios de Materiales / Moodboard', -- Espacios de Materiales / Moodboard, Asesoría Técnica de Producto, Taller / Capacitación
    asesor_usuario_id INT NOT NULL,
    estado_operativo VARCHAR(30) NOT NULL DEFAULT 'AGENDADA', -- AGENDADA, REALIZADA, NO_ASISTIO, REPROGRAMADA
    estado_comercial VARCHAR(30) NOT NULL DEFAULT 'SIN_COTIZAR', -- SIN_COTIZAR, COTIZACION_ENVIADA, GANADA_FACTURADA, PERDIDA
    motivo_perdida VARCHAR(150) NULL,
    cotizacion_id INT NULL,
    comprobante_id INT NULL,
    monto_facturado DECIMAL(14, 2) NOT NULL DEFAULT 0.00,
    notas VARCHAR(500) NULL,
    estado CHAR(1) NOT NULL DEFAULT 'A',
    usuario_creacion_id INT NULL,
    fecha_creacion DATETIME NOT NULL DEFAULT GETDATE (),
    usuario_modifica_id INT NULL,
    fecha_modifica DATETIME NULL
);

CREATE NONCLUSTERED INDEX IX_mk_visita_lead_id ON dbo.mk_visita_guiada (lead_id);

CREATE NONCLUSTERED INDEX IX_mk_visita_fecha ON dbo.mk_visita_guiada (fecha_hora_visita);

CREATE NONCLUSTERED INDEX IX_mk_visita_asesor ON dbo.mk_visita_guiada (asesor_usuario_id);

CREATE NONCLUSTERED INDEX IX_mk_visita_estado_com ON dbo.mk_visita_guiada (estado_comercial);

PRINT 'Tabla dbo.mk_visita_guiada creada exitosamente.';

END
GO

-- Columnas de Recordatorio WhatsApp en mk_visita_guiada si no existen
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'mk_visita_guiada' AND COLUMN_NAME = 'recordatorio_enviado')
BEGIN
    ALTER TABLE dbo.mk_visita_guiada ADD recordatorio_enviado BIT NOT NULL DEFAULT 0;
END;
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'mk_visita_guiada' AND COLUMN_NAME = 'recordatorio_enviado_fecha')
BEGIN
    ALTER TABLE dbo.mk_visita_guiada ADD recordatorio_enviado_fecha DATETIME NULL;
END;
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'mk_visita_guiada' AND COLUMN_NAME = 'recordatorio_enviado_por')
BEGIN
    ALTER TABLE dbo.mk_visita_guiada ADD recordatorio_enviado_por INT NULL;
END;
GO

-- 3. STORED PROCEDURE DE VINCULACIÓN AUTOMÁTICA EN BACKGROUND CON FACTURACIÓN
CREATE OR ALTER PROCEDURE dbo.sp_mk_vincular_comprobante_lead
    @comprobante_id INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        DECLARE @proveedor_id INT, @monto_total DECIMAL(14,2), @fecha DATETIME, @cotiza_id INT;
        DECLARE @num_doc VARCHAR(30), @telefono VARCHAR(30), @email VARCHAR(150);

        SELECT 
            @proveedor_id = c.proveedor_id,
            @monto_total = ISNULL(c.monto_total, 0),
            @fecha = ISNULL(c.fecha, GETDATE()),
            @cotiza_id = c.cotiza_id
        FROM dbo.comprobante c
        WHERE c.comprobante_id = @comprobante_id;

        IF (@proveedor_id IS NULL OR @proveedor_id <= 0) RETURN;

        SELECT 
            @num_doc = RTRIM(LTRIM(ISNULL(p.num_doc_iden, ''))),
            @telefono = RTRIM(LTRIM(ISNULL(p.telefono, ''))),
            @email = RTRIM(LTRIM(ISNULL(p.email, '')))
        FROM dbo.proveedor p
        WHERE p.proveedor_id = @proveedor_id;

        IF (@num_doc = '' AND @telefono = '' AND @email = '') RETURN;

        -- Buscar Lead coincidente por llave tripartita
        DECLARE @lead_id INT = NULL;
        SELECT TOP 1 @lead_id = lead_id
        FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (@num_doc <> '' AND num_documento = @num_doc) OR
              (@telefono <> '' AND (celular LIKE '%' + RIGHT(@telefono, 8) OR @telefono LIKE '%' + RIGHT(celular, 8))) OR
              (@email <> '' AND correo = @email)
          )
        ORDER BY lead_id DESC;

        IF (@lead_id IS NOT NULL AND @lead_id > 0)
        BEGIN
            -- Actualizar estadísticas de facturación y cliente en mk_lead
            UPDATE dbo.mk_lead
            SET 
                cliente_id = @proveedor_id,
                total_facturado = total_facturado + @monto_total,
                fecha_primera_compra = ISNULL(fecha_primera_compra, @fecha),
                fecha_ultima_compra = @fecha,
                estado_lead = 'CONVERTIDO_CLIENTE',
                fecha_modifica = GETDATE()
            WHERE lead_id = @lead_id;

            -- Actualizar visitas guiadas recientes (últimos 90 días) que estaban pendientes de cierre
            UPDATE dbo.mk_visita_guiada
            SET 
                estado_comercial = 'GANADA_FACTURADA',
                comprobante_id = @comprobante_id,
                monto_facturado = monto_facturado + @monto_total,
                cotizacion_id = ISNULL(cotizacion_id, @cotiza_id),
                cliente_id = ISNULL(cliente_id, @proveedor_id),
                fecha_modifica = GETDATE()
            WHERE (lead_id = @lead_id OR cliente_id = @proveedor_id)
              AND estado_comercial IN ('SIN_COTIZAR', 'COTIZACION_ENVIADA')
              AND fecha_hora_visita >= DATEADD(DAY, -90, @fecha);
        END
    END TRY
    BEGIN CATCH
        -- Falla silenciosa y segura para garantizar CERO interrupción o ralentización en caja
        DECLARE @ErrMsg NVARCHAR(4000) = ERROR_MESSAGE();
    END CATCH
END
GO
PRINT 'SP dbo.sp_mk_vincular_comprobante_lead compilado exitosamente.';
GO

-- 4. CONFIGURACIÓN DE MENÚS EN dbo.menu
-- Agrupador: Gestión Comercial & Leads (ID 198) bajo Marketing (ID 155)
IF NOT EXISTS (
    SELECT 1
    FROM dbo.menu
    WHERE
        menu_id = 198
) BEGIN
INSERT INTO
    dbo.menu (
        menu_id,
        nombre,
        area,
        url,
        icono,
        menu_padre_id,
        orden,
        estado
    )
VALUES (
        198,
        N'Gestión de Leads & Visitas',
        'MK',
        '',
        'fas fa-bullseye',
        155,
        3,
        'A'
    );

END

-- Submenú 1: Leads y Prospección (ID 195)
IF NOT EXISTS (
    SELECT 1
    FROM dbo.menu
    WHERE
        menu_id = 195
) BEGIN
INSERT INTO
    dbo.menu (
        menu_id,
        nombre,
        area,
        url,
        icono,
        menu_padre_id,
        orden,
        estado
    )
VALUES (
        195,
        N'Leads y Prospección',
        'MK',
        'lead/index',
        'fas fa-user-plus',
        198,
        1,
        'A'
    );

END

-- Submenú 2: Visitas Moodboard (ID 196)
IF NOT EXISTS (
    SELECT 1
    FROM dbo.menu
    WHERE
        menu_id = 196
) BEGIN
INSERT INTO
    dbo.menu (
        menu_id,
        nombre,
        area,
        url,
        icono,
        menu_padre_id,
        orden,
        estado
    )
VALUES (
        196,
        N'Visitas Moodboard',
        'MK',
        'visitaMoodboard/index',
        'fas fa-swatchbook',
        198,
        2,
        'A'
    );

END

-- Submenú 3: Segmentación Dinámica (ID 197)
IF NOT EXISTS (
    SELECT 1
    FROM dbo.menu
    WHERE
        menu_id = 197
) BEGIN
INSERT INTO
    dbo.menu (
        menu_id,
        nombre,
        area,
        url,
        icono,
        menu_padre_id,
        orden,
        estado
    )
VALUES (
        197,
        N'Segmentación Dinámica',
        'MK',
        'segmentacion/index',
        'fas fa-filter',
        198,
        3,
        'A'
    );

END

-- Submenú 4: Dashboard Marketing (ID 199)
IF NOT EXISTS (
    SELECT 1
    FROM dbo.menu
    WHERE
        menu_id = 199
        OR url = 'dashboardMarketing/index'
) BEGIN
INSERT INTO
    dbo.menu (
        menu_id,
        nombre,
        area,
        url,
        icono,
        menu_padre_id,
        orden,
        estado
    )
VALUES (
        199,
        N'Dashboard Marketing',
        'MK',
        'dashboardMarketing/index',
        'fas fa-chart-pie',
        198,
        1,
        'A'
    );

END

-- 5. ASIGNACIÓN DE PERMISOS EN dbo.rol_menu (Para Administradores rol_id = 1, Marketing rol_id = 14, TI rol_id = 19)
DECLARE @roles_mkt TABLE (rol_id INT);
INSERT INTO @roles_mkt (rol_id) VALUES (1), (14), (19);

DECLARE @menus_mkt TABLE (menu_id INT);
INSERT INTO @menus_mkt (menu_id) VALUES (195), (196), (197), (198), (199);

INSERT INTO dbo.rol_menu (rol_menu_id, rol_id, menu_id, lectura, escritura)
SELECT 
    ROW_NUMBER() OVER (ORDER BY r.rol_id, m.menu_id) + (SELECT ISNULL(MAX(rol_menu_id), 0) FROM dbo.rol_menu),
    r.rol_id,
    m.menu_id,
    'S',
    'S'
FROM @roles_mkt r
CROSS JOIN @menus_mkt m
WHERE EXISTS (SELECT 1 FROM dbo.rol WHERE rol_id = r.rol_id)
  AND EXISTS (SELECT 1 FROM dbo.menu WHERE menu_id = m.menu_id)
  AND NOT EXISTS (SELECT 1 FROM dbo.rol_menu rm WHERE rm.rol_id = r.rol_id AND rm.menu_id = m.menu_id);
IF NOT EXISTS (
    SELECT 1
    FROM dbo.rol_menu
    WHERE
        rol_id = 1
        AND menu_id = 198
)
INSERT INTO
    dbo.rol_menu (
        rol_menu_id,
        rol_id,
        menu_id,
        lectura,
        escritura
    )
VALUES (
        (
            SELECT ISNULL(MAX(rol_menu_id), 0) + 1
            FROM dbo.rol_menu
        ),
        1,
        198,
        'S',
        'S'
    );

IF NOT EXISTS (
    SELECT 1
    FROM dbo.rol_menu
    WHERE
        rol_id = 1
        AND menu_id = 195
)
INSERT INTO
    dbo.rol_menu (
        rol_menu_id,
        rol_id,
        menu_id,
        lectura,
        escritura
    )
VALUES (
        (
            SELECT ISNULL(MAX(rol_menu_id), 0) + 1
            FROM dbo.rol_menu
        ),
        1,
        195,
        'S',
        'S'
    );

IF NOT EXISTS (
    SELECT 1
    FROM dbo.rol_menu
    WHERE
        rol_id = 1
        AND menu_id = 196
)
INSERT INTO
    dbo.rol_menu (
        rol_menu_id,
        rol_id,
        menu_id,
        lectura,
        escritura
    )
VALUES (
        (
            SELECT ISNULL(MAX(rol_menu_id), 0) + 1
            FROM dbo.rol_menu
        ),
        1,
        196,
        'S',
        'S'
    );

IF NOT EXISTS (
    SELECT 1
    FROM dbo.rol_menu
    WHERE
        rol_id = 1
        AND menu_id = 197
)
INSERT INTO
    dbo.rol_menu (
        rol_menu_id,
        rol_id,
        menu_id,
        lectura,
        escritura
    )
VALUES (
        (
            SELECT ISNULL(MAX(rol_menu_id), 0) + 1
            FROM dbo.rol_menu
        ),
        1,
        197,
        'S',
        'S'
    );
GO
PRINT 'Menús y permisos registrados correctamente.';
GO

-- 6. DATOS DE PRUEBA / SEMILLA DEMOSTRATIVOS (Para visualización inicial ejecutiva)
IF NOT EXISTS (
    SELECT 1
    FROM dbo.mk_lead
) BEGIN
INSERT INTO
    dbo.mk_lead (
        codigo,
        tipo_documento_id,
        num_documento,
        nombres,
        apellidos,
        razon_social,
        celular,
        correo,
        linea_negocio,
        rubro_perfil,
        canal_origen,
        codigo_campana,
        direccion,
        estado_lead,
        total_cotizado,
        total_facturado,
        notas
    )
VALUES (
        'LEAD-2026-0001',
        2,
        '20601234567',
        'Valeria',
        'Rios Mendoza',
        'ESTUDIO ARQUITECTURA RIOS SAC',
        '51987654321',
        'vrios@estudiorios.pe',
        'PROYECTOS / VENTA DIRECTA',
        N'Arquitecto / Diseñador',
        'Visita Moodboard',
        'MOOD-NOV-26',
        'Av. Benavides 1450, Miraflores',
        'COTIZANDO',
        18500.00,
        0.00,
        N'Interesada en tableros melamínicos Pelíkano Roble y herrajes Blum para proyecto multifamiliar.'
    ),
    (
        'LEAD-2026-0002',
        1,
        '45678901',
        'Carlos',
        'Guerrero Silva',
        N'MUEBLES & DISEÑO C.G.',
        '51976543210',
        'carlos.muebles@gmail.com',
        N'DISTRIBUCIÓN B2B',
        'Constructor / Contratista',
        N'Formulario Capacitación',
        'CAP-2026-11',
        N'Jr. Húsares de Junín 320, Surco',
        'CALIFICADO',
        4200.00,
        0.00,
        N'Asistió a charla técnica de corte y optimización de tableros.'
    ),
    (
        'LEAD-2026-0003',
        2,
        '20554433221',
        'Fernando',
        'Castro Vega',
        N'FERRETERÍA & ACABADOS CASTRO EIRL',
        '51965432109',
        'fcastro@ferrecastro.com',
        N'DISTRIBUCIÓN B2B',
        N'Distribuidor / Ferretería',
        'Showroom / Tienda',
        'SHOW-SUR-01',
        'Av. Tomás Marsano 2800, Surquillo',
        'CONVERTIDO_CLIENTE',
        32000.00,
        28500.00,
        N'Cliente mayorista activo. Facturación recurrente en tapacantos y planchas.'
    ),
    (
        'LEAD-2026-0004',
        1,
        '70891234',
        'Mariana',
        N'López Prado',
        N'ARQ. MARIANA LÓPEZ',
        '51954321098',
        'mlopez.arq@gmail.com',
        'PROYECTOS / VENTA DIRECTA',
        N'Arquitecto / Diseñador',
        'WhatsApp Web / Redes',
        'DIGITAL-IG-26',
        'Calle Schell 380, Miraflores',
        'CONTACTADO',
        0.00,
        0.00,
        N'Solicitó información de muestrarios Vesto y visita guiada al Moodboard.'
    ),
    (
        'LEAD-2026-0005',
        1,
        '10234567',
        'Jorge',
        N'Paredes Núñez',
        'CONSTRUCTORA JP SAC',
        '51943210987',
        'jorge@constructorajp.com',
        'PROYECTOS / VENTA DIRECTA',
        'Constructor / Contratista',
        'Visita Moodboard',
        'MOOD-NOV-26',
        'Av. Primavera 1200, San Borja',
        'COTIZANDO',
        45000.00,
        0.00,
        N'Recorrido Moodboard realizado el 15/11. En espera de aprobación de cotización.'
    );

PRINT 'Leads de prueba insertados.';

END IF NOT EXISTS (
    SELECT 1
    FROM dbo.mk_visita_guiada
) BEGIN
INSERT INTO
    dbo.mk_visita_guiada (
        codigo,
        empresa_sede_id,
        lead_id,
        nombre_contacto,
        num_documento,
        celular,
        correo,
        fecha_hora_visita,
        tipo_recorrido,
        asesor_usuario_id,
        estado_operativo,
        estado_comercial,
        monto_facturado,
        notas
    )
VALUES (
        'VIS-2026-0001',
        1,
        1,
        N'Arq. Valeria Ríos',
        '20601234567',
        '51987654321',
        'vrios@estudiorios.pe',
        DATEADD (DAY, -4, GETDATE ()),
        'Espacios de Materiales / Moodboard',
        26,
        'REALIZADA',
        'COTIZACION_ENVIADA',
        0.00,
        N'Recorrido completo en showroom. Se le entregó muestrario y catálogo.'
    ),
    (
        'VIS-2026-0002',
        1,
        5,
        'Ing. Jorge Paredes',
        '10234567',
        '51943210987',
        'jorge@constructorajp.com',
        DATEADD (DAY, -2, GETDATE ()),
        'Espacios de Materiales / Moodboard',
        26,
        'REALIZADA',
        'COTIZACION_ENVIADA',
        0.00,
        N'Interés en tableros resistentes a la humedad para cocinas.'
    ),
    (
        'VIS-2026-0003',
        1,
        3,
        'Fernando Castro',
        '20554433221',
        '51965432109',
        'fcastro@ferrecastro.com',
        DATEADD (DAY, -10, GETDATE ()),
        N'Asesoría Técnica de Producto',
        26,
        'REALIZADA',
        'GANADA_FACTURADA',
        28500.00,
        N'Visita técnica cerrada con emisión de factura.'
    ),
    (
        'VIS-2026-0004',
        1,
        4,
        N'Mariana López',
        '70891234',
        '51954321098',
        'mlopez.arq@gmail.com',
        DATEADD (DAY, 2, GETDATE ()),
        'Espacios de Materiales / Moodboard',
        26,
        'AGENDADA',
        'SIN_COTIZAR',
        0.00,
        N'Cita programada para recorrido y combinación de texturas melamínicas.'
    );

PRINT 'Visitas Moodboard de prueba insertadas.';

END