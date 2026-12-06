#!/bin/bash

# VoxSpend Database Backup Script

set -e

# Run from the repository root (docker-compose.yml and ./backups live there)
cd "$(dirname "$0")/.."

# Create backups directory if it doesn't exist
mkdir -p ./backups

# Generate backup filename with timestamp
BACKUP_FILE="./backups/voxspend_backup_$(date +%Y%m%d_%H%M%S).sql"

echo "📥 Creating database backup..."
echo "Backup file: $BACKUP_FILE"

# Create database backup
docker-compose exec -T db pg_dump -U voxspend -d voxspend --clean --if-exists > "$BACKUP_FILE"

if [[ $? -eq 0 ]]; then
    echo "✅ Backup created successfully: $BACKUP_FILE"
    
    # Keep only last 7 backups
    echo "🧹 Cleaning up old backups (keeping last 7)..."
    ls -t ./backups/voxspend_backup_*.sql | tail -n +8 | xargs -r rm
    
    echo "📊 Available backups:"
    ls -la ./backups/voxspend_backup_*.sql 2>/dev/null || echo "No backups found"
else
    echo "❌ Backup failed!"
    exit 1
fi