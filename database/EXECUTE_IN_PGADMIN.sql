-- ============================================================
-- COPY AND PASTE THIS ENTIRE FILE IN pgAdmin
-- ============================================================
-- Instructions:
-- 1. Open pgAdmin
-- 2. Connect to PostgreSQL server
-- 3. Right-click on database "emcya_db"
-- 4. Select "Query Tool"
-- 5. Copy and paste this entire file
-- 6. Click "Execute" (F5)
-- ============================================================

-- STEP 1: Create main tables if they don't exist
-- ============================================================

\echo 'Creating roles table...';
CREATE TABLE IF NOT EXISTS roles (
    id          SERIAL PRIMARY KEY,
    name        VARCHAR(50)  NOT NULL UNIQUE,
    description VARCHAR(200) NOT NULL DEFAULT '',
    created_at  TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at  TIMESTAMPTZ
);

INSERT INTO roles (id, name, description, created_at) VALUES
    (1, 'Admin',       'Administrador del sistema',   NOW()),
    (2, 'Colaborador', 'Colaborador de la empresa',   NOW()),
    (3, 'Cliente',     'Cliente con acceso limitado', NOW())
ON CONFLICT (id) DO NOTHING;

\echo 'Creating users table...';
CREATE TABLE IF NOT EXISTS users (
    id            SERIAL PRIMARY KEY,
    first_name    VARCHAR(100) NOT NULL,
    last_name     VARCHAR(100) NOT NULL,
    email         VARCHAR(200) NOT NULL UNIQUE,
    password_hash TEXT         NOT NULL,
    is_active     BOOLEAN      NOT NULL DEFAULT TRUE,
    last_login_at TIMESTAMPTZ,
    role_id       INT          NOT NULL REFERENCES roles(id) ON DELETE RESTRICT,
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at    TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS ix_users_email   ON users(email);
CREATE INDEX IF NOT EXISTS ix_users_role_id ON users(role_id);

\echo 'Creating clients table...';
CREATE TABLE IF NOT EXISTS clients (
    id            SERIAL PRIMARY KEY,
    first_name    VARCHAR(100) NOT NULL,
    last_name     VARCHAR(100) NOT NULL,
    email         VARCHAR(200) NOT NULL UNIQUE,
    password_hash TEXT         NOT NULL,
    phone         VARCHAR(30),
    company       VARCHAR(200),
    is_active     BOOLEAN      NOT NULL DEFAULT TRUE,
    last_login_at TIMESTAMPTZ,
    role_id       INT          NOT NULL REFERENCES roles(id) ON DELETE RESTRICT,
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at    TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS ix_clients_email   ON clients(email);
CREATE INDEX IF NOT EXISTS ix_clients_role_id ON clients(role_id);

-- Insert default users if they don't exist
INSERT INTO users (first_name, last_name, email, password_hash, is_active, role_id, created_at) VALUES
    ('Admin', 'EMCYA', 'admin@emcya.com', '$2a$11$A7Tqmwa/2J5TzD6VvSZECeltSrp7w5af0iTNq/hpmBP9neUzxFVwG', TRUE, 1, NOW()),
    ('Juan', 'Pérez', 'colaborador@emcya.com', '$2a$11$7mVaztJW6qTt3NpKUrvBGu5ZM1v3dHfDZhICZdg6vsOTdeu5Bf.DK', TRUE, 2, NOW())
ON CONFLICT (email) DO NOTHING;

INSERT INTO clients (first_name, last_name, email, password_hash, is_active, role_id, created_at) VALUES
    ('María', 'García', 'cliente@emcya.com', '$2a$11$/2VpAV9bqsrA69MifCjl9eLRRZXILupkztZRggt1nbutv5gX1FBiC', TRUE, 3, NOW())
ON CONFLICT (email) DO NOTHING;

-- STEP 2: Create reports tables
-- ============================================================

\echo 'Creating reports table...';
CREATE TABLE IF NOT EXISTS reports (
    id                  SERIAL PRIMARY KEY,
    client_id           INT NOT NULL,
    report_type         VARCHAR(50) NOT NULL,
    month               INT NOT NULL CHECK (month BETWEEN 1 AND 12),
    year                INT NOT NULL CHECK (year BETWEEN 2000 AND 2100),
    created_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at          TIMESTAMPTZ,
    status              VARCHAR(20) NOT NULL DEFAULT 'Pending',
    created_by          VARCHAR(100),
    
    CONSTRAINT fk_reports_clients FOREIGN KEY (client_id) 
        REFERENCES clients(id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS ix_reports_client_id_year_month ON reports(client_id, year, month);
CREATE INDEX IF NOT EXISTS ix_reports_report_type ON reports(report_type);
CREATE INDEX IF NOT EXISTS ix_reports_status ON reports(status);

\echo 'Creating report_files table...';
CREATE TABLE IF NOT EXISTS report_files (
    id              SERIAL PRIMARY KEY,
    report_id       INT NOT NULL,
    file_name       VARCHAR(255) NOT NULL,
    extension       VARCHAR(50) NOT NULL,
    file_path       VARCHAR(500) NOT NULL,
    uploaded_at     TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    
    CONSTRAINT fk_report_files_reports FOREIGN KEY (report_id) 
        REFERENCES reports(id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS ix_report_files_report_id ON report_files(report_id);
CREATE INDEX IF NOT EXISTS ix_report_files_uploaded_at ON report_files(uploaded_at);

-- STEP 3: Verification
-- ============================================================

DO $$
DECLARE
    roles_count INT;
    users_count INT;
    clients_count INT;
    reports_count INT;
    files_count INT;
BEGIN
    SELECT COUNT(*) INTO roles_count FROM roles;
    SELECT COUNT(*) INTO users_count FROM users;
    SELECT COUNT(*) INTO clients_count FROM clients;
    SELECT COUNT(*) INTO reports_count FROM reports;
    SELECT COUNT(*) INTO files_count FROM report_files;
    
    RAISE NOTICE '';
    RAISE NOTICE '========================================';
    RAISE NOTICE 'DATABASE SETUP COMPLETE!';
    RAISE NOTICE '========================================';
    RAISE NOTICE 'Table "roles" has % records', roles_count;
    RAISE NOTICE 'Table "users" has % records', users_count;
    RAISE NOTICE 'Table "clients" has % records', clients_count;
    RAISE NOTICE 'Table "reports" has % records', reports_count;
    RAISE NOTICE 'Table "report_files" has % records', files_count;
    RAISE NOTICE '';
    RAISE NOTICE 'You can now run the application!';
    RAISE NOTICE '========================================';
END $$;

-- Show all tables created
SELECT 
    table_name,
    (SELECT COUNT(*) 
     FROM information_schema.columns 
     WHERE table_name = t.table_name) as column_count
FROM information_schema.tables t
WHERE table_name IN ('roles', 'users', 'clients', 'reports', 'report_files')
ORDER BY table_name;
