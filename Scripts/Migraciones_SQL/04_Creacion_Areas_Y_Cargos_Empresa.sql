-- =============================================================================
-- SCRIPT 04: CREACIÓN Y CARGA DE ÁREAS Y CARGOS DE LA EMPRESA (ERP-ARCO)
-- Base de datos: esderp_v6
-- Generado: 21/11/2026 11:07:40
-- Total Áreas: 8 | Total Cargos: 39
-- =============================================================================
-- USE esderp_v6; -- Seleccionar la base de datos correspondiente antes de ejecutar
GO

-- -----------------------------------------------------------------------------
-- BATCH 1: CREACIÓN DE TABLA dbo.area SI NO EXISTE
-- -----------------------------------------------------------------------------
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
    PRINT '   [OK] Tabla dbo.area creada exitosamente.';
END;
GO

-- -----------------------------------------------------------------------------
-- BATCH 2: ADECUAR TABLAS EXISTENTES (dbo.cargo_perso y dbo.personal)
-- -----------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'cargo_perso' AND COLUMN_NAME = 'area_id')
BEGIN
    ALTER TABLE dbo.cargo_perso ADD area_id INT NULL;
    PRINT '   [OK] Columna area_id agregada a dbo.cargo_perso.';
END;

IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'cargo_perso' AND COLUMN_NAME = 'nombre' AND CHARACTER_MAXIMUM_LENGTH < 100)
BEGIN
    ALTER TABLE dbo.cargo_perso ALTER COLUMN nombre VARCHAR(100) NOT NULL;
    PRINT '   [OK] Longitud de nombre en dbo.cargo_perso ampliada a VARCHAR(100).';
END;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_cargo_perso_area')
BEGIN
    ALTER TABLE dbo.cargo_perso ADD CONSTRAINT FK_cargo_perso_area FOREIGN KEY (area_id) REFERENCES dbo.area(area_id);
    PRINT '   [OK] Clave foránea FK_cargo_perso_area creada.';
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'personal' AND COLUMN_NAME = 'area_id')
BEGIN
    ALTER TABLE dbo.personal ADD area_id INT NULL;
    ALTER TABLE dbo.personal ADD CONSTRAINT FK_personal_area FOREIGN KEY (area_id) REFERENCES dbo.area(area_id);
    PRINT '   [OK] Columna area_id agregada a dbo.personal.';
END;
GO

