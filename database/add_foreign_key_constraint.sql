-- ============================================================
-- Add Foreign Key Constraint from reports to clients
-- ============================================================

-- OPTION 1: If the reports table already exists without the constraint
-- ============================================================

-- First, check if the constraint already exists
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 
        FROM information_schema.table_constraints 
        WHERE constraint_name = 'fk_reports_clients' 
        AND table_name = 'reports'
    ) THEN
        RAISE NOTICE 'Constraint "fk_reports_clients" already exists. Skipping...';
    ELSE
        -- Add the foreign key constraint
        ALTER TABLE reports
        ADD CONSTRAINT fk_reports_clients 
        FOREIGN KEY (client_id) 
        REFERENCES clients(id) 
        ON DELETE CASCADE;
        
        RAISE NOTICE 'Constraint "fk_reports_clients" created successfully!';
    END IF;
END $$;

-- ============================================================
-- OPTION 2: If you need to drop and recreate the constraint
-- ============================================================

-- Drop the constraint if it exists (be careful with this!)
-- ALTER TABLE reports DROP CONSTRAINT IF EXISTS fk_reports_clients;

-- Recreate it
-- ALTER TABLE reports
-- ADD CONSTRAINT fk_reports_clients 
-- FOREIGN KEY (client_id) 
-- REFERENCES clients(id) 
-- ON DELETE CASCADE;

-- ============================================================
-- OPTION 3: Create the table with the constraint from scratch
-- ============================================================

-- If you want to create the table with the constraint included:
/*
CREATE TABLE reports (
    id                  SERIAL PRIMARY KEY,
    client_id           INT NOT NULL,
    report_type         VARCHAR(50) NOT NULL,
    month               INT NOT NULL CHECK (month BETWEEN 1 AND 12),
    year                INT NOT NULL CHECK (year BETWEEN 2000 AND 2100),
    created_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at          TIMESTAMPTZ,
    status              VARCHAR(20) NOT NULL DEFAULT 'Pending',
    created_by          VARCHAR(100),
    
    -- Foreign Key Constraint
    CONSTRAINT fk_reports_clients 
        FOREIGN KEY (client_id) 
        REFERENCES clients(id) 
        ON DELETE CASCADE
);
*/

-- ============================================================
-- Verify the constraint was created
-- ============================================================

SELECT 
    tc.constraint_name,
    tc.table_name,
    kcu.column_name,
    ccu.table_name AS foreign_table_name,
    ccu.column_name AS foreign_column_name,
    rc.delete_rule
FROM information_schema.table_constraints AS tc
JOIN information_schema.key_column_usage AS kcu
    ON tc.constraint_name = kcu.constraint_name
    AND tc.table_schema = kcu.table_schema
JOIN information_schema.constraint_column_usage AS ccu
    ON ccu.constraint_name = tc.constraint_name
    AND ccu.table_schema = tc.table_schema
JOIN information_schema.referential_constraints AS rc
    ON rc.constraint_name = tc.constraint_name
WHERE tc.constraint_type = 'FOREIGN KEY'
AND tc.table_name = 'reports';

-- ============================================================
-- Test the constraint
-- ============================================================

DO $$
BEGIN
    RAISE NOTICE '';
    RAISE NOTICE '========================================';
    RAISE NOTICE 'Foreign Key Constraint Summary';
    RAISE NOTICE '========================================';
    RAISE NOTICE '';
    
    IF EXISTS (
        SELECT 1 
        FROM information_schema.table_constraints 
        WHERE constraint_name = 'fk_reports_clients'
    ) THEN
        RAISE NOTICE '✓ Constraint "fk_reports_clients" is ACTIVE';
        RAISE NOTICE '  - reports.client_id → clients.id';
        RAISE NOTICE '  - ON DELETE: CASCADE';
        RAISE NOTICE '';
        RAISE NOTICE 'This means:';
        RAISE NOTICE '  1. You cannot insert a report with non-existent client_id';
        RAISE NOTICE '  2. If you delete a client, all their reports are deleted too';
    ELSE
        RAISE WARNING '✗ Constraint "fk_reports_clients" NOT FOUND';
    END IF;
    
    RAISE NOTICE '========================================';
END $$;
