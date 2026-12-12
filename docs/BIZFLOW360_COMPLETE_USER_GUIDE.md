# BizFlow360 — Complete All-Module User Guide (English & தமிழ்)

**Updated:** 2026-12-12  
**Target Audience:** Business Owners, Admins, Staff, Service Advisors, Teachers, Cashiers & Accountants

---

## 1. Getting Started: Register, Login, Organizations & Branches
### A. Register (`/register`) & Login (`/login`)
- **Create Account (`/register`):** Enter First Name, Last Name, Email, Password, and Confirm Password. Password must have **minimum 8 characters**, **1 uppercase (A-Z)**, **1 lowercase (a-z)**, and **1 number (0-9)** (shown with live green checkmarks).
- **Sign In (`/login`):** Enter Email & Password. If you belong to multiple organizations, select your active workspace.
- **Account Security (`/security`):** Update your profile or change your password safely.
- **தமிழ்:** முதலில் `/register`-ல் கணக்கு உருவாக்கி `/login` மூலம் உள்நுழையவும். ஒன்றுக்கு மேற்பட்ட நிறுவனங்கள் இருந்தால் உங்கள் Organization-ஐத் தேர்வு செய்யலாம்.

### B. Dashboard (`/`) & Organizations (`/organizations`) & Branches (`/branches`)
- **Executive Dashboard (`/`):** Displays real-time organization KPIs (Active Branches, Team Members, Products, Sales, Purchases, Open Leads, Appointments, Employees, Projects, Documents, Garage Jobs, Tuition Students) and recent Audit Log activity.
- **Organizations (`/organizations`):** Onboard a new organization (select Business Type such as Garage, Education/Tuition, Retail, Services, etc.) and switch between workspaces.
- **Branches (`/branches`):** Create, edit, activate/deactivate branches, and set the Main HQ Branch.

---

## 2. Core SaaS — Workspace Administration (`/workspace-admin`)
1. **Organization Profile:** Update organization name, contact email, phone, tax/GST number.
2. **Team & Roles:** Invite team members, assign roles (`Owner`, `Admin`, `Manager`, `Staff`, `Accountant`, `Viewer`), activate/deactivate users, and review the role permission matrix.
3. **Subscription & Modules:** View current plan, switch subscription plans, and see included module entitlements.
4. **Settings & Comms:**
   - Configure `Invoice Prefix`, `Fiscal Year Start Month`, **SMTP Email** (`Host`, `Port`, `Username`, `App Password`, `Sender Name`, `Sender Email`, `Use SSL/TLS`), SMS & WhatsApp provider names.
   - Use **Send Test Email** to verify SMTP delivery and check **Recent Email Logs** (`Sent` / `Failed`).
   - Create/manage reusable **Notification Templates**.
5. **Usage, API & Sessions:** Monitor user/branch limits vs. plan quota, generate/revoke **API Keys**, configure **Outbound Webhooks**, and inspect **Recent Login Sessions**.
6. **Audit Logs:** Searchable organization audit trail (`300ms` debounced search).

---

## 3. Garage Management (`/customers`, `/garage`, `/garage/workshop`)
1. **Customers & Vehicles (`/customers`):** Add/edit customers, search by name/phone, register vehicles under customers (registration number auto-uppercase), and view full **Vehicle Service History**.
2. **Job Cards (`/garage`, `/garage/job-cards/:id`):**
   - Select Branch, Customer, Vehicle, enter complaint, technician, expected delivery, and add **Labour** & **Spare Parts** line items.
   - Update job status (`Open` → `In Progress` → `Waiting for Parts` → `Completed` → `Delivered` / `Cancelled`) with full timestamped status history.
   - Generate **Invoice** (server-calculated totals, discount, tax), open **Printable Invoice**, and record **Full or Partial Payments** (`Cash`, `UPI`, `Card`, `Bank Transfer`) with automatic balance tracking.
3. **Garage Workshop Pro (`/garage/workshop`):**
   - **Workshop Overview:** Active/waiting jobs, pending estimates, total workshop billed, and technician workload breakdown.
   - **Service Packages:** Standardized canned jobs with default labour/parts rates.
   - **DVI Inspections:** Digital Vehicle Inspection checklists (`Pass` / `Attention` / `Urgent`).
   - **Estimates & Approvals:** Create customer estimates and track `Draft` / `Sent` / `Approved` / `Declined`.
   - **Service Reminders:** Track due dates and odometer service reminders.

---

