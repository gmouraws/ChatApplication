#!/bin/bash

# Chat Application Run Script
# This script starts the entire application stack using Docker Compose

set -e

echo "[INFO] Starting Chat Application..."

# Navigate to docker directory
cd "$(dirname "$0")/../docker"

# Start services
echo "[INFO] Starting services with Docker Compose..."
docker-compose up -d

echo "[INFO] Waiting for services to be ready..."

# Wait for SQL Server
echo "[INFO] Checking SQL Server availability..."
timeout 60 bash -c 'until docker-compose exec -T sqlserver /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -Q "SELECT 1" &> /dev/null; do sleep 2; done'

# Wait for RabbitMQ
echo "[INFO] Checking RabbitMQ availability..."
timeout 60 bash -c 'until docker-compose exec -T rabbitmq rabbitmq-diagnostics ping &> /dev/null; do sleep 2; done'

# Wait for API
echo "[INFO] Checking Chat API availability..."
timeout 60 bash -c 'until curl -f http://localhost:5000/api/chatrooms &> /dev/null; do sleep 2; done'

echo "[OK] All services are running."
echo ""
echo "Access the application at:"
echo "Frontend:         http://localhost"
echo "API:              http://localhost:5000"
echo "RabbitMQ:         http://localhost:15672 (user: guest / password: guest)"
echo "SQL Server:       localhost:1433 (user: sa / password: YourStrong@Passw0rd)"
echo ""
echo "To view logs:"
echo "  docker-compose logs -f"
echo ""
echo "To stop the application:"
echo "  ./scripts/stop.sh"
