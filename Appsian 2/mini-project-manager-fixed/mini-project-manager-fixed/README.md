# Mini Project Manager

Full-stack **Assignment 2** starter with:

* **Backend:** .NET 8 Minimal API + EF Core (SQLite) + JWT Auth
* **Frontend:** React + TypeScript + Tailwind UI (Login/Register, Dashboard, Projects)

## Run Backend

```bash
cd backend
dotnet restore
dotnet run
```

Runs at **[http://localhost:5001](http://localhost:5001)**, creates `projectmanager.db`.

**(Optional: Migrations)**

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate
dotnet ef database update
```

## Run Frontend

```bash
cd frontend
npm install
npm start
```

Open **[http://localhost:3000](http://localhost:3000)**

## Notes

* JWT secret & SQLite path in `backend/appsettings.json` (update for production).
* Extend features, improve UI, or deploy to Render/Vercel.