-- -----------------------------------------------------------------------------
-- BATCH 3: POBLAR Y ACTUALIZAR ÁREAS (dbo.area y dbo.centro_costo)
-- -----------------------------------------------------------------------------
SET NOCOUNT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @v_areas_ins INT = 0;
    DECLARE @v_areas_upd INT = 0;
    DECLARE @v_next_cc_id INT;

    SELECT @v_next_cc_id = ISNULL(MAX(centro_costo_id), 0) + 1 FROM dbo.centro_costo;

    IF NOT EXISTS (SELECT 1 FROM dbo.area WHERE nombre = N'CONTABILIDAD')
    BEGIN
        INSERT INTO dbo.area (codigo, nombre, sigla, descripcion, estado, usuario_creacion_id, fecha_creacion)
        VALUES (N'ARE-01', N'CONTABILIDAD', N'CONT', N'Área de Contabilidad, Finanzas y Tesorería', 'A', 1, GETDATE());
        SET @v_areas_ins = @v_areas_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.area SET sigla = N'CONT', descripcion = N'Área de Contabilidad, Finanzas y Tesorería', estado = 'A' WHERE nombre = N'CONTABILIDAD';
        SET @v_areas_upd = @v_areas_upd + 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.area WHERE nombre = N'GERENCIA')
    BEGIN
        INSERT INTO dbo.area (codigo, nombre, sigla, descripcion, estado, usuario_creacion_id, fecha_creacion)
        VALUES (N'ARE-02', N'GERENCIA', N'GER', N'Dirección y Gerencia General, Financiera y Operativa', 'A', 1, GETDATE());
        SET @v_areas_ins = @v_areas_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.area SET sigla = N'GER', descripcion = N'Dirección y Gerencia General, Financiera y Operativa', estado = 'A' WHERE nombre = N'GERENCIA';
        SET @v_areas_upd = @v_areas_upd + 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.area WHERE nombre = N'LOGISTICA')
    BEGIN
        INSERT INTO dbo.area (codigo, nombre, sigla, descripcion, estado, usuario_creacion_id, fecha_creacion)
        VALUES (N'ARE-03', N'LOGISTICA', N'LOG', N'Área de Logística, Almacenes, Abastecimiento y Distribución', 'A', 1, GETDATE());
        SET @v_areas_ins = @v_areas_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.area SET sigla = N'LOG', descripcion = N'Área de Logística, Almacenes, Abastecimiento y Distribución', estado = 'A' WHERE nombre = N'LOGISTICA';
        SET @v_areas_upd = @v_areas_upd + 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.area WHERE nombre = N'MARKETING')
    BEGIN
        INSERT INTO dbo.area (codigo, nombre, sigla, descripcion, estado, usuario_creacion_id, fecha_creacion)
        VALUES (N'ARE-04', N'MARKETING', N'MKT', N'Área de Marketing, Publicidad y Marketing Digital', 'A', 1, GETDATE());
        SET @v_areas_ins = @v_areas_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.area SET sigla = N'MKT', descripcion = N'Área de Marketing, Publicidad y Marketing Digital', estado = 'A' WHERE nombre = N'MARKETING';
        SET @v_areas_upd = @v_areas_upd + 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.area WHERE nombre = N'PRODUCCION')
    BEGIN
        INSERT INTO dbo.area (codigo, nombre, sigla, descripcion, estado, usuario_creacion_id, fecha_creacion)
        VALUES (N'ARE-05', N'PRODUCCION', N'PROD', N'Área de Producción, Transformación, Corte, Enchape y Mantenimiento', 'A', 1, GETDATE());
        SET @v_areas_ins = @v_areas_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.area SET sigla = N'PROD', descripcion = N'Área de Producción, Transformación, Corte, Enchape y Mantenimiento', estado = 'A' WHERE nombre = N'PRODUCCION';
        SET @v_areas_upd = @v_areas_upd + 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.area WHERE nombre = N'RECURSOS HUMANOS')
    BEGIN
        INSERT INTO dbo.area (codigo, nombre, sigla, descripcion, estado, usuario_creacion_id, fecha_creacion)
        VALUES (N'ARE-06', N'RECURSOS HUMANOS', N'RRHH', N'Área de Gestión Humana, Talento y Personal', 'A', 1, GETDATE());
        SET @v_areas_ins = @v_areas_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.area SET sigla = N'RRHH', descripcion = N'Área de Gestión Humana, Talento y Personal', estado = 'A' WHERE nombre = N'RECURSOS HUMANOS';
        SET @v_areas_upd = @v_areas_upd + 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.area WHERE nombre = N'TI')
    BEGIN
        INSERT INTO dbo.area (codigo, nombre, sigla, descripcion, estado, usuario_creacion_id, fecha_creacion)
        VALUES (N'ARE-07', N'TI', N'TI', N'Área de Tecnología de la Información, Sistemas y Programación', 'A', 1, GETDATE());
        SET @v_areas_ins = @v_areas_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.area SET sigla = N'TI', descripcion = N'Área de Tecnología de la Información, Sistemas y Programación', estado = 'A' WHERE nombre = N'TI';
        SET @v_areas_upd = @v_areas_upd + 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.area WHERE nombre = N'VENTAS')
    BEGIN
        INSERT INTO dbo.area (codigo, nombre, sigla, descripcion, estado, usuario_creacion_id, fecha_creacion)
        VALUES (N'ARE-08', N'VENTAS', N'VNT', N'Área Comercial, Asesoría de Ventas, Interiorismo y Drywall', 'A', 1, GETDATE());
        SET @v_areas_ins = @v_areas_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.area SET sigla = N'VNT', descripcion = N'Área Comercial, Asesoría de Ventas, Interiorismo y Drywall', estado = 'A' WHERE nombre = N'VENTAS';
        SET @v_areas_upd = @v_areas_upd + 1;
    END

    -- Sincronizar en dbo.centro_costo para compatibilidad nativa con personal
    IF NOT EXISTS (SELECT 1 FROM dbo.centro_costo WHERE nombre = N'CONTABILIDAD')
    BEGIN
        INSERT INTO dbo.centro_costo (centro_costo_id, empresa_id, nombre, sigla, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cc_id, 1, N'CONTABILIDAD', N'CONT', 'A', 1, GETDATE());
        SET @v_next_cc_id = @v_next_cc_id + 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.centro_costo WHERE nombre = N'GERENCIA')
    BEGIN
        INSERT INTO dbo.centro_costo (centro_costo_id, empresa_id, nombre, sigla, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cc_id, 1, N'GERENCIA', N'GER', 'A', 1, GETDATE());
        SET @v_next_cc_id = @v_next_cc_id + 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.centro_costo WHERE nombre = N'LOGISTICA')
    BEGIN
        INSERT INTO dbo.centro_costo (centro_costo_id, empresa_id, nombre, sigla, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cc_id, 1, N'LOGISTICA', N'LOG', 'A', 1, GETDATE());
        SET @v_next_cc_id = @v_next_cc_id + 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.centro_costo WHERE nombre = N'MARKETING')
    BEGIN
        INSERT INTO dbo.centro_costo (centro_costo_id, empresa_id, nombre, sigla, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cc_id, 1, N'MARKETING', N'MKT', 'A', 1, GETDATE());
        SET @v_next_cc_id = @v_next_cc_id + 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.centro_costo WHERE nombre = N'PRODUCCION')
    BEGIN
        INSERT INTO dbo.centro_costo (centro_costo_id, empresa_id, nombre, sigla, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cc_id, 1, N'PRODUCCION', N'PROD', 'A', 1, GETDATE());
        SET @v_next_cc_id = @v_next_cc_id + 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.centro_costo WHERE nombre = N'RECURSOS HUMANOS')
    BEGIN
        INSERT INTO dbo.centro_costo (centro_costo_id, empresa_id, nombre, sigla, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cc_id, 1, N'RECURSOS HUMANOS', N'RRHH', 'A', 1, GETDATE());
        SET @v_next_cc_id = @v_next_cc_id + 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.centro_costo WHERE nombre = N'TI')
    BEGIN
        INSERT INTO dbo.centro_costo (centro_costo_id, empresa_id, nombre, sigla, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cc_id, 1, N'TI', N'TI', 'A', 1, GETDATE());
        SET @v_next_cc_id = @v_next_cc_id + 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.centro_costo WHERE nombre = N'VENTAS')
    BEGIN
        INSERT INTO dbo.centro_costo (centro_costo_id, empresa_id, nombre, sigla, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cc_id, 1, N'VENTAS', N'VNT', 'A', 1, GETDATE());
        SET @v_next_cc_id = @v_next_cc_id + 1;
    END
    COMMIT TRANSACTION;
    PRINT '   [OK] Áreas configuradas con éxito.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

