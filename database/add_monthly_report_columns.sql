-- Migration: Add monthly report Excel extracted values to reports table
-- Date: 2026-08-25
-- Description: Adds columns to store values extracted from "Proyeccion" Excel files

-- Add new columns for monthly report data
ALTER TABLE reports 
ADD COLUMN IF NOT EXISTS f931_value NUMERIC(15,2),
ADD COLUMN IF NOT EXISTS sp_value NUMERIC(15,2),
ADD COLUMN IF NOT EXISTS soipa_value NUMERIC(15,2),
ADD COLUMN IF NOT EXISTS uthgra_value NUMERIC(15,2),
ADD COLUMN IF NOT EXISTS autonomos_value NUMERIC(15,2);

-- Add comments for documentation
COMMENT ON COLUMN reports.f931_value IS 'F931 value extracted from Proyeccion Excel file (Monthly reports only)';
COMMENT ON COLUMN reports.sp_value IS 'SP value extracted from Proyeccion Excel file (Monthly reports only)';
COMMENT ON COLUMN reports.soipa_value IS 'SOIPA value extracted from Proyeccion Excel file (Monthly reports only)';
COMMENT ON COLUMN reports.uthgra_value IS 'UTHGRA value extracted from Proyeccion Excel file (Monthly reports only)';
COMMENT ON COLUMN reports.autonomos_value IS 'Autonomos value extracted from Proyeccion Excel file (Monthly reports only)';

-- Verify the columns were added
SELECT column_name, data_type, is_nullable
FROM information_schema.columns
WHERE table_name = 'reports' 
  AND column_name IN ('f931_value', 'sp_value', 'soipa_value', 'uthgra_value', 'autonomos_value')
ORDER BY column_name;
