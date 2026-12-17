#!/bin/bash

# VoxSpend Database Backup Script

set -euo pipefail

# Run from the repository root (docker-compose.yml and ./backups live there)
cd "$(dirname "$0")/.."

if [ -f .env ]; then
  set -a
  # shellcheck disable=SC1091
  . ./.env
  set +a
fi

COMPOSE_CMD="docker compose"
if ! docker compose version >/dev/null 2>&1; then
  COMPOSE_CMD="docker-compose"
fi

# Create backups directory if it doesn't exist
mkdir -p ./backups

# Generate backup filename with timestamp
BACKUP_FILE="./backups/voxspend_backup_$(date +%Y%m%d_%H%M%S).sql"

echo "Creating database backup: $BACKUP_FILE"

$COMPOSE_CMD exec -T db pg_dump -U "${POSTGRES_USER:-voxspend}" -d "${POSTGRES_DB:-voxspend}" --clean --if-exists > "$BACKUP_FILE"

echo "Backup created successfully: $BACKUP_FILE"

# Keep only last 7 backups
ls -t ./backups/voxspend_backup_*.sql 2>/dev/null | tail -n +8 | xargs -r rm --
ls -la ./backups/voxspend_backup_*.sql 2>/dev/null || echo "No backups found"
