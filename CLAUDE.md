# MobileHomes

App for managing mobile homes. .NET 11, C# 15, ASP.NET Core Web API.

## Commands
- Build: `dotnet build`
- Test: `dotnet test`
- Run API: `dotnet run --project src/MobileHomes.Api`

## Structure
Api -> Application + Infrastructure; Infrastructure -> Application -> Domain.
Domain has no external dependencies.

## Rules
- Read docs/SPEC.md and docs/ARCHITECTURE.md before adding a feature.
- Plan first, one feature at a time, with tests.
- Ask before adding a NuGet package.
- Update the docs when the design changes.
