# BizFlow 360

> A commercial multi-tenant SaaS platform built on Clean Architecture, Modular Monolith, ASP.NET Core 10, React 19, and MySQL 8.4 LTS.

---

## Database Architecture (MySQL 8.4 LTS + EF Core 10)

BizFlow 360 uses **Oracle's official `MySql.EntityFrameworkCore` (10.0.12)** provider, fully compatible with Entity Framework Core 10 LTS.

### Key Database Features:
- **Provider:** `MySql.EntityFrameworkCore` (Oracle official provider for EF Core 10).
- **DbContext:** `ApplicationDbContext` (inherits `IdentityDbContext<ApplicationUser>`).
- **Character Set & Collation:** Complete Unicode support via `utf8mb4` and `utf8mb4_unicode_ci` (stores emojis, international characters, symbols).
- **Audit Logging:** Automatic UTC tracking (`CreatedAt`, `UpdatedAt`) on all `BaseEntity` rows in `SaveChanges`/`SaveChangesAsync`.
- **Decimal Precision Convention:** Central convention enforcing `precision: 18, scale: 2` on all current and future `decimal` entity properties.
- **Health Checks:** ASP.NET Core health check (`/health`) verifying MySQL connectivity and response latency.
- **Multi-Tenant Foundation:** `Tenants` and `TenantUsers` tables with strict unique indexes and foreign key cascade rules.

---

## Database Setup & Migration Instructions

### 1. Database Creation (MySQL 8.4 LTS)

Run this SQL statement in MySQL Workbench, MySQL Shell, or command line:

```sql
CREATE DATABASE IF NOT EXISTS bizflow360
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;
```

For development testing, you can also create:
```sql
CREATE DATABASE IF NOT EXISTS bizflow360_dev
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;
```

### 2. Secure Connection String Configuration

Never commit production credentials to source control. BizFlow 360 supports multiple secure configuration approaches:

#### Option A: Local Development using .NET Secret Manager (Recommended)
From `backend/BizFlow360.API`:
```sh
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=bizflow360;User=your_user;Password=your_secure_password;CharSet=utf8mb4;SslMode=Preferred;"
```

#### Option B: Environment Variables (Containers & CI/CD)
```sh
# Linux / Docker
export ConnectionStrings__DefaultConnection="Server=mysql-host;Port=3306;Database=bizflow360;User=app_user;Password=secret_password;CharSet=utf8mb4;SslMode=Required;"

# Windows PowerShell
$env:ConnectionStrings__DefaultConnection="Server=localhost;Port=3306;Database=bizflow360;User=app_user;Password=secret_password;CharSet=utf8mb4;SslMode=Required;"
```

#### Option C: `appsettings.json` (Development Placeholder)
The default `appsettings.json` and `appsettings.Development.json` contain placeholders:
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Port=3306;Database=bizflow360;User=root;Password=YOUR_DEV_PASSWORD;CharSet=utf8mb4;SslMode=Preferred;"
}
```

---

### 3. Applying Database Migrations

The project includes the local tool `dotnet-ef` configured in `.config/dotnet-tools.json`.

#### Apply Migrations to the Database:
```sh
dotnet tool run dotnet-ef database update \
  --project backend/BizFlow360.Infrastructure \
  --startup-project backend/BizFlow360.API
```

#### Add a New Migration (Future):
```sh
dotnet tool run dotnet-ef migrations add <MigrationName> \
  --project backend/BizFlow360.Infrastructure \
  --startup-project backend/BizFlow360.API \
  --output-dir Persistence/Migrations
```

#### Generate SQL Script for Production Deployment (Idempotent):
```sh
dotnet tool run dotnet-ef migrations script \
  --project backend/BizFlow360.Infrastructure \
  --startup-project backend/BizFlow360.API \
  --idempotent \
  --output migrations.sql
```

---

## Solution Structure

```
BizFlow360/
├── BizFlow360.slnx                   ← .NET 10 Solution
├── .config/
│   └── dotnet-tools.json             ← Local dotnet-ef 10.0.12 manifest
│
├── backend/
│   ├── BizFlow360.Domain/            ← Entities, Value Objects, Domain Events, Rules
│   │   ├── Common/                   ← BaseEntity, ValueObject, BusinessRuleException, ITenantScoped
│   │   ├── Entities/                 ← Tenant, TenantUser
│   │   ├── Enums/                    ← SubscriptionPlan, TenantStatus, UserRole
│   │   ├── Events/                   ← TenantCreatedEvent, TenantSuspendedEvent
│   │   └── ValueObjects/             ← Email (normalized value object)
│   │
│   ├── BizFlow360.Application/       ← Use Cases, DTOs, Pipeline Behaviours, Validators
│   │   ├── ApplicationServiceExtensions.cs
│   │   ├── Common/Behaviours/        ← LoggingBehaviour, ValidationBehaviour
│   │   ├── Common/Interfaces/        ← IRepository, ITenantRepository, IUnitOfWork, ITenantContext
│   │   ├── Common/Models/            ← ApiResponse<T>, PagedResult<T>
│   │   └── Tenants/                  ← CreateTenantCommand, GetTenantByIdQuery
│   │
│   ├── BizFlow360.Infrastructure/    ← EF Core 10 + Oracle MySQL 8.4 Integration
│   │   ├── InfrastructureServiceExtensions.cs ← Oracle UseMySQL, HealthCheck, Identity, DI
│   │   ├── Identity/                 ← ApplicationUser
│   │   ├── Persistence/
│   │   │   ├── ApplicationDbContext.cs ← EF Core 10 DbContext (utf8mb4, audit, decimal precision)
│   │   │   ├── Configurations/       ← TenantConfiguration, TenantUserConfiguration
│   │   │   ├── Migrations/           ← InitialCreate migration files
│   │   │   ├── Repositories/         ← Repository<T>, TenantRepository
│   │   │   └── UnitOfWork.cs         ← Unit of work & domain event publisher
│   │   └── Services/                 ← HttpTenantContext, JwtTokenService, DateTimeProvider
│   │
│   ├── BizFlow360.API/               ← ASP.NET Core 10 Web API Host
│   │   ├── Controllers/              ← HealthController, TenantsController
│   │   ├── Extensions/               ← AuthenticationExtensions (JWT)
│   │   ├── Middleware/               ← GlobalExceptionMiddleware
│   │   ├── Program.cs                ← Composition Root
│   │   ├── appsettings.json
│   │   └── appsettings.Development.json
│   │
│   └── BizFlow360.Tests/             ← xUnit + Moq + FluentAssertions Test Suite
│       ├── Application/              ← Validator & Handler tests
│       ├── Common/                   ← ApiResponse envelope tests
│       └── Domain/                   ← Invariant, Event & Value Object tests
│
├── frontend/
│   └── bizflow360-ui/                ← React 19 + TypeScript + Vite + Tailwind CSS v4
│
└── docs/                             ← Documentation
```

---

## Build & Test Commands

### Backend Build
```sh
dotnet build
```

### Run Unit Tests
```sh
dotnet test backend/BizFlow360.Tests/BizFlow360.Tests.csproj
```

### Run API
```sh
dotnet run --project backend/BizFlow360.API/BizFlow360.API.csproj
```

Endpoints:
- API Root: `https://localhost:7001`
- Database Health Check: `https://localhost:7001/health`
- Health Detailed JSON: `https://localhost:7001/api/health`
- OpenAPI Specification: `https://localhost:7001/openapi/v1.json`

### Frontend Build
```sh
cd frontend/bizflow360-ui
npm run build
```
