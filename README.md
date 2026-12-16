# FreshFruitMS

FreshFruitMS is a .NET 10 controller-based API using Clean Architecture, PostgreSQL, EF Core, and CQRS. The SRS and backend technical specification are in `spec/`; the `docs/` directory is currently empty.

## Prerequisites

- .NET 10 SDK selected by `global.json`
- Docker Desktop with the Docker engine running

## Local PostgreSQL

From the repository root:

```powershell
docker compose up -d
```

The compose file starts PostgreSQL 17 on `localhost:5432` with a local-only development credential. Do not reuse that credential outside local development.

## User Secrets and Development API

The API reads its development connection string, JWT signing key, and initial Admin password from ASP.NET Core User Secrets. Set them once:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=freshfruitms;Username=freshfruit;Password=freshfruit_local_dev" --project src/FreshFruitMS.Api
dotnet user-secrets set "Jwt:SigningKey" "<random value of at least 32 characters>" --project src/FreshFruitMS.Api
dotnet user-secrets set "AdminSeed:Password" "<strong local Admin password>" --project src/FreshFruitMS.Api
```

The initial Admin user is seeded when the API starts in Development. Apply migrations and start the API:

```powershell
dotnet ef database update --project src/FreshFruitMS.Infrastructure --startup-project src/FreshFruitMS.Api
dotnet run --project src/FreshFruitMS.Api
```

Open Swagger at `https://localhost:<displayed-port>/swagger` (or the HTTP URL printed by the host). Sign in through `POST /api/v1/auth/login`, then use **Authorize** with the returned access token.

## Build and tests

```powershell
dotnet build FreshFruitMS.sln
dotnet test FreshFruitMS.sln
```

Unit tests use EF Core InMemory for isolated handler/validator coverage. Integration tests start a disposable `postgres:17` Testcontainers instance, apply EF migrations, disable Quartz, and exercise the API over HTTP; Docker must be running.

## Configuration and secrets

Do not commit passwords, database connection strings, JWT signing keys, or production credentials. Use User Secrets for local Development and environment variables or a managed secret store for deployed environments. The repository `.gitignore` excludes local environment files and build/test output.