-- -----------------------------------------------------------------------------
-- BATCH 4: POBLAR Y ACTUALIZAR CARGOS (dbo.cargo_perso)
-- -----------------------------------------------------------------------------
SET NOCOUNT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @v_cargos_ins INT = 0;
    DECLARE @v_cargos_upd INT = 0;
    DECLARE @v_next_cargo_id INT;
    DECLARE @v_next_cargo_code INT;
    DECLARE @v_code_str CHAR(5);
    DECLARE @v_curr_area_id INT;

    SELECT @v_next_cargo_id = ISNULL(MAX(cargo_perso_id), 0) + 1 FROM dbo.cargo_perso;
    SELECT @v_next_cargo_code = ISNULL(MAX(TRY_CAST(cargo_perso AS INT)), 0) + 1 FROM dbo.cargo_perso;

    -- Cargo #1: ASISTENTE CONTABLE -> Área: CONTABILIDAD
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'CONTABILIDAD';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'ASISTENTE CONTABLE')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'ASISTENTE CONTABLE', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'ASISTENTE CONTABLE';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #2: AUXILIAR DE CONTABILIDAD -> Área: CONTABILIDAD
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'CONTABILIDAD';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'AUXILIAR DE CONTABILIDAD')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'AUXILIAR DE CONTABILIDAD', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'AUXILIAR DE CONTABILIDAD';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #3: TESORERA -> Área: CONTABILIDAD
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'CONTABILIDAD';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'TESORERA')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'TESORERA', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'TESORERA';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #4: GERENTE FINANCIERO -> Área: GERENCIA
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'GERENCIA';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'GERENTE FINANCIERO')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'GERENTE FINANCIERO', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'GERENTE FINANCIERO';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #5: GERENTE GENERAL -> Área: GERENCIA
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'GERENCIA';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'GERENTE GENERAL')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'GERENTE GENERAL', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'GERENTE GENERAL';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #6: GERENTE MARKETING -> Área: GERENCIA
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'GERENCIA';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'GERENTE MARKETING')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'GERENTE MARKETING', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'GERENTE MARKETING';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #7: GERENTE OPERACIONES -> Área: GERENCIA
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'GERENCIA';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'GERENTE OPERACIONES')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'GERENTE OPERACIONES', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'GERENTE OPERACIONES';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #8: ANALISTA DE OPERACIONES -> Área: LOGISTICA
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'LOGISTICA';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'ANALISTA DE OPERACIONES')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'ANALISTA DE OPERACIONES', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'ANALISTA DE OPERACIONES';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #9: ASISTENTE DE OPERACIONES -> Área: LOGISTICA
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'LOGISTICA';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'ASISTENTE DE OPERACIONES')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'ASISTENTE DE OPERACIONES', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'ASISTENTE DE OPERACIONES';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #10: AUXILIAR DE OPERACIONES -> Área: LOGISTICA
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'LOGISTICA';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'AUXILIAR DE OPERACIONES')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'AUXILIAR DE OPERACIONES', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'AUXILIAR DE OPERACIONES';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #11: CONDUCTOR DE DISTRIBUCION DE MATERIALES -> Área: LOGISTICA
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'LOGISTICA';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'CONDUCTOR DE DISTRIBUCION DE MATERIALES')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'CONDUCTOR DE DISTRIBUCION DE MATERIALES', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'CONDUCTOR DE DISTRIBUCION DE MATERIALES';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #12: JEFE DE ALMACEN -> Área: LOGISTICA
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'LOGISTICA';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'JEFE DE ALMACEN')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'JEFE DE ALMACEN', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'JEFE DE ALMACEN';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #13: JEFE DE OPERACIONES -> Área: LOGISTICA
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'LOGISTICA';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'JEFE DE OPERACIONES')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'JEFE DE OPERACIONES', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'JEFE DE OPERACIONES';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #14: OPERADOR DE MONTACARGA -> Área: LOGISTICA
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'LOGISTICA';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'OPERADOR DE MONTACARGA')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'OPERADOR DE MONTACARGA', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'OPERADOR DE MONTACARGA';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #15: OPERARIO DE ABASTECIMIENTO -> Área: LOGISTICA
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'LOGISTICA';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'OPERARIO DE ABASTECIMIENTO')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'OPERARIO DE ABASTECIMIENTO', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'OPERARIO DE ABASTECIMIENTO';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #16: OPERARIO DE ALMACEN - ACCESORIOS -> Área: LOGISTICA
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'LOGISTICA';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'OPERARIO DE ALMACEN - ACCESORIOS')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'OPERARIO DE ALMACEN - ACCESORIOS', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'OPERARIO DE ALMACEN - ACCESORIOS';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #17: ANALISTA DE MARKETING DIGITAL -> Área: MARKETING
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'MARKETING';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'ANALISTA DE MARKETING DIGITAL')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'ANALISTA DE MARKETING DIGITAL', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'ANALISTA DE MARKETING DIGITAL';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #18: AUXILIAR DE CORTE -> Área: PRODUCCION
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'PRODUCCION';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'AUXILIAR DE CORTE')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'AUXILIAR DE CORTE', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'AUXILIAR DE CORTE';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #19: AUXILIAR DE MANTENIMIENTO -> Área: PRODUCCION
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'PRODUCCION';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'AUXILIAR DE MANTENIMIENTO')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'AUXILIAR DE MANTENIMIENTO', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'AUXILIAR DE MANTENIMIENTO';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #20: AUXILIAR ENCHAPE DE CANTO -> Área: PRODUCCION
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'PRODUCCION';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'AUXILIAR ENCHAPE DE CANTO')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'AUXILIAR ENCHAPE DE CANTO', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'AUXILIAR ENCHAPE DE CANTO';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #21: COORDINADOR DE OPERACIONES -> Área: PRODUCCION
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'PRODUCCION';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'COORDINADOR DE OPERACIONES')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'COORDINADOR DE OPERACIONES', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'COORDINADOR DE OPERACIONES';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #22: JEFE DE CORTE ESPECIAL -> Área: PRODUCCION
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'PRODUCCION';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'JEFE DE CORTE ESPECIAL')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'JEFE DE CORTE ESPECIAL', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'JEFE DE CORTE ESPECIAL';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #23: JEFE DE DESPACHO -> Área: PRODUCCION
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'PRODUCCION';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'JEFE DE DESPACHO')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'JEFE DE DESPACHO', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'JEFE DE DESPACHO';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #24: JEFE DE MANTENIMIENTO -> Área: PRODUCCION
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'PRODUCCION';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'JEFE DE MANTENIMIENTO')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'JEFE DE MANTENIMIENTO', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'JEFE DE MANTENIMIENTO';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #25: JEFE DE PRODUCCION -> Área: PRODUCCION
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'PRODUCCION';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'JEFE DE PRODUCCION')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'JEFE DE PRODUCCION', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'JEFE DE PRODUCCION';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #26: JEFE DE TAPACANTO -> Área: PRODUCCION
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'PRODUCCION';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'JEFE DE TAPACANTO')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'JEFE DE TAPACANTO', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'JEFE DE TAPACANTO';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #27: OPERARIO DE CORTE -> Área: PRODUCCION
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'PRODUCCION';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'OPERARIO DE CORTE')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'OPERARIO DE CORTE', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'OPERARIO DE CORTE';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #28: OPERARIO DE CORTE ESPECIAL -> Área: PRODUCCION
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'PRODUCCION';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'OPERARIO DE CORTE ESPECIAL')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'OPERARIO DE CORTE ESPECIAL', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'OPERARIO DE CORTE ESPECIAL';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #29: OPERARIO DE DESPACHO -> Área: PRODUCCION
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'PRODUCCION';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'OPERARIO DE DESPACHO')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'OPERARIO DE DESPACHO', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'OPERARIO DE DESPACHO';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #30: OPERARIO DE ENCHAPE DE CANTO -> Área: PRODUCCION
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'PRODUCCION';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'OPERARIO DE ENCHAPE DE CANTO')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'OPERARIO DE ENCHAPE DE CANTO', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'OPERARIO DE ENCHAPE DE CANTO';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #31: ASISTENTE DE RECURSOS HUMANOS -> Área: RECURSOS HUMANOS
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'RECURSOS HUMANOS';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'ASISTENTE DE RECURSOS HUMANOS')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'ASISTENTE DE RECURSOS HUMANOS', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'ASISTENTE DE RECURSOS HUMANOS';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #32: PROGRAMADOR -> Área: TI
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'TI';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'PROGRAMADOR')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'PROGRAMADOR', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'PROGRAMADOR';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #33: ASESOR VENTAS DE ACCESORIOS -> Área: VENTAS
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'VENTAS';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'ASESOR VENTAS DE ACCESORIOS')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'ASESOR VENTAS DE ACCESORIOS', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'ASESOR VENTAS DE ACCESORIOS';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #34: ASESORA VENTAS Y SERVICIOS -> Área: VENTAS
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'VENTAS';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'ASESORA VENTAS Y SERVICIOS')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'ASESORA VENTAS Y SERVICIOS', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'ASESORA VENTAS Y SERVICIOS';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #35: CAJERA -> Área: VENTAS
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'VENTAS';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'CAJERA')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'CAJERA', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'CAJERA';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #36: EJECUTIVA COMERCIAL -> Área: VENTAS
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'VENTAS';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'EJECUTIVA COMERCIAL')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'EJECUTIVA COMERCIAL', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'EJECUTIVA COMERCIAL';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #37: EJECUTIVO COMERCIAL DE ACABADOS DE INTERIORISMO -> Área: VENTAS
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'VENTAS';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'EJECUTIVO COMERCIAL DE ACABADOS DE INTERIORISMO')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'EJECUTIVO COMERCIAL DE ACABADOS DE INTERIORISMO', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'EJECUTIVO COMERCIAL DE ACABADOS DE INTERIORISMO';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #38: JEFE DE VENTAS -> Área: VENTAS
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'VENTAS';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'JEFE DE VENTAS')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'JEFE DE VENTAS', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'JEFE DE VENTAS';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    -- Cargo #39: ASESOR VENTAS DRYWALL -> Área: VENTAS
    SELECT @v_curr_area_id = area_id FROM dbo.area WHERE nombre = N'VENTAS';
    IF NOT EXISTS (SELECT 1 FROM dbo.cargo_perso WHERE nombre = N'ASESOR VENTAS DRYWALL')
    BEGIN
        SET @v_code_str = RIGHT('00000' + CAST(@v_next_cargo_code AS VARCHAR), 5);
        INSERT INTO dbo.cargo_perso (cargo_perso_id, cargo_perso, nombre, area_id, estado, usuario_creacion_id, fecha_creacion)
        VALUES (@v_next_cargo_id, @v_code_str, N'ASESOR VENTAS DRYWALL', @v_curr_area_id, 'A', 1, GETDATE());
        SET @v_next_cargo_id = @v_next_cargo_id + 1;
        SET @v_next_cargo_code = @v_next_cargo_code + 1;
        SET @v_cargos_ins = @v_cargos_ins + 1;
    END
    ELSE
    BEGIN
        UPDATE dbo.cargo_perso SET area_id = @v_curr_area_id, estado = 'A' WHERE nombre = N'ASESOR VENTAS DRYWALL';
        SET @v_cargos_upd = @v_cargos_upd + 1;
    END

    COMMIT TRANSACTION;
    PRINT '   [OK] Cargos configurados con éxito.';
    PRINT '    - Cargos Nuevos Insertados: ' + CAST(@v_cargos_ins AS VARCHAR);
    PRINT '    - Cargos Existentes Vinculados a su Área: ' + CAST(@v_cargos_upd AS VARCHAR);
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
