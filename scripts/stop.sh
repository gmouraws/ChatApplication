#!/bin/bash

# Chat Application Stop Script
# This script stops the entire application stack

set -e

echo "[INFO] Stopping Chat Application..."

# Navigate to docker directory
cd "$(dirname "$0")/../docker"

# Stop services
echo "[INFO] Stopping services..."
docker-compose down

echo "[OK] Chat Application stopped successfully."
echo ""
echo "To remove all persisted data (including database):"
echo "  docker-compose down -v"
echo ""
echo "To start the application again:"
echo "  ./scripts/run.sh"
