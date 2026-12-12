# BizFlow360 — Architecture & Module Map

## Solution Structure (`BizFlow360.slnx`)
- **`BizFlow360.Domain`**: Entities (`AuditableEntity`, `IOrganizationScoped`, `ITenantScoped`), Domain Enums, `BusinessRuleException`.
- **`BizFlow360.Application`**: Service interfaces/implementations (`GarageService`, `TuitionPhase1Service`), MediatR Auth/Org/Tenant handlers, DTOs, `ValidationException` / `NotFoundException` / `ConcurrencyException`.
- **`BizFlow360.Infrastructure`**: `ApplicationDbContext` (EF Core 10 + SQL Server 2022), `IEntityTypeConfiguration` files, Repositories (`GarageRepository`, `TuitionPhase1Repository`), `UnitOfWork`, `TuitionMasterSeeder`, Identity/JWT services.
- **`BizFlow360.API`**: Thin controllers (`AuthController`, `OrganizationsController`, `TenantsController`, `GarageController`, `TuitionController`, `HealthController`), `GlobalExceptionMiddleware`.
- **`BizFlow360.Tests`**: xUnit + FluentAssertions + Moq + EF Core InMemory unit/service/policy tests.
- **`frontend/bizflow360-ui`**: React 19 + TypeScript + Vite + Tailwind CSS v4 + Vitest.

## Module Boundaries
1. **Core SaaS:** `Tenant`, `Organization`, `OrganizationMember`, `Branch`, `RefreshToken`, `ApplicationUser`.
2. **Garage Module (`/api/garage`):** `Garage*` entities, `IGarageService`, `IGarageRepository`, `/customers`, `/garage`, `/garage/job-cards/:id`.
3. **Tuition Module (`/api/tuition`):** `Tuition*` entities, `ITuitionPhase1Service` (expanding to Phase 2–5 services), `ITuitionPhase1Repository`, `/tuition/*`.
