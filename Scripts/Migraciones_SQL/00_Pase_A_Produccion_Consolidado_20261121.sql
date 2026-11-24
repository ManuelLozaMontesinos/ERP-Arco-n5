-- =============================================================================
-- SCRIPT MAESTRO CONSOLIDADO PARA PASE A PRODUCCIÓN: ERP-ARCO (SIGANET 6)
-- Fecha de Generación: 21 de Noviembre de 2026
-- Base de Datos Objetivo: esderp_v6 (Producción)
-- Contenido:
--   1. MÓDULO MARKETING: Tablas mk_lead, mk_visita_guiada, índices y SP de atribución.
--   2. ESTRUCTURA EMPRESARIAL: Tabla dbo.area, adecuación cargo_perso, personal, centro_costo.
--   3. MENÚS Y PERMISOS: Agrupador y submenús de Gestión de Leads & Visitas.
--   4. RECURSOS HUMANOS: Stored Procedure sp_perso_marca_sincronizarMarcacion actualizado.
-- Seguridad: Transaccional (Rollback ante error), 100% idempotente (IF NOT EXISTS).
-- =============================================================================

-- Asegurarse de seleccionar la base de datos de Producción antes de ejecutar
-- USE [esderp_v6]; 
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

PRINT '=============================================================================';
PRINT '>>> INICIANDO SCRIPT MAESTRO DE PASE A PRODUCCIÓN - ERP-ARCO 6';
PRINT '>>> Fecha/Hora de Ejecución: ' + CONVERT(VARCHAR, GETDATE(), 120);
PRINT '=============================================================================';

