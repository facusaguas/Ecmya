-- ============================================================
-- Agregar columna Arca a la tabla clients
-- ============================================================

ALTER TABLE clients 
ADD COLUMN IF NOT EXISTS arca VARCHAR(13);

COMMENT ON COLUMN clients.arca IS 'Número de identificación Arca (formato similar a CUIT: 20-12345678-9)';
