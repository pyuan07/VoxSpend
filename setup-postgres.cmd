@echo off
echo ================================
echo    VoxSpend PostgreSQL Setup
echo ================================
echo.

echo [1/4] Starting PostgreSQL Docker container...
docker run --name voxspend-postgres ^
  -e POSTGRES_DB=VoxSpendDb_Dev ^
  -e POSTGRES_USER=voxspend_user ^
  -e POSTGRES_PASSWORD=***REMOVED*** ^
  -p 5432:5432 ^
  -v voxspend_data:/var/lib/postgresql/data ^
  -d postgres:15-alpine

if %ERRORLEVEL% neq 0 (
    echo Container might already exist, trying to start existing one...
    docker start voxspend-postgres
)

echo.
echo [2/4] Waiting for PostgreSQL to be ready...
timeout /t 10 /nobreak >nul

echo.
echo [3/4] Running database migrations...
dotnet ef database update -p VoxSpend.Data -s VoxSpend.WebApi --environment Development

if %ERRORLEVEL% neq 0 (
    echo.
    echo ERROR: Migration failed. Check the error above.
    echo Make sure PostgreSQL container is running and accessible.
    pause
    exit /b 1
)

echo.
echo [4/4] Verifying setup...
docker exec -it voxspend-postgres psql -U voxspend_user -d VoxSpendDb_Dev -c "SELECT COUNT(*) as category_count FROM \"Categories\";"

echo.
echo ================================
echo    Setup Complete! 
echo ================================
echo.
echo PostgreSQL is running on localhost:5432
echo Database: VoxSpendDb_Dev  
echo Username: voxspend_user
echo Password: ***REMOVED***
echo.
echo You can now run your VoxSpend application:
echo   cd VoxSpend.WebApi
echo   dotnet run
echo.
echo To stop PostgreSQL:
echo   docker stop voxspend-postgres
echo.
echo To start PostgreSQL later:  
echo   docker start voxspend-postgres
echo.
pause