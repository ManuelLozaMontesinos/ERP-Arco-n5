-- =============================================================================
-- PASE A PRODUCCION: Configuracion de ruta ATT2000.MDB en dbo.reloj
-- Ejecutar en la base de datos de produccion (esderp_v6)
-- =============================================================================
UPDATE dbo.reloj
SET ruta_archivo = '\\192.168.1.2\StarSoft GE\datareloj\ATT2000.MDB',
    fecha_modifica = GETDATE()
WHERE reloj_id = 1;

SELECT reloj_id, empresa_id, nombre, ruta_archivo, es_central, estado
FROM dbo.reloj
ORDER BY reloj_id;
