-- Crear tabla voucher_images con nombres de columna en PascalCase (convención de EF Core)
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

-- Crear índices para búsquedas comunes
CREATE INDEX IF NOT EXISTS "IX_voucher_images_ReportId" ON voucher_images("ReportId");
CREATE INDEX IF NOT EXISTS "IX_voucher_images_FileName" ON voucher_images("FileName");
CREATE INDEX IF NOT EXISTS "IX_voucher_images_CreatedAt" ON voucher_images("CreatedAt" DESC);

-- Comentarios de documentación
COMMENT ON TABLE voucher_images IS 'Imágenes de vouchers/comprobantes asociadas a cada reporte';
COMMENT ON COLUMN voucher_images."ReportId" IS 'ID del reporte al que pertenece esta imagen';
COMMENT ON COLUMN voucher_images."FileName" IS 'Nombre original del archivo subido';
COMMENT ON COLUMN voucher_images."ImagePath" IS 'Ruta física del archivo en el servidor (ej: wwwroot/uploads/vouchers/xxx.jpg)';
COMMENT ON COLUMN voucher_images."ImageUrl" IS 'URL pública para acceder a la imagen';
COMMENT ON COLUMN voucher_images."FileSize" IS 'Tamaño del archivo en bytes';
COMMENT ON COLUMN voucher_images."MimeType" IS 'Tipo MIME del archivo (image/jpeg, image/png, application/pdf)';
