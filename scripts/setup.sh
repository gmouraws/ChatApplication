#!/bin/bash

# Chat Application Setup Script
# This script sets up the development environment and builds the application

set -e

echo "[INFO] Setting up Chat Application..."

# Check if Docker is installed
if ! command -v docker &> /dev/null; then
    echo "[ERROR] Docker is not installed. Please install Docker before proceeding."
    exit 1
fi

# Check if Docker Compose is installed
if ! command -v docker-compose &> /dev/null; then
    echo "[ERROR] Docker Compose is not installed. Please install Docker Compose before proceeding."
    exit 1
fi

# Check if .NET SDK is installed
if ! command -v dotnet &> /dev/null; then
    echo "[ERROR] .NET SDK is not installed. Please install .NET 8 SDK before proceeding."
    exit 1
fi

echo "[OK] Prerequisite check passed."

# Navigate to project root
cd "$(dirname "$0")/.."

echo "[INFO] Restoring and building .NET solution..."
dotnet restore
dotnet build --configuration Release

echo "[INFO] Running automated tests..."
dotnet test --configuration Release --no-build --verbosity minimal

echo "[INFO] Building Docker images..."
cd docker
docker-compose build --no-cache

echo "[DONE] Setup completed successfully."
echo ""
echo "To start the application, run:"
echo "  ./scripts/run.sh"
echo ""
echo "To stop the application, run:"
echo "  ./scripts/stop.sh"
