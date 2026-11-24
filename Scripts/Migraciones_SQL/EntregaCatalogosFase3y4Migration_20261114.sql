-- =========================================================================================
-- MIGRACIÓN BASE DE DATOS: FASES 3 Y 4 - ENTREGA DE CATÁLOGOS, MARKETING Y UNIFORMES / EPPS
-- Sistema: ERP-Arco v6 / SIGANET 6
-- Fecha: 14/11/2026
-- =========================================================================================

USE esderp_v6;
GO

-- 1. CREACIÓN DE TABLA PARA CONTROL MATRICIAL DE UNIFORMES Y EPPS (FASE 4)
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'entrega_uniforme_epp')
BEGIN
    CREATE TABLE dbo.entrega_uniforme_epp (
        entrega_uniforme_id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        codigo VARCHAR(30) NOT NULL,
        empresa_sede_id INT NOT NULL DEFAULT 1,
        personal_id INT NULL,
        colaborador_nombre VARCHAR(250) NOT NULL,
        colaborador_doc VARCHAR(20) NULL,
        cargo VARCHAR(150) NULL,
        tipo_articulo VARCHAR(50) NOT NULL, -- 'Uniforme', 'EPP', 'Chaleco', 'Casco', 'Calzado', 'Merchandising'
        descripcion_articulo VARCHAR(250) NOT NULL,
        talla VARCHAR(20) NULL, -- 'S', 'M', 'L', 'XL', 'XXL', '38', '39', '40', '41', '42', 'Estándar'
        cantidad INT NOT NULL DEFAULT 1,
        fecha_entrega DATETIME NOT NULL DEFAULT GETDATE(),
        fecha_renovacion DATETIME NULL,
        estado_entrega_id INT NOT NULL DEFAULT 1, -- 1 = Entregado, 2 = En Espera / Pendiente, 3 = Anulado
        observaciones VARCHAR(500) NULL,
        usuario_creacion_id INT NULL,
        fecha_creacion DATETIME NOT NULL DEFAULT GETDATE(),
        usuario_modifica_id INT NULL,
        fecha_modifica DATETIME NULL
    );

    CREATE NONCLUSTERED INDEX IX_entrega_uniforme_sede_fecha 
    ON dbo.entrega_uniforme_epp (empresa_sede_id, fecha_entrega);

    CREATE NONCLUSTERED INDEX IX_entrega_uniforme_personal 
    ON dbo.entrega_uniforme_epp (personal_id, fecha_renovacion);

    PRINT 'Tabla dbo.entrega_uniforme_epp creada exitosamente con sus índices.';
END
ELSE
BEGIN
    PRINT 'La tabla dbo.entrega_uniforme_epp ya existe.';
END
GO

-- 2. REGISTROS INICIALES DE DEMOSTRACIÓN PARA UNIFORMES / EPPS
IF NOT EXISTS (SELECT 1 FROM dbo.entrega_uniforme_epp WHERE codigo = 'UNI-2026-0001')
BEGIN
    INSERT INTO dbo.entrega_uniforme_epp (
        codigo, empresa_sede_id, personal_id, colaborador_nombre, colaborador_doc, cargo,
        tipo_articulo, descripcion_articulo, talla, cantidad, fecha_entrega, fecha_renovacion,
        estado_entrega_id, observaciones
    ) VALUES 
    ('UNI-2026-0001', 1, 1, 'HUERTA SERNA MARIA DEL CARMEN', '41238901', 'Asesora Comercial de Tienda', 'Uniforme', 'Polo Camisero Corporativo Arco Azul', 'M', 2, DATEADD(MONTH, -2, GETDATE()), DATEADD(MONTH, 4, GETDATE()), 1, 'Dotación semestral de uniforme.'),
    ('UNI-2026-0002', 1, 2, 'MONTENEGRO ARRASCUE JULIA VICTORIA', '09871234', 'Supervisora de Ventas Marketing', 'Uniforme', 'Polo Camisero Corporativo Arco Azul', 'S', 2, DATEADD(MONTH, -3, GETDATE()), DATEADD(MONTH, 3, GETDATE()), 1, 'Dotación semestral.'),
    ('UNI-2026-0003', 1, 3, 'LOAIZA FARFAN PABLO', '07896543', 'Gerencia General', 'Chaleco', 'Chaleco Institucional Acolchado Arco', 'L', 1, DATEADD(MONTH, -1, GETDATE()), DATEADD(MONTH, 11, GETDATE()), 1, 'Uso institucional y visitas de obra.'),
    ('UNI-2026-0004', 1, 5, 'ROJAS CANCHARI HUGO RAUL', '45678912', 'Operario de Almacén', 'EPP', 'Zapatos de Seguridad Puntera de Acero', '41', 1, DATEADD(MONTH, -5, GETDATE()), DATEADD(MONTH, 1, GETDATE()), 1, 'Renovación próxima a vencer (1 mes restante).');

    PRINT 'Registros de prueba de Uniformes y EPPs creados.';
END
GO

-- 3. VERIFICAR REGISTROS DE CLIENTES EN ESPERA (FASE 3)
IF NOT EXISTS (SELECT 1 FROM dbo.entrega_catalogo WHERE estado_entrega_id = 2)
BEGIN
    -- Crear un registro de cliente en espera de prueba si no hay
    INSERT INTO dbo.entrega_catalogo (
        codigo, empresa_sede_id, almacen_id, tipo_entrega_id, estado_entrega_id,
        fecha_entrega, cliente_nombre, cliente_ruc_dni, cliente_telefono,
        vendedora_nombre, tier_cliente, monto_compra_anual, meses_recurrencia,
        cumple_regla_fidelizacion, observaciones
    ) VALUES (
        'ENT-2026-0003', 1, 1, 2, 2,
        DATEADD(DAY, -4, GETDATE()), 'HC STUDIO S.A.C.', '20601234567', '987654321',
        'Pamela Loaiza', 'ORO', 28500.00, 5,
        'S', 'Cliente en espera por agotamiento temporal del catálogo Pelíkano Sincro.'
    );

    DECLARE @NewEntregaId INT = SCOPE_IDENTITY();

    INSERT INTO dbo.entrega_catalogo_detalle (
        entrega_catalogo_id, producto_id, cantidad, precio_unitario
    )
    SELECT TOP 1 @NewEntregaId, producto_id, 1, 0.00
    FROM dbo.producto WHERE familia_producto_id = 244 AND estado = 'A';

    PRINT 'Registro de cliente en espera creado para pruebas de Fase 3.';
END
GO
