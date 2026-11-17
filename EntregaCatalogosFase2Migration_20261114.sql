-- =========================================================================================
-- MIGRACIÓN FASE 2: REGLAS DE FIDELIZACIÓN POR COMPRA ANUAL Y DESCARGO DE INVENTARIO
-- Sistema: ERP-Arco v6 (SIGANET 6)
-- Base de Datos: esderp_v6
-- Fecha: 14/11/2026
-- =========================================================================================

USE esderp_v6;
GO

SET NOCOUNT ON;

-- 1. Crear tabla de Reglas de Fidelización (Elegibilidad de Catálogos por Compras Anuales y Recurrencia)
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'entrega_catalogo_regla' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE dbo.entrega_catalogo_regla (
        regla_id INT IDENTITY(1,1) PRIMARY KEY,
        tier_codigo VARCHAR(20) NOT NULL,              -- PLATINO, ORO, PLATA, BRONCE
        nombre_regla NVARCHAR(120) NOT NULL,
        monto_minimo_anual DECIMAL(18,2) NOT NULL,      -- Monto X solicitado por Gerencia
        meses_recurrencia_minima INT NOT NULL,          -- N meses activos en el último año
        cantidad_max_bonificada INT NOT NULL DEFAULT 1, -- Z catálogos bonificados
        badge_color VARCHAR(30) NOT NULL DEFAULT 'primary', -- badge-primary, badge-warning, etc.
        descripcion NVARCHAR(255) NULL,
        estado CHAR(1) NOT NULL DEFAULT 'A',
        usuario_creacion_id INT NULL DEFAULT 1,
        fecha_creacion DATETIME NOT NULL DEFAULT GETDATE(),
        usuario_modifica_id INT NULL,
        fecha_modifica DATETIME NULL
    );
    PRINT 'Tabla dbo.entrega_catalogo_regla creada con éxito.';
END
GO

-- 2. Insertar Reglas de Fidelización Oficiales (Aprobadas por Gerencia)
IF NOT EXISTS (SELECT 1 FROM dbo.entrega_catalogo_regla)
BEGIN
    INSERT INTO dbo.entrega_catalogo_regla 
    (tier_codigo, nombre_regla, monto_minimo_anual, meses_recurrencia_minima, cantidad_max_bonificada, badge_color, descripcion)
    VALUES
    ('PLATINO', N'Cliente VIP Platino (Grandes Cuentas / Constructoras)', 50000.00, 6, 2, 'badge-purple text-white', N'Elegible a 2 Catálogos de lujo (Pelíkano Sentir Caja Completa o Vesto Forest) sin costo.'),
    ('ORO', N'Cliente Oro (Estudios de Arquitectura y Mueblistas Frecuentes)', 20000.00, 3, 1, 'badge-warning text-dark', N'Elegible a 1 Catálogo Pelíkano Sentir 2026 o Masisa Revestimiento sin costo.'),
    ('PLATA', N'Cliente Plata (Carpinteros y Fabricantes en Crecimiento)', 8000.00, 2, 1, 'badge-info', N'Elegible a 1 Colección Masisa o Muestrarios de Acabados / Llaveros sin costo.'),
    ('REGULAR', N'Cliente Regular / Nuevo Ingreso', 0.00, 0, 0, 'badge-secondary', N'Para catálogos premium corresponde Venta Directa o autorización especial como prospecto.');

    PRINT 'Reglas de Fidelización iniciales insertadas con éxito.';
END
GO

-- 3. Agregar columnas en dbo.entrega_catalogo si no existen
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.entrega_catalogo') AND name = 'tier_cliente')
BEGIN
    ALTER TABLE dbo.entrega_catalogo ADD tier_cliente VARCHAR(30) NULL;
    PRINT 'Columna tier_cliente agregada a dbo.entrega_catalogo.';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.entrega_catalogo') AND name = 'cumple_regla_fidelizacion')
BEGIN
    ALTER TABLE dbo.entrega_catalogo ADD cumple_regla_fidelizacion CHAR(1) NULL DEFAULT 'S';
    PRINT 'Columna cumple_regla_fidelizacion agregada a dbo.entrega_catalogo.';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.entrega_catalogo') AND name = 'meses_recurrencia')
BEGIN
    ALTER TABLE dbo.entrega_catalogo ADD meses_recurrencia INT NULL DEFAULT 0;
    PRINT 'Columna meses_recurrencia agregada a dbo.entrega_catalogo.';
END
GO

-- 4. Índice para optimizar consultas de compras anuales del cliente
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_comprobante_proveedor_fecha_estado' AND object_id = OBJECT_ID('dbo.comprobante'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_comprobante_proveedor_fecha_estado
    ON dbo.comprobante (proveedor_id, fecha, estado)
    INCLUDE (monto_total, estado_compro_id);
    PRINT 'Índice de compras acelerado creado con éxito.';
END
GO
