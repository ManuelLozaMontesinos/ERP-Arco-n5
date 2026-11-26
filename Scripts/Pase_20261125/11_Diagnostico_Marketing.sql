-- 11_Diagnostico_Marketing.sql  (SOLO LECTURA)
SET NOCOUNT ON;
SELECT o.tabla, IIF(OBJECT_ID(o.tabla, 'U') IS NULL, 'NO', 'SI') AS existe, o.pantallas
FROM (VALUES
    ('dbo.mk_lead',                  'Leads y Prospección, Segmentación, Dashboard'),
    ('dbo.mk_visita_guiada',         'Visitas Moodboard, Segmentación, Dashboard'),
    ('dbo.entrega_catalogo',         'Dashboard Marketing, Entrega de Catálogos'),
    ('dbo.entrega_catalogo_detalle', 'Dashboard Marketing, Entrega de Catálogos'),
    ('dbo.entrega_catalogo_tipo',    'Entrega de Catálogos'),
    ('dbo.entrega_catalogo_estado',  'Entrega de Catálogos'),
    ('dbo.entrega_catalogo_regla',   'Entrega de Catálogos'),
    ('dbo.entrega_uniforme_epp',     'Entrega de Catálogos (EPP)'),
    ('dbo.almacen_usuario',          'Movimientos/Saldos/Kardex/Saldo Unidades/Reporte de Entregas')
) o(tabla, pantallas)
ORDER BY existe, o.tabla;

SELECT p.sp, IIF(OBJECT_ID(p.sp, 'P') IS NULL, 'NO', 'SI') AS existe
FROM (VALUES ('dbo.sp_rptiv_kardexUnidadAnual'), ('dbo.sp_rptiv_kardexUnidadMensual'),
             ('dbo.sp_rptiv_kardexUnidadFecha'), ('dbo.sp_rptiv_saldoUnidad'),
             ('dbo.sp_rptiv_saldoUnidadConso'), ('dbo.sp_rptiv_saldoConsoAlmacen'),
             ('dbo.sp_mk_vincular_comprobante_lead')) p(sp);

IF OBJECT_ID('dbo.mk_lead', 'U') IS NOT NULL
    EXEC (N'SELECT ''mk_lead'' AS tabla, l.empresa_sede_id, es.nombre AS sede, COUNT(*) AS filas
            FROM dbo.mk_lead l LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = l.empresa_sede_id
            WHERE l.estado = ''A'' GROUP BY l.empresa_sede_id, es.nombre');
IF OBJECT_ID('dbo.mk_visita_guiada', 'U') IS NOT NULL
    EXEC (N'SELECT ''mk_visita_guiada'' AS tabla, v.empresa_sede_id, es.nombre AS sede, COUNT(*) AS filas
            FROM dbo.mk_visita_guiada v LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = v.empresa_sede_id
            WHERE v.estado = ''A'' GROUP BY v.empresa_sede_id, es.nombre');
SELECT empresa_sede_id, nombre, estado FROM dbo.empresa_sede ORDER BY empresa_sede_id;

;WITH arbol AS (
    SELECT m.menu_id, m.menu_padre_id, m.nombre, m.url, m.orden, m.estado, 0 AS nivel,
           CAST(RIGHT('000' + CAST(m.orden AS VARCHAR(3)), 3) + '.' + CAST(m.menu_id AS VARCHAR(10)) AS VARCHAR(400)) AS ruta
    FROM dbo.menu m
    WHERE m.menu_padre_id IS NULL AND m.area = 'mk'
    UNION ALL
    SELECT h.menu_id, h.menu_padre_id, h.nombre, h.url, h.orden, h.estado, a.nivel + 1,
           CAST(a.ruta + '/' + RIGHT('000' + CAST(h.orden AS VARCHAR(3)), 3) + '.' + CAST(h.menu_id AS VARCHAR(10)) AS VARCHAR(400))
    FROM dbo.menu h
    INNER JOIN arbol a ON h.menu_padre_id = a.menu_id
)
SELECT REPLICATE('    ', a.nivel) + a.nombre AS menu,
       a.menu_id, a.menu_padre_id, a.url, a.orden, a.estado,
       (SELECT COUNT(*) FROM dbo.rol_menu rm WHERE rm.menu_id = a.menu_id AND rm.lectura = 'S') AS roles_con_lectura,
       STUFF((SELECT ', ' + r.rol FROM dbo.rol_menu rm INNER JOIN dbo.rol r ON r.rol_id = rm.rol_id
              WHERE rm.menu_id = a.menu_id AND rm.lectura = 'S' ORDER BY r.rol FOR XML PATH('')), 1, 2, '') AS roles
FROM arbol a
ORDER BY a.ruta;

SELECT u.url, u.pantalla, 'FALTA MENU' AS estado
FROM (VALUES
    ('almacenInterno/index',    'Movimientos Internos'),
    ('saldoInterno/index',      'Saldos Internos'),
    ('repoKardexInterno/index', 'Kardex de Unidades'),
    ('repoSaldoInterno/index',  'Saldo Unidades'),
    ('reporteInterno/index',    'Reporte de Entregas'),
    ('entregaCatalogo/index',   'Entrega de Catálogos'),
    ('dashboardMarketing/index','Dashboard Marketing'),
    ('lead/index',              'Leads y Prospección'),
    ('visitaMoodboard/index',   'Visitas Moodboard'),
    ('segmentacion/index',      'Segmentación Dinámica'),
    ('merchandising/index',     'Almacen Merchandising')
) u(url, pantalla)
WHERE NOT EXISTS (SELECT 1 FROM dbo.menu m WHERE m.url = u.url AND m.estado = 'A');

SELECT menu_id, nombre, area, url, menu_padre_id, estado FROM dbo.menu WHERE menu_id = 183;

SELECT rol_id, rol, nombre, estado FROM dbo.rol WHERE rol IN ('S0001', '00015', '00020') ORDER BY rol;
