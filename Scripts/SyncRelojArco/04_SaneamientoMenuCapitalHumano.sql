-- ==============================================================================
-- 04_SaneamientoMenuCapitalHumano.sql
-- Limpieza de accesos inexistentes/rotos y activación del módulo de Vacaciones
-- Base de datos: esderp_v6
-- ==============================================================================
PRINT 'Iniciando saneamiento de menu para Capital Humano...';

-- 1. Rescate y activación de Vacaciones (Controlador RegVacacionController.cs ya existe)
UPDATE dbo.menu
SET url = 'regVacacion/index',
    estado = 'A'
WHERE menu_id = 45; -- Vacaciones

-- Inactivar submenús sin URL dentro de Vacaciones (la pantalla principal agrupa toda la funcionalidad)
UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id IN (46, 47); -- Programación, Gestión de descansos

-- Asegurar permisos de lectura y escritura en Vacaciones para roles de Capital Humano (8) y TI (19)
UPDATE dbo.rol_menu
SET lectura = 'S',
    escritura = 'S'
WHERE menu_id = 45 AND rol_id IN (8, 19);

-- Si no existieran los permisos en rol_menu, insertarlos
IF NOT EXISTS (SELECT 1 FROM dbo.rol_menu WHERE menu_id = 45 AND rol_id = 8)
BEGIN
    INSERT INTO dbo.rol_menu (rol_menu_id, rol_id, menu_id, lectura, escritura)
    VALUES (NEXT VALUE FOR dbo.rol_menu_seq, 8, 45, 'S', 'S');
END

IF NOT EXISTS (SELECT 1 FROM dbo.rol_menu WHERE menu_id = 45 AND rol_id = 19)
BEGIN
    INSERT INTO dbo.rol_menu (rol_menu_id, rol_id, menu_id, lectura, escritura)
    VALUES (NEXT VALUE FOR dbo.rol_menu_seq, 19, 45, 'S', 'S');
END

-- 2. Inactivar accesos que generan Error 404 (no existen controladores en Web.v6)
UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id = 51; -- T-Registro (tregistro/index no existe)

UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id = 33; -- Registro de Contratos (registroContrato/index no existe en Web.v6)

UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id = 34; -- Impresión de Contratos (URL NULL)

UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id = 32; -- Carpeta Contratos (al no tener hijos activos, se oculta)

-- 3. Inactivar opciones "fantasma" que tienen URL = NULL y no hacen ninguna acción
UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id = 29; -- Experiencia/Grado de Instrucción

UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id = 43; -- Bonificaciones (se gestiona vía Regularizaciones de Planilla)

UPDATE dbo.menu
SET estado = 'I'
WHERE menu_id = 53; -- Reporte Planilla (actualmente sin vista, se mantiene Boletas)

PRINT 'Saneamiento de menu completado con exito.';
GO

-- Verificación de menús activos en Capital Humano
SELECT menu_id, menu_padre_id, nombre, ISNULL(url, '[Carpeta/Contenedor]') AS url, estado, orden
FROM dbo.menu
WHERE area = 'rh' AND estado = 'A'
ORDER BY ISNULL(menu_padre_id, 0), orden, menu_id;
GO
