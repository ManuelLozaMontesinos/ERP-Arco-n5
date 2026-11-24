/****************************************************************************************************
 * PROYECTO:       ERP-Arco (SIGANET 6)
 * BASE DE DATOS:  esderp_v6
 * OBJETIVO:       Limpieza del campo "Detalle" (dbo.mov_alm_prod.descripcion) para los movimientos:
 *                 1) Ingreso: I000000416 (473 ítems)
 *                 2) Salida:  S000014356 (426 ítems)
 * ALMACÉN:        almacen_id = 3 (ALMACEN ILO)
 * PERIODO / SEDE: periodo_emp_sede_id = 12 (Sede 2 - Ilo, Periodo 2026)
 * MOTIVO:         El nombre del producto se visualiza por su relación con dbo.producto (producto_id);
 *                 el campo adicional "Detalle" debe quedar vacío ('') si no viene especificado en el Excel.
 ****************************************************************************************************/

USE [esderp_v6];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    PRINT '================================================================================';
    PRINT 'INICIANDO LIMPIEZA DE CAMPO DETALLE EN MOVIMIENTOS I000000416 Y S000014356...';
    PRINT '================================================================================';

    DECLARE @periodo_emp_sede_id INT = 12; -- Sede 2 - Ilo (2026)
    DECLARE @almacen_id INT = 3;          -- ALMACEN ILO
    DECLARE @usuario_id INT = 1;

    -- Obtener IDs de cabecera de ambos movimientos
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

    IF @mov_almacen_id_ingreso IS NULL AND @mov_almacen_id_salida IS NULL
    BEGIN
        PRINT 'No se encontraron las cabeceras I000000416 ni S000014356.';
        ROLLBACK TRANSACTION;
        RETURN;
    END

    -- Limpiar descripcion (dejar vacio '') en los detalles
    UPDATE dbo.mov_alm_prod
    SET descripcion = '',
        usuario_modifica_id = @usuario_id,
        fecha_modifica = GETDATE()
    WHERE mov_almacen_id IN (@mov_almacen_id_ingreso, @mov_almacen_id_salida)
      AND descripcion <> '';

    DECLARE @filas_actualizadas INT = @@ROWCOUNT;

    PRINT '--------------------------------------------------------------------------------';
    PRINT '-> Filas actualizadas con detalle vacío: ' + CAST(@filas_actualizadas AS VARCHAR(10));
    PRINT '--------------------------------------------------------------------------------';

    -- Verificación final
    DECLARE @items_ingreso INT, @items_salida INT;
    SELECT @items_ingreso = COUNT(*) FROM dbo.mov_alm_prod WHERE mov_almacen_id = @mov_almacen_id_ingreso AND descripcion = '';
    SELECT @items_salida  = COUNT(*) FROM dbo.mov_alm_prod WHERE mov_almacen_id = @mov_almacen_id_salida  AND descripcion = '';

    PRINT 'Verificación de ítems con detalle limpio:';
    PRINT '  - Ingreso (I000000416): ' + CAST(ISNULL(@items_ingreso, 0) AS VARCHAR(10)) + ' ítems';
    PRINT '  - Salida  (S000014356): ' + CAST(ISNULL(@items_salida, 0) AS VARCHAR(10)) + ' ítems';

    COMMIT TRANSACTION;
    PRINT '================================================================================';
    PRINT 'LIMPIEZA COMPLETADA CON ÉXITO (COMMIT REALIZADO).';
    PRINT '================================================================================';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    PRINT 'ERROR DURANTE LA LIMPIEZA:';
    PRINT ERROR_MESSAGE();
    THROW;
END CATCH;
GO
