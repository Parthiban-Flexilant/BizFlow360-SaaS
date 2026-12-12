# BizFlow360 — Module Screen Coverage Matrix

**Date:** 2026-12-11  
**Classification Legend:**
- `COMPLETE` — Implemented end-to-end (UI + API + Business Logic + DB + Auth + Tests)
- `PARTIAL` — Exists in code but missing key industry workflows, reports, or UI/API depth
- `MISSING` — Not implemented yet
- `BLOCKED` — External third-party credentials/gateway required (internal config + manual fallback provided)

---

## Summary Scorecard (Baseline Before Phases 1–14)

| Module | Complete | Partial | Missing | Blocked | Notes |
| :--- | :---: | :---: | :---: | :---: | :--- |
| **A. Core SaaS** | 8 | 4 | 5 | 2 | Auth, Orgs, Branches, Members, Plans, Audit, Notifications done; RBAC enforcement, Settings, Sessions, Webhooks/API keys, Email/SMS providers needed |
| **B. Garage** | 7 | 3 | 6 | 0 | MVP Customers, Vehicles, Job Cards, Invoices, Payments complete; DVI Inspections, Estimates, Service Packages, Reminders, Stock link, Reports needed |
| **C. Tuition Centre** | 18 | 4 | 3 | 0 | Phases 1–5 + PDF/WhatsApp enhancements complete; Batch Transfers, Scholarships, Exam Timetable/Progress, Teacher scoping needed |
| **D. Inventory** | 5 | 2 | 4 | 0 | Categories, Brands, Units, Warehouses, Products, Stock, Ledger complete; Reorder Alerts, Cycle Counts, Batches/Expiry, Valuation/Aging needed |
| **E. Purchase** | 4 | 2 | 4 | 0 | Suppliers, POs, Approval, GRN, Bills, Payments complete; Requisitions/RFQ, GRN QC, Purchase Returns, Supplier Ledger/Aging needed |
| **F. Sales & POS** | 4 | 2 | 4 | 0 | Customers, Orders, Invoices, Payments complete; Cashier Shifts/POS Register, Quotations, Discounts/Coupons, Returns/Credit Notes needed |
| **G. CRM** | 2 | 2 | 4 | 0 | Leads & Conversion complete; Deals/Opportunities, Kanban Pipeline, Activities/Tasks, Lead Scoring & Funnel Reports needed |
| **H. Appointments** | 3 | 2 | 4 | 0 | Services, Bookings, Reschedule, Status complete; Working Hours/Holidays, Slot Engine, Calendar View, Deposits/Reminders needed |
| **I. Accounting** | 4 | 2 | 5 | 0 | CoA, Journals, Reversals, Trial Balance, Summary complete; P&L, Balance Sheet, AR/AP Aging, Expenses, Bank Recon, Period Lock needed |
| **J. HR & Payroll** | 4 | 2 | 5 | 0 | Employees, Leaves, Payroll Runs->Accounting complete; Attendance/Shifts, Leave Balances, Loans, Payslips, Performance Reviews needed |
| **K. Projects** | 2 | 2 | 4 | 0 | Projects, Tasks, Logged Hours complete; Kanban UI, Milestones, Subtasks/Dependencies, Timesheets & Budget Reports needed |
| **L. Documents** | 2 | 1 | 4 | 0 | Upload/Download/Archive complete; Folders, Tags, Versioning, Expiry Alerts & Sharing Scope needed |

---

## Detailed Screen Coverage by Module

### A. Core SaaS
- Platform/Executive Dashboard (`DashboardPage`) — `COMPLETE`
- Organizations & Onboarding (`OrganizationsPage`, `OnboardOrganizationModal`) — `COMPLETE`
- Branches (`BranchesPage`, `BranchesController`) — `COMPLETE`
- Users & Members (`SaasAdminPage`, `CoreSaasController`) — `COMPLETE`
- Roles & Permission Matrix (`SaasAdminPage`) — `PARTIAL` (matrix visible; strict per-endpoint & route enforcement needed)
- Subscription Plans & Entitlements (`SaasAdminPage`) — `PARTIAL` (plan selection works; usage limits enforcement needed)
- Audit Logs (`SaasAdminPage`, `DashboardPage`) — `COMPLETE`
- Notifications (`TopNavbar` dropdown) — `COMPLETE`
- Security & Password Change (`SettingsPage`) — `COMPLETE`
- Organization Settings & Communication Providers (Email/SMS/WhatsApp config + templates) — `MISSING` (`BLOCKED` for live external SMTP/SMS/WhatsApp delivery without credentials)
- Login History & Active Sessions — `MISSING`
- API Keys & Webhooks Configuration — `MISSING`
- System Health (`HealthController`) — `COMPLETE`

