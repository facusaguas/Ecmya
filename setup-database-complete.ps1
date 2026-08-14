# ============================================================
# Complete Database Setup Script
# ============================================================

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "EMCYA - Complete Database Setup" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Database connection parameters
$dbHost = "localhost"
$dbPort = "5432"
$dbName = "emcya_db"
$dbUser = "postgres"
$dbPassword = "sa"

# Check if psql is available
Write-Host "Checking PostgreSQL client..." -ForegroundColor Yellow
try {
    $psqlVersion = psql --version 2>&1
    Write-Host "Found: $psqlVersion" -ForegroundColor Green
} catch {
    Write-Host "ERROR: psql command not found!" -ForegroundColor Red
    Write-Host "Please install PostgreSQL client tools" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "Step 1: Checking database status..." -ForegroundColor Yellow
Write-Host ""

# Set environment variable for password
$env:PGPASSWORD = $dbPassword

# Check database status
try {
    psql -h $dbHost -p $dbPort -U $dbUser -d $dbName -f "database\check_database.sql" 2>&1 | Tee-Object -Variable checkOutput
    
    # Check if clients table exists
    if ($checkOutput -match "clients.*DOES NOT EXIST") {
        Write-Host ""
        Write-Host "========================================" -ForegroundColor Yellow
        Write-Host "Main schema needs to be created first!" -ForegroundColor Yellow
        Write-Host "========================================" -ForegroundColor Yellow
        Write-Host ""
        
        $response = Read-Host "Do you want to create the main schema now? (y/n)"
        
        if ($response -eq 'y' -or $response -eq 'Y') {
            Write-Host ""
            Write-Host "Step 2: Creating main schema..." -ForegroundColor Yellow
            Write-Host ""
            
            psql -h $dbHost -p $dbPort -U $dbUser -d $dbName -f "database\schema.sql"
            
            if ($LASTEXITCODE -ne 0) {
                Write-Host ""
                Write-Host "ERROR: Failed to create main schema" -ForegroundColor Red
                exit 1
            }
            
            Write-Host ""
            Write-Host "Main schema created successfully!" -ForegroundColor Green
        } else {
            Write-Host ""
            Write-Host "Please run the main schema first:" -ForegroundColor Yellow
            Write-Host "  psql -h localhost -p 5432 -U postgres -d emcya_db -f database\schema.sql" -ForegroundColor Cyan
            exit 0
        }
    }
    
    Write-Host ""
    Write-Host "Step 3: Creating reports tables..." -ForegroundColor Yellow
    Write-Host ""
    
    psql -h $dbHost -p $dbPort -U $dbUser -d $dbName -f "database\quick_setup_reports.sql"
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host ""
        Write-Host "========================================" -ForegroundColor Green
        Write-Host "SUCCESS! Database is ready" -ForegroundColor Green
        Write-Host "========================================" -ForegroundColor Green
        Write-Host ""
        Write-Host "You can now run the application:" -ForegroundColor Cyan
        Write-Host "  dotnet run --project src/EMCYA.Web" -ForegroundColor White
    } else {
        Write-Host ""
        Write-Host "ERROR: Failed to create reports tables" -ForegroundColor Red
        exit 1
    }
    
} catch {
    Write-Host ""
    Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
} finally {
    Remove-Item Env:\PGPASSWORD -ErrorAction SilentlyContinue
}

Write-Host ""
Write-Host "Press any key to continue..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
