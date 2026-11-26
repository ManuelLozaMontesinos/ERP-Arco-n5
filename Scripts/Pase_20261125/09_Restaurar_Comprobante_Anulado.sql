-- ===== 09_Restaurar_Comprobante_Anulado.sql =====
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET DATEFORMAT ymd;

DECLARE @comprobante_id INT = 527989;
DECLARE @confirmar      BIT = 0;

DECLARE @t DATETIME, @u INT, @desde DATETIME, @hasta DATETIME;
DECLARE @id_anulado INT, @id_emitido INT, @id_mov_anulado INT, @id_mov_movimiento INT;

SELECT @t = c.fecha_modifica, @u = c.usuario_modifica_id
FROM dbo.comprobante c WHERE c.comprobante_id = @comprobante_id;
SET @desde = DATEADD(MINUTE, -2, @t);
SET @hasta = DATEADD(MINUTE,  2, @t);

SELECT @id_anulado = estado_compro_id FROM dbo.estado_compro WHERE estado_compro = '9';
SELECT @id_emitido = estado_compro_id FROM dbo.estado_compro WHERE estado_compro = '3';
SELECT @id_mov_anulado    = estado_mov_alm_id FROM dbo.estado_mov_alm WHERE estado_mov_alm = '9';
SELECT @id_mov_movimiento = estado_mov_alm_id FROM dbo.estado_mov_alm WHERE estado_mov_alm = 'M';

PRINT 'Ventana de la anulacion: ' + CONVERT(VARCHAR(30), @desde, 120) + ' a ' + CONVERT(VARCHAR(30), @hasta, 120)
    + ' (usuario ' + ISNULL(CAST(@u AS VARCHAR(10)), '?') + ')';

SELECT c.comprobante_id, c.serie, c.numero, c.fecha, c.monto_total, c.cotiza_id,
       ec.estado_compro AS cod_estado, ec.nombre AS estado_comprobante, c.estado,
       c.usuario_modifica_id, c.fecha_modifica
FROM dbo.comprobante c
LEFT JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
WHERE c.comprobante_id = @comprobante_id;

SELECT p.comprob_prod_id, p.producto_id, p.cantidad, p.reg_refe_id, p.estado, p.fecha_modifica
FROM dbo.comprob_prod p
WHERE p.comprobante_id = @comprobante_id;

SELECT m.mov_almacen_id, m.mov_almacen, m.tipo_mov_alma_id, m.afecta_saldo, m.mes_contable_id,
       em.estado_mov_alm AS cod_estado_mov, m.estado, m.fecha_modifica
FROM dbo.mov_almacen m
LEFT JOIN dbo.estado_mov_alm em ON em.estado_mov_alm_id = m.estado_mov_alm_id
WHERE m.comprobante_id = @comprobante_id;

SELECT p.mov_alm_prod_id, p.mov_almacen_id, p.producto_id, p.cantidad, p.estado, p.fecha_modifica
FROM dbo.mov_alm_prod p
WHERE p.mov_almacen_id IN (SELECT mov_almacen_id FROM dbo.mov_almacen WHERE comprobante_id = @comprobante_id);

SELECT a.anticipo_cliente_id, a.tipo_ope_antic_id, a.monto, a.monto_aplica, a.estado, a.fecha_modifica
FROM dbo.anticipo_cliente a
WHERE a.comprobante_id = @comprobante_id;

IF @confirmar = 0
BEGIN
    PRINT 'Solo vista previa. Cambia @confirmar = 1 para restaurar.';
    RETURN;
END

IF NOT EXISTS (SELECT 1 FROM dbo.comprobante WHERE comprobante_id = @comprobante_id AND estado_compro_id = @id_anulado)
BEGIN
    RAISERROR('El comprobante no esta ANULADO. No se hace nada.', 16, 1);
    RETURN;
END

IF EXISTS (SELECT 1 FROM dbo.anticipo_cliente
           WHERE comprobante_id = @comprobante_id AND fecha_modifica BETWEEN @desde AND @hasta)
BEGIN
    RAISERROR('La anulacion toco anticipos. Avisar antes de restaurar: no se hace nada.', 16, 1);
    RETURN;
END

