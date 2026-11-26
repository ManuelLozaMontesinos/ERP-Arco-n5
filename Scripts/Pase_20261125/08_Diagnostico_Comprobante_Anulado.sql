-- =============================================================================
-- PASE 25-11-2026 · 08_Diagnostico_Comprobante_Anulado.sql   (SOLO LECTURA)
-- Base: esderp_v6 (producción)
--
-- Caso: boleta del 17-nov anulada en el ERP el 23-nov, ya ACEPTADA en SUNAT.
-- Antes de restaurarla hay que ver todo lo que tocó la anulación. En el código
-- (ComprobanteBusiness.Delete) anular un comprobante hace, en una transacción:
--   1. sp_comprobante_eliminar            -> estado del comprobante = ANULADO (código 9)
--   2. comprob_traza                      -> fila de auditoría (ELIMINACION)
--   3. sp_comprob_prod_eliminarPorComprobanteId -> detalle del comprobante
--   4. movimiento de almacén ligado (comprobante_id) -> se elimina/anula (stock)
--   5. si viene de cotización: devuelve cantidades/reservas y recalcula el pedido
--   6. anticipos aplicados -> se anulan y se recalculan montos
-- Por eso restaurar solo el estado del comprobante y sus productos NO basta:
-- también hay que reponer la salida de almacén y, si aplica, cotización y
-- anticipos.
--
-- Uso: completar @serie y @numero (o @comprobante_id) y ejecutar. Enviar a
-- Claude todas las grillas de resultado; con eso se arma el script de
-- restauración exacto (09), que se ensaya primero en la copia de la BD.
-- =============================================================================
SET NOCOUNT ON;

-- Lo más seguro es usar @comprobante_id. Las series reales tienen 4 caracteres (BB01, FF01...).
DECLARE @serie          VARCHAR(10) = '';       -- <-- completar, ej. 'BB01'
DECLARE @numero         VARCHAR(20) = '';       -- <-- completar (con o sin ceros a la izquierda)
DECLARE @comprobante_id INT         = NULL;     -- si se conoce, tiene prioridad

IF @comprobante_id IS NULL AND LTRIM(RTRIM(@serie)) <> '' AND LTRIM(RTRIM(@numero)) <> ''
    SELECT TOP (1) @comprobante_id = c.comprobante_id
    FROM dbo.comprobante c
    WHERE LTRIM(RTRIM(c.serie)) = LTRIM(RTRIM(@serie))
      AND (c.numero = @numero OR TRY_CAST(c.numero AS BIGINT) = TRY_CAST(@numero AS BIGINT))
    ORDER BY c.comprobante_id DESC;

IF @comprobante_id IS NULL
BEGIN
    PRINT 'No se encontró el comprobante. Revisar @serie / @numero.';
    -- Ayuda: comprobantes anulados en los últimos días
    SELECT TOP (50) c.comprobante_id, c.serie, c.numero, c.fecha, c.monto_total,
           ec.nombre AS estado_comprobante, es.nombre AS estado_sunat, c.fecha_modifica, c.usuario_modifica_id
    FROM dbo.comprobante c
    LEFT JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
    LEFT JOIN dbo.estado_sunat  es ON es.estado_sunat_id  = c.estado_sunat_id
    WHERE ec.estado_compro = '9'
      AND c.fecha_modifica >= DATEADD(DAY, -10, GETDATE())
    ORDER BY c.fecha_modifica DESC;
    RETURN;
END

PRINT '=== 1. Cabecera del comprobante ===';
SELECT c.comprobante_id, c.periodo_emp_sede_id, c.tipo_doc_com_id, c.serie, c.numero, c.fecha,
       c.proveedor_id, c.nombre_alte, c.almacen_id, c.cotiza_id, c.pedido_id,
       c.monto_total, c.monto_anticipo,
       c.estado_compro_id, ec.estado_compro AS cod_estado_comprobante, ec.nombre AS estado_comprobante,
       c.estado_sunat_id, es.estado_sunat AS cod_estado_sunat, es.nombre AS estado_sunat,
       c.estado_despacho_id, c.emitido, c.compro_elec_id, c.estado,
       c.usuario_creacion_id, c.fecha_creacion, c.usuario_modifica_id, c.fecha_modifica
FROM dbo.comprobante c
LEFT JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
LEFT JOIN dbo.estado_sunat  es ON es.estado_sunat_id  = c.estado_sunat_id
WHERE c.comprobante_id = @comprobante_id;

