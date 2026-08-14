-- ============================================================
-- Script to rename/recreate reports table in English
-- IMPORTANT: This script drops the old 'reportes' table
-- Make sure to backup your data before running!
-- ============================================================

-- STEP 1: Backup existing data (example - adjust as needed)
-- You should run this manually and save the output before running the DROP
/*
SELECT * FROM reportes;
*/

-- STEP 2: Drop old table (WARNING: This deletes all data!)
DROP TABLE IF EXISTS reportes CASCADE;

-- STEP 3: Create new table with English names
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

-- STEP 4: Create indexes
CREATE INDEX IF NOT EXISTS ix_reports_client_id_year_month ON reports(client_id, year, month);
CREATE INDEX IF NOT EXISTS ix_reports_report_type ON reports(report_type);
CREATE INDEX IF NOT EXISTS ix_reports_status ON reports(status);

-- STEP 5: Add documentation
COMMENT ON TABLE reports IS 'Stores salary reports for clients';
COMMENT ON COLUMN reports.client_id IS 'Reference to the client who owns this report';
COMMENT ON COLUMN reports.report_type IS 'Type of report (e.g., MONTHLY, BONUS, ANNUAL)';
COMMENT ON COLUMN reports.month IS 'Month of the report (1-12)';
COMMENT ON COLUMN reports.year IS 'Year of the report';
COMMENT ON COLUMN reports.created_at IS 'Timestamp when the report was created';
COMMENT ON COLUMN reports.updated_at IS 'Timestamp when the report was last updated';
COMMENT ON COLUMN reports.status IS 'Current status (e.g., Pending, InReview, Completed)';
COMMENT ON COLUMN reports.created_by IS 'Username or email of the user who created the report';

-- Verify that changes were applied correctly
SELECT column_name, data_type 
FROM information_schema.columns 
WHERE table_name = 'reports'
ORDER BY ordinal_position;
