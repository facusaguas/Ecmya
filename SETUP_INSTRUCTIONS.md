# Setup Instructions - Reports System

## Error: "foreign key constraint" on clients(id)

This error occurs because the `clients` table doesn't exist yet in your database.

## Quick Fix (Step by Step)

### Step 1: Check Database Status

First, let's check what tables exist:

```powershell
# Option A: Use the check script
.\setup-database-complete.ps1

# Option B: Check manually
psql -h localhost -p 5432 -U postgres -d emcya_db -f database/check_database.sql
```

This will tell you:
- ✅ If `clients` table exists
- ✅ If `reports` table exists  
- ✅ What you need to do next

---

### Step 2: Setup Database

#### **Option 1: Automated Setup (Recommended)**

Run the complete setup script:
```powershell
.\setup-database-complete.ps1
```

This script will:
1. Check database status
2. Create main schema if needed (roles, users, clients, etc.)
3. Create reports tables
4. Verify everything is set up correctly

#### **Option 2: Manual Setup**

If `clients` table doesn't exist, run main schema first:
```bash
psql -h localhost -p 5432 -U postgres -d emcya_db -f database/schema.sql
```

Then create reports tables:
```bash
psql -h localhost -p 5432 -U postgres -d emcya_db -f database/quick_setup_reports.sql
```

---

## Verify Setup

After running the migration, you can verify it worked by running:

```sql
-- Check if tables exist
SELECT table_name 
FROM information_schema.tables 
WHERE table_name IN ('reports', 'report_files');

-- Check reports table structure
\d reports

-- Check report_files table structure
\d report_files
```

You should see both tables listed.

---

## Database Connection Settings

Current settings (from `appsettings.json`):
- **Host:** localhost
- **Port:** 5432
- **Database:** emcya_db
- **Username:** postgres
- **Password:** sa

If your settings are different, update them in:
- `src/EMCYA.Web/appsettings.json`
- `setup-reports-tables.ps1` (if using the script)

---

## Troubleshooting

### "psql: command not found"

**Solution:** Install PostgreSQL client tools or add them to your PATH.

Download from: https://www.postgresql.org/download/windows/

### "password authentication failed"

**Solution:** Check your PostgreSQL password in `appsettings.json` and update the script accordingly.

### "relation does not exist"

**Solution:** The old `reportes` table might still exist. You have two options:

1. **Keep old data:** Run `database/migrate_reportes_to_reports.sql`
2. **Fresh start:** Run `database/quick_setup_reports.sql`

### "foreign key constraint fails"

**Solution:** Make sure the `clients` table exists first. Run:

```sql
SELECT * FROM clients LIMIT 1;
```

If this fails, you need to run the main database schema first.

---

## Complete Database Setup (If Starting Fresh)

If you're setting up the database for the first time:

1. Create the database:
   ```sql
   CREATE DATABASE emcya_db;
   ```

2. Run the main schema:
   ```bash
   psql -h localhost -p 5432 -U postgres -d emcya_db -f database/schema.sql
   ```

3. Run the reports setup:
   ```bash
   psql -h localhost -p 5432 -U postgres -d emcya_db -f database/quick_setup_reports.sql
   ```

---

## Next Steps

After successful setup:

1. Build the project:
   ```bash
   dotnet build
   ```

2. Run the application:
   ```bash
   dotnet run --project src/EMCYA.Web
   ```

3. Navigate to the Reports page and test creating a report

---

## Tables Created

### `reports` table
Stores salary reports with columns:
- `id` - Primary key
- `client_id` - Foreign key to clients
- `report_type` - Type of report (MONTHLY, BONUS, etc.)
- `month` - Month (1-12)
- `year` - Year
- `created_at` - Creation timestamp
- `updated_at` - Update timestamp
- `status` - Status (Pending, InReview, Completed)
- `created_by` - Username who created it

### `report_files` table
Stores files associated with reports:
- `id` - Primary key
- `report_id` - Foreign key to reports
- `file_name` - Original filename
- `extension` - File extension
- `file_path` - Path where file is stored
- `uploaded_at` - Upload timestamp

---

## Support

If you continue to have issues:
1. Check the PostgreSQL logs
2. Verify the connection string in `appsettings.json`
3. Ensure the `clients` table exists
4. Check that Entity Framework configuration matches the database schema
