-- ============================================================
-- Salary Reports Table - PostgreSQL
-- ============================================================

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

-- Create indexes to optimize searches
CREATE INDEX IF NOT EXISTS ix_reports_client_id_year_month ON reports(client_id, year, month);
CREATE INDEX IF NOT EXISTS ix_reports_report_type ON reports(report_type);
CREATE INDEX IF NOT EXISTS ix_reports_status ON reports(status);

-- Add comments for documentation
COMMENT ON TABLE reports IS 'Stores salary reports for clients';
COMMENT ON COLUMN reports.client_id IS 'Reference to the client who owns this report';
COMMENT ON COLUMN reports.report_type IS 'Type of report (e.g., MONTHLY, BONUS, ANNUAL)';
COMMENT ON COLUMN reports.month IS 'Month of the report (1-12)';
COMMENT ON COLUMN reports.year IS 'Year of the report';
COMMENT ON COLUMN reports.created_at IS 'Timestamp when the report was created';
COMMENT ON COLUMN reports.updated_at IS 'Timestamp when the report was last updated';
COMMENT ON COLUMN reports.status IS 'Current status (e.g., Pending, InReview, Completed)';
COMMENT ON COLUMN reports.created_by IS 'Username or email of the user who created the report';

-- Insert sample records (optional)
-- Uncomment if you want test data
/*
INSERT INTO reports (client_id, report_type, month, year, status, created_by) VALUES
(1, 'MONTHLY', 1, 2026, 'Completed', 'admin@emcya.com'),
(1, 'MONTHLY', 2, 2026, 'InReview', 'admin@emcya.com'),
(1, 'BONUS', 6, 2025, 'Completed', 'admin@emcya.com');
*/
