/****************************************************************************************************
 * PROYECTO:       ERP-Arco (SIGANET 6)
 * BASE DE DATOS:  esderp_v6
 * OBJETIVO:       ROLLBACK URGENTE DE MOVIMIENTOS DE AJUSTE (I000000416 / S000014356)
 *                 1) Eliminar todos los detalles de productos (dbo.mov_alm_prod) de ambos movimientos.
 *                 2) Eliminar las cabeceras creadas (dbo.mov_almacen: 517101 y 517102).
 *                 3) Revertir los correlativos de almacén (dbo.mov_alm_corre) a 399 y 13755.
 *                 4) Resincronizar las secuencias SQL Server (mov_alm_prod_seq y mov_almacen_seq)
 *                    al MAX real de las tablas para desatorar inmediatamente las emisiones del sistema.
 * FECHA:          2026-11-21
 ****************************************************************************************************/

USE [esderp_v6];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    PRINT '================================================================================';
    PRINT 'INICIANDO ROLLBACK URGENTE DE MOVIMIENTOS I000000416 Y S000014356...';
    PRINT '================================================================================';

    DECLARE @periodo_emp_sede_id INT = 12; -- Sede 2 - Ilo (2026)
    DECLARE @almacen_id INT = 3;          -- ALMACEN ILO

    DECLARE @mov_almacen_id_ingreso INT;
    DECLARE @mov_almacen_id_salida  INT;

    SELECT @mov_almacen_id_ingreso = mov_almacen_id
    FROM dbo.mov_almacen
    WHERE periodo_emp_sede_id = @periodo_emp_sede_id
      AND almacen_id = @almacen_id
      AND mov_almacen = 'I000000416';

    SELECT @mov_almacen_id_salida = mov_almacen_id
    FROM dbo.mov_almacen
    WHERE periodo_emp_sede_id = @periodo_emp_sede_id
      AND almacen_id = @almacen_id
      AND mov_almacen = 'S000014356';

    --------------------------------------------------------------------------------
    -- 1. ELIMINAR DETALLES DE PRODUCTOS EN dbo.mov_alm_prod
    --------------------------------------------------------------------------------
    DELETE FROM dbo.mov_alm_prod
    WHERE mov_almacen_id IN (
        ISNULL(@mov_almacen_id_ingreso, 517101),
        ISNULL(@mov_almacen_id_salida,  517102)
    );

    DECLARE @detalles_eliminados INT = @@ROWCOUNT;
    PRINT '-> Detalles eliminados de dbo.mov_alm_prod: ' + CAST(@detalles_eliminados AS VARCHAR(10));

    --------------------------------------------------------------------------------
    -- 2. ELIMINAR CABECERAS EN dbo.mov_almacen
    --------------------------------------------------------------------------------
    DELETE FROM dbo.mov_almacen
    WHERE mov_almacen_id IN (
        ISNULL(@mov_almacen_id_ingreso, 517101),
        ISNULL(@mov_almacen_id_salida,  517102)
    );

    DECLARE @cabeceras_eliminadas INT = @@ROWCOUNT;
    PRINT '-> Cabeceras eliminadas de dbo.mov_almacen: ' + CAST(@cabeceras_eliminadas AS VARCHAR(10));

    --------------------------------------------------------------------------------
    -- 3. REVERTIR CORRELATIVOS EN dbo.mov_alm_corre PARA ALMACÉN ILO (almacen_id = 3)
    --------------------------------------------------------------------------------
    UPDATE dbo.mov_alm_corre
    SET correla = 399, fecha_modifica = GETDATE()
    WHERE periodo_emp_sede_id = @periodo_emp_sede_id
      AND almacen_id = @almacen_id
      AND tipo_mov_alma_id = 1
      AND correla = 416;

    UPDATE dbo.mov_alm_corre
    SET correla = 13755, fecha_modifica = GETDATE()
    WHERE periodo_emp_sede_id = @periodo_emp_sede_id
      AND almacen_id = @almacen_id
      AND tipo_mov_alma_id = 2
      AND correla = 14356;

    PRINT '-> Correlativos en dbo.mov_alm_corre revertidos a 399 y 13755.';

    --------------------------------------------------------------------------------
    -- 4. REALINEAR SECUENCIAS DEL SISTEMA (mov_alm_prod_seq y mov_almacen_seq)
    --------------------------------------------------------------------------------
    DECLARE @max_prod_id BIGINT;
    SELECT @max_prod_id = ISNULL(MAX(mov_alm_prod_id), 0) FROM dbo.mov_alm_prod;

    DECLARE @sql_seq_prod NVARCHAR(MAX) = N'ALTER SEQUENCE mov_alm_prod_seq RESTART WITH ' + CAST(@max_prod_id + 1 AS NVARCHAR(30));
    EXEC sp_executesql @sql_seq_prod;
    PRINT '-> Secuencia mov_alm_prod_seq reseteada en: ' + CAST(@max_prod_id + 1 AS VARCHAR(30));

    DECLARE @max_alm_id BIGINT;
    SELECT @max_alm_id = ISNULL(MAX(mov_almacen_id), 0) FROM dbo.mov_almacen;

    DECLARE @sql_seq_alm NVARCHAR(MAX) = N'ALTER SEQUENCE mov_almacen_seq RESTART WITH ' + CAST(@max_alm_id + 1 AS NVARCHAR(30));
    EXEC sp_executesql @sql_seq_alm;
    PRINT '-> Secuencia mov_almacen_seq reseteada en: ' + CAST(@max_alm_id + 1 AS VARCHAR(30));

    COMMIT TRANSACTION;
    PRINT '================================================================================';
    PRINT 'ROLLBACK COMPLETADO Y EMISIONES DESBLOQUEADAS (COMMIT REALIZADO).';
    PRINT '================================================================================';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    PRINT 'ERROR DURANTE EL ROLLBACK:';
    PRINT ERROR_MESSAGE();
    THROW;
END CATCH;
GO
