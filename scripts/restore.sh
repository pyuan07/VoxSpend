#!/bin/bash

# VoxSpend Database Restore Script

set -e

# Run from the repository root (docker-compose.yml and ./backups live there)
cd "$(dirname "$0")/.."

# Check if backup file is provided
if [[ $# -eq 0 ]]; then
    echo "Usage: $0 <backup_file>"
    echo "Available backups:"
    ls -la ./backups/voxspend_backup_*.sql 2>/dev/null || echo "No backups found"
    exit 1
fi

BACKUP_FILE="$1"

# Check if backup file exists
if [[ ! -f "$BACKUP_FILE" ]]; then
    echo "❌ Backup file not found: $BACKUP_FILE"
    exit 1
fi

echo "⚠️  WARNING: This will restore the database from backup."
echo "Backup file: $BACKUP_FILE"
echo "This will overwrite all current data!"
read -p "Are you sure? (y/N): " -n 1 -r
echo

if [[ $REPLY =~ ^[Yy]$ ]]; then
    echo "🔄 Restoring database from backup..."
    
    # Restore database
    docker-compose exec -T db psql -U voxspend -d voxspend < "$BACKUP_FILE"
    
    if [[ $? -eq 0 ]]; then
        echo "✅ Database restored successfully!"
    else
        echo "❌ Restore failed!"
        exit 1
    fi
else
    echo "❌ Restore cancelled."
fi