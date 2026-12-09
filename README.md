# UserAuthPortal — Blazor WebAssembly & ASP.NET Core Web API (.NET 10)

Web-based authentication application built with **Blazor WebAssembly (.NET 10)** on the frontend, **ASP.NET Core Web API (.NET 10)** on the backend, and **Microsoft SQL Server** via Entity Framework Core.

## Project Structure

- `UserAuthPortal.Shared`: Shared request/response DTO contracts (`RegisterRequest`, `RegisterResponse`, `LoginRequest`, `LoginResponse`, `AuthLockStatusResponse`).
- `UserAuthPortal.Api`: ASP.NET Core Web API (.NET 10) with EF Core SQL Server persistence, password hashing (`PasswordHasher<User>`), and session-based failed login tracking (`LoginAttemptTracker`).
- `UserAuthPortal.Client`: Standalone Blazor WebAssembly (.NET 10) frontend implementing the sitemap pages:
  - `/` and `/login` — **Login** (username and password inputs, Login and Register buttons, status notifications, and failed attempt counter).
  - `/register` — **Register** (username and password inputs, Save button, duplicate username check, and redirect to Login on success).
  - `/welcome` — **Welcome** (authenticated landing view displaying the signed-in username and a Logout button).
  - `/lock-screen` — **Lock Screen** (displayed automatically when `LoginFailed > 3`, with an option to reset the session lock and return to Login).
- `UserAuthPortal.Tests`: Unit and HTTP integration tests (xUnit) covering registration, login, duplicate username prevention, and lock-screen enforcement.

## Database Choice Rationale (SQL Server)

**Microsoft SQL Server** (via `Microsoft.EntityFrameworkCore.SqlServer`) was selected for the `users` store for the following reasons:

1. **First-Class .NET Integration**: SQL Server and EF Core (`Microsoft.EntityFrameworkCore.SqlServer`) provide native schema migrations, predictable type mapping, and optimized query execution on `.NET 10`.
2. **Data Integrity & Uniqueness Enforcement**: Registration requires checking whether a username is already taken. SQL Server enforces ACID transactions and a `UNIQUE INDEX` on `NormalizedUsername`, preventing duplicate accounts even under concurrent requests.
3. **Production Readiness & Scalability**: Unlike local file-based databases, SQL Server handles concurrent multi-user workloads cleanly and provides mature backup, security, and connection management features.

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- SQL Server 2022 (via Docker Compose) or a local SQL Server / LocalDB instance

### 1. Start SQL Server

**Option A — Using Docker Compose:**
```bash
docker compose up -d
```
The default connection string in `UserAuthPortal.Api/appsettings.json` targets this container (`Server=localhost,1433;Database=UserAuthPortalDb;User Id=sa;Password=DevPassword123!;TrustServerCertificate=True;Encrypt=False`).

**Option B — Using Local SQL Server / LocalDB:**
Update `ConnectionStrings:DefaultConnection` in `UserAuthPortal.Api/appsettings.json`, for example:
```json
"DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=UserAuthPortalDb;Trusted_Connection=True;TrustServerCertificate=True"
```
On startup, the API automatically runs `MigrateAsync()` to create the database and the `users` table.

### 2. Run the Backend API
```bash
dotnet run --project UserAuthPortal.Api
```
The API listens on `http://localhost:5157` (and `https://localhost:7208`).

### 3. Run the Blazor WebAssembly Client
In a separate terminal:
```bash
dotnet run --project UserAuthPortal.Client
```
Open `http://localhost:5226` (or `https://localhost:7246`) in your browser.

### 4. Run Automated Tests
```bash
dotnet test
```
