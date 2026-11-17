-- ==========================================================================================
-- MIGRACIÓN: ALMACENES INTERNOS ("I") - MULTI-ÁREA Y MULTI-SEDE (Marketing, EPPs, Repuestos, Oficina)
-- Base de Datos: esderp_v6
-- Fecha: 11/11/2026
-- ==========================================================================================
USE [esderp_v6];
GO

SET NOCOUNT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Tabla de permisos Usuario <-> Almacén Interno (dbo.almacen_usuario)
    IF OBJECT_ID('dbo.almacen_usuario', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.almacen_usuario (
            almacen_usuario_id   INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
            almacen_id           INT NOT NULL,
            usuario_id           INT NOT NULL,
            estado               CHAR(1) NOT NULL CONSTRAINT DF_almacen_usuario_estado DEFAULT 'A',
            usuario_creacion_id  INT NOT NULL,
            fecha_creacion       DATETIME NOT NULL CONSTRAINT DF_almacen_usuario_fecha DEFAULT GETDATE(),
            CONSTRAINT FK_almacen_usuario_almacen FOREIGN KEY (almacen_id) REFERENCES dbo.almacen(almacen_id),
            CONSTRAINT FK_almacen_usuario_usuario FOREIGN KEY (usuario_id) REFERENCES dbo.usuario(usuario_id),
            CONSTRAINT UQ_almacen_usuario UNIQUE (almacen_id, usuario_id)
        );
    END

    -- 2. Marcar MARKETING ASESOR como Interno ('I') y habilitar sus transacciones estándar
    UPDATE dbo.almacen
    SET es_venta = 'I'
    WHERE nombre LIKE '%MARKETING%' AND es_venta <> 'I';

    DECLARE @almId INT;
    DECLARE curAlm CURSOR LOCAL FAST_FORWARD FOR
        SELECT almacen_id FROM dbo.almacen WHERE es_venta = 'I' AND estado = 'A';
    OPEN curAlm;
    FETCH NEXT FROM curAlm INTO @almId;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        -- Transacciones estándar para almacenes internos:
        -- 1: S01 INGRESO COMPRA MANUAL, 3: S03 AJUSTE(I), 4: S04 AJUSTE(S),
        -- 9: S09 SALIDA CONSUMO INTERNO, 11: S11 TRANSFERENCIA ENTRE ALMACENES,
        -- 16: S13 INGRESO COMPRA (O/C), 18: 004 INGRESO POR INVENTARIO
        INSERT INTO dbo.alm_transa (alm_transa_id, almacen_id, trans_alma_id, estado, usuario_creacion_id, fecha_creacion)
        SELECT NEXT VALUE FOR dbo.alm_transa_seq, @almId, ta.trans_alma_id, 'A', 1, GETDATE()
        FROM dbo.trans_alma ta
        WHERE ta.trans_alma_id IN (1, 3, 4, 9, 11, 16, 18)
          AND NOT EXISTS (
              SELECT 1 FROM dbo.alm_transa x
              WHERE x.almacen_id = @almId AND x.trans_alma_id = ta.trans_alma_id
          );

        FETCH NEXT FROM curAlm INTO @almId;
    END
    CLOSE curAlm;
    DEALLOCATE curAlm;

    -- 3. Grupo PRODUCTOS INTERNOS ('INT') y Clases base (MARKETING, EPPS, REPUESTOS, OFICINA)
    DECLARE @grupoInternoId INT;
    SELECT @grupoInternoId = grupo_producto_id FROM dbo.grupo_producto WHERE grupo_producto = 'INT';

    IF @grupoInternoId IS NULL
    BEGIN
        SET @grupoInternoId = NEXT VALUE FOR dbo.grupo_producto_seq;
        INSERT INTO dbo.grupo_producto (
            grupo_producto_id, tipo_producto_id, grupo_producto, nombre, correla,
            usar_inc_fracc, es_combo, es_insumo, estado, fecha_alta, usuario_creacion_id, fecha_creacion
        )
        VALUES (
            @grupoInternoId, 1, 'INT', 'PRODUCTOS INTERNOS', 0,
            'N', 'N', 'N', 'A', CAST(GETDATE() AS DATE), 1, GETDATE()
        );
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.clase_producto WHERE grupo_producto_id = @grupoInternoId AND clase_producto = 'MKT')
    BEGIN
        INSERT INTO dbo.clase_producto (
            clase_producto_id, grupo_producto_id, clase_producto, nombre, correla,
            tipo_detrac_id, estado, fecha_alta, usuario_creacion_id, fecha_creacion
        )
        VALUES (NEXT VALUE FOR dbo.clase_producto_seq, @grupoInternoId, 'MKT', 'MARKETING', 0, 1, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.clase_producto WHERE grupo_producto_id = @grupoInternoId AND clase_producto = 'EPP')
    BEGIN
        INSERT INTO dbo.clase_producto (
            clase_producto_id, grupo_producto_id, clase_producto, nombre, correla,
            tipo_detrac_id, estado, fecha_alta, usuario_creacion_id, fecha_creacion
        )
        VALUES (NEXT VALUE FOR dbo.clase_producto_seq, @grupoInternoId, 'EPP', 'EPPS', 0, 1, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.clase_producto WHERE grupo_producto_id = @grupoInternoId AND clase_producto = 'REP')
    BEGIN
        INSERT INTO dbo.clase_producto (
            clase_producto_id, grupo_producto_id, clase_producto, nombre, correla,
            tipo_detrac_id, estado, fecha_alta, usuario_creacion_id, fecha_creacion
        )
        VALUES (NEXT VALUE FOR dbo.clase_producto_seq, @grupoInternoId, 'REP', 'REPUESTOS', 0, 1, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.clase_producto WHERE grupo_producto_id = @grupoInternoId AND clase_producto = 'OFI')
    BEGIN
        INSERT INTO dbo.clase_producto (
            clase_producto_id, grupo_producto_id, clase_producto, nombre, correla,
            tipo_detrac_id, estado, fecha_alta, usuario_creacion_id, fecha_creacion
        )
        VALUES (NEXT VALUE FOR dbo.clase_producto_seq, @grupoInternoId, 'OFI', 'OFICINA', 0, 1, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
    END

    -- 4. Menús dentro de Marketing (area = 'mk')
    DECLARE @menuMkRootId INT;
    SELECT @menuMkRootId = menu_id FROM dbo.menu WHERE area = 'mk' AND menu_padre_id IS NULL;

    IF @menuMkRootId IS NOT NULL
    BEGIN
        -- Carpeta Almacenes Internos bajo Marketing
        DECLARE @menuAlmIntFolderId INT;
        SELECT @menuAlmIntFolderId = menu_id
        FROM dbo.menu
        WHERE area = 'mk' AND menu_padre_id = @menuMkRootId AND nombre = 'Almacenes Internos';

        IF @menuAlmIntFolderId IS NULL
        BEGIN
            SET @menuAlmIntFolderId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuAlmIntFolderId, 'Almacenes Internos', 'mk', '', 'fas fa-boxes', @menuMkRootId, 2, 'A');
        END

        -- Opción 1: Movimientos Internos
        DECLARE @menuMovIntId INT;
        SELECT @menuMovIntId = menu_id FROM dbo.menu WHERE url = 'almacenInterno/index' AND area = 'mk';

        IF @menuMovIntId IS NOT NULL
        BEGIN
            UPDATE dbo.menu
            SET nombre = 'Movimientos Internos',
                url = 'almacenInterno/index',
                icono = 'fas fa-exchange-alt',
                menu_padre_id = @menuAlmIntFolderId,
                orden = 1,
                estado = 'A'
            WHERE menu_id = @menuMovIntId;
        END
        ELSE
        BEGIN
            SET @menuMovIntId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuMovIntId, 'Movimientos Internos', 'mk', 'almacenInterno/index', 'fas fa-exchange-alt', @menuAlmIntFolderId, 1, 'A');
        END

        -- Opción 2: Saldos Internos
        DECLARE @menuSaldoIntId INT;
        SELECT @menuSaldoIntId = menu_id FROM dbo.menu WHERE url = 'saldoInterno/index' AND area = 'mk';

        IF @menuSaldoIntId IS NULL
        BEGIN
            SET @menuSaldoIntId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuSaldoIntId, 'Saldos Internos', 'mk', 'saldoInterno/index', 'fas fa-warehouse', @menuAlmIntFolderId, 2, 'A');
        END

        -- Opción 3: Reporte de Entregas y Consumos
        DECLARE @menuReporteIntId INT;
        SELECT @menuReporteIntId = menu_id FROM dbo.menu WHERE url = 'reporteInterno/index' AND area = 'mk';

        IF @menuReporteIntId IS NULL
        BEGIN
            SET @menuReporteIntId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuReporteIntId, 'Reporte de Entregas', 'mk', 'reporteInterno/index', 'fas fa-file-alt', @menuAlmIntFolderId, 3, 'A');
        END

        -- Permisos iniciales en dbo.rol_menu para Marketing, TI y Almacenes/Logística
        INSERT INTO dbo.rol_menu (rol_menu_id, rol_id, menu_id, lectura, escritura)
        SELECT NEXT VALUE FOR dbo.rol_menu_seq, r.rol_id, m.menu_id, 'S', 'S'
        FROM dbo.rol r
        CROSS JOIN (
            SELECT @menuMkRootId AS menu_id
            UNION ALL SELECT @menuAlmIntFolderId
            UNION ALL SELECT @menuMovIntId
            UNION ALL SELECT @menuSaldoIntId
            UNION ALL SELECT @menuReporteIntId
        ) m
        WHERE r.rol IN ('00015', '00020', '00018', '00011', '00007')
          AND NOT EXISTS (
              SELECT 1 FROM dbo.rol_menu rm
              WHERE rm.rol_id = r.rol_id AND rm.menu_id = m.menu_id
          );
    END

    COMMIT TRANSACTION;
    PRINT 'Migración Almacenes Internos ejecutada correctamente.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH
GO

