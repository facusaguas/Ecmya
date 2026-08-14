-- ============================================================
-- Report Files Table - PostgreSQL
-- This table stores multiple files associated with each report
-- ============================================================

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

-- Create indexes to optimize searches
CREATE INDEX IF NOT EXISTS ix_report_files_report_id ON report_files(report_id);
CREATE INDEX IF NOT EXISTS ix_report_files_uploaded_at ON report_files(uploaded_at);

-- Comments for documentation
COMMENT ON TABLE report_files IS 'Stores files associated with each salary report';
COMMENT ON COLUMN report_files.report_id IS 'ID of the report to which the file belongs';
COMMENT ON COLUMN report_files.file_name IS 'Original file name';
COMMENT ON COLUMN report_files.extension IS 'File extension (e.g., .pdf, .xlsx, .docx)';
COMMENT ON COLUMN report_files.file_path IS 'Full path where the file is stored on the server';
COMMENT ON COLUMN report_files.uploaded_at IS 'Date and time when the file was uploaded';