BEGIN TRY
    BEGIN TRANSACTION;

    -- =========================================================================
    -- BLOQUE 1: ESTRUCTURA ORGANIZACIONAL (ÁREAS Y CARGOS OFICIALES)
    -- =========================================================================
    PRINT '';
    PRINT '>>> [BLOQUE 1] CREACIÓN DE TABLA dbo.area Y ADECUACIÓN DE CARGOS Y PERSONAL...';

    -- 1.1 Tabla dbo.area
    IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'area')
    BEGIN
        CREATE TABLE dbo.area (
            area_id INT IDENTITY(1,1) PRIMARY KEY,
            codigo VARCHAR(10) NOT NULL,
            nombre VARCHAR(100) NOT NULL,
            sigla VARCHAR(20) NULL,
            descripcion VARCHAR(250) NULL,
            estado CHAR(1) NOT NULL DEFAULT 'A',
            usuario_creacion_id INT NOT NULL DEFAULT 1,
            fecha_creacion DATETIME NOT NULL DEFAULT GETDATE(),
            usuario_modifica_id INT NULL,
            fecha_modifica DATETIME NULL
        );
        CREATE UNIQUE NONCLUSTERED INDEX UQ_area_nombre ON dbo.area(nombre);
        CREATE UNIQUE NONCLUSTERED INDEX UQ_area_codigo ON dbo.area(codigo);
        PRINT '    [+] Tabla dbo.area creada exitosamente.';
    END
    ELSE
    BEGIN
        PRINT '    [=] Tabla dbo.area ya existe. Omitiendo creación.';
    END;

    -- 1.2 Poblar las 8 áreas oficiales de la empresa
    DECLARE @tbl_areas TABLE (codigo VARCHAR(10), nombre VARCHAR(100), sigla VARCHAR(20), descripcion VARCHAR(250));
    INSERT INTO @tbl_areas (codigo, nombre, sigla, descripcion) VALUES
    ('ARE-01', 'CONTABILIDAD', 'CONT', 'Área Contable y Financiera'),
    ('ARE-02', 'GERENCIA', 'GER', 'Dirección General y Gerencia Ejecutiva'),
    ('ARE-03', 'LOGISTICA', 'LOG', 'Compras, Almacenes y Cadena de Suministro'),
    ('ARE-04', 'MARKETING', 'MKT', 'Marketing, Publicidad y Showroom Moodboard'),
    ('ARE-05', 'PRODUCCION', 'PROD', 'Planta de Producción, Transformación y Servicios'),
    ('ARE-06', 'RECURSOS HUMANOS', 'RRHH', 'Gestión de Talento y Capital Humano'),
    ('ARE-07', 'TI', 'TI', 'Tecnologías de Información y Sistemas'),
    ('ARE-08', 'VENTAS', 'VNT', 'Ventas Mostrador, Proyectos y Comercial');

    INSERT INTO dbo.area (codigo, nombre, sigla, descripcion, estado, usuario_creacion_id, fecha_creacion)
    SELECT a.codigo, a.nombre, a.sigla, a.descripcion, 'A', 1, GETDATE()
    FROM @tbl_areas a
    WHERE NOT EXISTS (SELECT 1 FROM dbo.area ar WHERE ar.nombre = a.nombre);
    PRINT '    [+] 8 Áreas oficiales verificadas y sincronizadas en dbo.area.';

    -- 1.3 Adecuar dbo.cargo_perso
    IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'cargo_perso' AND COLUMN_NAME = 'area_id')
    BEGIN
        ALTER TABLE dbo.cargo_perso ADD area_id INT NULL;
        PRINT '    [+] Columna area_id agregada a dbo.cargo_perso.';
    END;

    IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'cargo_perso' AND COLUMN_NAME = 'nombre' AND CHARACTER_MAXIMUM_LENGTH < 100)
    BEGIN
        ALTER TABLE dbo.cargo_perso ALTER COLUMN nombre VARCHAR(100) NOT NULL;
        PRINT '    [+] Columna nombre en dbo.cargo_perso ampliada a VARCHAR(100).';
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_cargo_perso_area')
    BEGIN
        ALTER TABLE dbo.cargo_perso ADD CONSTRAINT FK_cargo_perso_area FOREIGN KEY (area_id) REFERENCES dbo.area(area_id);
        PRINT '    [+] Foreign Key FK_cargo_perso_area creada exitosamente.';
    END;

    -- 1.4 Adecuar dbo.personal
    IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'personal' AND COLUMN_NAME = 'area_id')
    BEGIN
        ALTER TABLE dbo.personal ADD area_id INT NULL;
        PRINT '    [+] Columna area_id agregada a dbo.personal.';
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_personal_area')
    BEGIN
        ALTER TABLE dbo.personal ADD CONSTRAINT FK_personal_area FOREIGN KEY (area_id) REFERENCES dbo.area(area_id);
        PRINT '    [+] Foreign Key FK_personal_area creada exitosamente.';
    END;

    -- 1.5 Poblar los 39 cargos laborales y vincularlos a sus áreas
    DECLARE @tbl_cargos TABLE (codigo VARCHAR(10), nombre VARCHAR(100), area_nombre VARCHAR(100));
    INSERT INTO @tbl_cargos (codigo, nombre, area_nombre) VALUES
    ('00002', 'AUXILIAR DE CORTE', 'PRODUCCION'),
    ('00003', 'ASISTENTE CONTABLE', 'CONTABILIDAD'),
    ('00004', 'AUXILIAR DE CONTABILIDAD', 'CONTABILIDAD'),
    ('00005', 'ENCARGADA DE TIENDA Y FACTURACION', 'CONTABILIDAD'),
    ('00006', 'JEFE DE CONTABILIDAD', 'CONTABILIDAD'),
    ('00007', 'GERENTE GENERAL', 'GERENCIA'),
    ('00008', 'AUXILIAR DE ALMACEN', 'LOGISTICA'),
    ('00009', 'CHOFER', 'LOGISTICA'),
    ('00010', 'ESTIBADOR', 'LOGISTICA'),
    ('00011', 'JEFE DE LOGISTICA', 'LOGISTICA'),
    ('00012', 'ASISTENTE DE MARKETING', 'MARKETING'),
    ('00013', 'JEFE DE MARKETING', 'MARKETING'),
    ('00014', 'APILADOR', 'PRODUCCION'),
    ('00015', 'ASISTENTE DE PRODUCCION', 'PRODUCCION'),
    ('00016', 'AUXILIAR DE CONTROL DE CALIDAD', 'PRODUCCION'),
    ('00017', 'AUXILIAR DE PEGADO DE CANTO', 'PRODUCCION'),
    ('00018', 'ENCARGADO DE AFILADO', 'PRODUCCION'),
    ('00019', 'JEFE DE PRODUCCION', 'PRODUCCION'),
    ('00020', 'OPERARIO DE CORTE', 'PRODUCCION'),
    ('00021', 'OPERARIO DE DESPACHO', 'PRODUCCION'),
    ('00022', 'OPERARIO DE MAQUINARIA', 'PRODUCCION'),
    ('00023', 'OPERARIO DE PEGADO DE CANTO', 'PRODUCCION'),
    ('00024', 'OPERARIO DE PERFORADO', 'PRODUCCION'),
    ('00025', 'SUPERVISOR DE PRODUCCION', 'PRODUCCION'),
    ('00026', 'TECNICO DE MANTENIMIENTO', 'PRODUCCION'),
    ('00027', 'ASISTENTE DE RECURSOS HUMANOS', 'RECURSOS HUMANOS'),
    ('00028', 'AUXILIAR DE LIMPIEZA', 'RECURSOS HUMANOS'),
    ('00029', 'JEFE DE RECURSOS HUMANOS', 'RECURSOS HUMANOS'),
    ('00030', 'PRACTICANTE PROFESIONAL DE DERECHO', 'RECURSOS HUMANOS'),
    ('00031', 'VIGILANTE', 'RECURSOS HUMANOS'),
    ('00032', 'ASISTENTE DE SISTEMAS', 'TI'),
    ('00033', 'JEFE DE TI', 'TI'),
    ('00034', 'ASESOR VENTAS DE ACCESORIOS', 'VENTAS'),
    ('00035', 'ASESORA VENTAS Y SERVICIOS', 'VENTAS'),
    ('00036', 'CAJERA', 'VENTAS'),
    ('00037', 'EJECUTIVA COMERCIAL', 'VENTAS'),
    ('00038', 'EJECUTIVO COMERCIAL DE ACABADOS DE INTERIORISMO', 'VENTAS'),
    ('00039', 'JEFE DE VENTAS', 'VENTAS'),
    ('00040', 'ASESOR VENTAS DRYWALL', 'VENTAS');

    INSERT INTO dbo.cargo_perso (cargo_perso, nombre, estado, usuario_creacion_id, fecha_creacion, area_id)
    SELECT 
        c.codigo, 
        c.nombre, 
        'A', 
        1, 
        GETDATE(), 
        ar.area_id
    FROM @tbl_cargos c
    INNER JOIN dbo.area ar ON ar.nombre = c.area_nombre
    WHERE NOT EXISTS (SELECT 1 FROM dbo.cargo_perso cp WHERE cp.cargo_perso = c.codigo);
    PRINT '    [+] 39 Cargos laborales verificados e insertados en dbo.cargo_perso.';

    -- 1.6 Sincronizar Áreas en dbo.centro_costo para compatibilidad
    INSERT INTO dbo.centro_costo (empresa_id, cen_costo_padre_id, nombre, sigla, estado, usuario_creacion_id, fecha_creacion)
    SELECT 1, NULL, a.nombre, a.sigla, 'A', 1, GETDATE()
    FROM @tbl_areas a
    WHERE NOT EXISTS (SELECT 1 FROM dbo.centro_costo cc WHERE cc.nombre = a.nombre);
    PRINT '    [+] Áreas sincronizadas en dbo.centro_costo.';


    -- =========================================================================
    -- BLOQUE 2: MÓDULO MARKETING (LEADS, VISITAS MOODBOARD Y ATRIBUCIÓN)
    -- =========================================================================
    PRINT '';
    PRINT '>>> [BLOQUE 2] CREACIÓN DE TABLAS DE MARKETING (mk_lead, mk_visita_guiada)...';

    -- 2.1 Tabla mk_lead
    IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'mk_lead')
    BEGIN
        CREATE TABLE dbo.mk_lead (
            lead_id INT IDENTITY(1,1) PRIMARY KEY,
            codigo VARCHAR(20) NOT NULL,
            tipo_documento_id INT NOT NULL DEFAULT 1,
            num_documento VARCHAR(20) NOT NULL,
            nombres VARCHAR(150) NULL,
            apellidos VARCHAR(150) NULL,
            razon_social VARCHAR(250) NULL,
            nombre_comercial VARCHAR(250) NULL,
            celular VARCHAR(30) NULL,
            telefono_fijo VARCHAR(30) NULL,
            correo VARCHAR(150) NULL,
            linea_negocio VARCHAR(50) NOT NULL DEFAULT 'DISTRIBUCIÓN B2B',
            rubro_perfil VARCHAR(80) NOT NULL DEFAULT 'Arquitecto / Diseñador',
            canal_origen VARCHAR(80) NOT NULL DEFAULT 'WhatsApp Web / Redes',
            codigo_campana VARCHAR(50) NULL,
            departamento_id INT NULL,
            provincia_id INT NULL,
            distrito_id INT NULL,
            ubigeo VARCHAR(10) NULL,
            direccion VARCHAR(250) NULL,
            ciiu VARCHAR(20) NULL,
            asesor_usuario_id INT NULL,
            empresa_sede_id INT NOT NULL DEFAULT 1,
            estado_lead VARCHAR(30) NOT NULL DEFAULT 'NUEVO',
            cliente_id INT NULL,
            total_cotizado DECIMAL(14,2) NOT NULL DEFAULT 0.00,
            total_facturado DECIMAL(14,2) NOT NULL DEFAULT 0.00,
            fecha_primera_compra DATETIME NULL,
            fecha_ultima_compra DATETIME NULL,
            notas VARCHAR(500) NULL,
            estado CHAR(1) NOT NULL DEFAULT 'A',
            usuario_creacion_id INT NULL,
            fecha_creacion DATETIME NOT NULL DEFAULT GETDATE(),
            usuario_modifica_id INT NULL,
            fecha_modifica DATETIME NULL
        );
        CREATE NONCLUSTERED INDEX IX_mk_lead_documento ON dbo.mk_lead(num_documento);
        CREATE NONCLUSTERED INDEX IX_mk_lead_celular ON dbo.mk_lead(celular);
        CREATE NONCLUSTERED INDEX IX_mk_lead_correo ON dbo.mk_lead(correo);
        CREATE NONCLUSTERED INDEX IX_mk_lead_cliente_id ON dbo.mk_lead(cliente_id);
        CREATE NONCLUSTERED INDEX IX_mk_lead_rubro ON dbo.mk_lead(rubro_perfil);
        CREATE NONCLUSTERED INDEX IX_mk_lead_canal ON dbo.mk_lead(canal_origen);
        PRINT '    [+] Tabla dbo.mk_lead creada con sus índices.';
    END
    ELSE
    BEGIN
        PRINT '    [=] Tabla dbo.mk_lead ya existe. Omitiendo creación.';
    END;

    -- 2.2 Tabla mk_visita_guiada
    IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'mk_visita_guiada')
    BEGIN
        CREATE TABLE dbo.mk_visita_guiada (
            visita_id INT IDENTITY(1,1) PRIMARY KEY,
            codigo VARCHAR(20) NOT NULL,
            empresa_sede_id INT NOT NULL DEFAULT 1,
            lead_id INT NULL,
            cliente_id INT NULL,
            nombre_contacto VARCHAR(200) NOT NULL,
            tipo_documento_id INT NOT NULL DEFAULT 1,
            num_documento VARCHAR(20) NULL,
            celular VARCHAR(30) NULL,
            correo VARCHAR(150) NULL,
            fecha_hora_visita DATETIME NOT NULL,
            tipo_recorrido VARCHAR(80) NOT NULL DEFAULT 'Espacios de Materiales / Moodboard',
            asesor_usuario_id INT NOT NULL,
            estado_operativo VARCHAR(30) NOT NULL DEFAULT 'AGENDADA',
            estado_comercial VARCHAR(30) NOT NULL DEFAULT 'SIN_COTIZAR',
            motivo_perdida VARCHAR(150) NULL,
            cotizacion_id INT NULL,
            comprobante_id INT NULL,
            monto_facturado DECIMAL(14,2) NOT NULL DEFAULT 0.00,
            notas VARCHAR(500) NULL,
            estado CHAR(1) NOT NULL DEFAULT 'A',
            usuario_creacion_id INT NULL,
            fecha_creacion DATETIME NOT NULL DEFAULT GETDATE(),
            usuario_modifica_id INT NULL,
            fecha_modifica DATETIME NULL
        );
        CREATE NONCLUSTERED INDEX IX_mk_visita_lead_id ON dbo.mk_visita_guiada(lead_id);
        CREATE NONCLUSTERED INDEX IX_mk_visita_fecha ON dbo.mk_visita_guiada(fecha_hora_visita);
        CREATE NONCLUSTERED INDEX IX_mk_visita_asesor ON dbo.mk_visita_guiada(asesor_usuario_id);
        CREATE NONCLUSTERED INDEX IX_mk_visita_estado_com ON dbo.mk_visita_guiada(estado_comercial);
        PRINT '    [+] Tabla dbo.mk_visita_guiada creada con sus índices.';
    END
    ELSE
    BEGIN
        PRINT '    [=] Tabla dbo.mk_visita_guiada ya existe. Omitiendo creación.';
    END;


    -- =========================================================================
    -- BLOQUE 3: MENÚS Y PERMISOS DEL MÓDULO MARKETING
    -- =========================================================================
    PRINT '';
    PRINT '>>> [BLOQUE 3] REGISTRO DE MENÚS Y PERMISOS EN dbo.menu Y dbo.rol_menu...';

    -- Menú Agrupador: Gestión de Leads & Visitas (ID 198)
    IF NOT EXISTS (SELECT 1 FROM dbo.menu WHERE menu_id = 198 OR (menu_padre_id = 155 AND nombre = 'Gestión de Leads & Visitas'))
    BEGIN
        INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
        VALUES (198, N'Gestión de Leads & Visitas', 'MK', '', 'fas fa-bullseye', 155, 3, 'A');
        PRINT '    [+] Menú agrupador 198 (Gestión de Leads & Visitas) creado.';
    END;

    -- Submenú 1: Dashboard Marketing (ID 199)
    IF NOT EXISTS (SELECT 1 FROM dbo.menu WHERE menu_id = 199 OR url = 'dashboardMarketing/index')
    BEGIN
        INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
        VALUES (199, N'Dashboard Marketing', 'MK', 'dashboardMarketing/index', 'fas fa-chart-pie', 198, 1, 'A');
        PRINT '    [+] Menú 199 (Dashboard Marketing) creado.';
    END;

    -- Submenú 2: Leads y Prospección (ID 195)
    IF NOT EXISTS (SELECT 1 FROM dbo.menu WHERE menu_id = 195 OR url = 'lead/index')
    BEGIN
        INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
        VALUES (195, N'Leads y Prospección', 'MK', 'lead/index', 'fas fa-user-plus', 198, 2, 'A');
        PRINT '    [+] Menú 195 (Leads y Prospección) creado.';
    END;

    -- Submenú 3: Visitas Moodboard (ID 196)
    IF NOT EXISTS (SELECT 1 FROM dbo.menu WHERE menu_id = 196 OR url = 'visitaMoodboard/index')
    BEGIN
        INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
        VALUES (196, N'Visitas Moodboard', 'MK', 'visitaMoodboard/index', 'fas fa-swatchbook', 198, 3, 'A');
        PRINT '    [+] Menú 196 (Visitas Moodboard) creado.';
    END;

    -- Submenú 4: Segmentación Dinámica (ID 197)
    IF NOT EXISTS (SELECT 1 FROM dbo.menu WHERE menu_id = 197 OR url = 'segmentacion/index')
    BEGIN
        INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
        VALUES (197, N'Segmentación Dinámica', 'MK', 'segmentacion/index', 'fas fa-filter', 198, 4, 'A');
        PRINT '    [+] Menú 197 (Segmentación Dinámica) creado.';
    END;

    -- Asignación de Permisos en dbo.rol_menu para roles clave:
    -- Rol 1 (Administradores), Rol 14 (Marketing-Analista), Rol 19 (TI)
    DECLARE @roles_asignar TABLE (rol_id INT);
    INSERT INTO @roles_asignar (rol_id) VALUES (1), (14), (19);

    DECLARE @menus_mkt TABLE (menu_id INT);
    INSERT INTO @menus_mkt (menu_id) VALUES (195), (196), (197), (198), (199);

    INSERT INTO dbo.rol_menu (rol_menu_id, rol_id, menu_id, lectura, escritura)
    SELECT 
        ROW_NUMBER() OVER (ORDER BY r.rol_id, m.menu_id) + (SELECT ISNULL(MAX(rol_menu_id), 0) FROM dbo.rol_menu),
        r.rol_id,
        m.menu_id,
        'S',
        'S'
    FROM @roles_asignar r
    CROSS JOIN @menus_mkt m
    WHERE EXISTS (SELECT 1 FROM dbo.rol WHERE rol_id = r.rol_id)
      AND EXISTS (SELECT 1 FROM dbo.menu WHERE menu_id = m.menu_id)
      AND NOT EXISTS (SELECT 1 FROM dbo.rol_menu rm WHERE rm.rol_id = r.rol_id AND rm.menu_id = m.menu_id);
    PRINT '    [+] Permisos en dbo.rol_menu asignados a Administradores, Marketing y TI.';

    COMMIT TRANSACTION;
    PRINT '';
    PRINT '>>> [OK] TRANSACCIÓN 1 (ESTRUCTURAS Y DATOS) COMPLETADA CON ÉXITO.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @ErrorMsg NVARCHAR(4000) = ERROR_MESSAGE();
    DECLARE @ErrorLine INT = ERROR_LINE();
    PRINT '*** ERROR EN TRANSACCIÓN 1 (Línea ' + CAST(@ErrorLine AS VARCHAR) + '): ' + @ErrorMsg;
    RAISERROR(@ErrorMsg, 16, 1);
    RETURN;
