-- ============================================================
-- Database Check Script
-- Verifies that all required tables exist before creating reports
-- ============================================================

\echo '========================================';
\echo 'EMCYA Database Status Check';
\echo '========================================';
\echo '';

-- Check if clients table exists
\echo 'Checking required tables...';
\echo '';

DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'clients') THEN
        RAISE NOTICE '✓ Table "clients" exists';
    ELSE
        RAISE WARNING '✗ Table "clients" DOES NOT EXIST - You need to run schema.sql first!';
    END IF;
    
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'roles') THEN
        RAISE NOTICE '✓ Table "roles" exists';
    ELSE
        RAISE WARNING '✗ Table "roles" DOES NOT EXIST';
    END IF;
    
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'users') THEN
        RAISE NOTICE '✓ Table "users" exists';
    ELSE
        RAISE WARNING '✗ Table "users" DOES NOT EXIST';
    END IF;
END $$;

\echo '';
\echo 'Checking clients table structure...';
\echo '';

-- Check clients table structure
DO $$
DECLARE
    col_record RECORD;
    has_id BOOLEAN := FALSE;
BEGIN
    FOR col_record IN 
        SELECT column_name, data_type 
        FROM information_schema.columns 
        WHERE table_name = 'clients'
        ORDER BY ordinal_position
    LOOP
        RAISE NOTICE '  Column: % (Type: %)', col_record.column_name, col_record.data_type;
        IF col_record.column_name = 'id' THEN
            has_id := TRUE;
        END IF;
    END LOOP;
    
    IF NOT has_id THEN
        RAISE WARNING 'WARNING: clients table exists but has no "id" column!';
    END IF;
END $$;

\echo '';
\echo 'Checking existing reports tables...';
\echo '';

DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'reportes') THEN
        RAISE NOTICE '  Old table "reportes" exists (Spanish naming)';
    END IF;
    
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'reports') THEN
        RAISE NOTICE '  New table "reports" exists (English naming)';
    END IF;
    
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'report_files') THEN
        RAISE NOTICE '  Table "report_files" exists';
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name IN ('reportes', 'reports')) THEN
        RAISE NOTICE '  No reports table found (this is OK for first setup)';
    END IF;
END $$;

\echo '';
\echo '========================================';
\echo 'Summary';
\echo '========================================';
\echo '';

DO $$
DECLARE
    clients_exists BOOLEAN;
    reports_exists BOOLEAN;
BEGIN
    clients_exists := EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'clients');
    reports_exists := EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name IN ('reportes', 'reports'));
    
    IF NOT clients_exists THEN
        RAISE NOTICE 'ACTION REQUIRED:';
        RAISE NOTICE '  1. Run the main schema first:';
        RAISE NOTICE '     psql -h localhost -p 5432 -U postgres -d emcya_db -f database/schema.sql';
        RAISE NOTICE '  2. Then run the reports setup:';
        RAISE NOTICE '     psql -h localhost -p 5432 -U postgres -d emcya_db -f database/quick_setup_reports.sql';
    ELSIF NOT reports_exists THEN
        RAISE NOTICE 'READY FOR SETUP:';
        RAISE NOTICE '  Run: psql -h localhost -p 5432 -U postgres -d emcya_db -f database/quick_setup_reports.sql';
    ELSE
        RAISE NOTICE 'DATABASE READY:';
        RAISE NOTICE '  All tables are set up correctly!';
    END IF;
END $$;

\echo '';
