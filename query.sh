#!/bin/bash
# Landscape Text Enhancer — view the 5 most recent interactions
# Usage: ./query.sh

DB="backend/data/landscape_text_enhancer.db"
ROOT="$(cd "$(dirname "$0")" && pwd)"
DB_PATH="$ROOT/$DB"

if [ ! -f "$DB_PATH" ]; then
  echo "Database not found at $DB_PATH"
  echo "Run the API first: cd backend && dotnet run --project src/LandscapeTextEnhancer.Api"
  exit 1
fi

echo "┌──────────────────────────────────────────────────────────────────┐"
echo "│  Landscape Text Enhancer — 5 Most Recent Interactions            │"
echo "└──────────────────────────────────────────────────────────────────┘"
echo ""

sqlite3 -header -column "$DB_PATH" \
  "SELECT
     outcome,
     substr(raw_text, 1, 50) AS input,
     substr(coalesce(enhanced_text, error_message, ''), 1, 50) AS output,
     model,
     input_tokens,
     output_tokens,
     latency_ms,
     created_at
   FROM interactions
   ORDER BY created_at DESC
   LIMIT 5;"

echo ""
echo "Total interactions: $(sqlite3 "$DB_PATH" 'SELECT COUNT(*) FROM interactions;')"
echo "Database: $DB_PATH"
