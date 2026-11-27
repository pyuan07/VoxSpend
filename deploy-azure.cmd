@echo off
REM VoxSpend Azure Deployment Script for Windows
REM Prerequisites: Azure CLI installed and logged in

setlocal enabledelayedexpansion

REM Configuration
set RESOURCE_GROUP=voxspend-rg
set LOCATION=eastus
set REGISTRY_NAME=voxspendregistry
set CONTAINER_NAME=voxspend-api
set IMAGE_NAME=voxspend-api
set DNS_LABEL=voxspend-demo

echo 🚀 Starting VoxSpend deployment to Azure...

REM Check if logged into Azure
echo 📋 Checking Azure login status...
az account show >nul 2>&1
if errorlevel 1 (
    echo ❌ Please login to Azure first: az login
    exit /b 1
)

REM Create resource group
echo 📦 Creating resource group...
az group create --name %RESOURCE_GROUP% --location %LOCATION%

REM Create container registry
echo 🏭 Creating container registry...
az acr create --resource-group %RESOURCE_GROUP% --name %REGISTRY_NAME% --sku Basic

REM Get ACR login server
for /f "tokens=*" %%i in ('az acr show --name %REGISTRY_NAME% --query loginServer --output tsv') do set ACR_LOGIN_SERVER=%%i
echo 📡 ACR Login Server: %ACR_LOGIN_SERVER%

REM Enable admin access
az acr update -n %REGISTRY_NAME% --admin-enabled true

REM Get ACR credentials
for /f "tokens=*" %%i in ('az acr credential show --name %REGISTRY_NAME% --query username --output tsv') do set ACR_USERNAME=%%i
for /f "tokens=*" %%i in ('az acr credential show --name %REGISTRY_NAME% --query passwords[0].value --output tsv') do set ACR_PASSWORD=%%i

echo 🐳 Building Docker image...
docker build -t %IMAGE_NAME% .

echo 🏷️ Tagging image...
docker tag %IMAGE_NAME% %ACR_LOGIN_SERVER%/%IMAGE_NAME%:latest

echo 📡 Logging into ACR...
az acr login --name %REGISTRY_NAME%

echo ⬆️ Pushing image to registry...
docker push %ACR_LOGIN_SERVER%/%IMAGE_NAME%:latest

echo 📝 Please provide the following environment variables:
echo ❓ Enter your Supabase database connection string:
echo    Format: postgresql://postgres:[PASSWORD]@[PROJECT-REF].supabase.co:5432/postgres
set /p DATABASE_URL="DATABASE_URL: "

set /p JWT_SECRET="JWT_SECRET (min 32 characters): "
set /p OPENROUTER_API_KEY="OPENROUTER_API_KEY: "
set /p FRONTEND_URL="FRONTEND_URL (e.g., https://voxspend.pages.dev): "

REM Optional environment variables
set /p DEEPGRAM_API_KEY="DEEPGRAM_API_KEY (optional, press enter to skip): "
set /p GOOGLE_CLIENT_ID="GOOGLE_CLIENT_ID (optional, press enter to skip): "
set /p GOOGLE_CLIENT_SECRET="GOOGLE_CLIENT_SECRET (optional, press enter to skip): "

REM Prepare environment variables
set ENV_VARS=DATABASE_URL="%DATABASE_URL%" JWT_SECRET="%JWT_SECRET%" OPENROUTER_API_KEY="%OPENROUTER_API_KEY%" FRONTEND_URL="%FRONTEND_URL%" ASPNETCORE_ENVIRONMENT=Production

if not "%DEEPGRAM_API_KEY%"=="" set ENV_VARS=%ENV_VARS% DEEPGRAM_API_KEY="%DEEPGRAM_API_KEY%"
if not "%GOOGLE_CLIENT_ID%"=="" set ENV_VARS=%ENV_VARS% GOOGLE_CLIENT_ID="%GOOGLE_CLIENT_ID%"
if not "%GOOGLE_CLIENT_SECRET%"=="" set ENV_VARS=%ENV_VARS% GOOGLE_CLIENT_SECRET="%GOOGLE_CLIENT_SECRET%"

echo 🚢 Deploying container to Azure Container Instances...
az container create ^
    --resource-group %RESOURCE_GROUP% ^
    --name %CONTAINER_NAME% ^
    --image %ACR_LOGIN_SERVER%/%IMAGE_NAME%:latest ^
    --cpu 1 ^
    --memory 1 ^
    --registry-login-server %ACR_LOGIN_SERVER% ^
    --registry-username %ACR_USERNAME% ^
    --registry-password %ACR_PASSWORD% ^
    --dns-name-label %DNS_LABEL% ^
    --ports 8080 ^
    --environment-variables %ENV_VARS% ^
    --restart-policy Always

REM Get the public URL
for /f "tokens=*" %%i in ('az container show --resource-group %RESOURCE_GROUP% --name %CONTAINER_NAME% --query ipAddress.fqdn --output tsv') do set PUBLIC_URL=%%i

echo ✅ Deployment completed successfully!
echo 🌐 Your API is available at: https://%PUBLIC_URL%:8080
echo 🏥 Health check: https://%PUBLIC_URL%:8080/healthcheck
echo 📚 Swagger docs: https://%PUBLIC_URL%:8080/swagger
echo.
echo 📝 Next steps:
echo 1. Update your Cloudflare Pages environment variable VITE_API_BASE_URL to: https://%PUBLIC_URL%:8080/api
echo 2. Redeploy your frontend on Cloudflare Pages
echo 3. Test the complete application
echo.
echo 🔍 To check container status: az container show --resource-group %RESOURCE_GROUP% --name %CONTAINER_NAME%
echo 📄 To view logs: az container logs --resource-group %RESOURCE_GROUP% --name %CONTAINER_NAME%

pause