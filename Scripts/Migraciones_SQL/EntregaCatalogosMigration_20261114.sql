-- ==========================================================================================
-- MIGRACIÓN: MÓDULO DE ENTREGA DE CATÁLOGOS, MUESTRARIOS Y MARKETING (FASE 1)
-- Base de Datos: esderp_v6
-- Fecha: 14/11/2026
-- ==========================================================================================
USE [esderp_v6];
GO

SET NOCOUNT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Tabla de Tipos de Entrega (dbo.entrega_catalogo_tipo)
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
    END

    -- 2. Tabla de Estados de Entrega (dbo.entrega_catalogo_estado)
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
    END

    -- 3. Tabla Cabecera de Entrega de Catálogos (dbo.entrega_catalogo)
    IF OBJECT_ID('dbo.entrega_catalogo', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.entrega_catalogo (
            entrega_catalogo_id     INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
            codigo                  VARCHAR(30) NOT NULL UNIQUE,
            empresa_sede_id         INT NOT NULL,
            almacen_id              INT NOT NULL,
            tipo_entrega_id         INT NOT NULL,
            estado_entrega_id       INT NOT NULL,
            fecha_entrega           DATETIME NOT NULL,
            cliente_proveedor_id    INT NULL,
            cliente_nombre          VARCHAR(250) NOT NULL,
            cliente_ruc_dni         VARCHAR(20) NULL,
            cliente_telefono        VARCHAR(50) NULL,
            cliente_correo          VARCHAR(150) NULL,
            vendedor_id             INT NULL,
            vendedora_nombre        VARCHAR(150) NOT NULL,
            comprobante_tipo        VARCHAR(10) NULL,
            comprobante_serie_num   VARCHAR(30) NULL,
            mov_almacen_id          INT NULL,
            observaciones           VARCHAR(500) NULL,
            cargo_digital_url       VARCHAR(300) NULL,
            monto_compra_anual      DECIMAL(12,2) NULL, -- Preparado para Regla Fase 2 (Almendra Loaiza)
            estado                  CHAR(1) NOT NULL CONSTRAINT DF_entrega_cat_estado DEFAULT 'A',
            usuario_creacion_id     INT NOT NULL,
            fecha_creacion          DATETIME NOT NULL CONSTRAINT DF_entrega_cat_fecha DEFAULT GETDATE(),
            usuario_modifica_id     INT NULL,
            fecha_modifica          DATETIME NULL,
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
    END

    -- 4. Tabla Detalle de Catálogos (dbo.entrega_catalogo_detalle)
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
    END

    -- 5. Homologación e Inserción de Catálogos y Muestrarios en dbo.producto
    DECLARE @catList TABLE (
        cod VARCHAR(20),
        descrip VARCHAR(150),
        cod_ref VARCHAR(20)
    );

    INSERT INTO @catList (cod, descrip, cod_ref) VALUES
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

    -- Insertar catálogo en dbo.producto si no existe
    DECLARE @cCod VARCHAR(20), @cDesc VARCHAR(150), @cRef VARCHAR(20);
    DECLARE curProd CURSOR LOCAL FAST_FORWARD FOR
        SELECT cod, descrip, cod_ref FROM @catList;
    OPEN curProd;
    FETCH NEXT FROM curProd INTO @cCod, @cDesc, @cRef;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.producto WHERE producto = @cCod OR descripcion = @cDesc)
        BEGIN
            DECLARE @newProdId INT = NEXT VALUE FOR dbo.producto_seq;
            INSERT INTO dbo.producto (
                producto_id, producto, descripcion, cod_referencial,
                familia_producto_id, unidad_medida_id, tipo_igv_id,
                peso_neto, peso_bruto, valor_repo, volumen,
                tiene_pres_vta, es_opera, es_perecible, detalle_req, master_pack,
                color_id, estado_producto_id, estado_com_prod_id, estado,
                fecha_alta, usuario_creacion_id, fecha_creacion
            )
            VALUES (
                @newProdId, @cCod, @cDesc, @cRef,
                244, 4, 1,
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

    -- 6. Menú en dbo.menu: "Entrega de Catálogos" bajo Almacenes Internos
    DECLARE @menuAlmIntFolderId INT;
    SELECT @menuAlmIntFolderId = menu_id FROM dbo.menu WHERE area = 'mk' AND nombre = 'Almacenes Internos';

    IF @menuAlmIntFolderId IS NOT NULL
    BEGIN
        DECLARE @menuEntregaCatId INT;
        SELECT @menuEntregaCatId = menu_id FROM dbo.menu WHERE area = 'mk' AND url = 'entregaCatalogo/index';

        IF @menuEntregaCatId IS NULL
        BEGIN
            SET @menuEntregaCatId = NEXT VALUE FOR dbo.menu_seq;
            INSERT INTO dbo.menu (menu_id, nombre, area, url, icono, menu_padre_id, orden, estado)
            VALUES (@menuEntregaCatId, 'Entrega de Catálogos', 'mk', 'entregaCatalogo/index', 'fas fa-book-open', @menuAlmIntFolderId, 6, 'A');
            PRINT 'Menú Entrega de Catálogos creado con ID: ' + CAST(@menuEntregaCatId AS VARCHAR);
        END
        ELSE
        BEGIN
            UPDATE dbo.menu
            SET nombre = 'Entrega de Catálogos',
                url = 'entregaCatalogo/index',
                icono = 'fas fa-book-open',
                menu_padre_id = @menuAlmIntFolderId,
                orden = 6,
                estado = 'A'
            WHERE menu_id = @menuEntregaCatId;
            PRINT 'Menú Entrega de Catálogos actualizado con ID: ' + CAST(@menuEntregaCatId AS VARCHAR);
        END

        -- Permisos en dbo.rol_menu para roles clave
        INSERT INTO dbo.rol_menu (rol_menu_id, rol_id, menu_id, lectura, escritura)
        SELECT NEXT VALUE FOR dbo.rol_menu_seq, r.rol_id, @menuEntregaCatId, 'S', 'S'
        FROM dbo.rol r
        WHERE r.rol IN ('S0001', '00015', '00020', '00011', '00007', '00018')
          AND NOT EXISTS (
              SELECT 1 FROM dbo.rol_menu rm WHERE rm.rol_id = r.rol_id AND rm.menu_id = @menuEntregaCatId
          );
    END

    COMMIT TRANSACTION;
    PRINT 'Migración Entrega de Catálogos (Fase 1) ejecutada correctamente.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @errMsg NVARCHAR(4000) = ERROR_MESSAGE();
    RAISERROR(@errMsg, 16, 1);
END CATCH
GO
