-- ============================================================
-- Quick Setup Script - Reports Tables
-- This script checks and creates the reports tables if needed
-- ============================================================

-- Check current state
DO $$
BEGIN
    RAISE NOTICE 'Checking database state...';
    
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'reportes') THEN
        RAISE NOTICE '  - Old table "reportes" EXISTS';
    ELSE
        RAISE NOTICE '  - Old table "reportes" does not exist';
    END IF;
    
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'reports') THEN
        RAISE NOTICE '  - New table "reports" EXISTS';
    ELSE
        RAISE NOTICE '  - New table "reports" does not exist';
    END IF;
    
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'report_files') THEN
        RAISE NOTICE '  - Table "report_files" EXISTS';
    ELSE
        RAISE NOTICE '  - Table "report_files" does not exist';
    END IF;
END $$;

-- Create reports table if it doesn't exist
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

-- Create indexes
CREATE INDEX IF NOT EXISTS ix_reports_client_id_year_month ON reports(client_id, year, month);
CREATE INDEX IF NOT EXISTS ix_reports_report_type ON reports(report_type);
CREATE INDEX IF NOT EXISTS ix_reports_status ON reports(status);

-- Create report_files table if it doesn't exist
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

-- Create indexes for report_files
CREATE INDEX IF NOT EXISTS ix_report_files_report_id ON report_files(report_id);
CREATE INDEX IF NOT EXISTS ix_report_files_uploaded_at ON report_files(uploaded_at);

-- Verify final state
DO $$
DECLARE
    reports_count INT;
    report_files_count INT;
BEGIN
    RAISE NOTICE '';
    RAISE NOTICE '========================================';
    RAISE NOTICE 'Setup Complete!';
    RAISE NOTICE '========================================';
    
    SELECT COUNT(*) INTO reports_count FROM reports;
    SELECT COUNT(*) INTO report_files_count FROM report_files;
    
    RAISE NOTICE 'Table "reports" exists with % records', reports_count;
    RAISE NOTICE 'Table "report_files" exists with % records', report_files_count;
    RAISE NOTICE '';
    RAISE NOTICE 'You can now use the application!';
END $$;
