-- ============================================================
-- MIGRATION: Modify reports system to support multiple files
-- Date: 2026-08-11
-- Description: 
--   - Creates new reports table in English (replaces reportes)
--   - Creates report_files table to store multiple files per report
-- ============================================================

-- STEP 1: Drop old table if exists (backup data first if needed!)
-- WARNING: This will delete all existing data in reportes table
DROP TABLE IF EXISTS report_files CASCADE;
DROP TABLE IF EXISTS reportes CASCADE;

-- STEP 2: Create new reports table in English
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

-- STEP 3: Create indexes to optimize searches
CREATE INDEX IF NOT EXISTS ix_reports_client_id_year_month ON reports(client_id, year, month);
CREATE INDEX IF NOT EXISTS ix_reports_report_type ON reports(report_type);
CREATE INDEX IF NOT EXISTS ix_reports_status ON reports(status);

-- STEP 4: Add comments for documentation on reports table
COMMENT ON TABLE reports IS 'Stores salary reports for clients';
COMMENT ON COLUMN reports.client_id IS 'Reference to the client who owns this report';
COMMENT ON COLUMN reports.report_type IS 'Type of report (e.g., MONTHLY, BONUS, ANNUAL)';
COMMENT ON COLUMN reports.month IS 'Month of the report (1-12)';
COMMENT ON COLUMN reports.year IS 'Year of the report';
COMMENT ON COLUMN reports.created_at IS 'Timestamp when the report was created';
COMMENT ON COLUMN reports.updated_at IS 'Timestamp when the report was last updated';
COMMENT ON COLUMN reports.status IS 'Current status (e.g., Pending, InReview, Completed)';
COMMENT ON COLUMN reports.created_by IS 'Username or email of the user who created the report';

-- STEP 5: Create the report files table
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

-- STEP 6: Create indexes to optimize searches on report_files
CREATE INDEX IF NOT EXISTS ix_report_files_report_id ON report_files(report_id);
CREATE INDEX IF NOT EXISTS ix_report_files_uploaded_at ON report_files(uploaded_at);

-- STEP 7: Add comments for documentation on report_files table
COMMENT ON TABLE report_files IS 'Stores files associated with each salary report';
COMMENT ON COLUMN report_files.report_id IS 'ID of the report to which the file belongs';
COMMENT ON COLUMN report_files.file_name IS 'Original file name';
COMMENT ON COLUMN report_files.extension IS 'File extension (e.g., .pdf, .xlsx, .docx)';
COMMENT ON COLUMN report_files.file_path IS 'Full path where the file is stored on the server (format: ClientId-Month-Year/filename.ext)';
COMMENT ON COLUMN report_files.uploaded_at IS 'Date and time when the file was uploaded';

-- STEP 8: Verify final structure
SELECT 
    column_name, 
    data_type, 
    is_nullable,
    column_default
FROM information_schema.columns 
WHERE table_name = 'reports'
ORDER BY ordinal_position;

SELECT 
    column_name, 
    data_type, 
    is_nullable,
    column_default
FROM information_schema.columns 
WHERE table_name = 'report_files'
ORDER BY ordinal_position;

-- Success message
DO $$
BEGIN
    RAISE NOTICE 'Migration completed successfully';
    RAISE NOTICE 'Reports table created with English naming';
    RAISE NOTICE 'Report_files table created successfully';
    RAISE NOTICE 'Old reportes table dropped';
END $$;
