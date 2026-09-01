-- ============================================================================
-- Script de Creación de Tablas: Sistema de Vouchers con IA
-- ============================================================================
-- Descripción: Crea las tablas necesarias para el módulo de procesamiento
--              de vouchers/comprobantes con Inteligencia Artificial (Gemini/OpenAI)
-- 
-- Tablas creadas:
--   1. voucher_reports - Reportes de procesamiento
--   2. voucher_images  - Imágenes de vouchers asociadas
--
-- Dependencias: 
--   - Tabla 'users' debe existir
--   - Tabla 'clients' debe existir
-- ============================================================================

-- Verificar que existan las tablas dependientes
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'users') THEN
        RAISE EXCEPTION 'La tabla "users" no existe. Créala primero.';
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'clients') THEN
        RAISE EXCEPTION 'La tabla "clients" no existe. Créala primero.';
    END IF;
END $$;

-- ============================================================================
-- TABLA: voucher_reports
-- ============================================================================

-- Crear tabla voucher_reports
CREATE TABLE IF NOT EXISTS voucher_reports (
    "Id" SERIAL PRIMARY KEY,
    "UserId" INTEGER NOT NULL,
    "ClientId" INTEGER,
    "ClientName" VARCHAR(200),
    "Month" INTEGER NOT NULL CHECK ("Month" >= 1 AND "Month" <= 12),
    "Year" INTEGER NOT NULL CHECK ("Year" >= 2000),
    "Status" VARCHAR(50) NOT NULL DEFAULT 'Pending',
    "ExcelUrl" TEXT,
    "ErrorMessage" TEXT,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "ProcessedAt" TIMESTAMP WITH TIME ZONE,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    CONSTRAINT "FK_voucher_reports_users_UserId"
        FOREIGN KEY ("UserId")
        REFERENCES users("Id")
        ON DELETE CASCADE,
    CONSTRAINT "FK_voucher_reports_clients_ClientId"
        FOREIGN KEY ("ClientId")
        REFERENCES clients("Id")
        ON DELETE SET NULL,
    CONSTRAINT "CK_voucher_reports_Status"
        CHECK ("Status" IN ('Pending', 'Processing', 'Completed', 'Failed'))
);

-- Índices para voucher_reports
CREATE INDEX IF NOT EXISTS "IX_voucher_reports_UserId" 
    ON voucher_reports("UserId");

CREATE INDEX IF NOT EXISTS "IX_voucher_reports_ClientId" 
    ON voucher_reports("ClientId");

CREATE INDEX IF NOT EXISTS "IX_voucher_reports_Status" 
    ON voucher_reports("Status");

CREATE INDEX IF NOT EXISTS "IX_voucher_reports_Month_Year" 
    ON voucher_reports("Month", "Year");

CREATE INDEX IF NOT EXISTS "IX_voucher_reports_CreatedAt" 
    ON voucher_reports("CreatedAt" DESC);

-- Comentarios de documentación
COMMENT ON TABLE voucher_reports IS 
    'Reportes de procesamiento de vouchers/comprobantes con IA (Gemini/OpenAI Vision)';

COMMENT ON COLUMN voucher_reports."UserId" IS 
    'ID del usuario que creó el reporte';

COMMENT ON COLUMN voucher_reports."ClientId" IS 
    'ID del cliente asociado (opcional, puede ser NULL)';

COMMENT ON COLUMN voucher_reports."ClientName" IS 
    'Nombre del cliente (desnormalizado para performance en listados)';

COMMENT ON COLUMN voucher_reports."Month" IS 
    'Mes del reporte (1-12)';

COMMENT ON COLUMN voucher_reports."Year" IS 
    'Año del reporte (>= 2000)';

COMMENT ON COLUMN voucher_reports."Status" IS 
    'Estado del procesamiento: Pending (inicial), Processing (en proceso), Completed (exitoso), Failed (error)';

COMMENT ON COLUMN voucher_reports."ExcelUrl" IS 
    'URL del archivo Excel generado con los datos extraídos por la IA';

COMMENT ON COLUMN voucher_reports."ErrorMessage" IS 
    'Mensaje de error si el procesamiento falló (NULL si exitoso)';

COMMENT ON COLUMN voucher_reports."ProcessedAt" IS 
    'Fecha y hora UTC en que se completó el procesamiento (NULL si aún no procesado)';

-- ============================================================================
-- TABLA: voucher_images
-- ============================================================================

-- Crear tabla voucher_images
CREATE TABLE IF NOT EXISTS voucher_images (
    "Id" SERIAL PRIMARY KEY,
    "ReportId" INTEGER NOT NULL,
    "FileName" VARCHAR(255) NOT NULL,
    "ImagePath" TEXT NOT NULL,
    "ImageUrl" TEXT,
    "FileSize" BIGINT,
    "MimeType" VARCHAR(100),
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    CONSTRAINT "FK_voucher_images_voucher_reports_ReportId"
        FOREIGN KEY ("ReportId")
        REFERENCES voucher_reports("Id")
        ON DELETE CASCADE
);

-- Índices para voucher_images
CREATE INDEX IF NOT EXISTS "IX_voucher_images_ReportId" 
    ON voucher_images("ReportId");

CREATE INDEX IF NOT EXISTS "IX_voucher_images_FileName" 
    ON voucher_images("FileName");

CREATE INDEX IF NOT EXISTS "IX_voucher_images_CreatedAt" 
    ON voucher_images("CreatedAt" DESC);

-- Comentarios de documentación
COMMENT ON TABLE voucher_images IS 
    'Imágenes de vouchers/comprobantes asociadas a cada reporte';

COMMENT ON COLUMN voucher_images."ReportId" IS 
    'ID del reporte al que pertenece esta imagen (relación 1:N)';

COMMENT ON COLUMN voucher_images."FileName" IS 
    'Nombre original del archivo subido por el usuario';

COMMENT ON COLUMN voucher_images."ImagePath" IS 
    'Ruta física relativa del archivo (ej: uploads/vouchers/123/image_456.jpg)';

COMMENT ON COLUMN voucher_images."ImageUrl" IS 
    'URL pública para acceder a la imagen (puede ser relativa o absoluta)';

COMMENT ON COLUMN voucher_images."FileSize" IS 
    'Tamaño del archivo en bytes';

COMMENT ON COLUMN voucher_images."MimeType" IS 
    'Tipo MIME del archivo (image/jpeg, image/png, application/pdf)';

-- ============================================================================
-- VERIFICACIÓN Y RESUMEN
-- ============================================================================

-- Mostrar información de las tablas creadas
DO $$
DECLARE
    report_count INTEGER;
    image_count INTEGER;
BEGIN
    SELECT COUNT(*) INTO report_count FROM voucher_reports;
    SELECT COUNT(*) INTO image_count FROM voucher_images;
    
    RAISE NOTICE '════════════════════════════════════════════════════════';
    RAISE NOTICE 'Tablas de Vouchers creadas exitosamente';
    RAISE NOTICE '════════════════════════════════════════════════════════';
    RAISE NOTICE 'Tabla voucher_reports: % registros', report_count;
    RAISE NOTICE 'Tabla voucher_images: % registros', image_count;
    RAISE NOTICE '════════════════════════════════════════════════════════';
END $$;
