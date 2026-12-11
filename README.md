# MobileHomes
Web app for the office of a mobile home park. See docs/SPEC.md and docs/ARCHITECTURE.md.

1. Install the .NET 11 SDK, Node.js 22+, `jq`, and Docker or a local PostgreSQL 17+ (e.g. Postgres.app).
2. `./setup.sh`
3. Create your Owner account:
   `dotnet run --project src/MobileHomes.Api -- create-owner you@example.com "Your Name"`
4. Run the API (`dotnet run --project src/MobileHomes.Api`) and the frontend
   (`cd src/MobileHomes.Web && npm run dev`).