PRINT '=== 2. Trazabilidad (quién y cuándo) ===';
SELECT t.comprob_traza_id, t.fecha, ta.tipo_acc_audit, ta.nombre AS accion, t.descripcion,
       t.usuario_id, t.estado, t.fecha_creacion
FROM dbo.comprob_traza t
LEFT JOIN dbo.tipo_acc_audit ta ON ta.tipo_acc_audit_id = t.tipo_acc_audit_id
WHERE t.comprobante_id = @comprobante_id
ORDER BY t.comprob_traza_id;

PRINT '=== 3. Detalle del comprobante ===';
SELECT p.comprob_prod_id, p.producto_id, p.cantidad, p.precio_unitario, p.monto_total,
       p.reg_refe_id, p.reg_combo_id, p.cant_entrega, p.estado,
       p.usuario_modifica_id, p.fecha_modifica
FROM dbo.comprob_prod p
WHERE p.comprobante_id = @comprobante_id
ORDER BY p.comprob_prod_id;

PRINT '=== 4. Movimiento de almacén ligado (stock) ===';
SELECT m.mov_almacen_id, m.periodo_emp_sede_id, m.almacen_id, m.tipo_mov_alma_id, m.mov_almacen,
       m.fecha, m.afecta_saldo, m.estado_mov_alm_id, m.estado,
       m.usuario_modifica_id, m.fecha_modifica
FROM dbo.mov_almacen m
WHERE m.comprobante_id = @comprobante_id;

SELECT p.mov_alm_prod_id, p.mov_almacen_id, p.producto_id, p.cantidad, p.estado,
       p.usuario_modifica_id, p.fecha_modifica
FROM dbo.mov_alm_prod p
WHERE p.mov_almacen_id IN (SELECT m.mov_almacen_id FROM dbo.mov_almacen m WHERE m.comprobante_id = @comprobante_id)
ORDER BY p.mov_alm_prod_id;

PRINT '=== 5. Anticipos ligados ===';
SELECT a.anticipo_cliente_id, a.tipo_ope_antic_id, a.monto, a.monto_aplica, a.anticipo_cli_p_id,
       a.extornado, a.estado, a.fecha_baja, a.usuario_modifica_id, a.fecha_modifica
FROM dbo.anticipo_cliente a
WHERE a.comprobante_id = @comprobante_id;

PRINT '=== 6. Otros cambios del mismo usuario en el minuto de la anulación ===';
-- Ayuda a ver si la anulación vino de la pantalla de comprobantes o de otro camino.
DECLARE @t DATETIME, @u INT;
SELECT @t = fecha_modifica, @u = usuario_modifica_id FROM dbo.comprobante WHERE comprobante_id = @comprobante_id;
SELECT 'comprob_prod' AS tabla, COUNT(*) AS filas FROM dbo.comprob_prod
 WHERE usuario_modifica_id = @u AND fecha_modifica BETWEEN DATEADD(MINUTE, -1, @t) AND DATEADD(MINUTE, 1, @t)
UNION ALL
SELECT 'mov_almacen', COUNT(*) FROM dbo.mov_almacen
 WHERE usuario_modifica_id = @u AND fecha_modifica BETWEEN DATEADD(MINUTE, -1, @t) AND DATEADD(MINUTE, 1, @t)
UNION ALL
SELECT 'mov_alm_prod', COUNT(*) FROM dbo.mov_alm_prod
 WHERE usuario_modifica_id = @u AND fecha_modifica BETWEEN DATEADD(MINUTE, -1, @t) AND DATEADD(MINUTE, 1, @t)
UNION ALL
SELECT 'anticipo_cliente', COUNT(*) FROM dbo.anticipo_cliente
 WHERE usuario_modifica_id = @u AND fecha_modifica BETWEEN DATEADD(MINUTE, -1, @t) AND DATEADD(MINUTE, 1, @t);

PRINT '=== 7. Definición de los SP que intervienen en la anulación ===';
SELECT o.name AS sp, OBJECT_DEFINITION(o.object_id) AS definicion
FROM sys.objects o
WHERE o.type = 'P'
  AND o.name IN ('sp_comprobante_eliminar', 'sp_comprob_prod_eliminarPorComprobanteId',
                 'sp_mov_almacen_eliminar', 'sp_mov_alm_prod_eliminarPorMovimientoAlmacenId',
                 'sp_comprobante_actualizarEstado', 'sp_comprobante_actualizarEstadoSunat');
GO
