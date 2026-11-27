#!/bin/bash

# VoxSpend Azure Deployment Script
# Prerequisites: Azure CLI installed and logged in

set -e

# Configuration
RESOURCE_GROUP="voxspend-rg"
LOCATION="eastus"
REGISTRY_NAME="voxspendregistry"
CONTAINER_NAME="voxspend-api"
IMAGE_NAME="voxspend-api"
DNS_LABEL="voxspend-demo"

echo "🚀 Starting VoxSpend deployment to Azure..."

# Check if logged into Azure
echo "📋 Checking Azure login status..."
az account show > /dev/null 2>&1 || { echo "❌ Please login to Azure first: az login"; exit 1; }

# Create resource group
echo "📦 Creating resource group..."
az group create --name $RESOURCE_GROUP --location $LOCATION

# Create container registry
echo "🏭 Creating container registry..."
az acr create --resource-group $RESOURCE_GROUP --name $REGISTRY_NAME --sku Basic

# Get ACR login server
ACR_LOGIN_SERVER=$(az acr show --name $REGISTRY_NAME --query loginServer --output tsv)
echo "📡 ACR Login Server: $ACR_LOGIN_SERVER"

# Enable admin access
az acr update -n $REGISTRY_NAME --admin-enabled true

# Get ACR credentials
ACR_USERNAME=$(az acr credential show --name $REGISTRY_NAME --query username --output tsv)
ACR_PASSWORD=$(az acr credential show --name $REGISTRY_NAME --query passwords[0].value --output tsv)

echo "🐳 Building Docker image..."
docker build -t $IMAGE_NAME .

echo "🏷️ Tagging image..."
docker tag $IMAGE_NAME $ACR_LOGIN_SERVER/$IMAGE_NAME:latest

echo "📡 Logging into ACR..."
az acr login --name $REGISTRY_NAME

echo "⬆️ Pushing image to registry..."
docker push $ACR_LOGIN_SERVER/$IMAGE_NAME:latest

echo "📝 Please provide the following environment variables:"
echo "❓ Enter your Supabase database connection string:"
echo "   Format: postgresql://postgres:[PASSWORD]@[PROJECT-REF].supabase.co:5432/postgres"
read -p "DATABASE_URL: " DATABASE_URL

read -p "JWT_SECRET (min 32 characters): " JWT_SECRET
read -p "OPENROUTER_API_KEY: " OPENROUTER_API_KEY
read -p "FRONTEND_URL (e.g., https://voxspend.pages.dev): " FRONTEND_URL

# Optional environment variables
read -p "DEEPGRAM_API_KEY (optional, press enter to skip): " DEEPGRAM_API_KEY
read -p "GOOGLE_CLIENT_ID (optional, press enter to skip): " GOOGLE_CLIENT_ID
read -p "GOOGLE_CLIENT_SECRET (optional, press enter to skip): " GOOGLE_CLIENT_SECRET

# Prepare environment variables array
ENV_VARS="DATABASE_URL=\"$DATABASE_URL\" JWT_SECRET=\"$JWT_SECRET\" OPENROUTER_API_KEY=\"$OPENROUTER_API_KEY\" FRONTEND_URL=\"$FRONTEND_URL\" ASPNETCORE_ENVIRONMENT=Production"

if [ ! -z "$DEEPGRAM_API_KEY" ]; then
    ENV_VARS="$ENV_VARS DEEPGRAM_API_KEY=\"$DEEPGRAM_API_KEY\""
fi

if [ ! -z "$GOOGLE_CLIENT_ID" ]; then
    ENV_VARS="$ENV_VARS GOOGLE_CLIENT_ID=\"$GOOGLE_CLIENT_ID\""
fi

if [ ! -z "$GOOGLE_CLIENT_SECRET" ]; then
    ENV_VARS="$ENV_VARS GOOGLE_CLIENT_SECRET=\"$GOOGLE_CLIENT_SECRET\""
fi

echo "🚢 Deploying container to Azure Container Instances..."
az container create \
    --resource-group $RESOURCE_GROUP \
    --name $CONTAINER_NAME \
    --image $ACR_LOGIN_SERVER/$IMAGE_NAME:latest \
    --cpu 1 \
    --memory 1 \
    --registry-login-server $ACR_LOGIN_SERVER \
    --registry-username $ACR_USERNAME \
    --registry-password $ACR_PASSWORD \
    --dns-name-label $DNS_LABEL \
    --ports 8080 \
    --environment-variables $ENV_VARS \
    --restart-policy Always

# Get the public URL
PUBLIC_URL=$(az container show --resource-group $RESOURCE_GROUP --name $CONTAINER_NAME --query ipAddress.fqdn --output tsv)

echo "✅ Deployment completed successfully!"
echo "🌐 Your API is available at: https://$PUBLIC_URL:8080"
echo "🏥 Health check: https://$PUBLIC_URL:8080/healthcheck"
echo "📚 Swagger docs: https://$PUBLIC_URL:8080/swagger"
echo ""
echo "📝 Next steps:"
echo "1. Update your Cloudflare Pages environment variable VITE_API_BASE_URL to: https://$PUBLIC_URL:8080/api"
echo "2. Redeploy your frontend on Cloudflare Pages"
echo "3. Test the complete application"
echo ""
echo "🔍 To check container status: az container show --resource-group $RESOURCE_GROUP --name $CONTAINER_NAME"
echo "📄 To view logs: az container logs --resource-group $RESOURCE_GROUP --name $CONTAINER_NAME"