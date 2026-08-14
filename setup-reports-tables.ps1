# ============================================================
# PowerShell Script to Setup Reports Tables
# ============================================================

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "EMCYA - Setup Reports Tables" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Database connection parameters
$dbHost = "localhost"
$dbPort = "5432"
$dbName = "emcya_db"
$dbUser = "postgres"
$dbPassword = "sa"

Write-Host "Connecting to database: $dbName" -ForegroundColor Yellow
Write-Host ""

# Check if psql is available
try {
    $psqlVersion = psql --version
    Write-Host "Found: $psqlVersion" -ForegroundColor Green
} catch {
    Write-Host "ERROR: psql command not found!" -ForegroundColor Red
    Write-Host "Please install PostgreSQL client tools or add them to your PATH" -ForegroundColor Red
    Write-Host ""
    Write-Host "You can download PostgreSQL from: https://www.postgresql.org/download/" -ForegroundColor Yellow
    exit 1
}

Write-Host ""
Write-Host "Executing migration script..." -ForegroundColor Yellow
Write-Host ""

# Set environment variable for password
$env:PGPASSWORD = $dbPassword

# Execute the SQL script
try {
    psql -h $dbHost -p $dbPort -U $dbUser -d $dbName -f "database\quick_setup_reports.sql"
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host ""
        Write-Host "========================================" -ForegroundColor Green
        Write-Host "SUCCESS! Tables created/verified" -ForegroundColor Green
        Write-Host "========================================" -ForegroundColor Green
        Write-Host ""
        Write-Host "You can now run the application with: dotnet run --project src/EMCYA.Web" -ForegroundColor Cyan
    } else {
        Write-Host ""
        Write-Host "ERROR: Migration failed with exit code $LASTEXITCODE" -ForegroundColor Red
        Write-Host "Please check the error messages above" -ForegroundColor Red
        exit $LASTEXITCODE
    }
} catch {
    Write-Host ""
    Write-Host "ERROR: Failed to execute migration" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
} finally {
    # Clear password from environment
    Remove-Item Env:\PGPASSWORD -ErrorAction SilentlyContinue
}

Write-Host ""
Write-Host "Press any key to continue..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
