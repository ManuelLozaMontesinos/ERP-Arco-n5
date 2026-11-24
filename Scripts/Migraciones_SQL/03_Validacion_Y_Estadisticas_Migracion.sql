-- =============================================================================
-- SCRIPT 03: CONSULTAS DE VALIDACIÓN, AUDITORÍA Y ESTADÍSTICAS POST-MIGRACIÓN
-- Sistema: ERP-ARCO (SIGANET 6) - BD: esderp_v6
-- Generado: 19/11/2026 17:30:46
-- =============================================================================
USE esderp_v6;
GO

-- 1. Resumen de Leads por Estado
SELECT estado_lead, COUNT(*) AS total_leads
FROM dbo.mk_lead
WHERE estado = 'A'
GROUP BY estado_lead;

-- 2. Resumen de Leads por Campaña de Origen
SELECT ISNULL(codigo_campana, 'SIN CAMPAÑA') AS campana, COUNT(*) AS cantidad
FROM dbo.mk_lead
WHERE estado = 'A'
GROUP BY codigo_campana
ORDER BY cantidad DESC;

-- 3. Resumen de Leads por Perfil / Rubro
SELECT rubro_perfil, COUNT(*) AS total
FROM dbo.mk_lead
WHERE estado = 'A'
GROUP BY rubro_perfil;

-- 4. Total de Visitas y Talleres por Tipo de Recorrido y Estado Operativo
SELECT tipo_recorrido, estado_operativo, COUNT(*) AS cantidad
FROM dbo.mk_visita_guiada
WHERE estado = 'A'
GROUP BY tipo_recorrido, estado_operativo;

-- 5. Leads vinculados exitosamente a Clientes Comerciales (dbo.proveedor)
SELECT l.codigo, l.num_documento, l.nombres, l.apellidos, l.razon_social, p.proveedor_id, p.razon_social AS razon_social_proveedor
FROM dbo.mk_lead l
INNER JOIN dbo.proveedor p ON p.proveedor_id = l.cliente_id
WHERE l.estado = 'A';

-- 6. Leads con Documento Pendiente (SD) a regularizar en prospección
SELECT COUNT(*) AS total_leads_documento_pendiente
FROM dbo.mk_lead
WHERE estado = 'A' AND num_documento LIKE 'SD%';
GO
