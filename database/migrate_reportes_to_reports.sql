-- ============================================================
-- Data Migration Script: reportes → reports
-- This script migrates existing data from the old Spanish table
-- to the new English table structure
-- ============================================================

-- STEP 1: Check if old table exists and has data
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'reportes') THEN
        RAISE NOTICE 'Old reportes table found. Proceeding with migration...';
    ELSE
        RAISE NOTICE 'Old reportes table not found. No migration needed.';
    END IF;
END $$;

-- STEP 2: Create new reports table if it doesn't exist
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

-- STEP 3: Create indexes
CREATE INDEX IF NOT EXISTS ix_reports_client_id_year_month ON reports(client_id, year, month);
CREATE INDEX IF NOT EXISTS ix_reports_report_type ON reports(report_type);
CREATE INDEX IF NOT EXISTS ix_reports_status ON reports(status);

-- STEP 4: Migrate data from old table to new table (if old table exists)
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'reportes') THEN
        INSERT INTO reports (
            id,
            client_id,
            report_type,
            month,
            year,
            created_at,
            updated_at,
            status,
            created_by
        )
        SELECT 
            id,
            client_id,
            tipo_reporte,
            mes,
            anio,
            fecha_creacion,
            fecha_actualizacion,
            estado,
            usuario_creador
        FROM reportes
        ON CONFLICT (id) DO NOTHING;
        
        RAISE NOTICE 'Data migrated from reportes to reports';
        
        -- Update sequence to match max id
        PERFORM setval('reports_id_seq', (SELECT COALESCE(MAX(id), 1) FROM reports));
        RAISE NOTICE 'Sequence updated';
    END IF;
END $$;

-- STEP 5: Create report_files table if it doesn't exist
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

-- STEP 6: Migrate file references if old table exists
-- Note: This is only if you had archivo_url in the old table
DO $$
DECLARE
    reporte_record RECORD;
BEGIN
    IF EXISTS (
        SELECT 1 
        FROM information_schema.columns 
        WHERE table_name = 'reportes' 
        AND column_name = 'archivo_url'
    ) THEN
        FOR reporte_record IN 
            SELECT id, archivo_url, client_id, mes, anio
            FROM reportes 
            WHERE archivo_url IS NOT NULL AND archivo_url != ''
        LOOP
            INSERT INTO report_files (
                report_id,
                file_name,
                extension,
                file_path,
                uploaded_at
            ) VALUES (
                reporte_record.id,
                'legacy_file',
                '.pdf',
                reporte_record.archivo_url,
                NOW()
            );
        END LOOP;
        
        RAISE NOTICE 'Legacy file URLs migrated to report_files';
    END IF;
END $$;

-- STEP 7: Verification - Show counts
DO $$
DECLARE
    old_count INT := 0;
    new_count INT := 0;
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'reportes') THEN
        SELECT COUNT(*) INTO old_count FROM reportes;
    END IF;
    
    SELECT COUNT(*) INTO new_count FROM reports;
    
    RAISE NOTICE 'Migration Summary:';
    RAISE NOTICE '  Old reportes table: % records', old_count;
    RAISE NOTICE '  New reports table: % records', new_count;
END $$;

-- STEP 8: Add comments
COMMENT ON TABLE reports IS 'Stores salary reports for clients';
COMMENT ON COLUMN reports.client_id IS 'Reference to the client who owns this report';
COMMENT ON COLUMN reports.report_type IS 'Type of report (e.g., MONTHLY, BONUS, ANNUAL)';
COMMENT ON COLUMN reports.month IS 'Month of the report (1-12)';
COMMENT ON COLUMN reports.year IS 'Year of the report';
COMMENT ON COLUMN reports.created_at IS 'Timestamp when the report was created';
COMMENT ON COLUMN reports.updated_at IS 'Timestamp when the report was last updated';
COMMENT ON COLUMN reports.status IS 'Current status (e.g., Pending, InReview, Completed)';
COMMENT ON COLUMN reports.created_by IS 'Username or email of the user who created the report';

COMMENT ON TABLE report_files IS 'Stores files associated with each salary report';
COMMENT ON COLUMN report_files.report_id IS 'ID of the report to which the file belongs';
COMMENT ON COLUMN report_files.file_name IS 'Original file name';
COMMENT ON COLUMN report_files.extension IS 'File extension (e.g., .pdf, .xlsx, .docx)';
COMMENT ON COLUMN report_files.file_path IS 'Full path where the file is stored on the server';
COMMENT ON COLUMN report_files.uploaded_at IS 'Date and time when the file was uploaded';

-- STEP 9: (OPTIONAL) Drop old table - UNCOMMENT ONLY AFTER VERIFYING DATA
-- WARNING: This will permanently delete the old table!
/*
DROP TABLE IF EXISTS reportes CASCADE;
RAISE NOTICE 'Old reportes table dropped';
*/

RAISE NOTICE '========================================';
RAISE NOTICE 'Migration completed!';
RAISE NOTICE 'Review the data in the reports table.';
RAISE NOTICE 'If everything looks good, uncomment STEP 9 to drop the old table.';
RAISE NOTICE '========================================';
