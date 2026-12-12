# BizFlow360 — Implementation Roadmap (Phases 0–14)

**Start Date:** 2026-12-11  
**Target Database:** `VASS\SQL2022` / `BizFlow360_Dev` (backup before every migration)

---

## Sequential Execution Plan

| Phase | Scope | Key Deliverables |
| :---: | :--- | :--- |
| **0** | Discovery & Benchmark | Baseline verification + 5 mandatory `docs/*.md` files |
| **1** | Core SaaS | RBAC permission enforcement, Org Settings & Notification Templates/Providers, Login History/Sessions, API Keys & Webhooks, Usage Limits, tests |
| **2** | Garage Upgrade | DVI Inspections, Service Packages & Labour Rates, Estimates/Quotations & Approval, Service Reminders, Parts->Inventory sync, Garage KPI/Technician Dashboard, tests |
| **3** | Tuition Centre Closure | Batch Transfers, Scholarships/Discounts, Exam Timetable & Student Progress comparison, Teacher-scoped batch/attendance access, tests |
| **4** | Inventory Upgrade | Reorder Alerts, Cycle Stock Counts, Batch/Lot & Expiry tracking, Valuation & Stock Aging reports, tests |
| **5** | Purchase Upgrade | Purchase Requisitions, RFQs, GRN Quality Inspection, Purchase Returns/Debit Notes, Supplier Ledger & AP Aging, tests |
| **6** | Sales & POS Upgrade | POS Cashier Shifts, Sales Quotations, Promo Discounts, Sales Returns/Credit Notes, Printable POS Receipt & Sales Analytics, tests |
| **7** | CRM Upgrade | Opportunities/Deals, Kanban Pipeline UI, CRM Activities/Tasks/Follow-ups, Lead Scoring, Funnel Report, tests |
| **8** | Appointments Upgrade | Staff Working Hours & Holidays, Available Slots Engine, Calendar View UI, Deposits & Reminder Logs, tests |
| **9** | Accounting Upgrade | P&L, Balance Sheet, Cash Flow, AR/AP Aging, Expense Claims + Approval + GL posting, Bank Accounts & Reconciliation, Period Lock, tests |
| **10** | HR & Payroll Upgrade | Shifts & Attendance, Leave Balances, Loans/Advances, Printable Payslips, Performance Reviews, tests |
| **11** | Projects Upgrade | Kanban Board UI, Milestones, Subtasks & Dependencies, Structured Timesheets, Budget vs Actual Report, tests |
| **12** | Documents Upgrade | Folders, Tags, Version History, Expiry Alerts, Sharing Scope, tests |
| **13** | Shared & Cross-Module | Global Search (`Ctrl+K`), Universal Quick-Create, Approvals Inbox, CSV Export/Import Centre, Cross-Module Integration Tests |
| **14** | Security, Perf & Release | SQL Server backup + additive migration(s) applied & verified on `BizFlow360_Dev`, full backend/frontend builds & test suites, final scorecard |
