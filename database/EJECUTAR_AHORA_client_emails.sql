-- ===================================
-- CREAR TABLA client_emails
-- EJECUTAR ESTE SCRIPT EN pgAdmin
-- ===================================

-- Verificar si la tabla ya existe
DO $$ 
BEGIN
    IF EXISTS (SELECT FROM pg_tables WHERE schemaname = 'public' AND tablename = 'client_emails') THEN
        RAISE NOTICE 'La tabla client_emails ya existe. No se creará de nuevo.';
    ELSE
        -- Crear tabla client_emails
        CREATE TABLE client_emails (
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
        CREATE INDEX "IX_client_emails_ClientId" ON client_emails("ClientId");

        -- Crear índice único para email por cliente
        CREATE UNIQUE INDEX "IX_client_emails_ClientId_Email" ON client_emails("ClientId", "Email");

        RAISE NOTICE 'Tabla client_emails creada exitosamente!';
    END IF;
END $$;

-- Verificar que se creó correctamente
SELECT 
    'Tabla client_emails creada' as status,
    COUNT(*) as total_emails
FROM client_emails;
