#!/bin/bash
# Landscape Text Enhancer — start both backend and frontend for development
# Usage: ./dev.sh

set -e

ROOT="$(cd "$(dirname "$0")" && pwd)"

# Load .env
if [ -f "$ROOT/.env" ]; then
  export $(grep -v '^#' "$ROOT/.env" | xargs)
fi

# Kill any existing processes on our ports
lsof -ti:5000 | xargs kill -9 2>/dev/null || true
lsof -ti:5173 | xargs kill -9 2>/dev/null || true

echo "Starting Landscape Text Enhancer..."
echo ""

# Start backend
echo "[backend]  Starting on http://localhost:5000"
echo "[backend]  API docs:  http://localhost:5000/scalar"
cd "$ROOT/backend"
dotnet run --project src/LandscapeTextEnhancer.Api --urls "http://localhost:5000" &
BACKEND_PID=$!

# Wait for backend to be ready
sleep 4

# Start frontend (auto-install deps if missing)
echo "[frontend] Starting on http://localhost:5173"
cd "$ROOT/frontend"
if [ ! -d "node_modules" ]; then
  echo "[frontend] Installing dependencies..."
  pnpm install
fi
pnpm dev &
FRONTEND_PID=$!

echo ""
echo "============================================"
echo "  Landscape Text Enhancer is running!"
echo "  Frontend:  http://localhost:5173"
echo "  API docs:  http://localhost:5000/scalar"
echo "  Press Ctrl+C to stop both servers"
echo "============================================"

# Trap Ctrl+C to kill both processes and free ports
cleanup() {
  echo ''
  echo 'Shutting down...'
  kill $BACKEND_PID $FRONTEND_PID 2>/dev/null
  lsof -ti:5000 | xargs kill -9 2>/dev/null || true
  lsof -ti:5173 | xargs kill -9 2>/dev/null || true
  exit 0
}
trap cleanup INT TERM

# Wait for either to exit
wait
