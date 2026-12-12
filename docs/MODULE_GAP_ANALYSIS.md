# BizFlow360 — Module Gap Analysis

**Date:** 2026-12-11

This document summarizes the verified functional, architectural, security, and UX gaps between the current BizFlow360 baseline and industry-standard SaaS modules.

---

## 1. Cross-Cutting Architectural & Security Gaps
1. **Role-Based Permission Enforcement:** `SaasAdminPage` displays a role-permission matrix, and `OrganizationMember.Role` exists, but controllers rely primarily on `RequireOrganization` without fine-grained role/permission checks (`Owner`, `Admin`, `Manager`, `Staff`, `Accountant`, `Teacher`, `Viewer`) or UI nav/action gating.
2. **Communication Provider Configuration:** Notification templates, SMTP/SMS/WhatsApp provider config storage, and delivery logs are needed so organizations can configure channels cleanly while keeping external delivery `BLOCKED` without live credentials.
3. **Global Search & Universal Quick-Create:** Users currently navigate module-by-module; a command/search bar (`Ctrl+K`) and universal quick-create improve ERP usability significantly.
4. **Shared Data Import/Export:** CSV export exists in select places; a unified CSV export/import utility across core lists is needed.

---

## 2. Module-Specific Functional Gaps

| Module | High-Priority Industry Gaps | Business Impact |
| :--- | :--- | :--- |
| **Core SaaS** | Organization settings, notification templates, login history/active sessions, API keys/webhooks config, usage limit checks, RBAC enforcement | Security, governance, SaaS readiness |
| **Garage** | DVI inspection checklists, Service packages & labour rates, Estimates/Quotations + approval, Service reminders, Parts->Inventory deduction, Garage KPI & Technician workload dashboard | Moves Garage from basic RO/invoice to Tekmetric/Shopmonkey workflow |
| **Tuition** | Batch transfers with audit, Scholarships/Discounts master & invoice application, Exam timetable & multi-exam progress report, Teacher-scoped view | Closes remaining Classe365/Teachmint gaps |
| **Inventory** | Low-stock reorder alerts, Stock count/cycle count reconciliation, Batch/Lot & expiry tracking, Valuation & aging report | Prevents stockouts & inventory shrinkage |
| **Purchase** | Purchase requisitions & RFQ, GRN quality inspection, Purchase returns / debit notes, Supplier ledger & AP aging | Completes procure-to-pay lifecycle |
| **Sales & POS** | POS cashier shift open/close, Quotations -> Orders/Invoices, Discounts/Coupons, Sales returns / credit notes, Printable POS receipt | Enables real retail counter & quote-to-cash |
| **CRM** | Opportunities/Deals + Kanban pipeline, Activities (calls/meetings/tasks), Lead scoring, Funnel & forecast analytics | Upgrades CRM from lead list to pipeline CRM |
| **Appointments** | Staff working hours & holidays, Available slot engine, Calendar view, Deposits & reminder tracking | Eliminates manual schedule guessing |
| **Accounting** | P&L, Balance Sheet, Cash Flow, AR/AP Aging, Expense claims + approval + GL posting, Bank reconciliation, Period lock | Completes Zoho Books/Xero financial suite |
| **HR & Payroll** | Shifts & attendance, Leave balances, Loans/Advances, Printable payslips, Performance reviews | Completes Zoho People/GreytHR lifecycle |
| **Projects** | Kanban task board, Milestones, Subtasks/dependencies, Timesheet entries, Budget vs actual report | Upgrades Projects to Asana/Jira workflow |
| **Documents** | Folders, Tags, File versioning, Expiry alerts, Sharing/access scope | Upgrades Documents to DMS standard |
