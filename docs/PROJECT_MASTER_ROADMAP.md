# BizFlow360 — Master Project Roadmap

**Project Root:** `D:\Parthiban\MyApplication\BizFlow360`  
**Target SQL Server:** `VASS\SQL2022` / `BizFlow360_Dev`  
**Last Updated:** 2026-12-09

---

## Roadmap Status

| Priority | Workstream | Status | Notes |
| :---: | :--- | :--- | :--- |
| **1** | Existing App Stability & Garage MVP | **Completed & Preserved** | Zero Garage regressions (`c1a3ed6`) |
| **2** | Core SaaS Foundation | **Completed & Migrated** | Branches CRUD, Organization Profile, Members & Role Matrix, Subscription Plans & Entitlements, Audit Logs, Notifications, Password Change (`AddCoreSaasExpansion`) |
| **3** | Tuition Centre (Phases 1–5) | **Completed & Migrated** | All 32 `Tuition*` tables applied to `BizFlow360_Dev` (`AddTuitionCentreModule`) |
| **4** | Module A — Inventory & Stock | **Completed & Migrated** | Categories, Brands, Units, Warehouses, Products, WarehouseStock, Immutable StockLedger (`AddOperationsSuiteModules`) |
| **5** | Module B — Purchase & Supplier | **Completed & Migrated** | Suppliers, POs, Approval, Goods Receipts (auto-updating StockLedger), Purchase Bills, Supplier Payments |
| **6** | Module C — Sales & POS | **Completed & Migrated** | Sales Customers, Sales Orders, Sales Invoices (auto-deducting stock), Partial/Full Payments |
| **7** | Module D — CRM | **Completed & Migrated** | Leads, Pipeline Stages, Lead-to-Customer conversion |
| **8** | Module E — Appointments & Booking | **Completed & Migrated** | Service Catalog, Bookings, Staff conflict detection, Reschedule & Status lifecycle |
| **9** | Module F — Accounting & Finance | **Completed & Migrated** | Chart of Accounts, Balanced Double-Entry Journals, Reversals, Financial Periods, Trial Balance, Financial Summary |
| **10** | Module G — HR & Payroll | **Completed & Migrated** | Employees, Leave Requests, Payroll Runs integrated with Accounting double-entry posting |
| **11** | Module H — Projects & Tasks | **Completed & Migrated** | Projects, Tasks, Status & Logged Hours |
| **12** | Module I — Document Management | **Completed & Migrated** | Organization-scoped file upload/download, extension & size validation, soft archiving |
| **13** | Executive Dashboard & Reports | **Completed** | Real-time organization-scoped cross-module KPIs (`/api/dashboard/summary`, `/reports`) |
