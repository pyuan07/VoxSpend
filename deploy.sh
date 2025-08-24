#!/bin/bash

# VoxSpend Deployment Script
# This script pulls the latest code and deploys the application using Docker Compose

set -e  # Exit on any error

echo "🚀 Starting VoxSpend deployment..."

# Pull latest changes from GitHub
echo "📥 Pulling latest changes from GitHub..."
git pull origin master

# Stop existing containers
echo "🛑 Stopping existing containers..."
docker-compose down

# Build and start services
echo "🔨 Building and starting services..."
docker-compose build --no-cache api
docker-compose up -d

# Wait for services to be healthy
echo "⏳ Waiting for services to start..."
sleep 30

# Check if services are running
if docker-compose ps | grep -q "Up"; then
    echo "✅ Deployment successful!"
    echo "📊 API: http://localhost:5000"
    echo "🗄️  Database: localhost:5432"
    
    # Run database migrations if needed
    echo "🔄 Running database migrations..."
    docker-compose exec -T api dotnet ef database update || echo "⚠️  Migration failed or no migrations needed"
    
    echo "🎉 Deployment complete!"
else
    echo "❌ Deployment failed. Check logs with: docker-compose logs"
    exit 1
fi