## 4. Tuition Centre Management (`/tuition/*`)
1. **Institute Profile (`/tuition/institute-profile`):** Configure institute name, phone, address, receipt header/footer, and signature label for PDF receipts.
2. **Masters (`/tuition/masters`):** Manage Classes (1–12), Subjects, Course Categories, Academic Years, Batch Types, Fee Types, Payment Methods, Exam Types, Grade Scales, Guardian Relationships, and Student Types (soft delete & restore supported).
3. **Students & Guardians (`/tuition/students`, `/tuition/guardians`):** Admit school students (guardian mandatory) or adult coaching students (guardian optional), search/filter via API, edit inline, deactivate/restore, and view 7-tab Student Details.
4. **Courses, Teachers, Batches & Enrollments (`/tuition/courses`, `/tuition/teachers`, `/tuition/batches`, `/tuition/enrollments`):** Manage courses, subjects, teachers, batches, simultaneous multi-course/batch enrollments, and **Batch Transfers** with audit history.
5. **Attendance & Absent Alerts (`/tuition/attendance`):** Create batch sessions, mark Present/Absent/Late/Leave, view daily/monthly/low-attendance reports, and click **Absent Alerts** to send pre-filled WhatsApp parent notifications.
6. **Fees, Invoices, Payments & Scholarships (`/tuition/fees`, `/tuition/payments`):** Generate separate or consolidated monthly invoices, apply discounts/scholarships, record partial/full payments with multi-invoice allocation, download **PDF Receipts**, and share fee reminders via WhatsApp.
7. **Exams, Timetable, Notices & Reports (`/tuition/exams`, `/tuition/notices`, `/tuition`):** Schedule exams, enter marks with automatic grade/rank calculation, view student progress, publish notices, and export **PDF / Excel (CSV)** reports.

---

## 5. Inventory & Stock Management (`/inventory`)
- **Catalogue & Warehouses:** Manage Categories, Brands, Units of Measure, Warehouses (per branch), and Products (SKU, Barcode, Cost/Selling Price, Tax Rate, Reorder Level).
- **Stock Operations:** View real-time **Warehouse Stock**, post **Stock Adjustments** (opening stock, damage, audit), execute **Stock Transfers** between warehouses, and inspect the immutable **Stock Ledger**.
- **Pro Features (`/operations-pro`):** Reorder Alerts for low stock, Stock Valuation report, Cycle Stock Counts, and Batch/Lot expiry tracking.

---

## 6. Purchase & Supplier Management (`/purchase`)
- **Suppliers:** Create and manage supplier profiles and outstanding balances.
- **Procure-to-Pay:** Create **Purchase Requisitions** → **Purchase Orders (PO)** → Approve PO → record **Goods Receipt Notes (GRN)** (automatically increments Inventory Stock & Stock Ledger) → generate **Purchase Bills** → record **Supplier Payments** and **Purchase Returns**.

---

## 7. Sales & POS Management (`/sales`)
- **Customers, Orders & Invoices:** Manage Sales Customers, create **Sales Quotations**, **Sales Orders**, and **Sales Invoices** (automatically deducts Inventory Stock & posts to Stock Ledger), and record partial/full customer payments.
- **POS Shifts & Returns:** Open/close **POS Cashier Shifts** with cash float & variance reconciliation, and process **Sales Returns** (restores stock).

---

## 8. CRM (`/crm`) & Appointments (`/appointments`)
- **CRM (`/crm`):** Capture Leads, move pipeline stages (`New` → `Contacted` → `Qualified` → `Proposal` → `Won` / `Lost`), manage **CRM Deals**, log activities, convert won leads to customers, and view Pipeline Forecast (`/operations-pro`).
- **Appointments (`/appointments`):** Manage Service Catalog, configure **Staff Working Schedules** & **Holidays**, query conflict-free **Available Slots**, create bookings, reschedule, and update status (`Scheduled`, `Confirmed`, `Completed`, `Cancelled`).

---

## 9. Accounting & Finance (`/accounting`)
- **Chart of Accounts & Journals:** Manage Asset, Liability, Equity, Income, and Expense accounts; post balanced double-entry **Journal Entries** and reversals.
- **Financial Reports & Expenses:** View **Trial Balance**, **Profit & Loss (P&L)**, **Balance Sheet**, **AR / AP Aging**, and submit/approve **Expense Claims**.

---

## 10. HR & Payroll (`/hr`)
- **Employees & Attendance:** Maintain employee directory, departments, designations, daily **Attendance & Shift Logs** (with overtime), and **Leave Requests** (Approve/Reject).
- **Loans & Payroll:** Manage **Employee Loans/Advances**, generate **Payroll Runs**, view Payslips, and approve payroll (automatically posts double-entry salary journal to Accounting).

---

## 11. Project & Task Management (`/projects`)
- **Projects & Tasks:** Create projects with branch, start/due dates, and status; add tasks with priority and assignees; log hours and update task statuses.
- **Milestones & Timesheets:** Track **Project Milestones**, log billable/non-billable **Timesheets**, and view **Project Budget Summary**.

---

## 12. Document Management (`/documents`) & Executive Reports (`/reports`, `/operations-pro`)
- **Documents (`/documents`):** Upload files (PDF, PNG, JPG, CSV, XLSX, DOCX up to 10 MB), organize with Folders/Tags/Expiry metadata, click **Send Email** to email any document as an attachment via SMTP, or **Archive** (soft delete).
- **Executive Reports (`/reports`):** Real-time cross-module KPI overview.
- **Operations Pro & Global Search (`/operations-pro`):** Search across Garage, Tuition, Inventory, CRM, Projects, and Documents in one place, plus Inventory Valuation, CRM Forecast, P&L, Balance Sheet, and Expiring Documents alerts.
