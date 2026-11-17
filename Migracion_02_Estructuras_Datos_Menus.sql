-- =========================================================================================
-- MIGRACIÓN PRODUCCIÓN - PARTE 2: ESTRUCTURAS, DATOS MAESTROS, MENÚS Y PERMISOS
-- Sistema: ERP-Arco v6 (SIGANET 6)
-- Fecha: 17/11/2026
-- =========================================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    PRINT '====================================================================';
    PRINT '1. CREACIÓN DE GRUPO, CLASES Y FAMILIAS DE PRODUCTOS INTERNOS';
    PRINT '====================================================================';

    -- Grupo de Producto 'INT' (PRODUCTOS INTERNOS)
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
        PRINT 'Grupo de Producto INT creado con ID: ' + CAST(@grupoInternoId AS VARCHAR);
    END

    -- Clases de Producto: MKT, EPP, REP, OFI
    IF NOT EXISTS (SELECT 1 FROM dbo.clase_producto WHERE grupo_producto_id = @grupoInternoId AND clase_producto = 'MKT')
    BEGIN
        INSERT INTO dbo.clase_producto (clase_producto_id, grupo_producto_id, clase_producto, nombre, correla, tipo_detrac_id, estado, fecha_alta, usuario_creacion_id, fecha_creacion)
        VALUES (NEXT VALUE FOR dbo.clase_producto_seq, @grupoInternoId, 'MKT', 'MARKETING', 0, 1, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
        PRINT 'Clase MKT creada.';
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.clase_producto WHERE grupo_producto_id = @grupoInternoId AND clase_producto = 'EPP')
    BEGIN
        INSERT INTO dbo.clase_producto (clase_producto_id, grupo_producto_id, clase_producto, nombre, correla, tipo_detrac_id, estado, fecha_alta, usuario_creacion_id, fecha_creacion)
        VALUES (NEXT VALUE FOR dbo.clase_producto_seq, @grupoInternoId, 'EPP', 'EPPS', 0, 1, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
        PRINT 'Clase EPP creada.';
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.clase_producto WHERE grupo_producto_id = @grupoInternoId AND clase_producto = 'REP')
    BEGIN
        INSERT INTO dbo.clase_producto (clase_producto_id, grupo_producto_id, clase_producto, nombre, correla, tipo_detrac_id, estado, fecha_alta, usuario_creacion_id, fecha_creacion)
        VALUES (NEXT VALUE FOR dbo.clase_producto_seq, @grupoInternoId, 'REP', 'REPUESTOS', 0, 1, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
        PRINT 'Clase REP creada.';
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.clase_producto WHERE grupo_producto_id = @grupoInternoId AND clase_producto = 'OFI')
    BEGIN
        INSERT INTO dbo.clase_producto (clase_producto_id, grupo_producto_id, clase_producto, nombre, correla, tipo_detrac_id, estado, fecha_alta, usuario_creacion_id, fecha_creacion)
        VALUES (NEXT VALUE FOR dbo.clase_producto_seq, @grupoInternoId, 'OFI', 'OFICINA', 0, 1, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
        PRINT 'Clase OFI creada.';
    END

    -- Familias de Producto bajo Clase MKT: CATALOGOS (001) y MERCH (002)
    DECLARE @claseMktId INT;
    SELECT @claseMktId = clase_producto_id FROM dbo.clase_producto WHERE grupo_producto_id = @grupoInternoId AND clase_producto = 'MKT';

    IF NOT EXISTS (SELECT 1 FROM dbo.familia_producto WHERE clase_producto_id = @claseMktId AND familia_producto = '001')
    BEGIN
        INSERT INTO dbo.familia_producto (familia_producto_id, clase_producto_id, familia_producto, nombre, correla, estado, fecha_alta, usuario_creacion_id, fecha_creacion)
        VALUES (NEXT VALUE FOR dbo.familia_producto_seq, @claseMktId, '001', 'CATALOGOS', 1, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
        PRINT 'Familia CATALOGOS (001) creada.';
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.familia_producto WHERE clase_producto_id = @claseMktId AND familia_producto = '002')
    BEGIN
        INSERT INTO dbo.familia_producto (familia_producto_id, clase_producto_id, familia_producto, nombre, correla, estado, fecha_alta, usuario_creacion_id, fecha_creacion)
        VALUES (NEXT VALUE FOR dbo.familia_producto_seq, @claseMktId, '002', 'MERCH', 0, 'A', CAST(GETDATE() AS DATE), 1, GETDATE());
        PRINT 'Familia MERCH (002) creada.';
    END

    PRINT '====================================================================';
    PRINT '2. CREACIÓN DE ALMACENES INTERNOS Y TRANSACCIONES ESTÁNDAR';
    PRINT '====================================================================';

    -- Almacén 5: MARKETING ASESOR (Sede Central = 1)
    IF NOT EXISTS (SELECT 1 FROM dbo.almacen WHERE nombre = 'MARKETING ASESOR')
    BEGIN
        INSERT INTO dbo.almacen (
            almacen_id, empresa_sede_id, nombre, abrev, es_venta, tipo_via_id, nombre_via,
            numero_via, dpto, interior, manzana, lote, kilometro, block, etapa,
            tipo_zona_id, nombre_zona, distrito_id, codigo_sunat, origen_registro_id,
            servidor_imp, estado, usuario_creacion_id, fecha_creacion
        )
        VALUES (
            NEXT VALUE FOR dbo.almacen_seq, 1, 'MARKETING ASESOR', 'MARKETING', 'I', 12, 'PQE.IND.EL ASESOR',
            '', '', '', 'X', '34', '', '', '',
            12, '', 1283, '', 2,
            '', 'A', 1, GETDATE()
        );
        PRINT 'Almacén MARKETING ASESOR creado.';
    END

    -- Almacén 6: MARKETING ILO (Sede Ilo = 2)
    IF NOT EXISTS (SELECT 1 FROM dbo.almacen WHERE nombre = 'MARKETING ILO')
    BEGIN
        INSERT INTO dbo.almacen (
            almacen_id, empresa_sede_id, nombre, abrev, es_venta, tipo_via_id, nombre_via,
            numero_via, dpto, interior, manzana, lote, kilometro, block, etapa,
            tipo_zona_id, nombre_zona, distrito_id, codigo_sunat, origen_registro_id,
            servidor_imp, estado, usuario_creacion_id, fecha_creacion
        )
        VALUES (
            NEXT VALUE FOR dbo.almacen_seq, 2, 'MARKETING ILO', 'MKI', 'I', 1, 'PRUEBA',
            '', '', '', '', '', '', '', '',
            1, '', 1281, '', 2,
            '', 'A', 1, GETDATE()
        );
        PRINT 'Almacén MARKETING ILO creado.';
    END

    -- Almacén 7: EPP ASESOR (Sede Central = 1)
    IF NOT EXISTS (SELECT 1 FROM dbo.almacen WHERE nombre = 'EPP ASESOR')
    BEGIN
        INSERT INTO dbo.almacen (
            almacen_id, empresa_sede_id, nombre, abrev, es_venta, tipo_via_id, nombre_via,
            numero_via, dpto, interior, manzana, lote, kilometro, block, etapa,
            tipo_zona_id, nombre_zona, distrito_id, codigo_sunat, origen_registro_id,
            servidor_imp, estado, usuario_creacion_id, fecha_creacion
        )
        VALUES (
            NEXT VALUE FOR dbo.almacen_seq, 1, 'EPP ASESOR', 'EPPA', 'I', 12, '',
            '', '', '', '', '', '', '', '',
            12, '', 1281, '', 2,
            '', 'A', 1, GETDATE()
        );
        PRINT 'Almacén EPP ASESOR creado.';
    END

    -- Asegurar es_venta = 'I' en almacenes internos
    UPDATE dbo.almacen
    SET es_venta = 'I'
    WHERE nombre IN ('MARKETING ASESOR', 'MARKETING ILO', 'EPP ASESOR') AND es_venta <> 'I';

    -- Habilitar Transacciones Estándar para Almacenes Internos en dbo.alm_transa
    -- (1: S01 INGRESO COMPRA, 3: S03 AJUSTE(I), 4: S04 AJUSTE(S), 9: S09 SALIDA CONSUMO INTERNO,
    --  11: S11 TRANSFERENCIA ENTRE ALMACENES, 16: S13 INGRESO COMPRA O/C, 18: 004 INGRESO INVENTARIO)
    DECLARE @almId INT;
    DECLARE curAlm CURSOR LOCAL FAST_FORWARD FOR
        SELECT almacen_id FROM dbo.almacen WHERE es_venta = 'I' AND estado = 'A';
    OPEN curAlm;
    FETCH NEXT FROM curAlm INTO @almId;
    WHILE @@FETCH_STATUS = 0
    BEGIN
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

    -- Configurar Atributos Visibles y Requeridos para Transacciones en Almacenes Internos (dbo.alm_trans_config)
    INSERT INTO dbo.alm_trans_config (alm_trans_config_id, alm_transa_id, atrib_config_id, visible, requerido, estado, usuario_creacion_id, fecha_creacion)
    SELECT NEXT VALUE FOR dbo.alm_trans_config_seq, at.alm_transa_id, ac.atrib_id, ac.vis, ac.req, 'A', 1, GETDATE()
    FROM dbo.alm_transa at
    CROSS JOIN (
        VALUES (1, 'S', 'S'), (2, 'S', 'S'), (3, 'S', 'S'), (4, 'S', 'S'), (5, 'S', 'S')
    ) ac(atrib_id, vis, req)
    INNER JOIN dbo.almacen a ON at.almacen_id = a.almacen_id
    WHERE a.es_venta = 'I' AND at.trans_alma_id IN (1, 11)
      AND NOT EXISTS (
          SELECT 1 FROM dbo.alm_trans_config tc
          WHERE tc.alm_transa_id = at.alm_transa_id AND tc.atrib_config_id = ac.atrib_id
      );

    PRINT '====================================================================';
    PRINT '3. TABLA DE PERMISOS USUARIO <-> ALMACÉN INTERNO (almacen_usuario)';
    PRINT '====================================================================';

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
        PRINT 'Tabla dbo.almacen_usuario creada.';
    END

    -- Asignación inicial de permisos a usuarios clave en Almacenes Internos
    INSERT INTO dbo.almacen_usuario (almacen_id, usuario_id, estado, usuario_creacion_id, fecha_creacion)
    SELECT a.almacen_id, u.usuario_id, 'A', 1, GETDATE()
    FROM dbo.almacen a
    CROSS JOIN dbo.usuario u
    WHERE (
        (a.nombre = 'MARKETING ASESOR' AND u.usuario_logon IN ('ploaiza', 'administrador'))
        OR (a.nombre = 'MARKETING ILO' AND u.usuario_logon IN ('ploaiza', 'administrador'))
        OR (a.nombre = 'EPP ASESOR' AND u.usuario_logon IN ('ploaiza', 'doropeza'))
    )
    AND NOT EXISTS (
        SELECT 1 FROM dbo.almacen_usuario au WHERE au.almacen_id = a.almacen_id AND au.usuario_id = u.usuario_id
    );

    PRINT '====================================================================';
    PRINT '4. TABLAS DEL MÓDULO DE ENTREGA DE CATÁLOGOS, FIDELIZACIÓN Y EPPS';
    PRINT '====================================================================';

    -- Tipos de Entrega
    IF OBJECT_ID('dbo.entrega_catalogo_tipo', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.entrega_catalogo_tipo (
            tipo_entrega_id     INT NOT NULL PRIMARY KEY,
            codigo              VARCHAR(10) NOT NULL UNIQUE,
            nombre              VARCHAR(100) NOT NULL,
            requiere_comprobante CHAR(1) NOT NULL DEFAULT 'N',
            descripcion         VARCHAR(250) NULL,
            estado              CHAR(1) NOT NULL DEFAULT 'A'
        );

        INSERT INTO dbo.entrega_catalogo_tipo (tipo_entrega_id, codigo, nombre, requiere_comprobante, descripcion)
        VALUES 
            (1, 'VENTA', 'Venta Directa con Comprobante', 'S', 'Venta facturada emitiendo Factura FF01 o Boleta BB01'),
            (2, 'OBSEQUIO', 'Obsequio / Fidelización Comercial', 'N', 'Bonificación a clientes clave por compras y fidelización'),
            (3, 'CAPACITA', 'Jornada de Capacitación / Charla Técnica', 'N', 'Entrega a participantes en capacitaciones y eventos técnicos'),
            (4, 'PROYECTO', 'Muestrario de Proyecto / Arquitectura', 'N', 'Entrega de muestras para especificación en obras y estudios de diseño'),
            (5, 'SEDE', 'Transferencia entre Sedes (Lima / Ilo)', 'N', 'Despacho interno de catálogos para stock de sucursal');
        PRINT 'Tabla dbo.entrega_catalogo_tipo creada y poblada.';
    END

    -- Estados de Entrega
    IF OBJECT_ID('dbo.entrega_catalogo_estado', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.entrega_catalogo_estado (
            estado_entrega_id   INT NOT NULL PRIMARY KEY,
            codigo              VARCHAR(15) NOT NULL UNIQUE,
            nombre              VARCHAR(80) NOT NULL,
            color_badge         VARCHAR(30) NOT NULL DEFAULT 'secondary',
            estado              CHAR(1) NOT NULL DEFAULT 'A'
        );

        INSERT INTO dbo.entrega_catalogo_estado (estado_entrega_id, codigo, nombre, color_badge)
        VALUES 
            (1, 'ENTREGADO', 'Entregado al Cliente', 'success'),
            (2, 'PENDIENTE', 'Pendiente / En Espera (Sin Stock)', 'warning'),
            (3, 'ANULADO', 'Anulado', 'danger');
        PRINT 'Tabla dbo.entrega_catalogo_estado creada y poblada.';
    END

    -- Reglas de Fidelización (Tiers de Clientes)
    IF OBJECT_ID('dbo.entrega_catalogo_regla', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.entrega_catalogo_regla (
            regla_id INT IDENTITY(1,1) PRIMARY KEY,
            tier_codigo VARCHAR(20) NOT NULL,
            nombre_regla NVARCHAR(120) NOT NULL,
            monto_minimo_anual DECIMAL(18,2) NOT NULL,
            meses_recurrencia_minima INT NOT NULL,
            cantidad_max_bonificada INT NOT NULL DEFAULT 1,
            badge_color VARCHAR(30) NOT NULL DEFAULT 'primary',
            descripcion NVARCHAR(255) NULL,
            estado CHAR(1) NOT NULL DEFAULT 'A',
            usuario_creacion_id INT NULL DEFAULT 1,
            fecha_creacion DATETIME NOT NULL DEFAULT GETDATE(),
            usuario_modifica_id INT NULL,
            fecha_modifica DATETIME NULL
        );

        INSERT INTO dbo.entrega_catalogo_regla 
        (tier_codigo, nombre_regla, monto_minimo_anual, meses_recurrencia_minima, cantidad_max_bonificada, badge_color, descripcion)
        VALUES
        ('PLATINO', N'Cliente VIP Platino (Grandes Cuentas / Constructoras)', 50000.00, 6, 2, 'badge-purple text-white', N'Elegible a 2 Catálogos de lujo (Pelíkano Sentir Caja Completa o Vesto Forest) sin costo.'),
        ('ORO', N'Cliente Oro (Estudios de Arquitectura y Mueblistas Frecuentes)', 20000.00, 3, 1, 'badge-warning text-dark', N'Elegible a 1 Catálogo Pelíkano Sentir 2026 o Masisa Revestimiento sin costo.'),
        ('PLATA', N'Cliente Plata (Carpinteros y Fabricantes en Crecimiento)', 8000.00, 2, 1, 'badge-info', N'Elegible a 1 Colección Masisa o Muestrarios de Acabados / Llaveros sin costo.'),
        ('REGULAR', N'Cliente Regular / Nuevo Ingreso', 0.00, 0, 0, 'badge-secondary', N'Para catálogos premium corresponde Venta Directa o autorización especial como prospecto.');

        PRINT 'Tabla dbo.entrega_catalogo_regla creada y poblada.';
    END

    -- Cabecera de Entrega de Catálogos (dbo.entrega_catalogo)
    IF OBJECT_ID('dbo.entrega_catalogo', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.entrega_catalogo (
            entrega_catalogo_id         INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
            codigo                      VARCHAR(30) NOT NULL UNIQUE,
            empresa_sede_id             INT NOT NULL,
            almacen_id                  INT NOT NULL,
            tipo_entrega_id             INT NOT NULL,
            estado_entrega_id           INT NOT NULL,
            fecha_entrega               DATETIME NOT NULL,
            cliente_proveedor_id        INT NULL,
            cliente_nombre              VARCHAR(250) NOT NULL,
            cliente_ruc_dni             VARCHAR(20) NULL,
            cliente_telefono            VARCHAR(50) NULL,
            cliente_correo              VARCHAR(150) NULL,
            vendedor_id                 INT NULL,
            vendedora_nombre            VARCHAR(150) NOT NULL,
            comprobante_tipo            VARCHAR(10) NULL,
            comprobante_serie_num       VARCHAR(30) NULL,
            mov_almacen_id              INT NULL,
            observaciones               VARCHAR(500) NULL,
            cargo_digital_url           VARCHAR(300) NULL,
            monto_compra_anual          DECIMAL(12,2) NULL,
            tier_cliente                VARCHAR(30) NULL,
            cumple_regla_fidelizacion   CHAR(1) NULL DEFAULT 'S',
            meses_recurrencia           INT NULL DEFAULT 0,
            estado                      CHAR(1) NOT NULL CONSTRAINT DF_entrega_cat_estado DEFAULT 'A',
            usuario_creacion_id         INT NOT NULL,
            fecha_creacion              DATETIME NOT NULL CONSTRAINT DF_entrega_cat_fecha DEFAULT GETDATE(),
            usuario_modifica_id         INT NULL,
            fecha_modifica              DATETIME NULL,
            CONSTRAINT FK_entrega_cat_tipo FOREIGN KEY (tipo_entrega_id) REFERENCES dbo.entrega_catalogo_tipo(tipo_entrega_id),
            CONSTRAINT FK_entrega_cat_estado FOREIGN KEY (estado_entrega_id) REFERENCES dbo.entrega_catalogo_estado(estado_entrega_id),
            CONSTRAINT FK_entrega_cat_almacen FOREIGN KEY (almacen_id) REFERENCES dbo.almacen(almacen_id),
            CONSTRAINT FK_entrega_cat_cliente FOREIGN KEY (cliente_proveedor_id) REFERENCES dbo.proveedor(proveedor_id),
            CONSTRAINT FK_entrega_cat_vendedor FOREIGN KEY (vendedor_id) REFERENCES dbo.vendedor(vendedor_id)
        );

        CREATE NONCLUSTERED INDEX IX_entrega_cat_fecha ON dbo.entrega_catalogo(fecha_entrega DESC);
        CREATE NONCLUSTERED INDEX IX_entrega_cat_estado ON dbo.entrega_catalogo(estado_entrega_id);
        CREATE NONCLUSTERED INDEX IX_entrega_cat_sede ON dbo.entrega_catalogo(empresa_sede_id, almacen_id);
        CREATE NONCLUSTERED INDEX IX_entrega_cat_cliente ON dbo.entrega_catalogo(cliente_proveedor_id);
        PRINT 'Tabla dbo.entrega_catalogo creada con índices.';
    END

    -- Detalle de Entrega de Catálogos (dbo.entrega_catalogo_detalle)
    IF OBJECT_ID('dbo.entrega_catalogo_detalle', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.entrega_catalogo_detalle (
            entrega_catalogo_detalle_id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
            entrega_catalogo_id         INT NOT NULL,
            producto_id                 INT NOT NULL,
            cantidad                    INT NOT NULL CONSTRAINT CK_entrega_cat_cant CHECK (cantidad > 0),
            precio_unitario             DECIMAL(12,2) NOT NULL DEFAULT 0.00,
            observacion                 VARCHAR(250) NULL,
            estado                      CHAR(1) NOT NULL CONSTRAINT DF_entrega_cat_det_estado DEFAULT 'A',
            CONSTRAINT FK_entrega_cat_det_cab FOREIGN KEY (entrega_catalogo_id) REFERENCES dbo.entrega_catalogo(entrega_catalogo_id) ON DELETE CASCADE,
            CONSTRAINT FK_entrega_cat_det_prod FOREIGN KEY (producto_id) REFERENCES dbo.producto(producto_id)
        );

        CREATE NONCLUSTERED INDEX IX_entrega_cat_det_cab ON dbo.entrega_catalogo_detalle(entrega_catalogo_id);
        PRINT 'Tabla dbo.entrega_catalogo_detalle creada con índices.';
    END

    -- Control Matricial de Uniformes y EPPs (dbo.entrega_uniforme_epp)
    IF OBJECT_ID('dbo.entrega_uniforme_epp', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.entrega_uniforme_epp (
            entrega_uniforme_id  INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
            codigo               VARCHAR(30) NOT NULL,
            empresa_sede_id      INT NOT NULL DEFAULT 1,
            personal_id          INT NULL,
            colaborador_nombre   VARCHAR(250) NOT NULL,
            colaborador_doc      VARCHAR(20) NULL,
            cargo                VARCHAR(150) NULL,
            tipo_articulo        VARCHAR(50) NOT NULL,
            descripcion_articulo VARCHAR(250) NOT NULL,
            talla                VARCHAR(20) NULL,
            cantidad             INT NOT NULL DEFAULT 1,
            fecha_entrega        DATETIME NOT NULL DEFAULT GETDATE(),
            fecha_renovacion     DATETIME NULL,
            estado_entrega_id    INT NOT NULL DEFAULT 1,
            observaciones        VARCHAR(500) NULL,
            usuario_creacion_id  INT NULL,
            fecha_creacion       DATETIME NOT NULL DEFAULT GETDATE(),
            usuario_modifica_id  INT NULL,
            fecha_modifica       DATETIME NULL
        );

        CREATE NONCLUSTERED INDEX IX_entrega_uniforme_sede_fecha ON dbo.entrega_uniforme_epp (empresa_sede_id, fecha_entrega);
        CREATE NONCLUSTERED INDEX IX_entrega_uniforme_personal ON dbo.entrega_uniforme_epp (personal_id, fecha_renovacion);
        PRINT 'Tabla dbo.entrega_uniforme_epp creada con índices.';
    END

    -- Índice de Alto Rendimiento en dbo.comprobante para Historial de Compras por Cliente
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_comprobante_proveedor_fecha_estado' AND object_id = OBJECT_ID('dbo.comprobante'))
    BEGIN
        CREATE NONCLUSTERED INDEX IX_comprobante_proveedor_fecha_estado
        ON dbo.comprobante (proveedor_id, fecha, estado)
        INCLUDE (monto_total, estado_compro_id);
        PRINT 'Índice acelerador en dbo.comprobante creado.';
    END

    PRINT '====================================================================';
    PRINT '5. REGISTRO DE CATÁLOGOS Y MUESTRARIOS EN dbo.producto (44 ÍTEMS)';
    PRINT '====================================================================';

    DECLARE @famCatId INT;
    SELECT @famCatId = familia_producto_id FROM dbo.familia_producto WHERE nombre = 'CATALOGOS';
    IF @famCatId IS NULL SET @famCatId = 244;

    DECLARE @catList TABLE (
        cod VARCHAR(20),
        descrip VARCHAR(150),
        cod_ref VARCHAR(20)
    );

    INSERT INTO @catList (cod, descrip, cod_ref) VALUES
    ('INTMKT001001', 'CATÁLOGO PELIKANO', ''),
    ('INTMKT001002', 'CATÁLOGO PELIKANO SENTIR (2026) - COMPLETO / CAJA', 'C014-C026'),
    ('INTMKT001003', 'CATÁLOGO PELIKANO SENTIR 2026', 'C012-C003'),
    ('INTMKT001004', 'CATÁLOGO PELIKANO SENTIDO 2024 CAJA', 'C005-C002'),
    ('INTMKT001005', 'CAT. PELÍKANO ROBLE B/N', 'C001'),
    ('INTMKT001006', 'REVISTA PELIKANO SENTIR (2026)', 'C015-C014'),
    ('INTMKT001007', 'LLAVERO CANTO PELIKANO 2026', 'C027'),
    ('INTMKT001008', 'CATÁLOGO VESTO FOREST 2026', 'C013-C022'),
    ('INTMKT001009', 'CATÁLOGO VESTO BALANCE (2023-24)', 'C009-C001'),
    ('INTMKT001010', 'MUESTRA ENEBRO - VESTO FOREST', 'C023'),
    ('INTMKT001011', 'MUESTRA ARCILLA - VESTO FOREST', 'C024'),
    ('INTMKT001012', 'MUESTRA CORTEZA - VESTO FOREST', 'C025'),
    ('INTMKT001013', 'CATÁLOGO MASISA BEIGE 2024', 'C006-C004'),
    ('INTMKT001014', 'CAT. MASISA NEGRO 2022-2023', 'C002-C005'),
    ('INTMKT001015', 'CATÁLOGO MASISA REVESTIMIENTO 2024-25', 'C007-C006'),
    ('INTMKT001016', 'COLECCIÓN MASISA 2025 NUEVOS COLORES', 'C011'),
    ('INTMKT001017', 'CUBOS DE MELAMINA MASISA MUESTRAS 2025', 'C008-C007'),
    ('INTMKT001018', 'LLAVERO MUESTRARIO MASISA PANTONE', 'C015'),
    ('INTMKT001019', 'CATÁLOGO ALTO BRILLO', 'C004-C011'),
    ('INTMKT001020', 'JALADOR ALTO BRILLO', 'C018'),
    ('INTMKT001021', 'CATÁLOGO WALL PANEL', 'C012'),
    ('INTMKT001022', 'MUESTRARIO ARAUCO DUROLAC', 'C003-C013'),
    ('INTMKT001023', 'LLAVERO ARAUCO TRUPAN MDF', 'C017-C029'),
    ('INTMKT001024', 'ARAUCOPLY MASTER MUEBLERIA', 'C021'),
    ('INTMKT001025', 'CAT. T HISPANOS MDP 2025-26', 'C016-C019'),
    ('INTMKT001026', 'CATÁLOGO HISPANOS OCAMIÑO 2027-28', 'C028'),
    ('INTMKT001027', 'BOX MDF DIGITAL', 'C008'),
    ('INTMKT001028', 'BOX MDF 3D', 'C009'),
    ('INTMKT001029', 'BOX MDF ULTRAMATE', 'C010'),
    ('INTMKT001030', 'MUESTRA POLIBAMBU', 'C016'),
    ('INTMKT001031', 'MUESTRA TAPITAS ARCO', 'C020'),
    ('INTMKT001032', 'TAPACANTO PREENCOLADO (SUELTOS)', 'C017'),
    ('INTMKT001033', 'EXHIBIDOR TORNILLOS LECCO', 'C010'),
    ('INTMKT001034', 'PIEZA GOLDEN ONIX MUESTRA', 'C-VAR-01'),
    ('INTMKT001035', 'MUESTRARIO RENOVA / TRUPAN', 'C-VAR-02'),
    ('INTMKT001036', 'MUESTRA WALL PANEL ROBLE', 'WP-ROBLE'),
    ('INTMKT001037', 'MUESTRA WALL PANEL BLANCO', 'WP-BLANCO'),
    ('INTMKT001038', 'MUESTRA WALL PANEL CASTAÑO', 'WP-CAST'),
    ('INTMKT001039', 'MUESTRARIO TORNILLOS Y HERRAJES', 'HER-01'),
    ('INTMKT001040', 'CATÁLOGO GENERAL PRODUCTOS ARCO', 'CAT-ARCO-01'),
    ('INTMKT001041', 'REVISTA ARCO ARQUITECTURA Y DISEÑO', 'REV-ARCO-01'),
    ('INTMKT001042', 'CAJA PRESENTACIÓN MUESTRARIO ARCO', 'MER023'),
    ('INTMKT001043', 'BOLSA NOTEX ARCO INSTITUCIONAL', 'MER021'),
    ('INTMKT001044', 'BOLSA PLÁSTICO ARCO REFORZADA', 'MER020');

    DECLARE @cCod VARCHAR(20), @cDesc VARCHAR(150), @cRef VARCHAR(20);
    DECLARE curProd CURSOR LOCAL FAST_FORWARD FOR
        SELECT cod, descrip, cod_ref FROM @catList;
    OPEN curProd;
    FETCH NEXT FROM curProd INTO @cCod, @cDesc, @cRef;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.producto WHERE producto = @cCod OR descripcion = @cDesc)
        BEGIN
            INSERT INTO dbo.producto (
                producto_id, producto, descripcion, cod_referencial,
                familia_producto_id, unidad_medida_id, tipo_igv_id,
                peso_neto, peso_bruto, valor_repo, volumen,
                tiene_pres_vta, es_opera, es_perecible, detalle_req, master_pack,
                color_id, estado_producto_id, estado_com_prod_id, estado,
                fecha_alta, usuario_creacion_id, fecha_creacion
            )
            VALUES (
                NEXT VALUE FOR dbo.producto_seq, @cCod, @cDesc, @cRef,
                @famCatId, 4, 1,
                0.00, 0.00, 0.00, 0.00,
                'N', 'N', 'N', 'N', 0,
                NULL, 1, 1, 'A',
                GETDATE(), 1, GETDATE()
            );
        END
        FETCH NEXT FROM curProd INTO @cCod, @cDesc, @cRef;
    END
    CLOSE curProd;
    DEALLOCATE curProd;
    PRINT '44 Catálogos y Muestrarios insertados/verificados en dbo.producto.';

    PRINT '====================================================================';
    PRINT '6. CONFIGURACIÓN DE MENÚS Y PERMISOS POR ROL';
    PRINT '====================================================================';

    DECLARE @menuMkRootId INT;
    SELECT @menuMkRootId = menu_id FROM dbo.menu WHERE area = 'mk' AND menu_padre_id IS NULL;

    IF @menuMkRootId IS NOT NULL
    BEGIN
        -- 1. Carpeta Almacenes Internos (orden 2 bajo Marketing)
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

        -- 2. Movimientos Internos (ID 183 o nuevo)
        DECLARE @menuMovIntId INT;
        SELECT @menuMovIntId = menu_id FROM dbo.menu WHERE url = 'almacenInterno/index' AND area = 'mk';
        IF @menuMovIntId IS NULL
        BEGIN
            IF EXISTS (SELECT 1 FROM dbo.menu WHERE menu_id = 183)
            BEGIN
                UPDATE dbo.menu
                SET nombre = 'Movimientos Internos',
                    url = 'almacenInterno/index',
                    icono = 'fas fa-exchange-alt',
                    menu_padre_id = @menuAlmIntFolderId,
                    orden = 1,
                    estado = 'A'
                WHERE menu_id = 183;
                SET @menuMovIntId = 183;
            END
            ELSE
            BEGIN
                SET @menuMovIntId = NEXT VALUE FOR dbo.menu_seq;
                INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
                VALUES (@menuMovIntId, 'Movimientos Internos', 'mk', 'almacenInterno/index', 'fas fa-exchange-alt', @menuAlmIntFolderId, 1, 'A');
            END
        END

        -- 3. Saldos Internos
        DECLARE @menuSaldoIntId INT;
        SELECT @menuSaldoIntId = menu_id FROM dbo.menu WHERE url = 'saldoInterno/index' AND area = 'mk';
        IF @menuSaldoIntId IS NULL
        BEGIN
            SET @menuSaldoIntId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuSaldoIntId, 'Saldos Internos', 'mk', 'saldoInterno/index', 'fas fa-warehouse', @menuAlmIntFolderId, 2, 'A');
        END

        -- 4. Reporte de Entregas
        DECLARE @menuReporteIntId INT;
        SELECT @menuReporteIntId = menu_id FROM dbo.menu WHERE url = 'reporteInterno/index' AND area = 'mk';
        IF @menuReporteIntId IS NULL
        BEGIN
            SET @menuReporteIntId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuReporteIntId, 'Reporte de Entregas', 'mk', 'reporteInterno/index', 'fas fa-file-alt', @menuAlmIntFolderId, 5, 'A');
        END

        -- 5. Kardex de Unidades
        DECLARE @menuKardexIntId INT;
        SELECT @menuKardexIntId = menu_id FROM dbo.menu WHERE url = 'repoKardexInterno/index' AND area = 'mk';
        IF @menuKardexIntId IS NULL
        BEGIN
            SET @menuKardexIntId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuKardexIntId, 'Kardex de Unidades', 'mk', 'repoKardexInterno/index', 'fas fa-clipboard-list', @menuAlmIntFolderId, 3, 'A');
        END

        -- 6. Saldo Unidades
        DECLARE @menuSaldoUId INT;
        SELECT @menuSaldoUId = menu_id FROM dbo.menu WHERE url = 'repoSaldoInterno/index' AND area = 'mk';
        IF @menuSaldoUId IS NULL
        BEGIN
            SET @menuSaldoUId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuSaldoUId, 'Saldo Unidades', 'mk', 'repoSaldoInterno/index', 'fas fa-cubes', @menuAlmIntFolderId, 4, 'A');
        END

        -- 7. Almacen Merchandising (bajo Maestros 156)
        IF NOT EXISTS (SELECT 1 FROM dbo.menu WHERE url = 'merchandising/index')
        BEGIN
            DECLARE @menuMerchId INT = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuMerchId, 'Almacen Merchandising', 'mk', 'merchandising/index', '', 156, 4, 'A');
        END

        -- 8. Entrega de Catálogos
        DECLARE @menuEntregaCatId INT;
        SELECT @menuEntregaCatId = menu_id FROM dbo.menu WHERE url = 'entregaCatalogo/index' AND area = 'mk';
        IF @menuEntregaCatId IS NULL
        BEGIN
            SET @menuEntregaCatId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuEntregaCatId, N'Entrega de Catálogos', 'mk', 'entregaCatalogo/index', 'fas fa-book-reader', @menuAlmIntFolderId, 6, 'A');
        END
        ELSE
        BEGIN
            UPDATE dbo.menu
            SET nombre = N'Entrega de Catálogos',
                url = 'entregaCatalogo/index',
                icono = 'fas fa-book-reader',
                menu_padre_id = @menuAlmIntFolderId,
                orden = 6,
                estado = 'A'
            WHERE menu_id = @menuEntregaCatId;
        END

        -- Permisos en dbo.rol_menu para roles autorizados
        -- S0001 (Administradores), 00015 (Marketing), 00020 (TI), 00011 (Logística), 00007 (Almacén), 00018 (Insumos)
        INSERT INTO dbo.rol_menu (rol_menu_id, rol_id, menu_id, lectura, escritura)
        SELECT NEXT VALUE FOR dbo.rol_menu_seq, r.rol_id, m.menu_id, 'S', 'S'
        FROM dbo.rol r
        CROSS JOIN (
            SELECT @menuMkRootId AS menu_id
            UNION ALL SELECT @menuAlmIntFolderId
            UNION ALL SELECT @menuMovIntId
            UNION ALL SELECT @menuSaldoIntId
            UNION ALL SELECT @menuKardexIntId
            UNION ALL SELECT @menuSaldoUId
            UNION ALL SELECT @menuReporteIntId
            UNION ALL SELECT @menuEntregaCatId
        ) m
        WHERE r.rol IN ('S0001', '00015', '00020', '00018', '00011', '00007')
          AND NOT EXISTS (
              SELECT 1 FROM dbo.rol_menu rm
              WHERE rm.rol_id = r.rol_id AND rm.menu_id = m.menu_id
          );
        PRINT 'Menús y permisos de rol configurados exitosamente.';
    END

    PRINT '====================================================================';
    PRINT '7. RESINCRONIZACIÓN DE SECUENCIAS DEL SISTEMA';
    PRINT '====================================================================';

    DECLARE @sqlSync NVARCHAR(500);
    DECLARE @maxVal BIGINT;

    -- almacen_seq
    SELECT @maxVal = ISNULL(MAX(almacen_id), 0) + 1 FROM dbo.almacen;
    SET @sqlSync = N'ALTER SEQUENCE dbo.almacen_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- grupo_producto_seq
    SELECT @maxVal = ISNULL(MAX(grupo_producto_id), 0) + 1 FROM dbo.grupo_producto;
    SET @sqlSync = N'ALTER SEQUENCE dbo.grupo_producto_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- clase_producto_seq
    SELECT @maxVal = ISNULL(MAX(clase_producto_id), 0) + 1 FROM dbo.clase_producto;
    SET @sqlSync = N'ALTER SEQUENCE dbo.clase_producto_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- familia_producto_seq
    SELECT @maxVal = ISNULL(MAX(familia_producto_id), 0) + 1 FROM dbo.familia_producto;
    SET @sqlSync = N'ALTER SEQUENCE dbo.familia_producto_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- producto_seq
    SELECT @maxVal = ISNULL(MAX(producto_id), 0) + 1 FROM dbo.producto;
    SET @sqlSync = N'ALTER SEQUENCE dbo.producto_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- menu_seq
    SELECT @maxVal = ISNULL(MAX(menu_id), 0) + 1 FROM dbo.menu;
    SET @sqlSync = N'ALTER SEQUENCE dbo.menu_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- rol_menu_seq
    SELECT @maxVal = ISNULL(MAX(rol_menu_id), 0) + 1 FROM dbo.rol_menu;
    SET @sqlSync = N'ALTER SEQUENCE dbo.rol_menu_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- alm_transa_seq
    SELECT @maxVal = ISNULL(MAX(alm_transa_id), 0) + 1 FROM dbo.alm_transa;
    SET @sqlSync = N'ALTER SEQUENCE dbo.alm_transa_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    -- alm_trans_config_seq
    SELECT @maxVal = ISNULL(MAX(alm_trans_config_id), 0) + 1 FROM dbo.alm_trans_config;
    SET @sqlSync = N'ALTER SEQUENCE dbo.alm_trans_config_seq RESTART WITH ' + CAST(@maxVal AS NVARCHAR(20));
    EXEC sp_executesql @sqlSync;

    PRINT 'Secuencias del sistema sincronizadas correctamente.';

    COMMIT TRANSACTION;
    PRINT '====================================================================';
    PRINT 'MIGRACIÓN PARTE 2 COMPLETADA SATISFACTORIAMENTE.';
    PRINT '====================================================================';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
    DECLARE @ErrorSeverity INT = ERROR_SEVERITY();
    DECLARE @ErrorState INT = ERROR_STATE();
    RAISERROR (@ErrorMessage, @ErrorSeverity, @ErrorState);
END CATCH;
GO
