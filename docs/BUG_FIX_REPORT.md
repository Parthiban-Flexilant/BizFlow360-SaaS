# BizFlow360 — Bug Fix Report

**Date:** 2026-12-12

---

## Verified Issues Found & Fixed

| Severity | Area | Issue Found | Fix Applied | Verification |
| :---: | :--- | :--- | :--- | :--- |
| **High** | `SaasAdminPage.tsx` | `loadAll` depended on `[auditSearch]`, causing **13 parallel API calls** on every keystroke in the Audit Logs search box. | Decoupled `auditSearch` from `loadAll` and added a 300ms debounced `useEffect` calling only `getAuditLogs`. | `coreSaasAdmin.test.tsx` + Vite build pass |
| **Medium** | `ProjectDocumentDashboardRepository.cs` | `GetExecutiveSummaryAsync` executed 12 sequential SQL queries per Dashboard load. | Consolidated into a single projected EF Core query on `Organizations` (with safe fallback when `Organization` row is absent in isolated InMemory unit tests). | `ProjectsDocumentsDashboardTests` + full 225-test suite pass |
| **Medium** | `App.tsx` & `vite.config.ts` | `CustomersPage`, `GarageJobCardsPage`, `GarageJobCardDetailPage`, `SettingsPage`, and `ComponentShowcasePage` were eagerly bundled, pushing the main chunk to `500.24 kB` (>500 kB Vite warning). | Lazy-loaded all 5 pages and added `rolldownOptions.output.manualChunks` (`react-vendor`, `ui-vendor`), dropping main app chunk to `105.66 kB`. | `npm run build` (`0` warnings) |
| **Medium** | `Program.cs` | Missing HTTP response compression middleware for JSON API payloads. | Added `AddResponseCompression(o => o.EnableForHttps = true)` + `app.UseResponseCompression()`. | `dotnet build` & `dotnet test` pass |
| **Low** | `TuitionEnhancementTests.cs` | 1 nullable compiler warning (`CS8625`) on `SaveCourseRequest` argument. | Replaced `null` with `[]`. | `0 Warning(s)` on `dotnet build` |
