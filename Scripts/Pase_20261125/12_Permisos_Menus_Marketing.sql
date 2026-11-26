-- 12_Permisos_Menus_Marketing.sql  (correr después del maestro y del segundo 01_Realinear_Secuencias)
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @maxRolMenu BIGINT = (SELECT ISNULL(MAX(rol_menu_id), 0) FROM dbo.rol_menu);
    -- Próximo valor que entregará la secuencia (misma regla que 01_Realinear_Secuencias)
    DECLARE @seqProximo BIGINT = (
        SELECT CASE WHEN last_used_value IS NULL THEN CAST(current_value AS BIGINT)
                    ELSE CAST(current_value AS BIGINT) + CAST(increment AS BIGINT) END
        FROM sys.sequences WHERE name = 'rol_menu_seq');
    IF @seqProximo IS NOT NULL AND @seqProximo <= @maxRolMenu
    BEGIN
        DECLARE @sql NVARCHAR(200) = N'ALTER SEQUENCE dbo.rol_menu_seq RESTART WITH ' + CAST(@maxRolMenu + 1 AS NVARCHAR(20));
        EXEC sp_executesql @sql;
        PRINT 'rol_menu_seq adelantada a ' + CAST(@maxRolMenu + 1 AS VARCHAR(20));
    END

    DECLARE @menus TABLE (menu_id INT PRIMARY KEY);
    ;WITH arbol AS (
        SELECT menu_id FROM dbo.menu WHERE menu_padre_id IS NULL AND area = 'mk' AND estado = 'A'
        UNION ALL
        SELECT h.menu_id FROM dbo.menu h INNER JOIN arbol a ON h.menu_padre_id = a.menu_id
        WHERE h.estado = 'A'
    )
    INSERT INTO @menus (menu_id) SELECT DISTINCT menu_id FROM arbol;

    IF NOT EXISTS (SELECT 1 FROM @menus)
        RAISERROR('No se encontró la raíz del menú de Marketing (area = mk, sin padre).', 16, 1);

    DECLARE @insertados INT, @activados INT;

    INSERT INTO dbo.rol_menu (rol_menu_id, rol_id, menu_id, lectura, escritura)
    SELECT NEXT VALUE FOR dbo.rol_menu_seq, r.rol_id, m.menu_id, 'S', 'S'
    FROM dbo.rol r
    CROSS JOIN @menus m
    WHERE r.rol IN ('S0001', '00015', '00020')
      AND r.estado = 'A'
      AND NOT EXISTS (SELECT 1 FROM dbo.rol_menu rm WHERE rm.rol_id = r.rol_id AND rm.menu_id = m.menu_id);
    SET @insertados = @@ROWCOUNT;

    UPDATE rm
    SET rm.lectura = 'S'
    FROM dbo.rol_menu rm
    INNER JOIN dbo.rol r ON r.rol_id = rm.rol_id
    INNER JOIN @menus m ON m.menu_id = rm.menu_id
    WHERE r.rol IN ('S0001', '00015', '00020') AND r.estado = 'A' AND ISNULL(rm.lectura, 'N') <> 'S';
    SET @activados = @@ROWCOUNT;

    PRINT 'Permisos de Marketing insertados: ' + CAST(@insertados AS VARCHAR(10))
        + ' | lecturas activadas: ' + CAST(@activados AS VARCHAR(10));

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @msg NVARCHAR(4000) = ERROR_MESSAGE();
    PRINT '*** ERROR: ' + @msg + ' (no se cambió nada)';
    RAISERROR(@msg, 16, 1);
END CATCH;
GO
