# Backend - ProjectApi
This is a .NET 8 Minimal API with EF Core (SQLite) and JWT authentication.

## Requirements
- .NET 8 SDK
- dotnet-ef tool (optional for migrations): `dotnet tool install --global dotnet-ef`

## Run locally
1. From this folder run:
   ```
   dotnet restore
   dotnet run
   ```
   The API will start at http://localhost:5001

2. To create DB and apply migrations (first time):
   ```
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```
   OR simply run the app; it will call `Database.Migrate()` at startup which will create the DB.

## Notes
- Default JWT secret is in appsettings.json for dev. Change it in production.
- SQLite file will be created as `projectmanager.db` in this folder.
