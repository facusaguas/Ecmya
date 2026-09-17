-- ============================================================================
-- Diagnóstico de Reporte Atascado en "Procesando"
-- ============================================================================
-- Ejecutar este script para diagnosticar el reporte ID 41
-- ============================================================================

-- 1. Ver información del reporte
-- ============================================================================
SELECT 
    '📊 INFORMACIÓN DEL REPORTE' as seccion,
    id,
    client_id,
    month,
    year,
    status,
    total_images_uploaded,
    total_images_processed,
    total_amount,
    excel_file_path,
    processing_started_at,
    processing_completed_at,
    created_at,
    updated_at
FROM voucher_reports
WHERE id = 41;

-- 2. Ver estado de las imágenes
-- ============================================================================
SELECT 
    '📸 ESTADO DE IMÁGENES' as seccion,
    COUNT(*) as total_imagenes,
    COUNT(ai_extracted_total) as con_total_extraido,
    COUNT(ai_processing_error) FILTER (WHERE ai_processing_error IS NOT NULL AND ai_processing_error != '') as con_errores,
    COUNT(*) FILTER (WHERE ai_extracted_total IS NULL AND (ai_processing_error IS NULL OR ai_processing_error = '')) as sin_procesar,
    SUM(ai_extracted_total) as suma_totales,
    AVG(ai_confidence) as confianza_promedio
FROM voucher_images
WHERE report_id = 41;

-- 3. Ver detalle de cada imagen
-- ============================================================================
SELECT 
    '📋 DETALLE DE IMÁGENES' as seccion,
    id,
    file_name,
    ai_extracted_total,
    ai_confidence,
    CASE 
        WHEN ai_processing_error IS NOT NULL AND ai_processing_error != '' THEN '❌ Error'
        WHEN ai_extracted_total IS NOT NULL THEN '✅ OK'
        ELSE '⏳ Sin procesar'
    END as estado,
    LEFT(COALESCE(ai_processing_error, ''), 100) as error_preview
FROM voucher_images
WHERE report_id = 41
ORDER BY id;

-- 4. Ver jobs de Hangfire relacionados
-- ============================================================================
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'hangfire' AND table_name = 'job') THEN
        RAISE NOTICE '🔄 HANGFIRE JOBS:';
        
        -- Buscar jobs que contienen el reportId 41
        PERFORM * FROM (
            SELECT 
                j.id as job_id,
                j.invocationdata::json->>'Method' as metodo,
                j.arguments as argumentos,
                s.name as estado_actual,
                s.createdat as fecha_estado,
                s.reason as razon
            FROM hangfire.job j
            LEFT JOIN hangfire.state s ON s.jobid = j.id 
                AND s.id = (SELECT MAX(id) FROM hangfire.state WHERE jobid = j.id)
            WHERE j.arguments LIKE '%41%'
            ORDER BY j.createdat DESC
            LIMIT 10
        ) AS jobs_info;
    ELSE
        RAISE NOTICE '⚠️  Tablas de Hangfire no encontradas';
    END IF;
END $$;

-- 5. Ver el último estado del job en Hangfire
-- ============================================================================
SELECT 
    '🎯 ÚLTIMO ESTADO DEL JOB' as seccion,
    j.id as job_id,
    j.invocationdata::json->>'Type' as tipo,
    j.invocationdata::json->>'Method' as metodo,
    j.arguments,
    j.createdat as creado,
    s.name as estado,
    s.createdat as fecha_estado,
    s.reason as razon,
    s.data as datos_estado
FROM hangfire.job j
LEFT JOIN hangfire.state s ON s.jobid = j.id 
    AND s.id = (SELECT MAX(id) FROM hangfire.state WHERE jobid = j.id)
WHERE j.arguments LIKE '%"41"%'
ORDER BY j.createdat DESC
LIMIT 5;

-- 6. Ver TODOS los estados del job (historial completo)
-- ============================================================================
SELECT 
    '📜 HISTORIAL COMPLETO DEL JOB' as seccion,
    j.id as job_id,
    s.id as state_id,
    s.name as estado,
    s.reason as razon,
    s.createdat as fecha,
    s.data as datos
FROM hangfire.job j
JOIN hangfire.state s ON s.jobid = j.id
WHERE j.arguments LIKE '%"41"%'
ORDER BY j.id DESC, s.createdat ASC;

-- 7. Sugerencias de acción
-- ============================================================================
SELECT 
    '💡 DIAGNÓSTICO Y SUGERENCIAS' as titulo,
    '' as detalle
UNION ALL
SELECT '═══════════════════════════════', ''
UNION ALL
SELECT 'Si el job está en estado "Succeeded":', 
       '→ El procesamiento terminó OK, pero faltó actualizar el estado en voucher_reports'
UNION ALL
SELECT 'Si el job está en estado "Failed":', 
       '→ Ver el campo "reason" para saber qué falló'
UNION ALL
SELECT 'Si hay imágenes "sin procesar":', 
       '→ El job se interrumpió antes de terminar'
UNION ALL
SELECT 'Si ai_processing_error contiene datos:', 
       '→ Gemini API falló para esas imágenes específicas'
UNION ALL
SELECT 'Si total_images_processed = 0:', 
       '→ Ninguna imagen tuvo ExtractedTotal válido'
UNION ALL
SELECT '═══════════════════════════════', '';

-- ============================================================================
-- SCRIPT DE CORRECCIÓN (comentado - descomenta para ejecutar)
-- ============================================================================

/*
-- Opción A: Marcar como "Completado con errores" si hay datos parciales
UPDATE voucher_reports
SET 
    status = 'Completado con errores',
    processing_completed_at = NOW(),
    updated_at = NOW()
WHERE id = 41 
  AND status = 'Procesando'
  AND total_images_processed > 0;

-- Opción B: Recalcular totales y marcar como completado
WITH calculated_totals AS (
    SELECT 
        report_id,
        COUNT(*) FILTER (WHERE ai_extracted_total IS NOT NULL) as processed_count,
        SUM(ai_extracted_total) as total_amount
    FROM voucher_images
    WHERE report_id = 41
    GROUP BY report_id
)
UPDATE voucher_reports vr
SET 
    total_images_processed = ct.processed_count,
    total_amount = ct.total_amount,
    status = CASE 
        WHEN ct.processed_count = vr.total_images_uploaded THEN 'Completado'
        WHEN ct.processed_count > 0 THEN 'Completado con errores'
        ELSE 'Error'
    END,
    processing_completed_at = NOW(),
    updated_at = NOW()
FROM calculated_totals ct
WHERE vr.id = 41 AND vr.id = ct.report_id;

-- Opción C: Resetear a "Nuevo" para volver a procesar
UPDATE voucher_reports
SET 
    status = 'Nuevo',
    processing_started_at = NULL,
    processing_completed_at = NULL,
    total_images_processed = 0,
    total_amount = NULL,
    updated_at = NOW()
WHERE id = 41;

-- Luego, en la UI, volver a hacer clic en "Procesar con IA"
*/
