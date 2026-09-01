-- Crear tabla client_emails con nombres de columna en PascalCase (convención de EF Core)
CREATE TABLE IF NOT EXISTS client_emails (
    "Id" SERIAL PRIMARY KEY,
    "Name" VARCHAR(200) NOT NULL,
    "Email" VARCHAR(200) NOT NULL,
    "ClientId" INTEGER NOT NULL,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    CONSTRAINT "FK_client_emails_clients_ClientId"
        FOREIGN KEY ("ClientId")
        REFERENCES clients("Id")
        ON DELETE CASCADE
);

-- Crear índice para búsquedas por cliente
CREATE INDEX IF NOT EXISTS "IX_client_emails_ClientId" ON client_emails("ClientId");

-- Crear índice único para email por cliente
CREATE UNIQUE INDEX IF NOT EXISTS "IX_client_emails_ClientId_Email" ON client_emails("ClientId", "Email");

-- Comentarios de documentación
COMMENT ON TABLE client_emails IS 'Emails adicionales asociados a cada cliente';
COMMENT ON COLUMN client_emails."Name" IS 'Nombre descriptivo del contacto';
COMMENT ON COLUMN client_emails."Email" IS 'Dirección de correo electrónico';
COMMENT ON COLUMN client_emails."ClientId" IS 'ID del cliente al que pertenece este email';
