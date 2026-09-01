-- Crear tabla voucher_reports con nombres de columna en PascalCase (convención de EF Core)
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

-- Crear índices para búsquedas comunes
CREATE INDEX IF NOT EXISTS "IX_voucher_reports_UserId" ON voucher_reports("UserId");
CREATE INDEX IF NOT EXISTS "IX_voucher_reports_ClientId" ON voucher_reports("ClientId");
CREATE INDEX IF NOT EXISTS "IX_voucher_reports_Status" ON voucher_reports("Status");
CREATE INDEX IF NOT EXISTS "IX_voucher_reports_Month_Year" ON voucher_reports("Month", "Year");
CREATE INDEX IF NOT EXISTS "IX_voucher_reports_CreatedAt" ON voucher_reports("CreatedAt" DESC);

-- Comentarios de documentación
COMMENT ON TABLE voucher_reports IS 'Reportes de procesamiento de vouchers/comprobantes con IA';
COMMENT ON COLUMN voucher_reports."UserId" IS 'ID del usuario que creó el reporte';
COMMENT ON COLUMN voucher_reports."ClientId" IS 'ID del cliente asociado (opcional)';
COMMENT ON COLUMN voucher_reports."ClientName" IS 'Nombre del cliente (desnormalizado para performance)';
COMMENT ON COLUMN voucher_reports."Month" IS 'Mes del reporte (1-12)';
COMMENT ON COLUMN voucher_reports."Year" IS 'Año del reporte';
COMMENT ON COLUMN voucher_reports."Status" IS 'Estado del procesamiento: Pending, Processing, Completed, Failed';
COMMENT ON COLUMN voucher_reports."ExcelUrl" IS 'URL del archivo Excel generado con los datos extraídos';
COMMENT ON COLUMN voucher_reports."ErrorMessage" IS 'Mensaje de error si el procesamiento falló';
COMMENT ON COLUMN voucher_reports."ProcessedAt" IS 'Fecha y hora en que se completó el procesamiento';
