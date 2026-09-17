-- ============================================================================
-- Script de Verificación - Hangfire + Tablas de Vouchers
-- ============================================================================
-- Este script NO modifica la base de datos, solo verifica que todo esté listo
-- Ejecutar DESPUÉS de iniciar la aplicación por primera vez
-- ============================================================================

-- 1. Verificar que el schema de Hangfire existe
-- ============================================================================
SELECT 
    CASE 
        WHEN EXISTS (SELECT 1 FROM information_schema.schemata WHERE schema_name = 'hangfire')
        THEN '✅ Schema hangfire existe'
        ELSE '❌ Schema hangfire NO existe - Iniciar la aplicación para que Hangfire lo cree'
    END as schema_status;

-- 2. Listar todas las tablas de Hangfire creadas
-- ============================================================================
SELECT 
    '📋 Tablas de Hangfire:' as info,
    table_name 
FROM information_schema.tables 
WHERE table_schema = 'hangfire'
ORDER BY table_name;

-- 3. Verificar que la tabla voucher_reports tiene todos los campos necesarios
-- ============================================================================
SELECT 
    '📋 Campos de voucher_reports relacionados con procesamiento:' as info,
    column_name,
    data_type,
    is_nullable
FROM information_schema.columns
WHERE table_name = 'voucher_reports'
AND column_name IN (
    'processing_started_at',
    'processing_completed_at',
    'status',
    'total_images_uploaded',
    'total_images_processed',
    'total_amount',
    'excel_file_path'
)
ORDER BY ordinal_position;

-- 4. Verificar que la tabla voucher_images tiene campos para IA
-- ============================================================================
SELECT 
    '📋 Campos de voucher_images para datos extraídos por IA:' as info,
    column_name,
    data_type,
    is_nullable
FROM information_schema.columns
WHERE table_name = 'voucher_images'
AND column_name IN (
    'ai_extracted_total',
    'ai_extracted_date',
    'ai_extracted_vendor',
    'ai_confidence',
    'ai_processing_error'
)
ORDER BY ordinal_position;

-- 5. Contar jobs en Hangfire (si ya existen tablas)
-- ============================================================================
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'hangfire' AND table_name = 'job') THEN
        RAISE NOTICE '📊 Estadísticas de Hangfire Jobs:';
        
        -- Total de jobs
        RAISE NOTICE '   Total jobs: %', (SELECT COUNT(*) FROM hangfire.job);
        
        -- Jobs por estado (últimos estados)
        RAISE NOTICE '   Jobs por estado:';
        PERFORM * FROM (
            SELECT 
                s.name as estado,
                COUNT(*) as cantidad
            FROM hangfire.job j
            JOIN hangfire.state s ON s.jobid = j.id
            WHERE s.id = (SELECT MAX(id) FROM hangfire.state WHERE jobid = j.id)
            GROUP BY s.name
            ORDER BY cantidad DESC
        ) AS stats;
    ELSE
        RAISE NOTICE '⚠️  Las tablas de Hangfire aún no existen. Inicia la aplicación para que se creen automáticamente.';
    END IF;
END $$;

-- 6. Ver últimos 5 jobs ejecutados (si existen)
-- ============================================================================
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'hangfire' AND table_name = 'job') THEN
        RAISE NOTICE '📜 Últimos 5 jobs:';
        
        PERFORM * FROM (
            SELECT 
                j.id,
                j.invocationdata::json->>'Type' as tipo_job,
                j.invocationdata::json->>'Method' as metodo,
                s.name as estado,
                s.createdat as fecha
            FROM hangfire.job j
            JOIN hangfire.state s ON s.jobid = j.id
            WHERE s.id = (SELECT MAX(id) FROM hangfire.state WHERE jobid = j.id)
            ORDER BY j.createdat DESC
            LIMIT 5
        ) AS recent_jobs;
    END IF;
END $$;

-- 7. Verificar reportes de vouchers con su estado actual
-- ============================================================================
SELECT 
    '📊 Reportes de vouchers en el sistema:' as info,
    id,
    client_id,
    month,
    year,
    status,
    total_images_uploaded,
    total_images_processed,
    total_amount,
    CASE 
        WHEN excel_file_path IS NOT NULL THEN '✅ Tiene Excel'
        ELSE '❌ Sin Excel'
    END as excel_status,
    created_at
FROM voucher_reports
ORDER BY created_at DESC
LIMIT 10;

-- 8. Verificar imágenes procesadas con IA
-- ============================================================================
SELECT 
    '📊 Imágenes procesadas con IA:' as info,
    vi.report_id,
    COUNT(*) as total_imagenes,
    COUNT(vi.ai_extracted_total) as con_total_extraido,
    COUNT(vi.ai_processing_error) as con_errores,
    SUM(vi.ai_extracted_total) as suma_total_extraido,
    AVG(vi.ai_confidence) as confianza_promedio
FROM voucher_images vi
GROUP BY vi.report_id
ORDER BY vi.report_id DESC
LIMIT 10;

-- 9. Resumen de configuración esperada
-- ============================================================================
SELECT 
    '✅ RESUMEN DE CONFIGURACIÓN' as titulo,
    '' as detalle
UNION ALL
SELECT '═══════════════════════════════', ''
UNION ALL
SELECT 'Hangfire Workers:', '5 paralelos'
UNION ALL
SELECT 'Colas configuradas:', 'vouchers (prioritaria), default'
UNION ALL
SELECT 'Dashboard URL:', '/hangfire (solo Admin)'
UNION ALL
SELECT 'Modelo IA:', 'gemini-2.0-flash-001'
UNION ALL
SELECT 'Polling frontend:', 'Cada 3 segundos'
UNION ALL
SELECT 'Storage:', 'PostgreSQL'
UNION ALL
SELECT '═══════════════════════════════', '';

-- ============================================================================
-- NOTAS FINALES
-- ============================================================================
/*
✅ Si ves todos los campos listados arriba, tu base de datos está lista
✅ Si falta el schema 'hangfire', inicia la aplicación y se creará automáticamente
✅ Las tablas voucher_reports y voucher_images ya deberían existir de migraciones anteriores
✅ No necesitas ejecutar ningún script adicional

📝 Para monitorear jobs en tiempo real:
   - Accede a https://tu-dominio/hangfire (requiere rol Admin)
   - O ejecuta: SELECT * FROM hangfire.job ORDER BY createdat DESC;

🔄 Para procesar vouchers:
   1. Ir a /Comprobantes
   2. Seleccionar cliente
   3. Crear reporte y subir imágenes
   4. Hacer clic en "Procesar con IA"
   5. El procesamiento ocurre en background
   6. La UI se actualiza cada 3 segundos automáticamente
*/