### B. Garage Management (Preserve Existing MVP)
- Customers & Profile (`CustomersPage`) — `COMPLETE`
- Vehicles & Service History (`CustomersPage`) — `COMPLETE`
- Job Cards List & Creation (`GarageJobCardsPage`) — `COMPLETE`
- Job Card Details, Status History, Invoice & Print, Payments (`GarageJobCardDetailPage`) — `COMPLETE`
- Vehicle Inspection Checklists (DVI) — `MISSING`
- Service Packages & Labour Rates Catalogue — `MISSING`
- Estimates / Quotations & Customer Approval — `MISSING`
- Service Reminders & Follow-ups — `MISSING`
- Technician Workload & Garage Dashboard/Reports — `MISSING`
- Parts Consumption -> Inventory Stock Integration — `MISSING`

### C. Tuition Centre
- Tuition Dashboard & Reports (`TuitionDashboardReportsPage`) — `COMPLETE`
- Institute Profile & Receipt Settings (`TuitionInstituteProfilePage`) — `COMPLETE`
- Masters & Academic Years (`TuitionMastersPage`) — `COMPLETE`
- Students, Admission, Detail & Inline Edit (`TuitionStudentsPage`, `TuitionStudentDetailPage`) — `COMPLETE`
- Guardians (`TuitionGuardiansPage`) — `COMPLETE`
- Courses & Subjects (`TuitionCoursesPage`, `TuitionMastersPage`) — `COMPLETE`
- Teachers (`TuitionTeachersPage`) — `PARTIAL` (CRUD complete; teacher-scoped login/batch filter needed)
- Batches & Sessions (`TuitionBatchesPage`, `TuitionAttendancePage`) — `COMPLETE`
- Enrollments (`TuitionEnrollmentsPage`) — `COMPLETE`
- Batch Transfers — `MISSING`
- Attendance & Absent Follow-ups (`TuitionAttendancePage`) — `COMPLETE`
- Fee Plans, Invoices, Payments, Allocations, PDF Receipts (`TuitionFeesInvoicesPage`, `TuitionPaymentsPage`) — `COMPLETE`
- Scholarships & Discounts Config — `MISSING`
- Exams, Marks, Grades, Ranks (`TuitionExamsPage`) — `PARTIAL` (exams & results complete; exam timetable & multi-exam student progress comparison needed)
- Notices & Parent Communication (`TuitionNoticesPage`) — `COMPLETE`

### D–L. Operations Suite Modules
- **Inventory (`InventoryPage`)**: Catalogue/Categories/Brands/Units/Warehouses/Stock/Ledger = `COMPLETE`; Reorder Alerts, Stock Counts, Batches/Expiry, Valuation/Aging = `MISSING`.
- **Purchase (`PurchasePage`)**: Suppliers, POs, Approval, GRN, Bills, Payments = `COMPLETE`; Requisitions, RFQ, GRN Inspection, Purchase Returns, Supplier Ledger/Aging = `MISSING`.
- **Sales & POS (`SalesPosPage`)**: Customers, Orders, Invoices, Payments = `COMPLETE`; POS Cashier Shifts, Quotations, Promo Discounts, Sales Returns/Credit Notes, POS Receipt Print = `MISSING`.
- **CRM (`CrmPage`)**: Leads, Stage Update, Convert = `COMPLETE`; Deals/Opportunities, Kanban Board, Activities/Tasks, Lead Scoring, Funnel Reports = `MISSING`.
- **Appointments (`AppointmentsPage`)**: Services, Bookings, Reschedule, Status = `COMPLETE`; Working Hours/Holidays, Available Slots, Calendar View, Reminders/Deposits = `MISSING`.
- **Accounting (`AccountingPage`)**: CoA, Journals, Reversals, Periods, Trial Balance, Summary = `COMPLETE`; P&L, Balance Sheet, Cash Flow, AR/AP Aging, Expense Claims, Bank Recon, Period Close = `MISSING`.
- **HR & Payroll (`HrPayrollPage`)**: Employees, Leaves, Payroll Runs->Accounting = `COMPLETE`; Shifts, Attendance Logs, Leave Balances, Loans/Advances, Printable Payslips, Performance Reviews = `MISSING`.
- **Projects (`ProjectsPage`)**: Projects, Tasks, Logged Hours = `COMPLETE`; Kanban Board, Milestones, Subtasks/Dependencies, Timesheets, Budget vs Actual = `MISSING`.
- **Documents (`DocumentsPage`)**: Upload/Download/Archive = `COMPLETE`; Folders, Tags, Versioning, Expiry Alerts, Sharing Scope = `MISSING`.
- **Shared Cross-Module**: Executive Reports (`ReportsPage`) = `COMPLETE`; Global Search, Universal Quick-Create, My Approvals/Tasks Hub, Data Import/Export Centre = `MISSING`.