BEGIN TRANSACTION;

    UPDATE dbo.comprobante
    SET estado_compro_id = @id_emitido, estado = 'A', fecha_modifica = GETDATE()
    WHERE comprobante_id = @comprobante_id;
    PRINT 'Comprobante reactivado: ' + CAST(@@ROWCOUNT AS VARCHAR(10));

    UPDATE dbo.comprob_prod
    SET estado = 'A', fecha_modifica = GETDATE()
    WHERE comprobante_id = @comprobante_id
      AND estado = 'I'
      AND fecha_modifica BETWEEN @desde AND @hasta;
    PRINT 'Lineas del comprobante reactivadas: ' + CAST(@@ROWCOUNT AS VARCHAR(10));

    DECLARE @movs TABLE (mov_almacen_id INT PRIMARY KEY, afecta_saldo CHAR(1));
    INSERT INTO @movs
    SELECT m.mov_almacen_id, m.afecta_saldo
    FROM dbo.mov_almacen m
    WHERE m.comprobante_id = @comprobante_id
      AND (m.estado_mov_alm_id = @id_mov_anulado OR m.estado = 'I')
      AND m.fecha_modifica BETWEEN @desde AND @hasta;

    DECLARE @lineas TABLE (mov_alm_prod_id INT PRIMARY KEY);
    INSERT INTO @lineas
    SELECT p.mov_alm_prod_id
    FROM dbo.mov_alm_prod p
    WHERE p.mov_almacen_id IN (SELECT mov_almacen_id FROM @movs)
      AND p.estado = 'I'
      AND p.fecha_modifica BETWEEN @desde AND @hasta;

    IF EXISTS (SELECT 1 FROM @movs) AND NOT EXISTS (SELECT 1 FROM @lineas)
       AND NOT EXISTS (SELECT 1 FROM dbo.mov_alm_prod WHERE mov_almacen_id IN (SELECT mov_almacen_id FROM @movs))
    BEGIN
        ROLLBACK TRANSACTION;
        RAISERROR('La salida de almacen no tiene lineas (se borraron fisicamente). No se hace nada; avisar.', 16, 1);
        RETURN;
    END

    UPDATE m
    SET m.estado_mov_alm_id = @id_mov_movimiento, m.estado = 'A', m.fecha_modifica = GETDATE()
    FROM dbo.mov_almacen m
    JOIN @movs x ON x.mov_almacen_id = m.mov_almacen_id;
    PRINT 'Salidas de almacen reactivadas: ' + CAST(@@ROWCOUNT AS VARCHAR(10));

    UPDATE s
    SET s.cant_sal = ISNULL(s.cant_sal, 0) + x.cantidad
    FROM dbo.mov_alm_saldo s
    JOIN (SELECT m.periodo_emp_sede_id, m.almacen_id, m.mes_contable_id, p.producto_id,
                 SUM(p.cantidad) AS cantidad
          FROM dbo.mov_alm_prod p
          JOIN dbo.mov_almacen m ON m.mov_almacen_id = p.mov_almacen_id
          JOIN @movs mv ON mv.mov_almacen_id = m.mov_almacen_id AND mv.afecta_saldo = 'S'
          WHERE p.mov_alm_prod_id IN (SELECT mov_alm_prod_id FROM @lineas)
          GROUP BY m.periodo_emp_sede_id, m.almacen_id, m.mes_contable_id, p.producto_id) x
      ON  s.periodo_emp_sede_id = x.periodo_emp_sede_id
      AND s.almacen_id          = x.almacen_id
      AND s.mes_contable_id     = x.mes_contable_id
      AND s.producto_id         = x.producto_id;
    PRINT 'Saldos de stock ajustados: ' + CAST(@@ROWCOUNT AS VARCHAR(10));

    UPDATE dbo.mov_alm_prod
    SET estado = 'A', fecha_modifica = GETDATE()
    WHERE mov_alm_prod_id IN (SELECT mov_alm_prod_id FROM @lineas);
    PRINT 'Lineas de almacen reactivadas: ' + CAST(@@ROWCOUNT AS VARCHAR(10));

    DECLARE @cot INT, @cot_prod INT;
    SELECT @cot = cotiza_id FROM dbo.comprobante WHERE comprobante_id = @comprobante_id;
    IF @cot IS NOT NULL AND OBJECT_ID('dbo.sp_cotiza_prod_actualizarCantidadComprobante') IS NOT NULL
    BEGIN
        DECLARE cur_cot CURSOR LOCAL FAST_FORWARD FOR
            SELECT DISTINCT reg_refe_id FROM dbo.comprob_prod
            WHERE comprobante_id = @comprobante_id AND reg_refe_id IS NOT NULL;
        OPEN cur_cot;
        FETCH NEXT FROM cur_cot INTO @cot_prod;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            EXEC dbo.sp_cotiza_prod_actualizarCantidadComprobante @cotizacionId = @cot, @cotizacionProductoId = @cot_prod;
            FETCH NEXT FROM cur_cot INTO @cot_prod;
        END
        CLOSE cur_cot; DEALLOCATE cur_cot;
        PRINT 'Cotizacion ' + CAST(@cot AS VARCHAR(10)) + ': cantidades facturadas recalculadas.';
    END

COMMIT TRANSACTION;

SELECT c.comprobante_id, c.serie, c.numero, ec.nombre AS estado_comprobante, c.estado
FROM dbo.comprobante c
LEFT JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
WHERE c.comprobante_id = @comprobante_id;
SELECT comprob_prod_id, producto_id, cantidad, estado FROM dbo.comprob_prod WHERE comprobante_id = @comprobante_id;
GO