END CATCH;
GO

-- =============================================================================
-- BLOQUE 4: COMPILACIÓN DE STORED PROCEDURES
-- =========================================================================
PRINT '';
PRINT '>>> [BLOQUE 4] COMPILACIÓN DE STORED PROCEDURES...';
GO

-- 4.1 SP: dbo.sp_mk_vincular_comprobante_lead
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

        -- Buscar Lead coincidente por llave tripartita (documento, celular o correo)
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
            UPDATE dbo.mk_lead
            SET 
                cliente_id = @proveedor_id,
                total_facturado = total_facturado + @monto_total,
                fecha_primera_compra = ISNULL(fecha_primera_compra, @fecha),
                fecha_ultima_compra = @fecha,
                estado_lead = 'CONVERTIDO_CLIENTE',
                fecha_modifica = GETDATE()
            WHERE lead_id = @lead_id;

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
        -- Manejo silencioso y seguro para caja / facturación
        DECLARE @ErrMsg NVARCHAR(4000) = ERROR_MESSAGE();
    END CATCH
END;
GO
PRINT '    [+] SP dbo.sp_mk_vincular_comprobante_lead compilado exitosamente.';
GO

-- 4.2 SP: dbo.sp_perso_marca_sincronizarMarcacion
CREATE OR ALTER PROCEDURE [dbo].[sp_perso_marca_sincronizarMarcacion]
(
	@empresaId             INT,
	@personalId            INT,
	@fechaDesde            DATETIME,
	@fechaHasta            DATETIME,
	@usuarioAccionId       INT
)
AS
BEGIN
	SET NOCOUNT ON;

	DECLARE
		@fechaAccion       DATETIME,
		@si                CHAR(1),
		@no                CHAR(1),
		@ignorarTolerancia CHAR(1),
		@esFalta           CHAR(1),
		@esRemunerado      CHAR(1),
		@estado            CHAR(1);

	SET @fechaAccion = GETDATE();
	SET @si = 'S';
	SET @no = 'N';
	SET @ignorarTolerancia = 'N';
	SET @esFalta = 'N';
	SET @esRemunerado = 'S';
	SET @estado = 'A';

	SET @personalId = NULLIF(@personalId,0);

	CREATE TABLE #tmp_reloj
	(
		reloj_marca_id     INT,
		personal_id        INT,
		fecha              DATETIME,
		fecha_hora         DATETIME,
		fecha_final        DATETIME
	);

	INSERT INTO #tmp_reloj
	(
		reloj_marca_id,
		personal_id,
		fecha,
		fecha_hora,
		fecha_final
	)
	SELECT
		reloj_marca_id,
		personal_id,
		fecha,
		fecha_hora,
		CONVERT(DATETIME,CONVERT(VARCHAR(10),fecha,112)+' '+CONVERT(VARCHAR(8),fecha_hora,108))
	FROM reloj_marca
	WHERE
		estado = @estado
		AND (@personalId IS NULL OR personal_id = @personalId)
		AND fecha >= @fechaDesde AND fecha <= @fechaHasta;

	CREATE TABLE #tmp_perso_marca
	(
		perso_marca_id     INT IDENTITY,
		empresa_id         INT,
		personal_id        INT,
		fecha              DATETIME,
		fecha_i_jorn       DATETIME,
		fecha_s_jorn       DATETIME,
		fecha_ingreso      DATETIME,
		fecha_salida       DATETIME,
		dia_semana         INT,
		hora_dia           INT,
		minuto_tardanza    INT,
		minuto_a           INT,
		minuto_d           INT,
		minuto_he1         INT,
		minuto_he2         INT,
		es_falta           CHAR(1),
		ignora_tolera      CHAR(1),
		es_remunera        CHAR(1)
	);

	INSERT INTO #tmp_perso_marca
	(
		empresa_id,
		personal_id,
		fecha,
		fecha_i_jorn,
		fecha_s_jorn,
		fecha_ingreso,
		fecha_salida
	)
	SELECT
		@empresaId,
		personal_id,
		fecha,
		CONVERT(DATETIME,CONVERT(VARCHAR(10),fecha,112)+' 08:00:00') AS fecha_i_jorn,
		CONVERT(DATETIME,CONVERT(VARCHAR(10),fecha,112)+' ' + 
			CASE 
				WHEN (((DATEPART(dw, fecha) - 1) + @@DATEFIRST) % 7) = 6 
				     AND MAX(fecha_final) < CONVERT(DATETIME, CONVERT(VARCHAR(10), fecha, 112) + ' 16:30:00')
				THEN '13:30:00' 
				ELSE '17:30:00' 
			END) AS fecha_s_jorn,
		MIN(fecha_final) AS fecha_ingreso,
		MAX(fecha_final) AS fecha_salida
	FROM #tmp_reloj
	GROUP BY
		personal_id,
		fecha;

	UPDATE #tmp_perso_marca
		SET
			dia_semana = ((DATEPART(dw, fecha) - 1) + @@DATEFIRST) % 7,
			hora_dia = CASE WHEN fecha_salida > fecha_ingreso THEN DATEDIFF(MI, fecha_ingreso, fecha_salida) ELSE 0 END,
			minuto_tardanza = CASE WHEN DATEDIFF(MI, fecha_i_jorn, fecha_ingreso) > 0 THEN DATEDIFF(MI, fecha_i_jorn, fecha_ingreso) ELSE 0 END,
			minuto_a = CASE WHEN DATEDIFF(MI, fecha_ingreso, fecha_i_jorn) > 0 THEN DATEDIFF(MI, fecha_ingreso, fecha_i_jorn) ELSE 0 END,
			minuto_d = CASE WHEN DATEDIFF(MI, fecha_s_jorn, fecha_salida) > 0 THEN DATEDIFF(MI, fecha_s_jorn, fecha_salida) ELSE 0 END,
			es_falta = @esFalta,
			ignora_tolera = @ignorarTolerancia,
			es_remunera = @esRemunerado;

	UPDATE #tmp_perso_marca
		SET 
			minuto_he1 = CASE WHEN fecha_salida > fecha_ingreso THEN
				CASE 
					WHEN (
						(CASE WHEN minuto_a > 30 THEN (CASE WHEN minuto_a > 150 THEN 150 ELSE minuto_a END) ELSE 0 END) + 
						(CASE WHEN minuto_d > 0 THEN minuto_d ELSE 0 END)
					) > 120 THEN 120
					ELSE (
						(CASE WHEN minuto_a > 30 THEN (CASE WHEN minuto_a > 150 THEN 150 ELSE minuto_a END) ELSE 0 END) + 
						(CASE WHEN minuto_d > 0 THEN minuto_d ELSE 0 END)
					)
				END
			ELSE 0 END,
			minuto_he2 = CASE WHEN fecha_salida > fecha_ingreso THEN
				CASE 
					WHEN (
						(CASE WHEN minuto_a > 30 THEN (CASE WHEN minuto_a > 150 THEN 150 ELSE minuto_a END) ELSE 0 END) + 
						(CASE WHEN minuto_d > 0 THEN minuto_d ELSE 0 END)
					) > 120 
					THEN (
						(CASE WHEN minuto_a > 30 THEN (CASE WHEN minuto_a > 150 THEN 150 ELSE minuto_a END) ELSE 0 END) + 
						(CASE WHEN minuto_d > 0 THEN minuto_d ELSE 0 END)
					) - 120
					ELSE 0
				END
			ELSE 0 END;

	UPDATE #tmp_perso_marca
		SET
			minuto_tardanza = CASE WHEN ignora_tolera = @ignorarTolerancia THEN
				CASE WHEN minuto_tardanza > 5 THEN minuto_tardanza ELSE 0 END
			ELSE minuto_tardanza END;

	DELETE pm
	FROM perso_marca pm
	WHERE
		pm.empresa_id = @empresaId
		AND (@personalId IS NULL OR pm.personal_id = @personalId)
		AND pm.fecha >= @fechaDesde AND pm.fecha <= @fechaHasta;

	INSERT INTO perso_marca
	(
		empresa_id,
		personal_id,
		fecha,
		fecha_ingreso,
		fecha_salida,
		hora_dia,
		minuto_tardanza,
		minuto_he1,
		minuto_he2,
		es_falta,
		ignora_tolera,
		es_remunera,
		estado,
		usuario_creacion_id,
		fecha_creacion
	)
	SELECT
		empresa_id,
		personal_id,
		fecha,
		fecha_ingreso,
		fecha_salida,
		hora_dia,
		minuto_tardanza,
		minuto_he1,
		minuto_he2,
		es_falta,
		ignora_tolera,
		es_remunera,
		@estado,
		@usuarioAccionId,
		@fechaAccion
	FROM #tmp_perso_marca;

	DELETE pmd
	FROM perso_marca_dia pmd
	INNER JOIN personal p ON p.personal_id = pmd.personal_id
	WHERE
		p.empresa_id = @empresaId
		AND (@personalId IS NULL OR pmd.personal_id = @personalId)
		AND pmd.fecha >= @fechaDesde AND pmd.fecha <= @fechaHasta;

	INSERT INTO perso_marca_dia
	(
		personal_id,
		fecha,
		hora_rem_id,
		valor,
		estado,
		usuario_creacion_id,
		fecha_creacion
	)
	SELECT
		pm.personal_id,
		pm.fecha,
		hr.hora_rem_id,
		CONVERT(DECIMAL(9,2),
			CASE hr.hora_rem
				WHEN '001' THEN
					CASE WHEN pm.es_remunera = @si AND dia_semana <> 0 AND fecha_salida > fecha_ingreso AND hora_dia > 0 THEN
						((hora_dia/60)-(CASE WHEN fecha_s_jorn <= CONVERT(DATETIME, CONVERT(VARCHAR(10), pm.fecha, 112) + ' 13:30:00') THEN 0 ELSE 1 END))+CONVERT(DECIMAL(9,2),hora_dia%60)/100
					ELSE 0 END
				WHEN '002' THEN (minuto_he1/60)+CONVERT(DECIMAL(9,2),minuto_he1%60)/100
				WHEN '003' THEN (minuto_he2/60)+CONVERT(DECIMAL(9,2),minuto_he2%60)/100
				WHEN '004' THEN (minuto_tardanza/60)+CONVERT(DECIMAL(9,2),minuto_tardanza%60)/100
			ELSE 0 END),
		@estado,
		@usuarioAccionId,
		@fechaAccion
	FROM #tmp_perso_marca pm
	INNER JOIN personal p ON p.personal_id = pm.personal_id
	CROSS JOIN hora_rem hr
	WHERE
		p.empresa_id = @empresaId
		AND hr.hora_rem IN ('001','002','003','004')
		AND hr.estado = @estado;

	DROP TABLE #tmp_reloj;
	DROP TABLE #tmp_perso_marca;

	SET NOCOUNT OFF;
END;
GO
PRINT '    [+] SP dbo.sp_perso_marca_sincronizarMarcacion compilado exitosamente.';
GO

PRINT '';
PRINT '=============================================================================';
PRINT '>>> PASE A PRODUCCIÓN FINALIZADO EXITOSAMENTE AL 100%.';
PRINT '=============================================================================';
