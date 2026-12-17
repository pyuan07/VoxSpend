#!/bin/bash

# VoxSpend Database Restore Script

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

if [[ $# -eq 0 ]]; then
  echo "Usage: $0 <backup_file>"
  echo "Available backups:"
  ls -la ./backups/voxspend_backup_*.sql 2>/dev/null || echo "No backups found"
  exit 1
fi

BACKUP_FILE="$1"

if [[ ! -f "$BACKUP_FILE" ]]; then
  echo "Backup file not found: $BACKUP_FILE"
  exit 1
fi

echo "WARNING: This will overwrite all current data in '${POSTGRES_DB:-voxspend}' from: $BACKUP_FILE"
read -p "Are you sure? (y/N): " -n 1 -r
echo

if [[ $REPLY =~ ^[Yy]$ ]]; then
  echo "Restoring database from backup..."
  $COMPOSE_CMD exec -T db psql -U "${POSTGRES_USER:-voxspend}" -d "${POSTGRES_DB:-voxspend}" < "$BACKUP_FILE"
  echo "Database restored successfully!"
else
  echo "Restore cancelled."
fi
