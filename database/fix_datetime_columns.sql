-- =====================================================
-- Fix DateTime columns to use 'timestamp with time zone'
-- Ejecutar en PostgreSQL para corregir el problema de DateTime
-- =====================================================

-- Tabla voucher_reports
ALTER TABLE voucher_reports 
    ALTER COLUMN created_at TYPE timestamp with time zone USING created_at AT TIME ZONE 'UTC';

ALTER TABLE voucher_reports 
    ALTER COLUMN updated_at TYPE timestamp with time zone USING updated_at AT TIME ZONE 'UTC';

ALTER TABLE voucher_reports 
    ALTER COLUMN processing_started_at TYPE timestamp with time zone USING processing_started_at AT TIME ZONE 'UTC';

ALTER TABLE voucher_reports 
    ALTER COLUMN processing_completed_at TYPE timestamp with time zone USING processing_completed_at AT TIME ZONE 'UTC';

-- Tabla voucher_images
ALTER TABLE voucher_images 
    ALTER COLUMN uploaded_at TYPE timestamp with time zone USING uploaded_at AT TIME ZONE 'UTC';

ALTER TABLE voucher_images 
    ALTER COLUMN ai_extracted_date TYPE timestamp with time zone USING ai_extracted_date AT TIME ZONE 'UTC';

-- Verificar los cambios
SELECT 
    table_name, 
    column_name, 
    data_type 
FROM information_schema.columns 
WHERE table_name IN ('voucher_reports', 'voucher_images') 
  AND column_name LIKE '%at' OR column_name LIKE '%date'
ORDER BY table_name, ordinal_position;
