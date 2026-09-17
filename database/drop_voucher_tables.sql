-- ============================================================================
-- Script de Eliminación de Tablas: Sistema de Vouchers
-- ============================================================================
-- Descripción: Elimina las tablas del módulo de vouchers
-- ADVERTENCIA: Este script ELIMINA TODOS LOS DATOS de las tablas
-- ============================================================================

-- Mostrar advertencia
DO $$
BEGIN
    RAISE NOTICE '════════════════════════════════════════════════════════';
    RAISE NOTICE '⚠️  ADVERTENCIA: Eliminando tablas de Vouchers';
    RAISE NOTICE '════════════════════════════════════════════════════════';
    RAISE NOTICE 'Se eliminarán:';
    RAISE NOTICE '  - Tabla voucher_images';
    RAISE NOTICE '  - Tabla voucher_reports';
    RAISE NOTICE 'Todos los datos se perderán permanentemente.';
    RAISE NOTICE '════════════════════════════════════════════════════════';
END $$;

-- Contar registros antes de eliminar
DO $$
DECLARE
    report_count INTEGER := 0;
    image_count INTEGER := 0;
BEGIN
    -- Contar si las tablas existen
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'voucher_reports') THEN
        SELECT COUNT(*) INTO report_count FROM voucher_reports;
    END IF;
    
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'voucher_images') THEN
        SELECT COUNT(*) INTO image_count FROM voucher_images;
    END IF;
    
    IF report_count > 0 OR image_count > 0 THEN
        RAISE NOTICE 'Datos que se perderán:';
        RAISE NOTICE '  - voucher_reports: % registros', report_count;
        RAISE NOTICE '  - voucher_images: % registros', image_count;
    ELSE
        RAISE NOTICE 'Las tablas están vacías o no existen.';
    END IF;
END $$;

-- Eliminar tabla voucher_images (primero por la foreign key)
DROP TABLE IF EXISTS voucher_images CASCADE;

-- Eliminar tabla voucher_reports
DROP TABLE IF EXISTS voucher_reports CASCADE;

-- Confirmar eliminación
DO $$
BEGIN
    RAISE NOTICE '════════════════════════════════════════════════════════';
    RAISE NOTICE '✅ Tablas eliminadas exitosamente';
    RAISE NOTICE '════════════════════════════════════════════════════════';
END $$;
