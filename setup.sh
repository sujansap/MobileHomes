#!/usr/bin/env bash
# Sets up a development environment for MobileHomes. Safe to run more than once.
set -euo pipefail
cd "$(dirname "$0")"

need() { command -v "$1" >/dev/null 2>&1 || { echo "Missing: $1. $2" >&2; exit 1; }; }
need dotnet "Install the .NET 11 SDK."
need jq     "Install jq (used by the Claude Code format hook)."
need node   "Install Node.js 22 or newer."
need npm    "Install npm (comes with Node.js)."

dotnet_major=$(dotnet --version | cut -d. -f1)
[ "$dotnet_major" -ge 11 ] || { echo ".NET 11 SDK required, found $(dotnet --version)." >&2; exit 1; }

# --- .NET projects (already scaffolded; created only if missing) ---------------
[ -f MobileHomes.slnx ] || dotnet new sln -n MobileHomes --format slnx
new_proj() { # template name dir
  if [ ! -d "$3" ]; then
    dotnet new "$1" -n "$2" -o "$3" -f net11.0
    dotnet sln MobileHomes.slnx add "$3"
  fi
}
new_proj classlib MobileHomes.Domain         src/MobileHomes.Domain
new_proj classlib MobileHomes.Application    src/MobileHomes.Application
new_proj classlib MobileHomes.Infrastructure src/MobileHomes.Infrastructure
new_proj webapi   MobileHomes.Api            src/MobileHomes.Api
new_proj xunit    MobileHomes.Tests          tests/MobileHomes.Tests

# Project references: Api -> Application + Infrastructure; Infrastructure -> Application -> Domain
dotnet add src/MobileHomes.Application    reference src/MobileHomes.Domain
dotnet add src/MobileHomes.Infrastructure reference src/MobileHomes.Application
dotnet add src/MobileHomes.Api            reference src/MobileHomes.Application src/MobileHomes.Infrastructure
dotnet add tests/MobileHomes.Tests        reference src/MobileHomes.Domain src/MobileHomes.Application

# --- NuGet packages (approved: EF Core + PostgreSQL provider, Identity) --------
has_pkg() { grep -q "Include=\"$2\"" "$1"/*.csproj; }
add_pkg() { has_pkg "$1" "$2" || dotnet add "$1" package "$2"; }
add_pkg src/MobileHomes.Infrastructure Npgsql.EntityFrameworkCore.PostgreSQL
add_pkg src/MobileHomes.Infrastructure Microsoft.AspNetCore.Identity.EntityFrameworkCore
add_pkg src/MobileHomes.Api            Microsoft.EntityFrameworkCore.Design

# dotnet-ef CLI for migrations, as a local tool
[ -f dotnet-tools.json ] || [ -f .config/dotnet-tools.json ] || dotnet new tool-manifest
dotnet tool list --local | grep -q dotnet-ef || dotnet tool install dotnet-ef
dotnet tool restore

# --- React frontend ------------------------------------------------------------
if [ ! -f src/MobileHomes.Web/package.json ]; then
  npx --yes create-vite@latest src/MobileHomes.Web --template react-ts </dev/null
fi
# npm ci installs exactly what package-lock.json lists and never changes it.
(cd src/MobileHomes.Web && npm ci)

# --- Local database connection (user secrets, never in appsettings) ------------
# LOCAL DEVELOPMENT ONLY. The default password "mobilehomes" is public (it is in this
# repo), so the database must only be reachable from this machine. Production gets its
# own generated password through the ConnectionStrings__Default environment variable.
# Use your own password with: MOBILEHOMES_DEV_DB_PASSWORD=... ./setup.sh
# (applies to a new container and a new user secret; existing ones are kept).
db_password="${MOBILEHOMES_DEV_DB_PASSWORD:-mobilehomes}"
api=src/MobileHomes.Api
dotnet user-secrets init --project "$api" >/dev/null
if ! dotnet user-secrets list --project "$api" | grep -q "ConnectionStrings:Default"; then
  dotnet user-secrets set --project "$api" "ConnectionStrings:Default" \
    "Host=localhost;Port=5432;Database=mobilehomes;Username=mobilehomes;Password=$db_password"
fi

# PostgreSQL: start a container if Docker is available, otherwise explain.
# The port is bound to 127.0.0.1 only, so other machines on the network cannot reach it.
if command -v docker >/dev/null 2>&1; then
  if ! docker ps -a --format '{{.Names}}' | grep -qx mobilehomes-db; then
    docker run -d --name mobilehomes-db -p 127.0.0.1:5432:5432 \
      -e POSTGRES_USER=mobilehomes -e POSTGRES_PASSWORD="$db_password" -e POSTGRES_DB=mobilehomes \
      -v mobilehomes-db:/var/lib/postgresql/data postgres:17
  else
    docker start mobilehomes-db >/dev/null
  fi
else
  cat <<MSG
Docker not found. Provide PostgreSQL yourself (Postgres.app or
\`brew install postgresql@17\`), listening on localhost only (the default), then
create the app's login and database once:
  psql -h localhost -d postgres -c "CREATE ROLE mobilehomes LOGIN PASSWORD '$db_password' CREATEDB;"
  psql -h localhost -d postgres -c "CREATE DATABASE mobilehomes OWNER mobilehomes;"
(Postgres.app's psql: /Applications/Postgres.app/Contents/Versions/latest/bin/psql)
MSG
fi

# --- Verify --------------------------------------------------------------------
dotnet build MobileHomes.slnx
dotnet test MobileHomes.slnx --no-build
(cd src/MobileHomes.Web && npm run build)
echo "Setup complete."
