-- =============================================================================
-- SCRIPT 01: MIGRACIÓN DE LEADS / PROSPECTOS DE WORKSHOPS Y MOODBOARD
-- Sistema: ERP-ARCO (SIGANET 6) - BD: esderp_v6
-- Generado: 19/11/2026 17:30:46
-- Total registros a procesar: 374
-- Candados: BEGIN TRY/CATCH, TRANSACTIONS, ANTI-DUPLICADOS (WHERE NOT EXISTS)
-- =============================================================================
-- USE esderp_v6; -- Seleccionar base de datos de destino antes de ejecutar

GO
SET NOCOUNT ON;

PRINT '>>> INICIANDO MIGRACIÓN DE LEADS DE WORKSHOPS MOODBOARD...';

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @v_insertados INT = 0;
    DECLARE @v_omitidos INT = 0;
    DECLARE @v_year INT = YEAR(GETDATE());
    DECLARE @v_next_num INT;
    DECLARE @v_codigo VARCHAR(20);

    -- Obtener siguiente correlativo base para LEAD
    SELECT @v_next_num = ISNULL(MAX(CAST(RIGHT(codigo, 4) AS INT)), 0) + 1
    FROM dbo.mk_lead
    WHERE codigo LIKE 'LEAD-' + CAST(@v_year AS VARCHAR) + '-%';

    -- Lead #1:   (SD997212309 - 51997212309)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD997212309' <> '' AND num_documento = N'SD997212309')
              OR (N'51997212309' <> '' AND (celular = N'51997212309' OR RIGHT(celular, 9) = '997212309'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD997212309', NULL, NULL,
            NULL, NULL, N'51997212309', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-LISTA-ESPERA-JUL18',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, NULL,
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #2: ClaudCrespo ia Alejandra Muñoz (75341150 - 51987813633)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'75341150' <> '' AND num_documento = N'75341150')
              OR (N'51987813633' <> '' AND (celular = N'51987813633' OR RIGHT(celular, 9) = '987813633'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'75341150', N'ClaudCrespo ia', N'Alejandra Muñoz',
            N'Implementaciones oficinas y viviendas', NULL, N'51987813633', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-LISTA-ESPERA-JUL18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #3: Cecilia Romero (09995705 - 51946148544)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'09995705' <> '' AND num_documento = N'09995705')
              OR (N'51946148544' <> '' AND (celular = N'51946148544' OR RIGHT(celular, 9) = '946148544'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'09995705', N'Cecilia', N'Romero',
            NULL, NULL, N'51946148544', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-LISTA-ESPERA-JUL18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #4: Nicole Maria Talizo Balbín (76051909 - 51981108045)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'76051909' <> '' AND num_documento = N'76051909')
              OR (N'51981108045' <> '' AND (celular = N'51981108045' OR RIGHT(celular, 9) = '981108045'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'76051909', N'Nicole Maria', N'Talizo Balbín',
            N'Diseño de interiores', NULL, N'51981108045', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-LISTA-ESPERA-JUL18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #5:   (SD960907414 - 51960907414)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD960907414' <> '' AND num_documento = N'SD960907414')
              OR (N'51960907414' <> '' AND (celular = N'51960907414' OR RIGHT(celular, 9) = '960907414'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD960907414', NULL, NULL,
            NULL, NULL, N'51960907414', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-LISTA-ESPERA-JUL18',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, NULL,
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #6:   (SD997002796 - 51997002796)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD997002796' <> '' AND num_documento = N'SD997002796')
              OR (N'51997002796' <> '' AND (celular = N'51997002796' OR RIGHT(celular, 9) = '997002796'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD997002796', NULL, NULL,
            NULL, NULL, N'51997002796', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-LISTA-ESPERA-JUL18',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, NULL,
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #7: Isabel De la O Morales (77796797 - 51966469329)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'77796797' <> '' AND num_documento = N'77796797')
              OR (N'51966469329' <> '' AND (celular = N'51966469329' OR RIGHT(celular, 9) = '966469329'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'77796797', N'Isabel De', N'la O Morales',
            N'Interiorismo', NULL, N'51966469329', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-LISTA-ESPERA-JUL18',
            NULL, NULL, 1, N'CONVERTIDO_CLIENTE',
            39334, 0.00, 0.00, N'Lista Final Workshop Sábado 18',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #8: Jairo CamonesRay Varona (73640413 - 51963669810)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'73640413' <> '' AND num_documento = N'73640413')
              OR (N'51963669810' <> '' AND (celular = N'51963669810' OR RIGHT(celular, 9) = '963669810'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'73640413', N'Jairo', N'CamonesRay Varona',
            N'Diseñador Interiorista', NULL, N'51963669810', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-LISTA-ESPERA-JUL18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #9: Jael usca boluarte (70911835 - 51933083509)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'70911835' <> '' AND num_documento = N'70911835')
              OR (N'51933083509' <> '' AND (celular = N'51933083509' OR RIGHT(celular, 9) = '933083509'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'70911835', N'Jael', N'usca boluarte',
            N'Diseñador de kusarq', NULL, N'51933083509', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta | Inscrito Presencial: Posicionamiento en la era de la IA | Lista Final Workshop Sábado 18 | Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Kusarq | Taller: El Visual del futuro. Empresa: Diseñador de kusarq',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #10: Ariadna Lopez Riva (SD936576982 - 51936576982)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD936576982' <> '' AND num_documento = N'SD936576982')
              OR (N'51936576982' <> '' AND (celular = N'51936576982' OR RIGHT(celular, 9) = '936576982'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD936576982', N'Ariadna', N'Lopez Riva',
            NULL, NULL, N'51936576982', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #11: Jimena de la Jara (SD951056228 - 51951056228)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD951056228' <> '' AND num_documento = N'SD951056228')
              OR (N'51951056228' <> '' AND (celular = N'51951056228' OR RIGHT(celular, 9) = '951056228'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD951056228', N'Jimena de', N'la Jara',
            NULL, NULL, N'51951056228', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #12: Sara García (SD980639000 - 51980639000)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD980639000' <> '' AND num_documento = N'SD980639000')
              OR (N'51980639000' <> '' AND (celular = N'51980639000' OR RIGHT(celular, 9) = '980639000'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD980639000', N'Sara', N'García',
            NULL, NULL, N'51980639000', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #13: Maryori Tinco (SD927059043 - 51927059043)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD927059043' <> '' AND num_documento = N'SD927059043')
              OR (N'51927059043' <> '' AND (celular = N'51927059043' OR RIGHT(celular, 9) = '927059043'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD927059043', N'Maryori', N'Tinco',
            NULL, NULL, N'51927059043', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #14: Eliana Morales Poma (SD978135359 - 51978135359)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD978135359' <> '' AND num_documento = N'SD978135359')
              OR (N'51978135359' <> '' AND (celular = N'51978135359' OR RIGHT(celular, 9) = '978135359'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD978135359', N'Eliana', N'Morales Poma',
            NULL, NULL, N'51978135359', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #15: Ariana Magallanes (SD903098746 - 51903098746)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD903098746' <> '' AND num_documento = N'SD903098746')
              OR (N'51903098746' <> '' AND (celular = N'51903098746' OR RIGHT(celular, 9) = '903098746'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD903098746', N'Ariana', N'Magallanes',
            NULL, NULL, N'51903098746', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #16: Carolina Almonacid (SD943987392 - 51943987392)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD943987392' <> '' AND num_documento = N'SD943987392')
              OR (N'51943987392' <> '' AND (celular = N'51943987392' OR RIGHT(celular, 9) = '943987392'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD943987392', N'Carolina', N'Almonacid',
            NULL, NULL, N'51943987392', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #17: Estefany Torres (SD963001459 - 51963001459)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD963001459' <> '' AND num_documento = N'SD963001459')
              OR (N'51963001459' <> '' AND (celular = N'51963001459' OR RIGHT(celular, 9) = '963001459'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD963001459', N'Estefany', N'Torres',
            NULL, NULL, N'51963001459', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #18: Jessica Hinostroza (SD957304408 - 51957304408)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD957304408' <> '' AND num_documento = N'SD957304408')
              OR (N'51957304408' <> '' AND (celular = N'51957304408' OR RIGHT(celular, 9) = '957304408'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD957304408', N'Jessica', N'Hinostroza',
            N'Allpa Studio', NULL, N'51957304408', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta | Lista Final Workshop Sábado 18 | Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: ALLPA STUDIO | Taller: El Visual del futuro. Empresa: Allpa Studio | Taller: Nuevos escenarios para el Diseño. Empresa: Allpa Studio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #19: Raytza Chappa (SD946091773 - 51946091773)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD946091773' <> '' AND num_documento = N'SD946091773')
              OR (N'51946091773' <> '' AND (celular = N'51946091773' OR RIGHT(celular, 9) = '946091773'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD946091773', N'Raytza', N'Chappa',
            NULL, NULL, N'51946091773', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #20: Carmen Lara (SD963261276 - 51963261276)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD963261276' <> '' AND num_documento = N'SD963261276')
              OR (N'51963261276' <> '' AND (celular = N'51963261276' OR RIGHT(celular, 9) = '963261276'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD963261276', N'Carmen', N'Lara',
            N'Toulouse Lautrec', NULL, N'51963261276', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta | Workshop: Casa de playa de lujo 2027. Empresa: Toulouse Lautrec',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #21: Reyna Goycochea (SD989183866 - 51989183866)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD989183866' <> '' AND num_documento = N'SD989183866')
              OR (N'51989183866' <> '' AND (celular = N'51989183866' OR RIGHT(celular, 9) = '989183866'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD989183866', N'Reyna', N'Goycochea',
            NULL, NULL, N'51989183866', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #22: Javier Fernández (SD961443911 - 51961443911)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD961443911' <> '' AND num_documento = N'SD961443911')
              OR (N'51961443911' <> '' AND (celular = N'51961443911' OR RIGHT(celular, 9) = '961443911'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD961443911', N'Javier', N'Fernández',
            NULL, NULL, N'51961443911', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #23: Amy Medina (SD952612499 - 51952612499)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD952612499' <> '' AND num_documento = N'SD952612499')
              OR (N'51952612499' <> '' AND (celular = N'51952612499' OR RIGHT(celular, 9) = '952612499'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD952612499', N'Amy', N'Medina',
            NULL, NULL, N'51952612499', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #24: Samantha Salvador (75414969 - 51987381739)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'75414969' <> '' AND num_documento = N'75414969')
              OR (N'51987381739' <> '' AND (celular = N'51987381739' OR RIGHT(celular, 9) = '987381739'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'75414969', N'Samantha', N'Salvador',
            NULL, NULL, N'51987381739', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta | Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #25: Ximena Sanabria (SD995562708 - 51995562708)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD995562708' <> '' AND num_documento = N'SD995562708')
              OR (N'51995562708' <> '' AND (celular = N'51995562708' OR RIGHT(celular, 9) = '995562708'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD995562708', N'Ximena', N'Sanabria',
            NULL, NULL, N'51995562708', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #26: Estyb Yauri (SD990846452 - 51990846452)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD990846452' <> '' AND num_documento = N'SD990846452')
              OR (N'51990846452' <> '' AND (celular = N'51990846452' OR RIGHT(celular, 9) = '990846452'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD990846452', N'Estyb', N'Yauri',
            NULL, NULL, N'51990846452', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #27: Giordano Sota (SD918342780 - 51918342780)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD918342780' <> '' AND num_documento = N'SD918342780')
              OR (N'51918342780' <> '' AND (celular = N'51918342780' OR RIGHT(celular, 9) = '918342780'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD918342780', N'Giordano', N'Sota',
            NULL, NULL, N'51918342780', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #28: Flor Pedraza (72387625 - 51986720724)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72387625' <> '' AND num_documento = N'72387625')
              OR (N'51986720724' <> '' AND (celular = N'51986720724' OR RIGHT(celular, 9) = '986720724'))
              OR (N'pedrazadurandflor@gmail.com' <> '' AND LOWER(correo) = N'pedrazadurandflor@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72387625', N'Flor', N'Pedraza',
            NULL, NULL, N'51986720724', NULL, N'pedrazadurandflor@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            N'San Juan de Miraflores Lima Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta | Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #29: Yamila Jacobo (SD968377117 - 51968377117)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD968377117' <> '' AND num_documento = N'SD968377117')
              OR (N'51968377117' <> '' AND (celular = N'51968377117' OR RIGHT(celular, 9) = '968377117'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD968377117', N'Yamila', N'Jacobo',
            NULL, NULL, N'51968377117', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #30: Sofia Zuñiga (SD981637898 - 51981637898)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD981637898' <> '' AND num_documento = N'SD981637898')
              OR (N'51981637898' <> '' AND (celular = N'51981637898' OR RIGHT(celular, 9) = '981637898'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD981637898', N'Sofia', N'Zuñiga',
            NULL, NULL, N'51981637898', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-EJECUTA-OCT2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Asistió al Workshop Ejecuta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #31: Andrea Benavides (SD948152575 - 51948152575)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD948152575' <> '' AND num_documento = N'SD948152575')
              OR (N'51948152575' <> '' AND (celular = N'51948152575' OR RIGHT(celular, 9) = '948152575'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD948152575', N'Andrea', N'Benavides',
            NULL, NULL, N'51948152575', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #32: Andrea Hernández (SD937660559 - 51937660559)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD937660559' <> '' AND num_documento = N'SD937660559')
              OR (N'51937660559' <> '' AND (celular = N'51937660559' OR RIGHT(celular, 9) = '937660559'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD937660559', N'Andrea', N'Hernández',
            NULL, NULL, N'51937660559', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #33: Hayley Carrasco (SD912121168 - 51912121168)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD912121168' <> '' AND num_documento = N'SD912121168')
              OR (N'51912121168' <> '' AND (celular = N'51912121168' OR RIGHT(celular, 9) = '912121168'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD912121168', N'Hayley', N'Carrasco',
            NULL, NULL, N'51912121168', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: NO ASISTIRA | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: .',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #34: Katherine Retto (SD924560001 - 51924560001)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD924560001' <> '' AND num_documento = N'SD924560001')
              OR (N'51924560001' <> '' AND (celular = N'51924560001' OR RIGHT(celular, 9) = '924560001'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD924560001', N'Katherine', N'Retto',
            NULL, NULL, N'51924560001', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #35: Andrea Vásquez (SD991253987 - 51991253987)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD991253987' <> '' AND num_documento = N'SD991253987')
              OR (N'51991253987' <> '' AND (celular = N'51991253987' OR RIGHT(celular, 9) = '991253987'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD991253987', N'Andrea', N'Vásquez',
            N'Scala Arquitectos', N'Scala Arquitectos', N'51991253987', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #36: Narda Díaz (SD991684896 - 51991684896)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD991684896' <> '' AND num_documento = N'SD991684896')
              OR (N'51991684896' <> '' AND (celular = N'51991684896' OR RIGHT(celular, 9) = '991684896'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD991684896', N'Narda', N'Díaz',
            N'Arqlab', N'Arqlab', N'51991684896', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #37: Andre Caballero (SD1001 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1001' <> '' AND num_documento = N'SD1001')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1001', N'Andre', N'Caballero',
            N'Acompañante Narda', N'Acompañante Narda', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #38: Stephanie  (SD987244845 - 51987244845)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD987244845' <> '' AND num_documento = N'SD987244845')
              OR (N'51987244845' <> '' AND (celular = N'51987244845' OR RIGHT(celular, 9) = '987244845'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD987244845', N'Stephanie', NULL,
            N'Arqlab', N'Arqlab', N'51987244845', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: .',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #39: Francis Mubarak (SD1002 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1002' <> '' AND num_documento = N'SD1002')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1002', N'Francis', N'Mubarak',
            N'Acompañante Stephanie', N'Acompañante Stephanie', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #40: Lesly Valdivieso (SD920216972 - 51920216972)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD920216972' <> '' AND num_documento = N'SD920216972')
              OR (N'51920216972' <> '' AND (celular = N'51920216972' OR RIGHT(celular, 9) = '920216972'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD920216972', N'Lesly', N'Valdivieso',
            NULL, NULL, N'51920216972', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #41: Olenka Marquina (SD943811380 - 51943811380)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD943811380' <> '' AND num_documento = N'SD943811380')
              OR (N'51943811380' <> '' AND (celular = N'51943811380' OR RIGHT(celular, 9) = '943811380'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD943811380', N'Olenka', N'Marquina',
            NULL, NULL, N'51943811380', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: NO ASISTIRA | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #42: Claudia Allende (SD956258926 - 51956258926)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD956258926' <> '' AND num_documento = N'SD956258926')
              OR (N'51956258926' <> '' AND (celular = N'51956258926' OR RIGHT(celular, 9) = '956258926'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD956258926', N'Claudia', N'Allende',
            N'Stancia Arquitectos', N'Stancia Arquitectos', N'51956258926', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #43: Gabriela Fajardo (SD999963772 - 51999963772)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD999963772' <> '' AND num_documento = N'SD999963772')
              OR (N'51999963772' <> '' AND (celular = N'51999963772' OR RIGHT(celular, 9) = '999963772'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD999963772', N'Gabriela', N'Fajardo',
            N'Stancia Arquitectos', N'Stancia Arquitectos', N'51999963772', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #44: Ximena Tuesta (SD996801019 - 51996801019)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD996801019' <> '' AND num_documento = N'SD996801019')
              OR (N'51996801019' <> '' AND (celular = N'51996801019' OR RIGHT(celular, 9) = '996801019'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD996801019', N'Ximena', N'Tuesta',
            N'Ximena Tuesta Estudio', N'Ximena Tuesta Estudio', N'51996801019', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #45: Frank  (SD989855743 - 51989855743)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD989855743' <> '' AND num_documento = N'SD989855743')
              OR (N'51989855743' <> '' AND (celular = N'51989855743' OR RIGHT(celular, 9) = '989855743'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD989855743', N'Frank', NULL,
            N'Ximena Tuesta Estudio', N'Ximena Tuesta Estudio', N'51989855743', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #46: Nathaly Goñi (SD989734868 - 51989734868)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD989734868' <> '' AND num_documento = N'SD989734868')
              OR (N'51989734868' <> '' AND (celular = N'51989734868' OR RIGHT(celular, 9) = '989734868'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD989734868', N'Nathaly', N'Goñi',
            NULL, NULL, N'51989734868', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #47: Silene Gallo (SD971516900 - 51971516900)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD971516900' <> '' AND num_documento = N'SD971516900')
              OR (N'51971516900' <> '' AND (celular = N'51971516900' OR RIGHT(celular, 9) = '971516900'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD971516900', N'Silene', N'Gallo',
            N'Galma Studio', N'Galma Studio', N'51971516900', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #48: Sofia Silva (SD986367118 - 51986367118)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD986367118' <> '' AND num_documento = N'SD986367118')
              OR (N'51986367118' <> '' AND (celular = N'51986367118' OR RIGHT(celular, 9) = '986367118'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD986367118', N'Sofia', N'Silva',
            NULL, NULL, N'51986367118', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #49: Claudia Tassara (SD987744765 - 51987744765)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD987744765' <> '' AND num_documento = N'SD987744765')
              OR (N'51987744765' <> '' AND (celular = N'51987744765' OR RIGHT(celular, 9) = '987744765'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD987744765', N'Claudia', N'Tassara',
            NULL, NULL, N'51987744765', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #50: Georgette Cardenas (SD987726689 - 51987726689)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD987726689' <> '' AND num_documento = N'SD987726689')
              OR (N'51987726689' <> '' AND (celular = N'51987726689' OR RIGHT(celular, 9) = '987726689'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD987726689', N'Georgette', N'Cardenas',
            NULL, NULL, N'51987726689', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #51: Carlos Quiroz (SD962492644 - 51962492644)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD962492644' <> '' AND num_documento = N'SD962492644')
              OR (N'51962492644' <> '' AND (celular = N'51962492644' OR RIGHT(celular, 9) = '962492644'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD962492644', N'Carlos', N'Quiroz',
            N'Arquitectura +Q', N'Arquitectura +Q', N'51962492644', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #52: Robert Quiroz (SD933907966 - 51933907966)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD933907966' <> '' AND num_documento = N'SD933907966')
              OR (N'51933907966' <> '' AND (celular = N'51933907966' OR RIGHT(celular, 9) = '933907966'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD933907966', N'Robert', N'Quiroz',
            N'Arquitectura +Q', N'Arquitectura +Q', N'51933907966', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: .',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #53: Miguel Ruiz (SD969897154 - 51969897154)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD969897154' <> '' AND num_documento = N'SD969897154')
              OR (N'51969897154' <> '' AND (celular = N'51969897154' OR RIGHT(celular, 9) = '969897154'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD969897154', N'Miguel', N'Ruiz',
            N'Arquitectura +Q', N'Arquitectura +Q', N'51969897154', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #54: Alfredo Suito (SD923537987 - 51923537987)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD923537987' <> '' AND num_documento = N'SD923537987')
              OR (N'51923537987' <> '' AND (celular = N'51923537987' OR RIGHT(celular, 9) = '923537987'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD923537987', N'Alfredo', N'Suito',
            N'Kuro Interiores', N'Kuro Interiores', N'51923537987', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #55: Takashi Higa (SD946440084 - 51946440084)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD946440084' <> '' AND num_documento = N'SD946440084')
              OR (N'51946440084' <> '' AND (celular = N'51946440084' OR RIGHT(celular, 9) = '946440084'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD946440084', N'Takashi', N'Higa',
            N'Kuro Interiores', N'Kuro Interiores', N'51946440084', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: .',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #56: César Irigoyen (SD997262022 - 51997262022)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD997262022' <> '' AND num_documento = N'SD997262022')
              OR (N'51997262022' <> '' AND (celular = N'51997262022' OR RIGHT(celular, 9) = '997262022'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD997262022', N'César', N'Irigoyen',
            NULL, NULL, N'51997262022', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #57: Shirley Cuadrado (SD939059263 - 51939059263)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD939059263' <> '' AND num_documento = N'SD939059263')
              OR (N'51939059263' <> '' AND (celular = N'51939059263' OR RIGHT(celular, 9) = '939059263'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD939059263', N'Shirley', N'Cuadrado',
            N'Scai proyectos', N'Scai proyectos', N'51939059263', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #58: Claudia Weis Coello (SD913829850 - 51913829850)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD913829850' <> '' AND num_documento = N'SD913829850')
              OR (N'51913829850' <> '' AND (celular = N'51913829850' OR RIGHT(celular, 9) = '913829850'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD913829850', N'Claudia', N'Weis Coello',
            N'Weis Studio Arq', N'Weis Studio Arq', N'51913829850', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #59: Andrés Rieckhof (SD986301838 - 51986301838)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD986301838' <> '' AND num_documento = N'SD986301838')
              OR (N'51986301838' <> '' AND (celular = N'51986301838' OR RIGHT(celular, 9) = '986301838'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD986301838', N'Andrés', N'Rieckhof',
            N'Varkof', N'Varkof', N'51986301838', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #60: Gerardo Hernández (SD987989319 - 51987989319)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD987989319' <> '' AND num_documento = N'SD987989319')
              OR (N'51987989319' <> '' AND (celular = N'51987989319' OR RIGHT(celular, 9) = '987989319'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD987989319', N'Gerardo', N'Hernández',
            N'Varkof', N'Varkof', N'51987989319', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #61: Darwin Arcos (SD994179334 - 51994179334)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD994179334' <> '' AND num_documento = N'SD994179334')
              OR (N'51994179334' <> '' AND (celular = N'51994179334' OR RIGHT(celular, 9) = '994179334'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD994179334', N'Darwin', N'Arcos',
            N'Ecléctico', N'Ecléctico', N'51994179334', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado - Asistió | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #62: Stefano Gioia (SD940609865 - 51940609865)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD940609865' <> '' AND num_documento = N'SD940609865')
              OR (N'51940609865' <> '' AND (celular = N'51940609865' OR RIGHT(celular, 9) = '940609865'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD940609865', N'Stefano', N'Gioia',
            NULL, NULL, N'51940609865', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #63: Renzo Capelletti (SD941394952 - 51941394952)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD941394952' <> '' AND num_documento = N'SD941394952')
              OR (N'51941394952' <> '' AND (celular = N'51941394952' OR RIGHT(celular, 9) = '941394952'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD941394952', N'Renzo', N'Capelletti',
            NULL, NULL, N'51941394952', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #64: Daniel flores (SD996767805 - 51996767805)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD996767805' <> '' AND num_documento = N'SD996767805')
              OR (N'51996767805' <> '' AND (celular = N'51996767805' OR RIGHT(celular, 9) = '996767805'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD996767805', N'Daniel', N'flores',
            NULL, NULL, N'51996767805', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #65: César Guerrero- Factory 177 (SD998855588 - 51998855588)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD998855588' <> '' AND num_documento = N'SD998855588')
              OR (N'51998855588' <> '' AND (celular = N'51998855588' OR RIGHT(celular, 9) = '998855588'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD998855588', N'César Guerrero-', N'Factory 177',
            NULL, NULL, N'51998855588', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #66: Jaydee Gallegos – Factory 177 (SD1003 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1003' <> '' AND num_documento = N'SD1003')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1003', N'Jaydee Gallegos', N'– Factory 177',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #67: Flavia Vega (SD952402697 - 51952402697)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD952402697' <> '' AND num_documento = N'SD952402697')
              OR (N'51952402697' <> '' AND (celular = N'51952402697' OR RIGHT(celular, 9) = '952402697'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD952402697', N'Flavia', N'Vega',
            NULL, NULL, N'51952402697', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: NO ASISTIRA | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #68: Valeria Tantalean (SD986650369 - 51986650369)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD986650369' <> '' AND num_documento = N'SD986650369')
              OR (N'51986650369' <> '' AND (celular = N'51986650369' OR RIGHT(celular, 9) = '986650369'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD986650369', N'Valeria', N'Tantalean',
            NULL, NULL, N'51986650369', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #69: Jeff Miranda (SD986604460 - 51986604460)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD986604460' <> '' AND num_documento = N'SD986604460')
              OR (N'51986604460' <> '' AND (celular = N'51986604460' OR RIGHT(celular, 9) = '986604460'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD986604460', N'Jeff', N'Miranda',
            N'Supervisor Valeria Tantalean', N'Supervisor Valeria Tantalean', N'51986604460', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #70: Rosa Roncal (SD980775597 - 51980775597)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD980775597' <> '' AND num_documento = N'SD980775597')
              OR (N'51980775597' <> '' AND (celular = N'51980775597' OR RIGHT(celular, 9) = '980775597'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD980775597', N'Rosa', N'Roncal',
            NULL, NULL, N'51980775597', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #71: Marcela Vásquez (SD999917230 - 51999917230)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD999917230' <> '' AND num_documento = N'SD999917230')
              OR (N'51999917230' <> '' AND (celular = N'51999917230' OR RIGHT(celular, 9) = '999917230'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD999917230', N'Marcela', N'Vásquez',
            NULL, NULL, N'51999917230', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Si - añadir muestras. Solicitó muestras completas , estaba mal historial',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #72: Carla Montes de Oca (SD993212844 - 51993212844)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD993212844' <> '' AND num_documento = N'SD993212844')
              OR (N'51993212844' <> '' AND (celular = N'51993212844' OR RIGHT(celular, 9) = '993212844'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD993212844', N'Carla Montes', N'de Oca',
            NULL, NULL, N'51993212844', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Si - añadir muestras. Solicitó muestras completas , estaba mal historial',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #73: Micaela Puertas (SD995058523 - 51995058523)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD995058523' <> '' AND num_documento = N'SD995058523')
              OR (N'51995058523' <> '' AND (celular = N'51995058523' OR RIGHT(celular, 9) = '995058523'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD995058523', N'Micaela', N'Puertas',
            NULL, NULL, N'51995058523', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #74: Yessica Requejo (SD960729906 - 51960729906)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD960729906' <> '' AND num_documento = N'SD960729906')
              OR (N'51960729906' <> '' AND (celular = N'51960729906' OR RIGHT(celular, 9) = '960729906'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD960729906', N'Yessica', N'Requejo',
            NULL, NULL, N'51960729906', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #75: Katty Rondon (SD987702423 - 51987702423)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD987702423' <> '' AND num_documento = N'SD987702423')
              OR (N'51987702423' <> '' AND (celular = N'51987702423' OR RIGHT(celular, 9) = '987702423'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD987702423', N'Katty', N'Rondon',
            NULL, NULL, N'51987702423', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #76: Ingrid Mamani (SD946532959 - 51946532959)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD946532959' <> '' AND num_documento = N'SD946532959')
              OR (N'51946532959' <> '' AND (celular = N'51946532959' OR RIGHT(celular, 9) = '946532959'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD946532959', N'Ingrid', N'Mamani',
            NULL, NULL, N'51946532959', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #77: Augusta Pastor (SD965000137 - 51965000137)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD965000137' <> '' AND num_documento = N'SD965000137')
              OR (N'51965000137' <> '' AND (celular = N'51965000137' OR RIGHT(celular, 9) = '965000137'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD965000137', N'Augusta', N'Pastor',
            NULL, NULL, N'51965000137', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #78: Arizema Aliaga (SD902229774 - 51902229774)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD902229774' <> '' AND num_documento = N'SD902229774')
              OR (N'51902229774' <> '' AND (celular = N'51902229774' OR RIGHT(celular, 9) = '902229774'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD902229774', N'Arizema', N'Aliaga',
            NULL, NULL, N'51902229774', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #79: Luis Escobar (SD979353262 - 51979353262)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD979353262' <> '' AND num_documento = N'SD979353262')
              OR (N'51979353262' <> '' AND (celular = N'51979353262' OR RIGHT(celular, 9) = '979353262'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD979353262', N'Luis', N'Escobar',
            NULL, NULL, N'51979353262', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #80: Yahaira Samaniego (SD944132975 - 51944132975)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD944132975' <> '' AND num_documento = N'SD944132975')
              OR (N'51944132975' <> '' AND (celular = N'51944132975' OR RIGHT(celular, 9) = '944132975'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD944132975', N'Yahaira', N'Samaniego',
            NULL, NULL, N'51944132975', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #81: Xiomary Santos (SD1004 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1004' <> '' AND num_documento = N'SD1004')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1004', N'Xiomary', N'Santos',
            N'Studio Deconfort', N'Studio Deconfort', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado:  - Asistió | Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #82: Lorena Velarde (SD940151291 - 51940151291)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD940151291' <> '' AND num_documento = N'SD940151291')
              OR (N'51940151291' <> '' AND (celular = N'51940151291' OR RIGHT(celular, 9) = '940151291'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD940151291', N'Lorena', N'Velarde',
            NULL, NULL, N'51940151291', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #83: Josué Perez (SD1005 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1005' <> '' AND num_documento = N'SD1005')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1005', N'Josué', N'Perez',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #84: Carla Vanessa Arrisueño (SD1006 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1006' <> '' AND num_documento = N'SD1006')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1006', N'Carla', N'Vanessa Arrisueño',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #85: Viviana Arrisueño Barreto (SD990019491 - 51990019491)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD990019491' <> '' AND num_documento = N'SD990019491')
              OR (N'51990019491' <> '' AND (celular = N'51990019491' OR RIGHT(celular, 9) = '990019491'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD990019491', N'Viviana', N'Arrisueño Barreto',
            NULL, NULL, N'51990019491', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #86: Cinthya Arana (SD960845521 - 51960845521)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD960845521' <> '' AND num_documento = N'SD960845521')
              OR (N'51960845521' <> '' AND (celular = N'51960845521' OR RIGHT(celular, 9) = '960845521'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD960845521', N'Cinthya', N'Arana',
            NULL, NULL, N'51960845521', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #87: André Loo (SD1007 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1007' <> '' AND num_documento = N'SD1007')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1007', N'André', N'Loo',
            N'Socio Cinthya Arana', N'Socio Cinthya Arana', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ | Inauguración Showroom Mayo 2026. Estado:  - Asistió',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #88: César Lee (SD998258966 - 51998258966)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD998258966' <> '' AND num_documento = N'SD998258966')
              OR (N'51998258966' <> '' AND (celular = N'51998258966' OR RIGHT(celular, 9) = '998258966'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD998258966', N'César', N'Lee',
            NULL, NULL, N'51998258966', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #89: Raúl Arróspide (SD1008 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1008' <> '' AND num_documento = N'SD1008')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1008', N'Raúl', N'Arróspide',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #90: Zoe Beteta (SD998377210 - 51998377210)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD998377210' <> '' AND num_documento = N'SD998377210')
              OR (N'51998377210' <> '' AND (celular = N'51998377210' OR RIGHT(celular, 9) = '998377210'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD998377210', N'Zoe', N'Beteta',
            N'Studio Darqma', N'Studio Darqma', N'51998377210', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #91:   (SD921379271 - 51921379271)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD921379271' <> '' AND num_documento = N'SD921379271')
              OR (N'51921379271' <> '' AND (celular = N'51921379271' OR RIGHT(celular, 9) = '921379271'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD921379271', NULL, NULL,
            N'Karen Esquerrer / Studio Darqma', N'Karen Esquerrer / Studio Darqma', N'51921379271', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #92: Giancarlo Bouverie (SD1009 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1009' <> '' AND num_documento = N'SD1009')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1009', N'Giancarlo', N'Bouverie',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #93: Barbara Biglieri (SD998186369 - 51998186369)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD998186369' <> '' AND num_documento = N'SD998186369')
              OR (N'51998186369' <> '' AND (celular = N'51998186369' OR RIGHT(celular, 9) = '998186369'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD998186369', N'Barbara', N'Biglieri',
            NULL, NULL, N'51998186369', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #94: Fiorella Milla (SD958207052 - 51958207052)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD958207052' <> '' AND num_documento = N'SD958207052')
              OR (N'51958207052' <> '' AND (celular = N'51958207052' OR RIGHT(celular, 9) = '958207052'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD958207052', N'Fiorella', N'Milla',
            NULL, NULL, N'51958207052', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #95: Paula Olcese (SD1010 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1010' <> '' AND num_documento = N'SD1010')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1010', N'Paula', N'Olcese',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #96: Oskar Sarmiento (SD922461995 - 51922461995)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD922461995' <> '' AND num_documento = N'SD922461995')
              OR (N'51922461995' <> '' AND (celular = N'51922461995' OR RIGHT(celular, 9) = '922461995'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD922461995', N'Oskar', N'Sarmiento',
            NULL, NULL, N'51922461995', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #97: Victoria Cerna Alvarez (SD1011 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1011' <> '' AND num_documento = N'SD1011')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1011', N'Victoria', N'Cerna Alvarez',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #98: Romina Spetale (SD1012 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1012' <> '' AND num_documento = N'SD1012')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1012', N'Romina', N'Spetale',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #99: Diego Olivera (SD994007731 - 51994007731)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD994007731' <> '' AND num_documento = N'SD994007731')
              OR (N'51994007731' <> '' AND (celular = N'51994007731' OR RIGHT(celular, 9) = '994007731'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD994007731', N'Diego', N'Olivera',
            NULL, NULL, N'51994007731', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #100: Marilu Salcedo (SD1013 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1013' <> '' AND num_documento = N'SD1013')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1013', N'Marilu', N'Salcedo',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #101: Yesenia Schultz (SD1014 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1014' <> '' AND num_documento = N'SD1014')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1014', N'Yesenia', N'Schultz',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado IG',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #102: Rocío Puga (SD994961153 - 51994961153)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD994961153' <> '' AND num_documento = N'SD994961153')
              OR (N'51994961153' <> '' AND (celular = N'51994961153' OR RIGHT(celular, 9) = '994961153'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD994961153', N'Rocío', N'Puga',
            NULL, NULL, N'51994961153', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #103: Marisol Dulude (SD993480603 - 51993480603)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD993480603' <> '' AND num_documento = N'SD993480603')
              OR (N'51993480603' <> '' AND (celular = N'51993480603' OR RIGHT(celular, 9) = '993480603'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD993480603', N'Marisol', N'Dulude',
            NULL, NULL, N'51993480603', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió | Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #104: Diana Reategui (SD1015 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1015' <> '' AND num_documento = N'SD1015')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1015', N'Diana', N'Reategui',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #105: Ricardo Peralta (SD997466288 - 51997466288)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD997466288' <> '' AND num_documento = N'SD997466288')
              OR (N'51997466288' <> '' AND (celular = N'51997466288' OR RIGHT(celular, 9) = '997466288'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD997466288', N'Ricardo', N'Peralta',
            NULL, NULL, N'51997466288', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #106: Kary Ruiz (SD1016 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1016' <> '' AND num_documento = N'SD1016')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1016', N'Kary', N'Ruiz',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #107: Veria Guimet (SD1017 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1017' <> '' AND num_documento = N'SD1017')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1017', N'Veria', N'Guimet',
            N'Lúmica Studio', N'Lúmica Studio', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado IG',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #108: Ernesto Monge (SD1018 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1018' <> '' AND num_documento = N'SD1018')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1018', N'Ernesto', N'Monge',
            N'Lúmica Studio', N'Lúmica Studio', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado IG',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #109: Eduardo Cabezas (SD974130372 - 51974130372)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD974130372' <> '' AND num_documento = N'SD974130372')
              OR (N'51974130372' <> '' AND (celular = N'51974130372' OR RIGHT(celular, 9) = '974130372'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD974130372', N'Eduardo', N'Cabezas',
            NULL, NULL, N'51974130372', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ | Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #110: Karen Lazarte (SD1019 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1019' <> '' AND num_documento = N'SD1019')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1019', N'Karen', N'Lazarte',
            N'Socia Eduardo Cabezas', N'Socia Eduardo Cabezas', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #111: Luciana Mejía (SD1020 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1020' <> '' AND num_documento = N'SD1020')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1020', N'Luciana', N'Mejía',
            N'Arena y Gula', N'Arena y Gula', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #112: Jean Carlo Rivera (SD1021 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1021' <> '' AND num_documento = N'SD1021')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1021', N'Jean', N'Carlo Rivera',
            N'Arena y Gula', N'Arena y Gula', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #113: José Miguel Apoyala (SD1022 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1022' <> '' AND num_documento = N'SD1022')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1022', N'José', N'Miguel Apoyala',
            N'invitado Laura Garay', N'invitado Laura Garay', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #114: PROVINCIA  (SD1023 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1023' <> '' AND num_documento = N'SD1023')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1023', N'PROVINCIA', NULL,
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #115: Giorgio Altuna (Cajamarca) (SD923774125 - 51923774125)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD923774125' <> '' AND num_documento = N'SD923774125')
              OR (N'51923774125' <> '' AND (celular = N'51923774125' OR RIGHT(celular, 9) = '923774125'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD923774125', N'Giorgio', N'Altuna (Cajamarca)',
            N'Altuna Arquitectos', N'Altuna Arquitectos', N'51923774125', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #116: Fabiana Candiotty (SD1024 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1024' <> '' AND num_documento = N'SD1024')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1024', N'Fabiana', N'Candiotty',
            N'Acompañante Giogio Altuna', N'Acompañante Giogio Altuna', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #117: Daniel Rodriguez (SD944352244 - 51944352244)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD944352244' <> '' AND num_documento = N'SD944352244')
              OR (N'51944352244' <> '' AND (celular = N'51944352244' OR RIGHT(celular, 9) = '944352244'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD944352244', N'Daniel', N'Rodriguez',
            N'Trujillo', N'Trujillo', N'51944352244', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #118: Mariale Rugel (SD928872969 - 51928872969)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD928872969' <> '' AND num_documento = N'SD928872969')
              OR (N'51928872969' <> '' AND (celular = N'51928872969' OR RIGHT(celular, 9) = '928872969'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD928872969', N'Mariale', N'Rugel',
            N'Trujillo', N'Trujillo', N'51928872969', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #119: Paola Carolina (SD993108760 - 51993108760)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD993108760' <> '' AND num_documento = N'SD993108760')
              OR (N'51993108760' <> '' AND (celular = N'51993108760' OR RIGHT(celular, 9) = '993108760'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD993108760', N'Paola', N'Carolina',
            N'Arequipa', N'Arequipa', N'51993108760', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: NO ASISTIRA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #120: Barbara Yzu (SD961843071 - 51961843071)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD961843071' <> '' AND num_documento = N'SD961843071')
              OR (N'51961843071' <> '' AND (celular = N'51961843071' OR RIGHT(celular, 9) = '961843071'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD961843071', N'Barbara', N'Yzu',
            N'Trujillo', N'Trujillo', N'51961843071', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: NO ASISTIRA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #121: Daniel Chong (SD952336941 - 51952336941)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD952336941' <> '' AND num_documento = N'SD952336941')
              OR (N'51952336941' <> '' AND (celular = N'51952336941' OR RIGHT(celular, 9) = '952336941'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD952336941', N'Daniel', N'Chong',
            NULL, NULL, N'51952336941', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #122: Valentin Valdez (SD975980750 - 51975980750)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD975980750' <> '' AND num_documento = N'SD975980750')
              OR (N'51975980750' <> '' AND (celular = N'51975980750' OR RIGHT(celular, 9) = '975980750'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD975980750', N'Valentin', N'Valdez',
            NULL, NULL, N'51975980750', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #123: PR  (SD1025 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1025' <> '' AND num_documento = N'SD1025')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1025', N'PR', NULL,
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #124: Saúl Carrasco (SD1026 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1026' <> '' AND num_documento = N'SD1026')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1026', N'Saúl', N'Carrasco',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ - Asistió',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #125: Luis Liendo (SD1027 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1027' <> '' AND num_documento = N'SD1027')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1027', N'Luis', N'Liendo',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #126: Maricarmen  (SD1028 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1028' <> '' AND num_documento = N'SD1028')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1028', N'Maricarmen', NULL,
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: Enviado',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #127: Cynthia Álvarez Calderón (SD1029 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1029' <> '' AND num_documento = N'SD1029')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1029', N'Cynthia', N'Álvarez Calderón',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #128: ALIADOS  (SD1030 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1030' <> '' AND num_documento = N'SD1030')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1030', N'ALIADOS', NULL,
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #129: Rossmary Pérez (SD1031 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1031' <> '' AND num_documento = N'SD1031')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1031', N'Rossmary', N'Pérez',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #130: Paul Calderón de la Barca (SD1032 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1032' <> '' AND num_documento = N'SD1032')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1032', N'Paul Calderón', N'de la Barca',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #131: Nicole Juscamaita (SD1033 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1033' <> '' AND num_documento = N'SD1033')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1033', N'Nicole', N'Juscamaita',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #132: Eduardo Wieland (SD1034 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1034' <> '' AND num_documento = N'SD1034')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1034', N'Eduardo', N'Wieland',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #133: Laura Garay (SD1035 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1035' <> '' AND num_documento = N'SD1035')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1035', N'Laura', N'Garay',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #134: Noelia Mogollón (SD1036 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1036' <> '' AND num_documento = N'SD1036')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1036', N'Noelia', N'Mogollón',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #135: Carlos Amorós (SD1037 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1037' <> '' AND num_documento = N'SD1037')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1037', N'Carlos', N'Amorós',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #136: Luciana Marca (SD1038 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1038' <> '' AND num_documento = N'SD1038')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1038', N'Luciana', N'Marca',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #137: Lilia Limón (SD1039 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1039' <> '' AND num_documento = N'SD1039')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1039', N'Lilia', N'Limón',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #138: Aurea  (SD1040 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1040' <> '' AND num_documento = N'SD1040')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1040', N'Aurea', NULL,
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #139: Alexis  (SD1041 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1041' <> '' AND num_documento = N'SD1041')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1041', N'Alexis', NULL,
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #140: Almendra  (SD1042 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1042' <> '' AND num_documento = N'SD1042')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1042', N'Almendra', NULL,
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #141: Pablo  (SD1043 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1043' <> '' AND num_documento = N'SD1043')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1043', N'Pablo', NULL,
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #142: Renzo  (SD1044 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1044' <> '' AND num_documento = N'SD1044')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1044', N'Renzo', NULL,
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #143: Lady  (SD1045 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1045' <> '' AND num_documento = N'SD1045')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1045', N'Lady', NULL,
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'INAUGURACION-MAYO-2026',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Inauguración Showroom Mayo 2026. Estado: CONFIRMÓ',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #144: Frans Cárdenas Castro (73506734 - 51991698135)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'73506734' <> '' AND num_documento = N'73506734')
              OR (N'51991698135' <> '' AND (celular = N'51991698135' OR RIGHT(celular, 9) = '991698135'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'73506734', N'Frans', N'Cárdenas Castro',
            NULL, NULL, N'51991698135', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #145: Sebastian Aaron Vega Ramirez (73974616 - 51950157295)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'73974616' <> '' AND num_documento = N'73974616')
              OR (N'51950157295' <> '' AND (celular = N'51950157295' OR RIGHT(celular, 9) = '950157295'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'73974616', N'Sebastian Aaron', N'Vega Ramirez',
            NULL, NULL, N'51950157295', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #146: Facundo Thomas Cusi Mayuri (72506118 - 51901663130)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72506118' <> '' AND num_documento = N'72506118')
              OR (N'51901663130' <> '' AND (celular = N'51901663130' OR RIGHT(celular, 9) = '901663130'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72506118', N'Facundo Thomas', N'Cusi Mayuri',
            NULL, NULL, N'51901663130', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #147: Milagros Nicoll Mogollon Lamas (72319860 - 51990650813)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72319860' <> '' AND num_documento = N'72319860')
              OR (N'51990650813' <> '' AND (celular = N'51990650813' OR RIGHT(celular, 9) = '990650813'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72319860', N'Milagros Nicoll', N'Mogollon Lamas',
            NULL, NULL, N'51990650813', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #148: Gabriela Meza (72400464 - 51945608994)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72400464' <> '' AND num_documento = N'72400464')
              OR (N'51945608994' <> '' AND (celular = N'51945608994' OR RIGHT(celular, 9) = '945608994'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72400464', N'Gabriela', N'Meza',
            NULL, NULL, N'51945608994', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #149: Luz thalia Guevara Silva (70160989 - 51984266934)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'70160989' <> '' AND num_documento = N'70160989')
              OR (N'51984266934' <> '' AND (celular = N'51984266934' OR RIGHT(celular, 9) = '984266934'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'70160989', N'Luz thalia', N'Guevara Silva',
            NULL, NULL, N'51984266934', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #150: Katherine Inoñan Monge (70216389 - 5195505540)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'70216389' <> '' AND num_documento = N'70216389')
              OR (N'5195505540' <> '' AND (celular = N'5195505540' OR RIGHT(celular, 9) = '195505540'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'70216389', N'Katherine', N'Inoñan Monge',
            NULL, NULL, N'5195505540', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #151: Diana Pinedo (72413646 - 51942856396)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72413646' <> '' AND num_documento = N'72413646')
              OR (N'51942856396' <> '' AND (celular = N'51942856396' OR RIGHT(celular, 9) = '942856396'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72413646', N'Diana', N'Pinedo',
            NULL, NULL, N'51942856396', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #152: Rosario Bernilla (73995062 - 51982336758)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'73995062' <> '' AND num_documento = N'73995062')
              OR (N'51982336758' <> '' AND (celular = N'51982336758' OR RIGHT(celular, 9) = '982336758'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'73995062', N'Rosario', N'Bernilla',
            NULL, NULL, N'51982336758', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #153: Valeria Almendra Cabrera Melo (71618189 - 51934495531)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'71618189' <> '' AND num_documento = N'71618189')
              OR (N'51934495531' <> '' AND (celular = N'51934495531' OR RIGHT(celular, 9) = '934495531'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'71618189', N'Valeria Almendra', N'Cabrera Melo',
            NULL, NULL, N'51934495531', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #154: Leslie Medina Avalos (44468197 - 51920142738)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'44468197' <> '' AND num_documento = N'44468197')
              OR (N'51920142738' <> '' AND (celular = N'51920142738' OR RIGHT(celular, 9) = '920142738'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'44468197', N'Leslie', N'Medina Avalos',
            N'LeslieVanessaDesigner', NULL, N'51920142738', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA | Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: LeslieVanessaDesigner | Taller: Nuevos escenarios para el Diseño. Empresa: Leslie Medina',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #155: Sonia Villazon Ubillus (73257523 - 51937420720)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'73257523' <> '' AND num_documento = N'73257523')
              OR (N'51937420720' <> '' AND (celular = N'51937420720' OR RIGHT(celular, 9) = '937420720'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'73257523', N'Sonia', N'Villazon Ubillus',
            N'VILLAZON UBILLUS SONIA', NULL, N'51937420720', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CONVERTIDO_CLIENTE',
            39964, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #156: Priscylla Carrion (76824556 - 51942080813)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'76824556' <> '' AND num_documento = N'76824556')
              OR (N'51942080813' <> '' AND (celular = N'51942080813' OR RIGHT(celular, 9) = '942080813'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'76824556', N'Priscylla', N'Carrion',
            NULL, NULL, N'51942080813', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #157: Daniela Valerie Rodriguez Rosales (72721447 - 51955016600)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72721447' <> '' AND num_documento = N'72721447')
              OR (N'51955016600' <> '' AND (celular = N'51955016600' OR RIGHT(celular, 9) = '955016600'))
              OR (N'danielarod561@gmail.com' <> '' AND LOWER(correo) = N'danielarod561@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72721447', N'Daniela Valerie', N'Rodriguez Rosales',
            NULL, NULL, N'51955016600', NULL, N'danielarod561@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            N'Los Olivos-Lima-Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA | Crea Studio - Arq. Barbara Biglieri. Registrado: 6/10/26 21:02 | Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #158: Kristell Alexandra Montalvo Rijalva (75127192 - 51914076611)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'75127192' <> '' AND num_documento = N'75127192')
              OR (N'51914076611' <> '' AND (celular = N'51914076611' OR RIGHT(celular, 9) = '914076611'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'75127192', N'Kristell Alexandra', N'Montalvo Rijalva',
            NULL, NULL, N'51914076611', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #159: Yasmin vitanzo (72854226 - 51959597585)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72854226' <> '' AND num_documento = N'72854226')
              OR (N'51959597585' <> '' AND (celular = N'51959597585' OR RIGHT(celular, 9) = '959597585'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72854226', N'Yasmin', N'vitanzo',
            NULL, NULL, N'51959597585', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #160: Fernando Salas (71702083 - 51966926577)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'71702083' <> '' AND num_documento = N'71702083')
              OR (N'51966926577' <> '' AND (celular = N'51966926577' OR RIGHT(celular, 9) = '966926577'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'71702083', N'Fernando', N'Salas',
            N'Fernando. creativedesigner', NULL, N'51966926577', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA | Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Fernando. creativedesigner',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #161: Adrián Bernal (77821036 - 51983815169)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'77821036' <> '' AND num_documento = N'77821036')
              OR (N'51983815169' <> '' AND (celular = N'51983815169' OR RIGHT(celular, 9) = '983815169'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'77821036', N'Adrián', N'Bernal',
            N'Cubodec', NULL, N'51983815169', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA | Taller: Nuevos escenarios para el Diseño. Empresa: Cubodec',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #162: Marcela Padilla (77049992 - 51956651898)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'77049992' <> '' AND num_documento = N'77049992')
              OR (N'51956651898' <> '' AND (celular = N'51956651898' OR RIGHT(celular, 9) = '956651898'))
              OR (N'arq.mpadilla@outlook.com' <> '' AND LOWER(correo) = N'arq.mpadilla@outlook.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'77049992', N'Marcela', N'Padilla',
            N'Cubodec studio', NULL, N'51956651898', NULL, N'arq.mpadilla@outlook.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            N'Lima, Lima, Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA | Taller Presencial Modo Obra | Taller: Nuevos escenarios para el Diseño. Empresa: Cubodec studio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #163: Ángela Yuleisy Leiva Cabello (71526260 - 51937032262)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'71526260' <> '' AND num_documento = N'71526260')
              OR (N'51937032262' <> '' AND (celular = N'51937032262' OR RIGHT(celular, 9) = '937032262'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'71526260', N'Ángela Yuleisy', N'Leiva Cabello',
            N'UPN', NULL, N'51937032262', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA | Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: UPN',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #164: Fiorela Alexandra Conza Paulino (72734034 - 51942877585)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72734034' <> '' AND num_documento = N'72734034')
              OR (N'51942877585' <> '' AND (celular = N'51942877585' OR RIGHT(celular, 9) = '942877585'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72734034', N'Fiorela Alexandra', N'Conza Paulino',
            NULL, NULL, N'51942877585', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #165: Lucero Nicole López Lavalle Valladares (72299364 - 51992878039)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72299364' <> '' AND num_documento = N'72299364')
              OR (N'51992878039' <> '' AND (celular = N'51992878039' OR RIGHT(celular, 9) = '992878039'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72299364', N'Lucero Nicole', N'López Lavalle Valladares',
            NULL, NULL, N'51992878039', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #166: Diana Gabriela Bravo Castillo (60941685 - 51900518281)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'60941685' <> '' AND num_documento = N'60941685')
              OR (N'51900518281' <> '' AND (celular = N'51900518281' OR RIGHT(celular, 9) = '900518281'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'60941685', N'Diana Gabriela', N'Bravo Castillo',
            NULL, NULL, N'51900518281', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'BYS-NS-IA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Inscrito Presencial: Posicionamiento en la era de la IA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #167: Darlene Helga Rojas Simón (72619640 - 51997903620)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72619640' <> '' AND num_documento = N'72619640')
              OR (N'51997903620' <> '' AND (celular = N'51997903620' OR RIGHT(celular, 9) = '997903620'))
              OR (N'darlyn20rojas@gmail.com' <> '' AND LOWER(correo) = N'darlyn20rojas@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72619640', N'Darlene Helga', N'Rojas Simón',
            NULL, NULL, N'51997903620', NULL, N'darlyn20rojas@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'Lima, El Agustino', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 5/26/26 10:47',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #168: Carla Cochachi Ore (71693672 - 51946161303)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'71693672' <> '' AND num_documento = N'71693672')
              OR (N'51946161303' <> '' AND (celular = N'51946161303' OR RIGHT(celular, 9) = '946161303'))
              OR (N'carlacor6@gmail.com' <> '' AND LOWER(correo) = N'carlacor6@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'71693672', N'Carla', N'Cochachi Ore',
            N'Estudio Tinkuy', NULL, N'51946161303', NULL, N'carlacor6@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Cliente Final', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'Lima,lima,lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 5/26/26 13:23 | Lista Final Workshop Sábado 18 | Taller Presencial Modo Obra | Taller: El Visual del futuro. Empresa: Estudio Tinkuy',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #169: Romina Xiomara de la Torre Valderrama (71012482 - 51902083083)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'71012482' <> '' AND num_documento = N'71012482')
              OR (N'51902083083' <> '' AND (celular = N'51902083083' OR RIGHT(celular, 9) = '902083083'))
              OR (N'rominexx.mayo2002@gmail.com' <> '' AND LOWER(correo) = N'rominexx.mayo2002@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'71012482', N'Romina Xiomara', N'de la Torre Valderrama',
            N'NORTCONS', NULL, N'51902083083', NULL, N'rominexx.mayo2002@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'SJL, Lima, Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 5/26/26 13:28 | Lista Final Workshop Sábado 18 | Taller Presencial Modo Obra | Taller: El Visual del futuro. Empresa: NORTCONS',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #170: Regina Olortegui Huaman (74154437 - 51993284983)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'74154437' <> '' AND num_documento = N'74154437')
              OR (N'51993284983' <> '' AND (celular = N'51993284983' OR RIGHT(celular, 9) = '993284983'))
              OR (N'regi.olortegui@gmail.com' <> '' AND LOWER(correo) = N'regi.olortegui@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'74154437', N'Regina', N'Olortegui Huaman',
            NULL, NULL, N'51993284983', NULL, N'regi.olortegui@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Cliente Final', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'Callao, callao, callao', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 5/28/26 17:50',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #171: Luis Alberto Huaman Aburto (75326040 - 51914954424)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'75326040' <> '' AND num_documento = N'75326040')
              OR (N'51914954424' <> '' AND (celular = N'51914954424' OR RIGHT(celular, 9) = '914954424'))
              OR (N'lui4766@gmail.com' <> '' AND LOWER(correo) = N'lui4766@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'75326040', N'Luis Alberto', N'Huaman Aburto',
            NULL, NULL, N'51914954424', NULL, N'lui4766@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 5/29/26 11:48',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #172: Jackqueline Obispo Nicho (71464562 - 51952873593)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'71464562' <> '' AND num_documento = N'71464562')
              OR (N'51952873593' <> '' AND (celular = N'51952873593' OR RIGHT(celular, 9) = '952873593'))
              OR (N'obispoj11798@gmail.com' <> '' AND LOWER(correo) = N'obispoj11798@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'71464562', N'Jackqueline', N'Obispo Nicho',
            N'Terzé Studio', NULL, N'51952873593', NULL, N'obispoj11798@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'Cercado de Lima, Lima, Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 5/29/26 21:48 | Taller: El Visual del futuro. Empresa: Terzé Studio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #173: Debora Antonella Passano Valencia (77685195 - 51920430536)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'77685195' <> '' AND num_documento = N'77685195')
              OR (N'51920430536' <> '' AND (celular = N'51920430536' OR RIGHT(celular, 9) = '920430536'))
              OR (N'debpassanov@gmail.com' <> '' AND LOWER(correo) = N'debpassanov@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'77685195', N'Debora Antonella', N'Passano Valencia',
            NULL, NULL, N'51920430536', NULL, N'debpassanov@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Cliente Final', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'VMT , Lima , Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 5/30/26 13:11',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #174: Kattia García (10587005 - 51992714179)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'10587005' <> '' AND num_documento = N'10587005')
              OR (N'51992714179' <> '' AND (celular = N'51992714179' OR RIGHT(celular, 9) = '992714179'))
              OR (N'kgarcia@gardek.com.pe' <> '' AND LOWER(correo) = N'kgarcia@gardek.com.pe')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'10587005', N'Kattia', N'García',
            NULL, NULL, N'51992714179', NULL, N'kgarcia@gardek.com.pe',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'Jesús María- lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 5/31/26 8:43',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #175: Cinthya Yolanda Villalobos Rivasplata (44119751 - 51970565737)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'44119751' <> '' AND num_documento = N'44119751')
              OR (N'51970565737' <> '' AND (celular = N'51970565737' OR RIGHT(celular, 9) = '970565737'))
              OR (N'cinthyarivasplata@hotmail.com' <> '' AND LOWER(correo) = N'cinthyarivasplata@hotmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'44119751', N'Cinthya Yolanda', N'Villalobos Rivasplata',
            NULL, NULL, N'51970565737', NULL, N'cinthyarivasplata@hotmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Cliente Final', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'San Miguel, Lima, Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 5/31/26 13:27',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #176: Cristy Selene Ipanaque Quinte (72940755 - 51922192283)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72940755' <> '' AND num_documento = N'72940755')
              OR (N'51922192283' <> '' AND (celular = N'51922192283' OR RIGHT(celular, 9) = '922192283'))
              OR (N'cristyipanaqueq@gmail.com' <> '' AND LOWER(correo) = N'cristyipanaqueq@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72940755', N'Cristy Selene', N'Ipanaque Quinte',
            NULL, NULL, N'51922192283', NULL, N'cristyipanaqueq@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'Huaral - Huaral - Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 6/1/26 12:19',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #177: Helena del Pilar De La Cruz Ventura (71318310 - 51937523232)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'71318310' <> '' AND num_documento = N'71318310')
              OR (N'51937523232' <> '' AND (celular = N'51937523232' OR RIGHT(celular, 9) = '937523232'))
              OR (N'pilardelacruzventura@gmail.com' <> '' AND LOWER(correo) = N'pilardelacruzventura@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'71318310', N'Helena del', N'Pilar De La Cruz Ventura',
            NULL, NULL, N'51937523232', NULL, N'pilardelacruzventura@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'Trujillo', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 6/1/26 13:18',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #178: karin rojas meggo (09871708 - 51992646735)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'09871708' <> '' AND num_documento = N'09871708')
              OR (N'51992646735' <> '' AND (celular = N'51992646735' OR RIGHT(celular, 9) = '992646735'))
              OR (N'karinhan12@gmail.com' <> '' AND LOWER(correo) = N'karinhan12@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'09871708', N'karin', N'rojas meggo',
            NULL, NULL, N'51992646735', NULL, N'karinhan12@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 6/3/26 11:57',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #179: María del Pilar Buleje Orihuela (43459416 - 51986983152)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'43459416' <> '' AND num_documento = N'43459416')
              OR (N'51986983152' <> '' AND (celular = N'51986983152' OR RIGHT(celular, 9) = '986983152'))
              OR (N'pilarbuleje@gmail.com' <> '' AND LOWER(correo) = N'pilarbuleje@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'43459416', N'María del', N'Pilar Buleje Orihuela',
            NULL, NULL, N'51986983152', NULL, N'pilarbuleje@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'San Isidro, Lima, Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 6/3/26 12:22',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #180: Carmen Esperanza Enero Castro (40972647 - 51966615381)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'40972647' <> '' AND num_documento = N'40972647')
              OR (N'51966615381' <> '' AND (celular = N'51966615381' OR RIGHT(celular, 9) = '966615381'))
              OR (N'frutasdeliveryzambrano@hotmail.com' <> '' AND LOWER(correo) = N'frutasdeliveryzambrano@hotmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'40972647', N'Carmen Esperanza', N'Enero Castro',
            NULL, NULL, N'51966615381', NULL, N'frutasdeliveryzambrano@hotmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'Puente piedra - Lima - Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 6/7/26 10:28',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #181: Patricia Ramos (09674482 - 51934374520)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'09674482' <> '' AND num_documento = N'09674482')
              OR (N'51934374520' <> '' AND (celular = N'51934374520' OR RIGHT(celular, 9) = '934374520'))
              OR (N'patriciavrperotti@gmail.com' <> '' AND LOWER(correo) = N'patriciavrperotti@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'09674482', N'Patricia', N'Ramos',
            NULL, NULL, N'51934374520', NULL, N'patriciavrperotti@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 6/7/26 11:13',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #182: Camila Brigitte Dávila Obregón (73966073 - 51971681691)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'73966073' <> '' AND num_documento = N'73966073')
              OR (N'51971681691' <> '' AND (celular = N'51971681691' OR RIGHT(celular, 9) = '971681691'))
              OR (N'camilacorreo10@gmail.com' <> '' AND LOWER(correo) = N'camilacorreo10@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'73966073', N'Camila Brigitte', N'Dávila Obregón',
            N'Nortcons', NULL, N'51971681691', NULL, N'camilacorreo10@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'CREASTUDIO-BBIGLIERI',
            N'LIMA', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Crea Studio - Arq. Barbara Biglieri. Registrado: 6/9/26 10:02 | Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Nortcons',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #183: Andrea Victorio (74631687 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'74631687' <> '' AND num_documento = N'74631687')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'74631687', N'Andrea', N'Victorio',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #184: Cielo Parián Gallegos (SD947389395 - 51947389395)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD947389395' <> '' AND num_documento = N'SD947389395')
              OR (N'51947389395' <> '' AND (celular = N'51947389395' OR RIGHT(celular, 9) = '947389395'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD947389395', N'Cielo', N'Parián Gallegos',
            NULL, NULL, N'51947389395', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #185: Claudia Zoila Bertolero Herrera (SD969331464 - 51969331464)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD969331464' <> '' AND num_documento = N'SD969331464')
              OR (N'51969331464' <> '' AND (celular = N'51969331464' OR RIGHT(celular, 9) = '969331464'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD969331464', N'Claudia Zoila', N'Bertolero Herrera',
            N'Empresa', N'Empresa', N'51969331464', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Prospección', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Empresa',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #186: Daniel Carlo Farfan Paredes (SD937657580 - 51937657580)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD937657580' <> '' AND num_documento = N'SD937657580')
              OR (N'51937657580' <> '' AND (celular = N'51937657580' OR RIGHT(celular, 9) = '937657580'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD937657580', N'Daniel Carlo', N'Farfan Paredes',
            N'La octava planta', N'La octava planta', N'51937657580', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: La octava planta',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #187: Diana Elescano Castillo (SD956031417 - 51956031417)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD956031417' <> '' AND num_documento = N'SD956031417')
              OR (N'51956031417' <> '' AND (celular = N'51956031417' OR RIGHT(celular, 9) = '956031417'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD956031417', N'Diana', N'Elescano Castillo',
            N'Diseño de Interiores', N'Diseño de Interiores', N'51956031417', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Diseño de Interiores',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #188: Flor Sarmiento (SD989686792 - 51989686792)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD989686792' <> '' AND num_documento = N'SD989686792')
              OR (N'51989686792' <> '' AND (celular = N'51989686792' OR RIGHT(celular, 9) = '989686792'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD989686792', N'Flor', N'Sarmiento',
            N'FMI interiores', N'FMI interiores', N'51989686792', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: FMI interiores',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #189: Giuliana chupica marzano (SD945992485 - 51945992485)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD945992485' <> '' AND num_documento = N'SD945992485')
              OR (N'51945992485' <> '' AND (celular = N'51945992485' OR RIGHT(celular, 9) = '945992485'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD945992485', N'Giuliana', N'chupica marzano',
            N'Empresa y estudio', N'Empresa y estudio', N'51945992485', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Empresa y estudio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #190: Greisy Gavidia Diaz (SD969075682 - 51969075682)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD969075682' <> '' AND num_documento = N'SD969075682')
              OR (N'51969075682' <> '' AND (celular = N'51969075682' OR RIGHT(celular, 9) = '969075682'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD969075682', N'Greisy', N'Gavidia Diaz',
            N'Mirai / Arquitectura & Construcción', N'Mirai / Arquitectura & Construcción', N'51969075682', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Mirai / Arquitectura & Construcción',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #191: Harold silva (SD961211993 - 51961211993)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD961211993' <> '' AND num_documento = N'SD961211993')
              OR (N'51961211993' <> '' AND (celular = N'51961211993' OR RIGHT(celular, 9) = '961211993'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD961211993', N'Harold', N'silva',
            N'Estudio', N'Estudio', N'51961211993', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Estudio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #192: Ismael Augusto Bautista Molina (SD991579416 - 51991579416)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD991579416' <> '' AND num_documento = N'SD991579416')
              OR (N'51991579416' <> '' AND (celular = N'51991579416' OR RIGHT(celular, 9) = '991579416'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD991579416', N'Ismael Augusto', N'Bautista Molina',
            N'Rkrearchitects', N'Rkrearchitects', N'51991579416', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Rkrearchitects',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #193: Jacqueline Flor Arutaipe Vidal (SD965350293 - 51965350293)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD965350293' <> '' AND num_documento = N'SD965350293')
              OR (N'51965350293' <> '' AND (celular = N'51965350293' OR RIGHT(celular, 9) = '965350293'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD965350293', N'Jacqueline Flor', N'Arutaipe Vidal',
            N'Arqte Lima Estudio', N'Arqte Lima Estudio', N'51965350293', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Arqte Lima Estudio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #194: Jamir Efraim Sullón Sanchez (SD997885651 - 51997885651)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD997885651' <> '' AND num_documento = N'SD997885651')
              OR (N'51997885651' <> '' AND (celular = N'51997885651' OR RIGHT(celular, 9) = '997885651'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD997885651', N'Jamir Efraim', N'Sullón Sanchez',
            N'Empresa Kusarq', N'Empresa Kusarq', N'51997885651', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Empresa Kusarq',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #195: Jazmín Mallcco Rosales (SD950763904 - 51950763904)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD950763904' <> '' AND num_documento = N'SD950763904')
              OR (N'51950763904' <> '' AND (celular = N'51950763904' OR RIGHT(celular, 9) = '950763904'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD950763904', N'Jazmín', N'Mallcco Rosales',
            N'JM Diseño Interior', N'JM Diseño Interior', N'51950763904', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: JM Diseño Interior | Taller: El Visual del futuro. Empresa: JM Diseño Interior',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #196: Jeanette Tejada (SD991346303 - 51991346303)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD991346303' <> '' AND num_documento = N'SD991346303')
              OR (N'51991346303' <> '' AND (celular = N'51991346303' OR RIGHT(celular, 9) = '991346303'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD991346303', N'Jeanette', N'Tejada',
            N'Independiente', N'Independiente', N'51991346303', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Independiente',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #197: Jessica Fernandez Espinoza (SD962201977 - 51962201977)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD962201977' <> '' AND num_documento = N'SD962201977')
              OR (N'51962201977' <> '' AND (celular = N'51962201977' OR RIGHT(celular, 9) = '962201977'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD962201977', N'Jessica', N'Fernandez Espinoza',
            N'Independiente', N'Independiente', N'51962201977', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Independiente',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #198: Karla Flores (SD990538310 - 51990538310)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD990538310' <> '' AND num_documento = N'SD990538310')
              OR (N'51990538310' <> '' AND (celular = N'51990538310' OR RIGHT(celular, 9) = '990538310'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD990538310', N'Karla', N'Flores',
            N'Kapah', N'Kapah', N'51990538310', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Kapah',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #199: Katia maguiña (SD922578286 - 51922578286)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD922578286' <> '' AND num_documento = N'SD922578286')
              OR (N'51922578286' <> '' AND (celular = N'51922578286' OR RIGHT(celular, 9) = '922578286'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD922578286', N'Katia', N'maguiña',
            NULL, NULL, N'51922578286', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: | Workshop: Casa de playa de lujo 2027. Empresa:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #200: Laleshka vargas (SD956247708 - 51956247708)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD956247708' <> '' AND num_documento = N'SD956247708')
              OR (N'51956247708' <> '' AND (celular = N'51956247708' OR RIGHT(celular, 9) = '956247708'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD956247708', N'Laleshka', N'vargas',
            N'LVG INTERIOR STUDIO', N'LVG INTERIOR STUDIO', N'51956247708', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: LVG INTERIOR STUDIO',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #201: Lucero Pardo Mauricio (SD973587075 - 51973587075)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD973587075' <> '' AND num_documento = N'SD973587075')
              OR (N'51973587075' <> '' AND (celular = N'51973587075' OR RIGHT(celular, 9) = '973587075'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD973587075', N'Lucero', N'Pardo Mauricio',
            N'Lucero Pardo - Design Studio', N'Lucero Pardo - Design Studio', N'51973587075', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Lucero Pardo - Design Studio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #202: Lucia Alejandra Sanchez Verde (SD910434860 - 51910434860)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD910434860' <> '' AND num_documento = N'SD910434860')
              OR (N'51910434860' <> '' AND (celular = N'51910434860' OR RIGHT(celular, 9) = '910434860'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD910434860', N'Lucia Alejandra', N'Sanchez Verde',
            N'Universidad Privada del norte', N'Universidad Privada del norte', N'51910434860', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Universidad Privada del norte',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #203: Luis giancarlo jimenez sanchez (SD921433741 - 51921433741)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD921433741' <> '' AND num_documento = N'SD921433741')
              OR (N'51921433741' <> '' AND (celular = N'51921433741' OR RIGHT(celular, 9) = '921433741'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD921433741', N'Luis giancarlo', N'jimenez sanchez',
            N'Walon sport', N'Walon sport', N'51921433741', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Walon sport',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #204: María Fernanda Davalillo (SD959675598 - 51959675598)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD959675598' <> '' AND num_documento = N'SD959675598')
              OR (N'51959675598' <> '' AND (celular = N'51959675598' OR RIGHT(celular, 9) = '959675598'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD959675598', N'María', N'Fernanda Davalillo',
            N'RAMTAM servicios', N'RAMTAM servicios', N'51959675598', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: RAMTAM servicios',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #205: Mariangelica Vergara (SD915035692 - 51915035692)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD915035692' <> '' AND num_documento = N'SD915035692')
              OR (N'51915035692' <> '' AND (celular = N'51915035692' OR RIGHT(celular, 9) = '915035692'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD915035692', N'Mariangelica', N'Vergara',
            N'Empresa', N'Empresa', N'51915035692', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Empresa',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #206: Martha Gabriela Suarez Lana (76607984 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'76607984' <> '' AND num_documento = N'76607984')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'76607984', N'Martha Gabriela', N'Suarez Lana',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #207: Mateo Nicolas Robles Díaz (SD987383625 - 51987383625)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD987383625' <> '' AND num_documento = N'SD987383625')
              OR (N'51987383625' <> '' AND (celular = N'51987383625' OR RIGHT(celular, 9) = '987383625'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD987383625', N'Mateo Nicolas', N'Robles Díaz',
            N'UPC', N'UPC', N'51987383625', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Cliente Final', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: UPC',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #208: Melany Karolin Arroyo Soles (SD947105530 - 51947105530)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD947105530' <> '' AND num_documento = N'SD947105530')
              OR (N'51947105530' <> '' AND (celular = N'51947105530' OR RIGHT(celular, 9) = '947105530'))
              OR (N'melanymeg@gmail.com' <> '' AND LOWER(correo) = N'melanymeg@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD947105530', N'Melany Karolin', N'Arroyo Soles',
            N'Mantra Studio', N'Mantra Studio', N'51947105530', NULL, N'melanymeg@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Mantra Studio | Workshop Moodboard Junio (K. Retto, A. Hernández, A. Vásquez). Temas de interés: Paisajismo, mobiliario',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #209: Melissa Karoline Contreras Haumani (SD998937667 - 51998937667)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD998937667' <> '' AND num_documento = N'SD998937667')
              OR (N'51998937667' <> '' AND (celular = N'51998937667' OR RIGHT(celular, 9) = '998937667'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD998937667', N'Melissa Karoline', N'Contreras Haumani',
            N'Empresa', N'Empresa', N'51998937667', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Empresa',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #210: Melissa Ormeño Coplan (SD907316713 - 51907316713)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD907316713' <> '' AND num_documento = N'SD907316713')
              OR (N'51907316713' <> '' AND (celular = N'51907316713' OR RIGHT(celular, 9) = '907316713'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD907316713', N'Melissa', N'Ormeño Coplan',
            N'Hym', N'Hym', N'51907316713', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Hym',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #211: Patricia Beatriz Carbonell León (SD976885895 - 51976885895)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD976885895' <> '' AND num_documento = N'SD976885895')
              OR (N'51976885895' <> '' AND (celular = N'51976885895' OR RIGHT(celular, 9) = '976885895'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD976885895', N'Patricia Beatriz', N'Carbonell León',
            N'MM ligthing desing', N'MM ligthing desing', N'51976885895', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: MM ligthing desing',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #212: Roxana Ruth Zavaleta Del Águila (SD994122362 - 51994122362)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD994122362' <> '' AND num_documento = N'SD994122362')
              OR (N'51994122362' <> '' AND (celular = N'51994122362' OR RIGHT(celular, 9) = '994122362'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD994122362', N'Roxana Ruth', N'Zavaleta Del Águila',
            N'Routhz', N'Routhz', N'51994122362', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa: Routhz',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #213: Vanessa Fajardo Negrillo (SD997824221 - 51997824221)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD997824221' <> '' AND num_documento = N'SD997824221')
              OR (N'51997824221' <> '' AND (celular = N'51997824221' OR RIGHT(celular, 9) = '997824221'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD997824221', N'Vanessa', N'Fajardo Negrillo',
            NULL, NULL, N'51997824221', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-SAB-18',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Lista Final Workshop Sábado 18 | Taller: El Visual del futuro. Empresa:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #214: Shirley Cuadrado (SD1046 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1046' <> '' AND num_documento = N'SD1046')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1046', N'Shirley', N'Cuadrado',
            N'scai', N'scai', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #215: Xiomary Santos (SD1047 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1047' <> '' AND num_documento = N'SD1047')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1047', N'Xiomary', N'Santos',
            N'deconfort', N'deconfort', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #216: Denisse Henostroza (SD1048 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1048' <> '' AND num_documento = N'SD1048')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1048', N'Denisse', N'Henostroza',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #217: Claudia Herrera (SD1049 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1049' <> '' AND num_documento = N'SD1049')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1049', N'Claudia', N'Herrera',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #218: Diana Álvarez (SD1050 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1050' <> '' AND num_documento = N'SD1050')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1050', N'Diana', N'Álvarez',
            N'Binswager', N'Binswager', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #219: Cinthya Navarro (SD1051 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1051' <> '' AND num_documento = N'SD1051')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1051', N'Cinthya', N'Navarro',
            N'Binswager', N'Binswager', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #220: Sofía Silva (SD1052 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1052' <> '' AND num_documento = N'SD1052')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1052', N'Sofía', N'Silva',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #221: Claudia Allende (SD1053 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1053' <> '' AND num_documento = N'SD1053')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1053', N'Claudia', N'Allende',
            N'Stancia Arquitectos', N'Stancia Arquitectos', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #222: Gabriela Fajardo (SD1054 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1054' <> '' AND num_documento = N'SD1054')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1054', N'Gabriela', N'Fajardo',
            N'Stancia Arq', N'Stancia Arq', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: .',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #223: André Loy (SD1055 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1055' <> '' AND num_documento = N'SD1055')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1055', N'André', N'Loy',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #224: Cinthia Hofbauer (SD1056 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1056' <> '' AND num_documento = N'SD1056')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1056', N'Cinthia', N'Hofbauer',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: .',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #225: Mariale Venturo (SD1057 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1057' <> '' AND num_documento = N'SD1057')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1057', N'Mariale', N'Venturo',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #226: Ivanna Mauricci (SD1058 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1058' <> '' AND num_documento = N'SD1058')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1058', N'Ivanna', N'Mauricci',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #227: Lorena Haro (SD1059 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1059' <> '' AND num_documento = N'SD1059')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1059', N'Lorena', N'Haro',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #228: Andrés Rieckhof -Varkof (SD1060 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1060' <> '' AND num_documento = N'SD1060')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1060', N'Andrés', N'Rieckhof -Varkof',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #229: Gerardo Hernández - Varkof (SD1061 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1061' <> '' AND num_documento = N'SD1061')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1061', N'Gerardo Hernández', N'- Varkof',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #230: Mario Quenaya (SD1062 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1062' <> '' AND num_documento = N'SD1062')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1062', N'Mario', N'Quenaya',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #231: Erika Trujillo (SD991364144 - 51991364144)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD991364144' <> '' AND num_documento = N'SD991364144')
              OR (N'51991364144' <> '' AND (celular = N'51991364144' OR RIGHT(celular, 9) = '991364144'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD991364144', N'Erika', N'Trujillo',
            NULL, NULL, N'51991364144', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #232: Melina Callupe (SD980200024 - 51980200024)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD980200024' <> '' AND num_documento = N'SD980200024')
              OR (N'51980200024' <> '' AND (celular = N'51980200024' OR RIGHT(celular, 9) = '980200024'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD980200024', N'Melina', N'Callupe',
            NULL, NULL, N'51980200024', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #233: Daniel Quiñones - Doce (SD1063 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1063' <> '' AND num_documento = N'SD1063')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1063', N'Daniel Quiñones', N'- Doce',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #234:   (SD954710929 - 51954710929)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD954710929' <> '' AND num_documento = N'SD954710929')
              OR (N'51954710929' <> '' AND (celular = N'51954710929' OR RIGHT(celular, 9) = '954710929'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD954710929', NULL, NULL,
            N'Lusiana Guevara - Alma Studio', N'Lusiana Guevara - Alma Studio', N'51954710929', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #235: Arq. Bruno Ferreccio (SD1064 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1064' <> '' AND num_documento = N'SD1064')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1064', N'Arq.', N'Bruno Ferreccio',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #236: Arq. Román Fernández. (SD1065 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1065' <> '' AND num_documento = N'SD1065')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1065', N'Arq.', N'Román Fernández.',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo mañana). Muestras: .',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #237: Grecia Sáenz (SD1066 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1066' <> '' AND num_documento = N'SD1066')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1066', N'Grecia', N'Sáenz',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: .',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #238: Andrea Hernandez (SD1067 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1067' <> '' AND num_documento = N'SD1067')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1067', N'Andrea', N'Hernandez',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #239: Harumi kohatsu nuñez (SD1068 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1068' <> '' AND num_documento = N'SD1068')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1068', N'Harumi', N'kohatsu nuñez',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #240: Claudia Weis (SD1069 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1069' <> '' AND num_documento = N'SD1069')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1069', N'Claudia', N'Weis',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #241:   (SD1070 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1070' <> '' AND num_documento = N'SD1070')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1070', NULL, NULL,
            N'Contraste Arquitectura', N'Contraste Arquitectura', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #242: Yesenia Schulz (SD1071 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1071' <> '' AND num_documento = N'SD1071')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1071', N'Yesenia', N'Schulz',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #243: Katty Rondón (SD1072 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1072' <> '' AND num_documento = N'SD1072')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1072', N'Katty', N'Rondón',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #244: Camila Gos (SD1073 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1073' <> '' AND num_documento = N'SD1073')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1073', N'Camila', N'Gos',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #245: Jordi Puig (SD997919037 - 51997919037)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD997919037' <> '' AND num_documento = N'SD997919037')
              OR (N'51997919037' <> '' AND (celular = N'51997919037' OR RIGHT(celular, 9) = '997919037'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD997919037', N'Jordi', N'Puig',
            NULL, NULL, N'51997919037', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #246: Andrea Ruiz Caro (SD1074 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1074' <> '' AND num_documento = N'SD1074')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1074', N'Andrea', N'Ruiz Caro',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #247: Bryan Rojas (SD955949744 - 51955949744)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD955949744' <> '' AND num_documento = N'SD955949744')
              OR (N'51955949744' <> '' AND (celular = N'51955949744' OR RIGHT(celular, 9) = '955949744'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD955949744', N'Bryan', N'Rojas',
            NULL, NULL, N'51955949744', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #248: Pamela Salas (SD993507975 - 51993507975)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD993507975' <> '' AND num_documento = N'SD993507975')
              OR (N'51993507975' <> '' AND (celular = N'51993507975' OR RIGHT(celular, 9) = '993507975'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD993507975', N'Pamela', N'Salas',
            NULL, NULL, N'51993507975', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #249: Piero Corpancho (SD1075 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1075' <> '' AND num_documento = N'SD1075')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1075', N'Piero', N'Corpancho',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #250: Jean carlo (SD1076 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1076' <> '' AND num_documento = N'SD1076')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1076', N'Jean', N'carlo',
            N'Arena y gula', N'Arena y gula', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #251: Dayana nuñez (SD1077 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1077' <> '' AND num_documento = N'SD1077')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1077', N'Dayana', N'nuñez',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #252: Marcos Aguilar (SD1078 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1078' <> '' AND num_documento = N'SD1078')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1078', N'Marcos', N'Aguilar',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #253: Migue Ruiz (SD1079 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1079' <> '' AND num_documento = N'SD1079')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1079', N'Migue', N'Ruiz',
            N'Arquitectura +Q', N'Arquitectura +Q', NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'NUEVO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: .',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #254: Alejandra Ruiz (SD1080 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1080' <> '' AND num_documento = N'SD1080')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1080', N'Alejandra', N'Ruiz',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Dar muestra completa.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #255: Rafael Ruiz (SD1081 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1081' <> '' AND num_documento = N'SD1081')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1081', N'Rafael', N'Ruiz',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: .',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #256: Georgette Cárdenas (SD1082 - )
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD1082' <> '' AND num_documento = N'SD1082')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD1082', N'Georgette', N'Cárdenas',
            NULL, NULL, NULL, NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'MOODBOARD-KAINDL-LATAM',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Moodboard Sessions Kaindl Latam (Grupo tarde). Muestras: Si - añadir muestras.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #257: Ana Paula Kcomt Ruiz (70291332 - 51924039378)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'70291332' <> '' AND num_documento = N'70291332')
              OR (N'51924039378' <> '' AND (celular = N'51924039378' OR RIGHT(celular, 9) = '924039378'))
              OR (N'paula_10oct@hotmail.com' <> '' AND LOWER(correo) = N'paula_10oct@hotmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'70291332', N'Ana Paula', N'Kcomt Ruiz',
            NULL, NULL, N'51924039378', NULL, N'paula_10oct@hotmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Chepen', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #258: Ana Gabriela Kcomt Ruiz (70669551 - 51945366715)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'70669551' <> '' AND num_documento = N'70669551')
              OR (N'51945366715' <> '' AND (celular = N'51945366715' OR RIGHT(celular, 9) = '945366715'))
              OR (N'gabykcomt8@hotmail.con' <> '' AND LOWER(correo) = N'gabykcomt8@hotmail.con')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'70669551', N'Ana Gabriela', N'Kcomt Ruiz',
            NULL, NULL, N'51945366715', NULL, N'gabykcomt8@hotmail.con',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Chepen, Chepén, La Libertad', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #259: Carla Arlett Rosenthal Ojeda (73876243 - 51942559381)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'73876243' <> '' AND num_documento = N'73876243')
              OR (N'51942559381' <> '' AND (celular = N'51942559381' OR RIGHT(celular, 9) = '942559381'))
              OR (N'rosenthalcarla27@gmail.com' <> '' AND LOWER(correo) = N'rosenthalcarla27@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'73876243', N'Carla Arlett', N'Rosenthal Ojeda',
            NULL, NULL, N'51942559381', NULL, N'rosenthalcarla27@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #260: Alejandra Domenica Solorzano Salleres (75248825 - 51949512410)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'75248825' <> '' AND num_documento = N'75248825')
              OR (N'51949512410' <> '' AND (celular = N'51949512410' OR RIGHT(celular, 9) = '949512410'))
              OR (N'alesolo43@gmail.com' <> '' AND LOWER(correo) = N'alesolo43@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'75248825', N'Alejandra Domenica', N'Solorzano Salleres',
            NULL, NULL, N'51949512410', NULL, N'alesolo43@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Pueblo Libre, Lima, Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #261: Wendy Mendoza (72357367 - 51974017738)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72357367' <> '' AND num_documento = N'72357367')
              OR (N'51974017738' <> '' AND (celular = N'51974017738' OR RIGHT(celular, 9) = '974017738'))
              OR (N'wendymf.10@gmail.com' <> '' AND LOWER(correo) = N'wendymf.10@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72357367', N'Wendy', N'Mendoza',
            NULL, NULL, N'51974017738', NULL, N'wendymf.10@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'La victoria, Lima, lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #262: Yaneth Lucy Quispe Castro (74700620 - 51961204353)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'74700620' <> '' AND num_documento = N'74700620')
              OR (N'51961204353' <> '' AND (celular = N'51961204353' OR RIGHT(celular, 9) = '961204353'))
              OR (N'yanethquispecastro@gmail.com' <> '' AND LOWER(correo) = N'yanethquispecastro@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'74700620', N'Yaneth Lucy', N'Quispe Castro',
            N'QABA Diseño y Construcción SAC', NULL, N'51961204353', NULL, N'yanethquispecastro@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'San Juan de Miraflores, Lima, Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra | Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: QABA Diseño y Construcción SAC | Taller: Nuevos escenarios para el Diseño. Empresa: QABA Diseño y Construcción SAC',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #263: Estefany Torres Pascual (72927649 - 51973448913)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72927649' <> '' AND num_documento = N'72927649')
              OR (N'51973448913' <> '' AND (celular = N'51973448913' OR RIGHT(celular, 9) = '973448913'))
              OR (N'esteftorres.design@gmail.com' <> '' AND LOWER(correo) = N'esteftorres.design@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72927649', N'Estefany', N'Torres Pascual',
            N'estef.design', NULL, N'51973448913', NULL, N'esteftorres.design@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Santa Anita, lima ,lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra | Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: estef.design',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #264: María Grazia Mujica Cusquisiban (71724088 - 51949717249)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'71724088' <> '' AND num_documento = N'71724088')
              OR (N'51949717249' <> '' AND (celular = N'51949717249' OR RIGHT(celular, 9) = '949717249'))
              OR (N'mariamujica0416@gmail.com' <> '' AND LOWER(correo) = N'mariamujica0416@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'71724088', N'María Grazia', N'Mujica Cusquisiban',
            NULL, NULL, N'51949717249', NULL, N'mariamujica0416@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'La Molina, Lima, Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #265: Norma Giselle Huanca Santiago (72684322 - 51954129090)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72684322' <> '' AND num_documento = N'72684322')
              OR (N'51954129090' <> '' AND (celular = N'51954129090' OR RIGHT(celular, 9) = '954129090'))
              OR (N'gisellenorma21@gmail.com' <> '' AND LOWER(correo) = N'gisellenorma21@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72684322', N'Norma Giselle', N'Huanca Santiago',
            NULL, NULL, N'51954129090', NULL, N'gisellenorma21@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Ica', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #266: 12 GRACIELA ESTELA NOELI LEIVA BOCANEGRA45896025 Arquitecto TRUJILLO - LA LIBERTAD 12/08/1989 (SD903104297 - 51903104297)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD903104297' <> '' AND num_documento = N'SD903104297')
              OR (N'51903104297' <> '' AND (celular = N'51903104297' OR RIGHT(celular, 9) = '903104297'))
              OR (N'nleivab1208@gmail.com' <> '' AND LOWER(correo) = N'nleivab1208@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD903104297', N'12 GRACIELA', N'ESTELA NOELI LEIVA BOCANEGRA45896025 Arquitecto TRUJILLO - LA LIBERTAD 12/08/1989',
            N'a', N'a', N'51903104297', NULL, N'nleivab1208@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #267: Ana Maria Fernandez Castrillón (73248687 - 51922123374)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'73248687' <> '' AND num_documento = N'73248687')
              OR (N'51922123374' <> '' AND (celular = N'51922123374' OR RIGHT(celular, 9) = '922123374'))
              OR (N'afernandez.interiores@gmail.com' <> '' AND LOWER(correo) = N'afernandez.interiores@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'73248687', N'Ana Maria', N'Fernandez Castrillón',
            NULL, NULL, N'51922123374', NULL, N'afernandez.interiores@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #268: Jhomara yeslita espinoza lucano (76682725 - 51993817932)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'76682725' <> '' AND num_documento = N'76682725')
              OR (N'51993817932' <> '' AND (celular = N'51993817932' OR RIGHT(celular, 9) = '993817932'))
              OR (N'jhomara2405@gmail.com' <> '' AND LOWER(correo) = N'jhomara2405@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'76682725', N'Jhomara yeslita', N'espinoza lucano',
            NULL, NULL, N'51993817932', NULL, N'jhomara2405@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Trujillo, la libertad', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #269: Dayana Mireily Guerrero Rios (75993497 - 51997762429)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'75993497' <> '' AND num_documento = N'75993497')
              OR (N'51997762429' <> '' AND (celular = N'51997762429' OR RIGHT(celular, 9) = '997762429'))
              OR (N'wilton1823@gmail.com' <> '' AND LOWER(correo) = N'wilton1823@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'75993497', N'Dayana Mireily', N'Guerrero Rios',
            NULL, NULL, N'51997762429', NULL, N'wilton1823@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Victor larco herrera, Trujillo, la libertad', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #270: Yenifher Esperanza Casanova Espinola (75736697 - 51981584709)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'75736697' <> '' AND num_documento = N'75736697')
              OR (N'51981584709' <> '' AND (celular = N'51981584709' OR RIGHT(celular, 9) = '981584709'))
              OR (N'yenifher_07_28@hotmail.com' <> '' AND LOWER(correo) = N'yenifher_07_28@hotmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'75736697', N'Yenifher Esperanza', N'Casanova Espinola',
            NULL, NULL, N'51981584709', NULL, N'yenifher_07_28@hotmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Trujillo la libertad', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #271: Tania Stefani Rojas Grados (74580888 - 51913937031)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'74580888' <> '' AND num_documento = N'74580888')
              OR (N'51913937031' <> '' AND (celular = N'51913937031' OR RIGHT(celular, 9) = '913937031'))
              OR (N'tania.18802@gmail.com' <> '' AND LOWER(correo) = N'tania.18802@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'74580888', N'Tania Stefani', N'Rojas Grados',
            NULL, NULL, N'51913937031', NULL, N'tania.18802@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'La esperanza, Trujillo, la libertad', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #272: Maria Elizabeth Lazo Solís (46168204 - 51953582018)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'46168204' <> '' AND num_documento = N'46168204')
              OR (N'51953582018' <> '' AND (celular = N'51953582018' OR RIGHT(celular, 9) = '953582018'))
              OR (N'maelazo25@gmail.com' <> '' AND LOWER(correo) = N'maelazo25@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'46168204', N'Maria Elizabeth', N'Lazo Solís',
            NULL, NULL, N'51953582018', NULL, N'maelazo25@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #273: Sonia Cecilia Segura Olea (08142560 - 51923603531)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'08142560' <> '' AND num_documento = N'08142560')
              OR (N'51923603531' <> '' AND (celular = N'51923603531' OR RIGHT(celular, 9) = '923603531'))
              OR (N'ceciliasegura1972@gmail.com' <> '' AND LOWER(correo) = N'ceciliasegura1972@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'08142560', N'Sonia Cecilia', N'Segura Olea',
            NULL, NULL, N'51923603531', NULL, N'ceciliasegura1972@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #274: Angie Johana Reyes Medrano (48048032 - 51939472755)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'48048032' <> '' AND num_documento = N'48048032')
              OR (N'51939472755' <> '' AND (celular = N'51939472755' OR RIGHT(celular, 9) = '939472755'))
              OR (N'angie.joha16@gmail.com' <> '' AND LOWER(correo) = N'angie.joha16@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'48048032', N'Angie Johana', N'Reyes Medrano',
            NULL, NULL, N'51939472755', NULL, N'angie.joha16@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Breña, Lima, Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #275: GISEL LOURDES LA ROSA CERVANTES (09935683 - 51951193055)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'09935683' <> '' AND num_documento = N'09935683')
              OR (N'51951193055' <> '' AND (celular = N'51951193055' OR RIGHT(celular, 9) = '951193055'))
              OR (N'gisel.larosa.cervantes@gmail.com' <> '' AND LOWER(correo) = N'gisel.larosa.cervantes@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'09935683', N'GISEL LOURDES', N'LA ROSA CERVANTES',
            NULL, NULL, N'51951193055', NULL, N'gisel.larosa.cervantes@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'La Molina', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #276: Lizaura Natividad Moreno Paredes (44652675 - 51963955597)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'44652675' <> '' AND num_documento = N'44652675')
              OR (N'51963955597' <> '' AND (celular = N'51963955597' OR RIGHT(celular, 9) = '963955597'))
              OR (N'nakemy89@gmail.com' <> '' AND LOWER(correo) = N'nakemy89@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'44652675', N'Lizaura Natividad', N'Moreno Paredes',
            NULL, NULL, N'51963955597', NULL, N'nakemy89@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Trujillo, Trujillo, La Libertad', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #277: Michelle Xiomara Santisteban Vilca (70626483 - 51910438264)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'70626483' <> '' AND num_documento = N'70626483')
              OR (N'51910438264' <> '' AND (celular = N'51910438264' OR RIGHT(celular, 9) = '910438264'))
              OR (N'michelle.s.vilca@gmail.com' <> '' AND LOWER(correo) = N'michelle.s.vilca@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'70626483', N'Michelle Xiomara', N'Santisteban Vilca',
            NULL, NULL, N'51910438264', NULL, N'michelle.s.vilca@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Lima', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #278: Diana Sanchez (72696093 - 51925022850)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'72696093' <> '' AND num_documento = N'72696093')
              OR (N'51925022850' <> '' AND (celular = N'51925022850' OR RIGHT(celular, 9) = '925022850'))
              OR (N'disanchezmar@gmail.com' <> '' AND LOWER(correo) = N'disanchezmar@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'72696093', N'Diana', N'Sanchez',
            N'ISIL', NULL, N'51925022850', NULL, N'disanchezmar@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Formulario Capacitación', N'MODO-OBRA-PRESENCIAL',
            N'Miraflores', NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller Presencial Modo Obra | Workshop: Casa de playa de lujo 2027. Empresa: ISIL',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #279: Aylen Camila Ramirez Abanto (SD952799657 - 51952799657)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD952799657' <> '' AND num_documento = N'SD952799657')
              OR (N'51952799657' <> '' AND (celular = N'51952799657' OR RIGHT(celular, 9) = '952799657'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD952799657', N'Aylen Camila', N'Ramirez Abanto',
            N'By Aylen Ramirez', N'By Aylen Ramirez', N'51952799657', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: By Aylen Ramirez',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #280: Elizabeth vargas (SD996126689 - 51996126689)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD996126689' <> '' AND num_documento = N'SD996126689')
              OR (N'51996126689' <> '' AND (celular = N'51996126689' OR RIGHT(celular, 9) = '996126689'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD996126689', N'Elizabeth', N'vargas',
            N'Rys decor', N'Rys decor', N'51996126689', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Rys decor | Taller: Nuevos escenarios para el Diseño. Empresa: Rys decor',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #281: Dara Mirhella Mendoza Moscoso (SD970049870 - 51970049870)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD970049870' <> '' AND num_documento = N'SD970049870')
              OR (N'51970049870' <> '' AND (celular = N'51970049870' OR RIGHT(celular, 9) = '970049870'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD970049870', N'Dara Mirhella', N'Mendoza Moscoso',
            N'Alma Studio', N'Alma Studio', N'51970049870', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Alma Studio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #282: Mireya Soto Castañeda (SD922414928 - 51922414928)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD922414928' <> '' AND num_documento = N'SD922414928')
              OR (N'51922414928' <> '' AND (celular = N'51922414928' OR RIGHT(celular, 9) = '922414928'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD922414928', N'Mireya', N'Soto Castañeda',
            N'Freelance', N'Freelance', N'51922414928', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Freelance | Taller: Nuevos escenarios para el Diseño. Empresa: S&S desing Studio | Taller: Nuevos escenarios para el Diseño. Empresa: S&S Design Studio | Workshop: Casa de playa de lujo 2027. Empresa: S&S Design Studio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #283: Fiorella Sasha Silva Onofre (SD981412199 - 51981412199)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD981412199' <> '' AND num_documento = N'SD981412199')
              OR (N'51981412199' <> '' AND (celular = N'51981412199' OR RIGHT(celular, 9) = '981412199'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD981412199', N'Fiorella Sasha', N'Silva Onofre',
            N'Estudio', N'Estudio', N'51981412199', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Estudio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #284: Ana toshiko harumi camones calixtro (SD992524268 - 51992524268)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD992524268' <> '' AND num_documento = N'SD992524268')
              OR (N'51992524268' <> '' AND (celular = N'51992524268' OR RIGHT(celular, 9) = '992524268'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD992524268', N'Ana toshiko', N'harumi camones calixtro',
            N'Arlima sac', N'Arlima sac', N'51992524268', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Arlima sac',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #285: Lorena Salcedo (SD992688608 - 51992688608)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD992688608' <> '' AND num_documento = N'SD992688608')
              OR (N'51992688608' <> '' AND (celular = N'51992688608' OR RIGHT(celular, 9) = '992688608'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD992688608', N'Lorena', N'Salcedo',
            N'Diseñadora de interiores independiente', N'Diseñadora de interiores independiente', N'51992688608', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Diseñadora de interiores independiente',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #286: Vanessa Rivera (SD993865840 - 51993865840)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD993865840' <> '' AND num_documento = N'SD993865840')
              OR (N'51993865840' <> '' AND (celular = N'51993865840' OR RIGHT(celular, 9) = '993865840'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD993865840', N'Vanessa', N'Rivera',
            NULL, NULL, N'51993865840', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #287: Shirley Raquel Montalbán Montalván (SD942753385 - 51942753385)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD942753385' <> '' AND num_documento = N'SD942753385')
              OR (N'51942753385' <> '' AND (celular = N'51942753385' OR RIGHT(celular, 9) = '942753385'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD942753385', N'Shirley Raquel', N'Montalbán Montalván',
            N'Shiraq Studio', N'Shiraq Studio', N'51942753385', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Shiraq Studio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #288: José Ñahui (SD908699445 - 51908699445)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD908699445' <> '' AND num_documento = N'SD908699445')
              OR (N'51908699445' <> '' AND (celular = N'51908699445' OR RIGHT(celular, 9) = '908699445'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD908699445', N'José', N'Ñahui',
            N'Toulose lautrec', N'Toulose lautrec', N'51908699445', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Prospección', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Toulose lautrec',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #289: Gordillo Vargas Rosa María (SD946552879 - 51946552879)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD946552879' <> '' AND num_documento = N'SD946552879')
              OR (N'51946552879' <> '' AND (celular = N'51946552879' OR RIGHT(celular, 9) = '946552879'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD946552879', N'Gordillo Vargas', N'Rosa María',
            N'Particular', N'Particular', N'51946552879', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Particular',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #290: Ingrid Zadkia Becerra Rodríguez (SD955171068 - 51955171068)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD955171068' <> '' AND num_documento = N'SD955171068')
              OR (N'51955171068' <> '' AND (celular = N'51955171068' OR RIGHT(celular, 9) = '955171068'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD955171068', N'Ingrid Zadkia', N'Becerra Rodríguez',
            N'Ulima', N'Ulima', N'51955171068', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Ulima | Taller: Nuevos escenarios para el Diseño. Empresa: ULIMA',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #291: Zully Andrea Altamirano Yucra (SD922638856 - 51922638856)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD922638856' <> '' AND num_documento = N'SD922638856')
              OR (N'51922638856' <> '' AND (celular = N'51922638856' OR RIGHT(celular, 9) = '922638856'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD922638856', N'Zully Andrea', N'Altamirano Yucra',
            N'UPN', N'UPN', N'51922638856', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: UPN',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #292: Jessica Ingrid Sifuentes Vela (SD943916476 - 51943916476)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD943916476' <> '' AND num_documento = N'SD943916476')
              OR (N'51943916476' <> '' AND (celular = N'51943916476' OR RIGHT(celular, 9) = '943916476'))
              OR (N'ingridsifuentes472@gmail.com' <> '' AND LOWER(correo) = N'ingridsifuentes472@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD943916476', N'Jessica Ingrid', N'Sifuentes Vela',
            N'Indalia.arq', N'Indalia.arq', N'51943916476', NULL, N'ingridsifuentes472@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Indalia.arq | Workshop Moodboard Junio (K. Retto, A. Hernández, A. Vásquez). Temas de interés: Errores comunes en obra',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #293: Meliza Carol macedo heredia (SD970161717 - 51970161717)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD970161717' <> '' AND num_documento = N'SD970161717')
              OR (N'51970161717' <> '' AND (celular = N'51970161717' OR RIGHT(celular, 9) = '970161717'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD970161717', N'Meliza Carol', N'macedo heredia',
            N'MADECO', N'MADECO', N'51970161717', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: MADECO',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #294: Adriana Karen Custodio Gutiérrez (SD939282644 - 51939282644)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD939282644' <> '' AND num_documento = N'SD939282644')
              OR (N'51939282644' <> '' AND (celular = N'51939282644' OR RIGHT(celular, 9) = '939282644'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD939282644', N'Adriana Karen', N'Custodio Gutiérrez',
            N'Universidad Peruana de ciencias aplicadas', N'Universidad Peruana de ciencias aplicadas', N'51939282644', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Prospección', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Universidad Peruana de ciencias aplicadas | Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Universidad Peruana de Ciencias Aplicadas',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #295: Antuanet Miranda callupe (SD917068754 - 51917068754)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD917068754' <> '' AND num_documento = N'SD917068754')
              OR (N'51917068754' <> '' AND (celular = N'51917068754' OR RIGHT(celular, 9) = '917068754'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD917068754', N'Antuanet', N'Miranda callupe',
            N'Estudio- Universidad peruana de Ciencias aplicadas', N'Estudio- Universidad peruana de Ciencias aplicadas', N'51917068754', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Prospección', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Estudio- Universidad peruana de Ciencias aplicadas',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #296: Jadhe Yadhira Palomino Reyes (SD943203238 - 51943203238)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD943203238' <> '' AND num_documento = N'SD943203238')
              OR (N'51943203238' <> '' AND (celular = N'51943203238' OR RIGHT(celular, 9) = '943203238'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD943203238', N'Jadhe Yadhira', N'Palomino Reyes',
            N'R&T multifamily', N'R&T multifamily', N'51943203238', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: R&T multifamily',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #297: Vilma Chávez Riojas (SD985963076 - 51985963076)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD985963076' <> '' AND num_documento = N'SD985963076')
              OR (N'51985963076' <> '' AND (celular = N'51985963076' OR RIGHT(celular, 9) = '985963076'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD985963076', N'Vilma', N'Chávez Riojas',
            N'Costrucperu a&b sac', N'Costrucperu a&b sac', N'51985963076', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Costrucperu a&b sac',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #298: Matías Esteban Mallorca (SD936565633 - 51936565633)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD936565633' <> '' AND num_documento = N'SD936565633')
              OR (N'51936565633' <> '' AND (celular = N'51936565633' OR RIGHT(celular, 9) = '936565633'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD936565633', N'Matías', N'Esteban Mallorca',
            N'Estudiante de la carrera de diseño de interior', N'Estudiante de la carrera de diseño de interior', N'51936565633', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Estudiante de la carrera de diseño de interior | Taller: Nuevos escenarios para el Diseño. Empresa: estudiante de la carrera de diseño de interiores - SENCICO',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #299: Emily Sotelo (SD942405380 - 51942405380)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD942405380' <> '' AND num_documento = N'SD942405380')
              OR (N'51942405380' <> '' AND (celular = N'51942405380' OR RIGHT(celular, 9) = '942405380'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD942405380', N'Emily', N'Sotelo',
            N'UPC', N'UPC', N'51942405380', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Prospección', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: UPC',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #300: Armando Homar Rosales Alegre (SD907584031 - 51907584031)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD907584031' <> '' AND num_documento = N'SD907584031')
              OR (N'51907584031' <> '' AND (celular = N'51907584031' OR RIGHT(celular, 9) = '907584031'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD907584031', N'Armando Homar', N'Rosales Alegre',
            N'-', N'-', N'51907584031', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: -',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #301: Jennifer Seminario Medrano (SD995443049 - 51995443049)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD995443049' <> '' AND num_documento = N'SD995443049')
              OR (N'51995443049' <> '' AND (celular = N'51995443049' OR RIGHT(celular, 9) = '995443049'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD995443049', N'Jennifer', N'Seminario Medrano',
            N'Independiente', N'Independiente', N'51995443049', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Prospección', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Independiente | Taller: Nuevos escenarios para el Diseño. Empresa: Independiente',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #302: Fabiola Montoya (SD941551961 - 51941551961)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD941551961' <> '' AND num_documento = N'SD941551961')
              OR (N'51941551961' <> '' AND (celular = N'51941551961' OR RIGHT(celular, 9) = '941551961'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD941551961', N'Fabiola', N'Montoya',
            N'Montoya arq.', N'Montoya arq.', N'51941551961', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: Montoya arq.',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #303: María Inés Quispe Lévano (SD979383432 - 51979383432)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD979383432' <> '' AND num_documento = N'SD979383432')
              OR (N'51979383432' <> '' AND (celular = N'51979383432' OR RIGHT(celular, 9) = '979383432'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD979383432', N'María Inés', N'Quispe Lévano',
            N'MC estudio', N'MC estudio', N'51979383432', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-OFICINA-HOY',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: ¿Cómo diseñar la Oficina de hoy?. Empresa: MC estudio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #304: Alessia Torres Guevara (SD963829353 - 51963829353)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD963829353' <> '' AND num_documento = N'SD963829353')
              OR (N'51963829353' <> '' AND (celular = N'51963829353' OR RIGHT(celular, 9) = '963829353'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD963829353', N'Alessia', N'Torres Guevara',
            N'Alessia Torres interiorismo', N'Alessia Torres interiorismo', N'51963829353', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-VISUAL-FUTURO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: El Visual del futuro. Empresa: Alessia Torres interiorismo',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #305: Wendy Jannina Contreras Humani (SD975131301 - 51975131301)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD975131301' <> '' AND num_documento = N'SD975131301')
              OR (N'51975131301' <> '' AND (celular = N'51975131301' OR RIGHT(celular, 9) = '975131301'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD975131301', N'Wendy Jannina', N'Contreras Humani',
            N'Atelier Espace', N'Atelier Espace', N'51975131301', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-VISUAL-FUTURO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: El Visual del futuro. Empresa: Atelier Espace',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #306: Josemaria  (SD970891312 - 51970891312)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD970891312' <> '' AND num_documento = N'SD970891312')
              OR (N'51970891312' <> '' AND (celular = N'51970891312' OR RIGHT(celular, 9) = '970891312'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD970891312', N'Josemaria', NULL,
            N'San Ignacio de Loyola', N'San Ignacio de Loyola', N'51970891312', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-VISUAL-FUTURO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: El Visual del futuro. Empresa: San Ignacio de Loyola',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #307: Irene Garcia (SD973730372 - 51973730372)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD973730372' <> '' AND num_documento = N'SD973730372')
              OR (N'51973730372' <> '' AND (celular = N'51973730372' OR RIGHT(celular, 9) = '973730372'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD973730372', N'Irene', N'Garcia',
            NULL, NULL, N'51973730372', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-VISUAL-FUTURO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: El Visual del futuro. Empresa:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #308: Carlos vargas (SD997909277 - 51997909277)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD997909277' <> '' AND num_documento = N'SD997909277')
              OR (N'51997909277' <> '' AND (celular = N'51997909277' OR RIGHT(celular, 9) = '997909277'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD997909277', N'Carlos', N'vargas',
            N'LVG INTERIOR STUDIO', N'LVG INTERIOR STUDIO', N'51997909277', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-VISUAL-FUTURO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: El Visual del futuro. Empresa: LVG INTERIOR STUDIO',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #309: Giovanna Calderón Correa (SD912826377 - 51912826377)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD912826377' <> '' AND num_documento = N'SD912826377')
              OR (N'51912826377' <> '' AND (celular = N'51912826377' OR RIGHT(celular, 9) = '912826377'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD912826377', N'Giovanna', N'Calderón Correa',
            N'Gc diseño interior', N'Gc diseño interior', N'51912826377', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-VISUAL-FUTURO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: El Visual del futuro. Empresa: Gc diseño interior',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #310: Eliana Tovar Alvarado (SD912232918 - 51912232918)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD912232918' <> '' AND num_documento = N'SD912232918')
              OR (N'51912232918' <> '' AND (celular = N'51912232918' OR RIGHT(celular, 9) = '912232918'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD912232918', N'Eliana', N'Tovar Alvarado',
            N'Spacio31', N'Spacio31', N'51912232918', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-VISUAL-FUTURO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: El Visual del futuro. Empresa: Spacio31',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #311: Ingrid Inoñan (SD968333006 - 51968333006)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD968333006' <> '' AND num_documento = N'SD968333006')
              OR (N'51968333006' <> '' AND (celular = N'51968333006' OR RIGHT(celular, 9) = '968333006'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD968333006', N'Ingrid', N'Inoñan',
            N'Keastudio', N'Keastudio', N'51968333006', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-VISUAL-FUTURO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: El Visual del futuro. Empresa: Keastudio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #312: Lady Reategui Sobened (SD947722427 - 51947722427)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD947722427' <> '' AND num_documento = N'SD947722427')
              OR (N'51947722427' <> '' AND (celular = N'51947722427' OR RIGHT(celular, 9) = '947722427'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD947722427', N'Lady', N'Reategui Sobened',
            N'LARS.INTERIORISMO', N'LARS.INTERIORISMO', N'51947722427', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-ESCENARIOS-DISENO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: Nuevos escenarios para el Diseño. Empresa: LARS.INTERIORISMO',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #313: Katherine Cáceres (SD940133905 - 51940133905)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD940133905' <> '' AND num_documento = N'SD940133905')
              OR (N'51940133905' <> '' AND (celular = N'51940133905' OR RIGHT(celular, 9) = '940133905'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD940133905', N'Katherine', N'Cáceres',
            N'Katherine Cáceres - Arquitectura Interior', N'Katherine Cáceres - Arquitectura Interior', N'51940133905', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Prospección', N'TALLER-ESCENARIOS-DISENO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: Nuevos escenarios para el Diseño. Empresa: Katherine Cáceres - Arquitectura Interior',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #314: LESLIE PISCO CHUMBILE (SD933099802 - 51933099802)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD933099802' <> '' AND num_documento = N'SD933099802')
              OR (N'51933099802' <> '' AND (celular = N'51933099802' OR RIGHT(celular, 9) = '933099802'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD933099802', N'LESLIE', N'PISCO CHUMBILE',
            N'BAWAL DISEÑO Y CONSTRUCCION', N'BAWAL DISEÑO Y CONSTRUCCION', N'51933099802', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-ESCENARIOS-DISENO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: Nuevos escenarios para el Diseño. Empresa: BAWAL DISEÑO Y CONSTRUCCION',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #315: WALTER DAVILA ALARCON (SD963240325 - 51963240325)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD963240325' <> '' AND num_documento = N'SD963240325')
              OR (N'51963240325' <> '' AND (celular = N'51963240325' OR RIGHT(celular, 9) = '963240325'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD963240325', N'WALTER', N'DAVILA ALARCON',
            N'BAWAL DISEÑIO Y CONSTRUCCIÓN', N'BAWAL DISEÑIO Y CONSTRUCCIÓN', N'51963240325', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-ESCENARIOS-DISENO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: Nuevos escenarios para el Diseño. Empresa: BAWAL DISEÑIO Y CONSTRUCCIÓN',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #316: Mel Urquiaga Montes (SD943845942 - 51943845942)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD943845942' <> '' AND num_documento = N'SD943845942')
              OR (N'51943845942' <> '' AND (celular = N'51943845942' OR RIGHT(celular, 9) = '943845942'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD943845942', N'Mel', N'Urquiaga Montes',
            N'Mel Urquiaga Studio', N'Mel Urquiaga Studio', N'51943845942', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-ESCENARIOS-DISENO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: Nuevos escenarios para el Diseño. Empresa: Mel Urquiaga Studio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #317: Jamily Guerra (SD987818804 - 51987818804)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD987818804' <> '' AND num_documento = N'SD987818804')
              OR (N'51987818804' <> '' AND (celular = N'51987818804' OR RIGHT(celular, 9) = '987818804'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD987818804', N'Jamily', N'Guerra',
            N'Jamily Guerra Interiores', N'Jamily Guerra Interiores', N'51987818804', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-ESCENARIOS-DISENO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: Nuevos escenarios para el Diseño. Empresa: Jamily Guerra Interiores',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #318: Isabel Saori Luizar Felix (SD981347044 - 51981347044)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD981347044' <> '' AND num_documento = N'SD981347044')
              OR (N'51981347044' <> '' AND (celular = N'51981347044' OR RIGHT(celular, 9) = '981347044'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD981347044', N'Isabel Saori', N'Luizar Felix',
            N'Sencico', N'Sencico', N'51981347044', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-ESCENARIOS-DISENO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: Nuevos escenarios para el Diseño. Empresa: Sencico | Workshop: Casa de playa de lujo 2027. Empresa: Independiente',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #319: Jessenia Chaupijulca (SD906862326 - 51906862326)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD906862326' <> '' AND num_documento = N'SD906862326')
              OR (N'51906862326' <> '' AND (celular = N'51906862326' OR RIGHT(celular, 9) = '906862326'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD906862326', N'Jessenia', N'Chaupijulca',
            N'Estudio de arquitectura', N'Estudio de arquitectura', N'51906862326', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-ESCENARIOS-DISENO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: Nuevos escenarios para el Diseño. Empresa: Estudio de arquitectura',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #320: Deborah Bazalar (SD947529763 - 51947529763)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD947529763' <> '' AND num_documento = N'SD947529763')
              OR (N'51947529763' <> '' AND (celular = N'51947529763' OR RIGHT(celular, 9) = '947529763'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD947529763', N'Deborah', N'Bazalar',
            N'Arquitecta interiorista independiente', N'Arquitecta interiorista independiente', N'51947529763', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-ESCENARIOS-DISENO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: Nuevos escenarios para el Diseño. Empresa: Arquitecta interiorista independiente',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #321: Katherine Dayana Vega Chaname (SD904080508 - 51904080508)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD904080508' <> '' AND num_documento = N'SD904080508')
              OR (N'51904080508' <> '' AND (celular = N'51904080508' OR RIGHT(celular, 9) = '904080508'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD904080508', N'Katherine Dayana', N'Vega Chaname',
            N'Ucal', N'Ucal', N'51904080508', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-ESCENARIOS-DISENO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: Nuevos escenarios para el Diseño. Empresa: Ucal',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #322: Jazmin Vasquez Francisco (SD970907480 - 51970907480)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD970907480' <> '' AND num_documento = N'SD970907480')
              OR (N'51970907480' <> '' AND (celular = N'51970907480' OR RIGHT(celular, 9) = '970907480'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD970907480', N'Jazmin', N'Vasquez Francisco',
            N'Independiente', N'Independiente', N'51970907480', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Prospección', N'TALLER-ESCENARIOS-DISENO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: Nuevos escenarios para el Diseño. Empresa: Independiente',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #323: Grecia Isabela Aurora Zagaceta (SD966516958 - 51966516958)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD966516958' <> '' AND num_documento = N'SD966516958')
              OR (N'51966516958' <> '' AND (celular = N'51966516958' OR RIGHT(celular, 9) = '966516958'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD966516958', N'Grecia Isabela', N'Aurora Zagaceta',
            N'Proyecto19', N'Proyecto19', N'51966516958', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Prospección', N'TALLER-ESCENARIOS-DISENO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: Nuevos escenarios para el Diseño. Empresa: Proyecto19',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #324: Alex piña (SD928762517 - 51928762517)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD928762517' <> '' AND num_documento = N'SD928762517')
              OR (N'51928762517' <> '' AND (celular = N'51928762517' OR RIGHT(celular, 9) = '928762517'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD928762517', N'Alex', N'piña',
            N'Maraca', N'Maraca', N'51928762517', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Prospección', N'TALLER-ESCENARIOS-DISENO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: Nuevos escenarios para el Diseño. Empresa: Maraca',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #325: Luz Fabiola Salazar Bautista (SD933254341 - 51933254341)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD933254341' <> '' AND num_documento = N'SD933254341')
              OR (N'51933254341' <> '' AND (celular = N'51933254341' OR RIGHT(celular, 9) = '933254341'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD933254341', N'Luz Fabiola', N'Salazar Bautista',
            N'Independiente', N'Independiente', N'51933254341', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'TALLER-ESCENARIOS-DISENO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Taller: Nuevos escenarios para el Diseño. Empresa: Independiente',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #326: Arlyn Honorio (71580920 - 51985199055)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'71580920' <> '' AND num_documento = N'71580920')
              OR (N'51985199055' <> '' AND (celular = N'51985199055' OR RIGHT(celular, 9) = '985199055'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'71580920', N'Arlyn', N'Honorio',
            N'Espacio decor', N'Espacio decor', N'51985199055', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CONVERTIDO_CLIENTE',
            11838, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Espacio decor',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #327: ROXAMNA SÁNCHEZ YARASCA (SD928399705 - 51928399705)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD928399705' <> '' AND num_documento = N'SD928399705')
              OR (N'51928399705' <> '' AND (celular = N'51928399705' OR RIGHT(celular, 9) = '928399705'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD928399705', N'ROXAMNA', N'SÁNCHEZ YARASCA',
            N'SANDECO', N'SANDECO', N'51928399705', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: SANDECO',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #328: MARIANA ALMESTAR PIGHI (SD955294392 - 51955294392)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD955294392' <> '' AND num_documento = N'SD955294392')
              OR (N'51955294392' <> '' AND (celular = N'51955294392' OR RIGHT(celular, 9) = '955294392'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD955294392', N'MARIANA', N'ALMESTAR PIGHI',
            N'AURA STUDIO', N'AURA STUDIO', N'51955294392', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: AURA STUDIO',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #329: Jazmin Vasquez (SD923437189 - 51923437189)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD923437189' <> '' AND num_documento = N'SD923437189')
              OR (N'51923437189' <> '' AND (celular = N'51923437189' OR RIGHT(celular, 9) = '923437189'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD923437189', N'Jazmin', N'Vasquez',
            N'Aura Studio', N'Aura Studio', N'51923437189', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Prospección', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Aura Studio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #330: Renata Roque (SD970768630 - 51970768630)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD970768630' <> '' AND num_documento = N'SD970768630')
              OR (N'51970768630' <> '' AND (celular = N'51970768630' OR RIGHT(celular, 9) = '970768630'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD970768630', N'Renata', N'Roque',
            N'Renata | arq.studio', N'Renata | arq.studio', N'51970768630', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Renata | arq.studio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #331: Fatima Delgado Garcia (SD993610545 - 51993610545)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD993610545' <> '' AND num_documento = N'SD993610545')
              OR (N'51993610545' <> '' AND (celular = N'51993610545' OR RIGHT(celular, 9) = '993610545'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD993610545', N'Fatima', N'Delgado Garcia',
            N'Guerrero Ingeniería', N'Guerrero Ingeniería', N'51993610545', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Guerrero Ingeniería',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #332: Camila Massiel Morales Bezada (SD914416816 - 51914416816)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD914416816' <> '' AND num_documento = N'SD914416816')
              OR (N'51914416816' <> '' AND (celular = N'51914416816' OR RIGHT(celular, 9) = '914416816'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD914416816', N'Camila Massiel', N'Morales Bezada',
            N'Estudiante en Corriente Alterna', N'Estudiante en Corriente Alterna', N'51914416816', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Estudiante en Corriente Alterna',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #333: Naomy Gabriela Rico García (SD910101749 - 51910101749)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD910101749' <> '' AND num_documento = N'SD910101749')
              OR (N'51910101749' <> '' AND (celular = N'51910101749' OR RIGHT(celular, 9) = '910101749'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD910101749', N'Naomy Gabriela', N'Rico García',
            N'Institución Corriente alterna', N'Institución Corriente alterna', N'51910101749', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Institución Corriente alterna',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #334: Lonnie Michelle Blanco Calderon (SD962551765 - 51962551765)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD962551765' <> '' AND num_documento = N'SD962551765')
              OR (N'51962551765' <> '' AND (celular = N'51962551765' OR RIGHT(celular, 9) = '962551765'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD962551765', N'Lonnie Michelle', N'Blanco Calderon',
            NULL, NULL, N'51962551765', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #335: Maria Hirahoka Lozano (SD987776621 - 51987776621)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD987776621' <> '' AND num_documento = N'SD987776621')
              OR (N'51987776621' <> '' AND (celular = N'51987776621' OR RIGHT(celular, 9) = '987776621'))
              OR (N'arq.mariahirahoka@gmail.com' <> '' AND LOWER(correo) = N'arq.mariahirahoka@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD987776621', N'Maria', N'Hirahoka Lozano',
            N'Inspira studio', N'Inspira studio', N'51987776621', NULL, N'Arq.mariahirahoka@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Inspira studio | Workshop Moodboard Junio (K. Retto, A. Hernández, A. Vásquez). Temas de interés: Materiales en tendencia',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #336: Paola Dayanne Bernaola Villacorta (SD989970312 - 51989970312)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD989970312' <> '' AND num_documento = N'SD989970312')
              OR (N'51989970312' <> '' AND (celular = N'51989970312' OR RIGHT(celular, 9) = '989970312'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD989970312', N'Paola Dayanne', N'Bernaola Villacorta',
            N'Bernaola interiorismo', N'Bernaola interiorismo', N'51989970312', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Bernaola interiorismo',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #337: Katherin Andagua Reyes (SD986712810 - 51986712810)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD986712810' <> '' AND num_documento = N'SD986712810')
              OR (N'51986712810' <> '' AND (celular = N'51986712810' OR RIGHT(celular, 9) = '986712810'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD986712810', N'Katherin', N'Andagua Reyes',
            N'Andalo Interiorismo', N'Andalo Interiorismo', N'51986712810', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Prospección', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Andalo Interiorismo',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #338: Dayanna Canales Wong (SD989428171 - 51989428171)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD989428171' <> '' AND num_documento = N'SD989428171')
              OR (N'51989428171' <> '' AND (celular = N'51989428171' OR RIGHT(celular, 9) = '989428171'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD989428171', N'Dayanna', N'Canales Wong',
            N'Estudio', N'Estudio', N'51989428171', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Estudio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #339: Ivette Alexandra Badillo Velarde (SD954048008 - 51954048008)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD954048008' <> '' AND num_documento = N'SD954048008')
              OR (N'51954048008' <> '' AND (celular = N'51954048008' OR RIGHT(celular, 9) = '954048008'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD954048008', N'Ivette Alexandra', N'Badillo Velarde',
            N'Sencico', N'Sencico', N'51954048008', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Cliente Final', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Sencico',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #340: Teresa Sugeyt Ruiz Sanchez (SD934646826 - 51934646826)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD934646826' <> '' AND num_documento = N'SD934646826')
              OR (N'51934646826' <> '' AND (celular = N'51934646826' OR RIGHT(celular, 9) = '934646826'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD934646826', N'Teresa Sugeyt', N'Ruiz Sanchez',
            N'Arquitecta independiente', N'Arquitecta independiente', N'51934646826', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Arquitecta independiente',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #341: Santiago Emilio Apaza Pariona (SD934704570 - 51934704570)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD934704570' <> '' AND num_documento = N'SD934704570')
              OR (N'51934704570' <> '' AND (celular = N'51934704570' OR RIGHT(celular, 9) = '934704570'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD934704570', N'Santiago Emilio', N'Apaza Pariona',
            N'Sencico', N'Sencico', N'51934704570', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Sencico',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #342: Ariana Alessandra Saavedra Dávalos (SD902702850 - 51902702850)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD902702850' <> '' AND num_documento = N'SD902702850')
              OR (N'51902702850' <> '' AND (celular = N'51902702850' OR RIGHT(celular, 9) = '902702850'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD902702850', N'Ariana Alessandra', N'Saavedra Dávalos',
            N'Universidad Peruana de Ciencias Aplicadas', N'Universidad Peruana de Ciencias Aplicadas', N'51902702850', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Cliente Final', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Universidad Peruana de Ciencias Aplicadas',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #343: Jessica Hinostroza Parraga (SD983479774 - 51983479774)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD983479774' <> '' AND num_documento = N'SD983479774')
              OR (N'51983479774' <> '' AND (celular = N'51983479774' OR RIGHT(celular, 9) = '983479774'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD983479774', N'Jessica', N'Hinostroza Parraga',
            N'Allpa Studio', N'Allpa Studio', N'51983479774', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Allpa Studio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #344: Ariana Cruzado Valdivia (SD969373034 - 51969373034)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD969373034' <> '' AND num_documento = N'SD969373034')
              OR (N'51969373034' <> '' AND (celular = N'51969373034' OR RIGHT(celular, 9) = '969373034'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD969373034', N'Ariana', N'Cruzado Valdivia',
            N'Toulouse Lautrec', N'Toulouse Lautrec', N'51969373034', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Cliente Final', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Toulouse Lautrec',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #345: Danilo Gómez Briceño (SD959735278 - 51959735278)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD959735278' <> '' AND num_documento = N'SD959735278')
              OR (N'51959735278' <> '' AND (celular = N'51959735278' OR RIGHT(celular, 9) = '959735278'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD959735278', N'Danilo', N'Gómez Briceño',
            N'Independiente', N'Independiente', N'51959735278', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Independiente',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #346: Claudia Macuri Chávez (SD954115517 - 51954115517)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD954115517' <> '' AND num_documento = N'SD954115517')
              OR (N'51954115517' <> '' AND (celular = N'51954115517' OR RIGHT(celular, 9) = '954115517'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD954115517', N'Claudia', N'Macuri Chávez',
            N'Cincinnati Inmobiliaria', N'Cincinnati Inmobiliaria', N'51954115517', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Cliente Final', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Cincinnati Inmobiliaria',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #347: Mireya Alexandra Quintana Atista (SD953854652 - 51953854652)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD953854652' <> '' AND num_documento = N'SD953854652')
              OR (N'51953854652' <> '' AND (celular = N'51953854652' OR RIGHT(celular, 9) = '953854652'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD953854652', N'Mireya Alexandra', N'Quintana Atista',
            N'Archibim studio', N'Archibim studio', N'51953854652', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Archibim studio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #348: Nicole Nerida Rojas Avila (SD995290562 - 51995290562)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD995290562' <> '' AND num_documento = N'SD995290562')
              OR (N'51995290562' <> '' AND (celular = N'51995290562' OR RIGHT(celular, 9) = '995290562'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD995290562', N'Nicole Nerida', N'Rojas Avila',
            N'Independiente', N'Independiente', N'51995290562', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Independiente',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #349: Alissa Reátegui (SD991454085 - 51991454085)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD991454085' <> '' AND num_documento = N'SD991454085')
              OR (N'51991454085' <> '' AND (celular = N'51991454085' OR RIGHT(celular, 9) = '991454085'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD991454085', N'Alissa', N'Reátegui',
            N'Independiente', N'Independiente', N'51991454085', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Independiente',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #350: Marjory Adanaque Avellaneda (SD923642002 - 51923642002)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD923642002' <> '' AND num_documento = N'SD923642002')
              OR (N'51923642002' <> '' AND (celular = N'51923642002' OR RIGHT(celular, 9) = '923642002'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD923642002', N'Marjory', N'Adanaque Avellaneda',
            N'MarStudio.interiorismo', N'MarStudio.interiorismo', N'51923642002', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: MarStudio.interiorismo',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #351: Flor Maria Ricci Cerrutti (SD942086247 - 51942086247)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD942086247' <> '' AND num_documento = N'SD942086247')
              OR (N'51942086247' <> '' AND (celular = N'51942086247' OR RIGHT(celular, 9) = '942086247'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD942086247', N'Flor Maria', N'Ricci Cerrutti',
            N'Cerrutti - Diseño Interior Residencial y Comercial', N'Cerrutti - Diseño Interior Residencial y Comercial', N'51942086247', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Cerrutti - Diseño Interior Residencial y Comercial',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #352: Stefanny Cordova (SD949378291 - 51949378291)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD949378291' <> '' AND num_documento = N'SD949378291')
              OR (N'51949378291' <> '' AND (celular = N'51949378291' OR RIGHT(celular, 9) = '949378291'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD949378291', N'Stefanny', N'Cordova',
            N'WarmiStudio', N'WarmiStudio', N'51949378291', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Prospección', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: WarmiStudio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #353: Milagros de los Angeles Palomino Huanhuayo (SD973780651 - 51973780651)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD973780651' <> '' AND num_documento = N'SD973780651')
              OR (N'51973780651' <> '' AND (celular = N'51973780651' OR RIGHT(celular, 9) = '973780651'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD973780651', N'Milagros de', N'los Angeles Palomino Huanhuayo',
            N'Milagros Palomino Arquitecta de Interiores', N'Milagros Palomino Arquitecta de Interiores', N'51973780651', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Milagros Palomino Arquitecta de Interiores',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #354: Azucena Acosta (SD952519639 - 51952519639)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD952519639' <> '' AND num_documento = N'SD952519639')
              OR (N'51952519639' <> '' AND (celular = N'51952519639' OR RIGHT(celular, 9) = '952519639'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD952519639', N'Azucena', N'Acosta',
            N'Azre Studio', N'Azre Studio', N'51952519639', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Azre Studio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #355: Camila Daniela Torres Cervantes (SD981990565 - 51981990565)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD981990565' <> '' AND num_documento = N'SD981990565')
              OR (N'51981990565' <> '' AND (celular = N'51981990565' OR RIGHT(celular, 9) = '981990565'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD981990565', N'Camila Daniela', N'Torres Cervantes',
            N'camitoportfolio', N'camitoportfolio', N'51981990565', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: camitoportfolio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #356: María Alejandra Custodio Codarlupo (SD945786307 - 51945786307)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD945786307' <> '' AND num_documento = N'SD945786307')
              OR (N'51945786307' <> '' AND (celular = N'51945786307' OR RIGHT(celular, 9) = '945786307'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD945786307', N'María Alejandra', N'Custodio Codarlupo',
            N'Vivaria', N'Vivaria', N'51945786307', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Vivaria',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #357: Rene Wilfredo Flores Chayña (SD992529356 - 51992529356)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD992529356' <> '' AND num_documento = N'SD992529356')
              OR (N'51992529356' <> '' AND (celular = N'51992529356' OR RIGHT(celular, 9) = '992529356'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD992529356', N'Rene Wilfredo', N'Flores Chayña',
            N'Malka', N'Malka', N'51992529356', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Malka',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #358: Sams Yauyo (SD930271446 - 51930271446)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD930271446' <> '' AND num_documento = N'SD930271446')
              OR (N'51930271446' <> '' AND (celular = N'51930271446' OR RIGHT(celular, 9) = '930271446'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD930271446', N'Sams', N'Yauyo',
            N'Spacio Muebles', N'Spacio Muebles', N'51930271446', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Spacio Muebles',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #359: Evelin Cuno Ticona (SD982886263 - 51982886263)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD982886263' <> '' AND num_documento = N'SD982886263')
              OR (N'51982886263' <> '' AND (celular = N'51982886263' OR RIGHT(celular, 9) = '982886263'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD982886263', N'Evelin', N'Cuno Ticona',
            N'Promedio Arquitectos', N'Promedio Arquitectos', N'51982886263', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Promedio Arquitectos',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #360: Camila leon huamani (SD925795870 - 51925795870)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD925795870' <> '' AND num_documento = N'SD925795870')
              OR (N'51925795870' <> '' AND (celular = N'51925795870' OR RIGHT(celular, 9) = '925795870'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD925795870', N'Camila', N'leon huamani',
            N'Estudio', N'Estudio', N'51925795870', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Estudio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #361: ursula gomez-valera (SD961770622 - 51961770622)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD961770622' <> '' AND num_documento = N'SD961770622')
              OR (N'51961770622' <> '' AND (celular = N'51961770622' OR RIGHT(celular, 9) = '961770622'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD961770622', N'ursula', N'gomez-valera',
            N'qbik arquitectura y diseño interior', N'qbik arquitectura y diseño interior', N'51961770622', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: qbik arquitectura y diseño interior',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #362: Esther Betsabé díaz urbano (SD918511487 - 51918511487)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD918511487' <> '' AND num_documento = N'SD918511487')
              OR (N'51918511487' <> '' AND (celular = N'51918511487' OR RIGHT(celular, 9) = '918511487'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD918511487', N'Esther Betsabé', N'díaz urbano',
            N'Arquitecto independiente', N'Arquitecto independiente', N'51918511487', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Arquitecto independiente',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #363: Lourdes Mendoza (SD982744162 - 51982744162)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD982744162' <> '' AND num_documento = N'SD982744162')
              OR (N'51982744162' <> '' AND (celular = N'51982744162' OR RIGHT(celular, 9) = '982744162'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD982744162', N'Lourdes', N'Mendoza',
            N'independiente', N'independiente', N'51982744162', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Prospección', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: independiente',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #364: Milenka Córdova (SD903271046 - 51903271046)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD903271046' <> '' AND num_documento = N'SD903271046')
              OR (N'51903271046' <> '' AND (celular = N'51903271046' OR RIGHT(celular, 9) = '903271046'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD903271046', N'Milenka', N'Córdova',
            N'ISIL', N'ISIL', N'51903271046', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: ISIL',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #365: Alejandra Palma Arroyo (SD938330760 - 51938330760)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD938330760' <> '' AND num_documento = N'SD938330760')
              OR (N'51938330760' <> '' AND (celular = N'51938330760' OR RIGHT(celular, 9) = '938330760'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD938330760', N'Alejandra', N'Palma Arroyo',
            N'Alepalma.design', N'Alepalma.design', N'51938330760', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: Alepalma.design',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #366: Beatriz Valeria Acuña Chavez (SD949174464 - 51949174464)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD949174464' <> '' AND num_documento = N'SD949174464')
              OR (N'51949174464' <> '' AND (celular = N'51949174464' OR RIGHT(celular, 9) = '949174464'))
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD949174464', N'Beatriz Valeria', N'Acuña Chavez',
            N'K+M Arquitectura y Urbanismo', N'K+M Arquitectura y Urbanismo', N'51949174464', NULL, NULL,
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'WhatsApp Web / Redes', N'WORKSHOP-PLAYA-LUJO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop: Casa de playa de lujo 2027. Empresa: K+M Arquitectura y Urbanismo',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #367: Valeria Manrique Rodríguez (SD989203118 - 51989203118)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD989203118' <> '' AND num_documento = N'SD989203118')
              OR (N'51989203118' <> '' AND (celular = N'51989203118' OR RIGHT(celular, 9) = '989203118'))
              OR (N'valeriamanriquerod@gmail.com' <> '' AND LOWER(correo) = N'valeriamanriquerod@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD989203118', N'Valeria', N'Manrique Rodríguez',
            NULL, NULL, N'51989203118', NULL, N'valeriamanriquerod@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-MOODBOARD-JUNIO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop Moodboard Junio (K. Retto, A. Hernández, A. Vásquez). Temas de interés: Todo el proceso de la implementación de un diseño interior',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #368: Danna Chumpitaz (SD966841044 - 51966841044)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD966841044' <> '' AND num_documento = N'SD966841044')
              OR (N'51966841044' <> '' AND (celular = N'51966841044' OR RIGHT(celular, 9) = '966841044'))
              OR (N'dannachr12@gmail.com' <> '' AND LOWER(correo) = N'dannachr12@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD966841044', N'Danna', N'Chumpitaz',
            NULL, NULL, N'51966841044', NULL, N'dannachr12@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-MOODBOARD-JUNIO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop Moodboard Junio (K. Retto, A. Hernández, A. Vásquez). Temas de interés: Aprender más sobre el moodboard ya que es importante al momento de diseñar espacios y así crecer mis conocimientos sobre mi carrera',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #369: Alexandra Espinoza (SD949049003 - 51949049003)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD949049003' <> '' AND num_documento = N'SD949049003')
              OR (N'51949049003' <> '' AND (celular = N'51949049003' OR RIGHT(celular, 9) = '949049003'))
              OR (N'aleespinozaarevalo14@gmail.com' <> '' AND LOWER(correo) = N'aleespinozaarevalo14@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD949049003', N'Alexandra', N'Espinoza',
            NULL, NULL, N'51949049003', NULL, N'aleespinozaarevalo14@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-MOODBOARD-JUNIO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop Moodboard Junio (K. Retto, A. Hernández, A. Vásquez). Temas de interés: Conocer sobre materiales (especialmente revestimiento)',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #370: Claudia Amalia Baltazar Palomino (SD936016932 - 51936016932)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD936016932' <> '' AND num_documento = N'SD936016932')
              OR (N'51936016932' <> '' AND (celular = N'51936016932' OR RIGHT(celular, 9) = '936016932'))
              OR (N'amaliabaltazarp21@gmail.com' <> '' AND LOWER(correo) = N'amaliabaltazarp21@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD936016932', N'Claudia Amalia', N'Baltazar Palomino',
            NULL, NULL, N'51936016932', NULL, N'amaliabaltazarp21@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-MOODBOARD-JUNIO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop Moodboard Junio (K. Retto, A. Hernández, A. Vásquez). Temas de interés: Sobre materiales e instalaciones',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #371: Celeste Diaz (SD999149052 - 51999149052)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD999149052' <> '' AND num_documento = N'SD999149052')
              OR (N'51999149052' <> '' AND (celular = N'51999149052' OR RIGHT(celular, 9) = '999149052'))
              OR (N'celestediazg11@gmail.com' <> '' AND LOWER(correo) = N'celestediazg11@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD999149052', N'Celeste', N'Diaz',
            NULL, NULL, N'51999149052', NULL, N'celestediazg11@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-MOODBOARD-JUNIO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop Moodboard Junio (K. Retto, A. Hernández, A. Vásquez). Temas de interés: Nuevas tendencias en Interiorismo, teoría del color, de todo',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #372: Laylet Cervantes (SD989672946 - 51989672946)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD989672946' <> '' AND num_documento = N'SD989672946')
              OR (N'51989672946' <> '' AND (celular = N'51989672946' OR RIGHT(celular, 9) = '989672946'))
              OR (N'lacer1495@hotmail.com' <> '' AND LOWER(correo) = N'lacer1495@hotmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD989672946', N'Laylet', N'Cervantes',
            NULL, NULL, N'51989672946', NULL, N'lacer1495@hotmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-MOODBOARD-JUNIO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop Moodboard Junio (K. Retto, A. Hernández, A. Vásquez). Temas de interés: Texturas, materiales y composición',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #373: Mylagros Abensur (SD977567519 - 51977567519)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD977567519' <> '' AND num_documento = N'SD977567519')
              OR (N'51977567519' <> '' AND (celular = N'51977567519' OR RIGHT(celular, 9) = '977567519'))
              OR (N'mylaabensur@gmail.com' <> '' AND LOWER(correo) = N'mylaabensur@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD977567519', N'Mylagros', N'Abensur',
            NULL, NULL, N'51977567519', NULL, N'Mylaabensur@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-MOODBOARD-JUNIO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop Moodboard Junio (K. Retto, A. Hernández, A. Vásquez). Temas de interés:',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    -- Lead #374: Leydi Juarez (SD930511073 - 51930511073)
    IF NOT EXISTS (
        SELECT 1 FROM dbo.mk_lead
        WHERE estado = 'A'
          AND (
              (N'SD930511073' <> '' AND num_documento = N'SD930511073')
              OR (N'51930511073' <> '' AND (celular = N'51930511073' OR RIGHT(celular, 9) = '930511073'))
              OR (N'arq.leydijuarez@gmail.com' <> '' AND LOWER(correo) = N'arq.leydijuarez@gmail.com')
          )
    )
    BEGIN
        SET @v_codigo = 'LEAD-' + CAST(@v_year AS VARCHAR) + '-' + RIGHT('0000' + CAST(@v_next_num AS VARCHAR), 4);
        INSERT INTO dbo.mk_lead (
            codigo, tipo_documento_id, num_documento, nombres, apellidos,
            razon_social, nombre_comercial, celular, telefono_fijo, correo,
            linea_negocio, rubro_perfil, canal_origen, codigo_campana,
            direccion, asesor_usuario_id, empresa_sede_id, estado_lead,
            cliente_id, total_cotizado, total_facturado, notas,
            estado, usuario_creacion_id, fecha_creacion
        ) VALUES (
            @v_codigo, 1, N'SD930511073', N'Leydi', N'Juarez',
            NULL, NULL, N'51930511073', NULL, N'arq.leydijuarez@gmail.com',
            N'PROYECTOS / VENTA DIRECTA', N'Arquitecto / Diseñador', N'Visita Moodboard', N'WORKSHOP-MOODBOARD-JUNIO',
            NULL, NULL, 1, N'CALIFICADO',
            NULL, 0.00, 0.00, N'Workshop Moodboard Junio (K. Retto, A. Hernández, A. Vásquez). Temas de interés: La teoría del color y cómo mezclar estilos con criterio',
            'A', 1, GETDATE()
        );
        SET @v_next_num = @v_next_num + 1;
        SET @v_insertados = @v_insertados + 1;
    END
    ELSE
    BEGIN
        SET @v_omitidos = @v_omitidos + 1;
    END

    COMMIT TRANSACTION;
    PRINT '>>> MIGRACIÓN DE LEADS COMPLETADA CON ÉXITO.';
    PRINT '    - Leads Insertados: ' + CAST(@v_insertados AS VARCHAR);
    PRINT '    - Leads Omitidos (Ya Existentes): ' + CAST(@v_omitidos AS VARCHAR);
END

TRY BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

DECLARE @v_ErrMsg NVARCHAR(4000) = ERROR_MESSAGE();
    DECLARE @v_ErrSev INT = ERROR_SEVERITY();
    DECLARE @v_ErrState INT = ERROR_STATE();
    PRINT '*** ERROR EN MIGRACIÓN DE LEADS: ' + @v_ErrMsg;
    RAISERROR(@v_ErrMsg, @v_ErrSev, @v_ErrState);
END CATCH;
;
;
;
GO