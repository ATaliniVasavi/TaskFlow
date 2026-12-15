# TaskFlow

TaskFlow is a monolithic task and project management system. The backend follows `API → Business → Application contracts → DataAccess → SQL Server`; the Angular client lives in `frontend/`.

## Projects

- `TaskFlow.API` – ASP.NET Core controllers and composition root.
- `TaskFlow.Application` – service, repository, and UnitOfWork contracts.
- `TaskFlow.Business` – use case services and business rules.
- `TaskFlow.CoreModels` – entities, DTOs, and enums.
- `TaskFlow.DataAccess` – EF Core SQL Server context, mappings, repositories, and UnitOfWork.
- `TaskFlow.Tests` – NUnit and Moq test project.
- `frontend` – Angular standalone client.

## Database

The Development profile uses SQL Server Express at `localhost\SQLEXPRESS`. The API applies the committed EF Core migration and seeds Development accounts, projects, and tasks on startup. In SSMS, connect to `localhost\SQLEXPRESS` to inspect it. SQL Server connection retries are enabled. Override the connection with `ConnectionStrings__TaskFlow` when using another SQL Server instance.

## Run the application

After cloning, create your local Development settings from the safe template:

```powershell
Copy-Item .\TaskFlow.API\appsettings.Development.example.json .\TaskFlow.API\appsettings.Development.json
```

Edit the new file: use a local JWT signing key of at least 32 characters and replace the demo password placeholders. Adjust the SQL Server connection if needed. `appsettings.Development.json` is excluded from Git. Never run the Development seeder in Production.

Open a terminal at the repository root. On first API startup, EF Core creates `TaskFlowDB` on the local `SQLEXPRESS` instance and the Development seeder adds local accounts and sample projects/tasks. Start the API:

```powershell
dotnet run --project .\TaskFlow.API\TaskFlow.API.csproj
```

The `TaskFlow.API` Development launch profile uses `http://localhost:5027`. Open **http://localhost:5027/swagger** to explore the API; the liveness endpoint is **http://localhost:5027/health**. The launch profile sets `ASPNETCORE_ENVIRONMENT=Development`, which enables Swagger. If you choose IIS Express instead, use the port shown by Visual Studio and append `/swagger` (the current IIS Express URL is **http://localhost:56058/swagger**).

### Start Angular from Visual Studio

Open **View → Terminal** in Visual Studio and run these commands from the repository root:

```powershell
cd .\frontend
. .\use-node24.ps1
ng serve -o
```

The PowerShell helper selects the project's user-local Node 24.22.3 and its local Angular CLI. The dev server uses **http://localhost:4200**.

### Run the full application with Docker Compose

Docker Compose is an optional way to run the API, Angular frontend, and a development SQL Server together. The existing Visual Studio, `dotnet run`, and `ng serve` workflow remains available separately.

Prerequisites: Docker Desktop with Linux containers enabled, and a local `TaskFlow.API/appsettings.Development.json` created from the example above. The development settings file contains the demo account passwords used by the development seeder; it is mounted read-only into the API container and is not included in the API image.

From the repository root, make a local Compose environment file and edit its placeholders:

```powershell
Copy-Item .\.env.example .\.env
```

Set a strong local SQL password (use a value with uppercase, lowercase, number, and symbol; avoid semicolons) and a random JWT signing key of at least 32 characters. `.env` is ignored by Git. These are development-only credentials.

Start the stack:

```powershell
docker compose up --build
```

Open **http://localhost:4200** for TaskFlow and **http://localhost:5027/swagger** for Swagger. The health endpoint is **http://localhost:5027/health**. In SSMS, connect using SQL Server Authentication to **localhost,14330** with login `sa` and the local SQL password from `.env`; open `TaskFlowDB` to inspect the tables. Compose waits for the database health check before starting the API; the Development API then applies the EF migration and seeds demo accounts/projects/tasks from the mounted local settings file.

Stop the containers with `docker compose down`. The named SQL volume is kept, so database data remains for the next start. Do not use `docker compose down -v` unless you intentionally want to remove the Docker database and all its data. This Docker database is separate from the installed `localhost\\SQLEXPRESS` database used by the normal workflow.

For the normal workflow, stop the Compose stack first to free ports 4200 and 5027, then use the Visual Studio / `dotnet run` and `ng serve` steps above. If you want both workflows running simultaneously, assign different host ports using `TASKFLOW_WEB_PORT`, `TASKFLOW_API_PORT`, and `TASKFLOW_SQL_PORT` in `.env`; the normal Angular environment still points to the local API at port 5027, so keep that API port reserved for the normal workflow or update the local environment URL as well.

The Compose SQL Server image is for local development. Production deployment needs a production database configuration, managed secrets/identity, and a controlled migration process; do not use the development seeder or the SQL `sa` account for the deployed API.

### Register and sign in

Password reset email setup is documented in docs/password-reset-email.md. Development displays the OTP in a toast when SMTP is not configured.

Start the API with the `TaskFlow.API` Development profile and the frontend with the commands above. Open **http://localhost:4200**. Registration creates a Member account; passwords must be at least 8 characters and include uppercase, lowercase, and a number. Sign-in returns a 60-minute JWT. The access token is kept in the browser tab's session storage. Task list and detail endpoints require sign-in; only Administrator, Project Manager, and Member roles can create tasks or update task status. Viewer is read-only.

Development startup creates local test accounts in the configured SQL Server database. Their credentials are configured only in your ignored local Development file and are not shown on the sign-in page. Never run the Development seeder in a deployed environment. The sign-in screen provides registration and a three-step forgot-password flow (email, OTP verification, then new password and confirmation). The API exposes `POST /api/v1/auth/register`, `/login`, `/forgot-password`, `/verify-reset-otp`, `/reset-password`, and authenticated `GET /api/v1/auth/me`. In Development, the reset code appears in a toast; OTPs are stored hashed, expire in 10 minutes, and allow up to five attempts. Brevo SMTP sends reset codes in Development and Production when configured. The light/dark theme choice is saved in the browser. Set `Jwt__SigningKey`, `Jwt__Issuer`, and `Jwt__Audience` in the environment when running outside Development. Do not publish working administrator passwords in a public README.

Open `TaskFlow.sln` in Visual Studio (the existing `TaskFlow.slnx` is also available). The Angular files are visible under the `frontend` solution folder. In Solution Explorer, right-click `TaskFlow.API` and choose **Set as Startup Project**. Select the `TaskFlow.API` launch profile beside the green Run button, then press F5. It opens Swagger automatically. The generated Web API files are under `TaskFlow.API`: `Controllers/TasksController.cs`, `Program.cs`, `appsettings.json`, `appsettings.Development.json`, and `Properties/launchSettings.json`.

Build the backend and run its unit tests from the repository root:

```powershell
dotnet build TaskFlow.sln
dotnet test TaskFlow.sln
```

## Current implementation

The implemented slices include account registration and login with JWT role claims, role-protected task endpoints, Development-seeded local accounts, and password reset with expiring OTPs. The Angular client has sign-in/register/reset screens and task/project management workflows backed by the API.

