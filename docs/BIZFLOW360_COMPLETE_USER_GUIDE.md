# BizFlow360 — Complete End-User Guide (Login to All Modules)

**Version:** 2026-12-13  
**Languages:** Clear English + Simple Tamil (தமிழ்)

---

## Quick Navigation Flow
`Register (/register)` → `Login (/login)` → `Select / Create Organization` → `Dashboard (/)` → `Choose Any Business Module` → `Logout (Top-Right Profile Menu)`

---

## PART 1: Login, Registration, Organization & Security

### 1. Register (`/register`)
- **Steps:** Enter **First Name**, **Last Name**, **Email**, **Password**, and **Confirm Password** → click **Create Account**.
- **Password Rules:** Minimum **8 characters**, **1 uppercase (A-Z)**, **1 lowercase (a-z)**, **1 number (0-9)**. Live green checkmarks (`✓`) guide you as you type.
- **தமிழ்:** புதிய Account உருவாக்கும்போது Password விதிகள் பூர்த்தியானதும் **Create Account** click செய்யவும்.

### 2. Login (`/login`) & Organization Selection
- **Steps:** Enter **Email** & **Password** → click **Sign In**.
- If you belong to multiple workspaces, choose your Organization from the popup; if you have none yet, use **Onboard Organization** to create one and pick your **Business Type**.

### 3. Executive Dashboard (`/`)
- Displays live database KPIs (Active Branches, Team Members, Products, Sales, Purchases, Open Leads, Appointments, Employees, Projects, Documents, Garage Jobs, Tuition Students) and recent Audit Log activity.

### 4. Organizations (`/organizations`) & Branches (`/branches`)
- **Organizations:** Create new organizations and switch your active workspace at any time.
- **Branches:** Add branches, edit branch contact details, activate/deactivate branches, or set the **Main HQ Branch**.

### 5. Account Security (`/security`) & Logout
- **Change Password:** Enter Current Password + New Password (min 8 chars with upper/lower/digit) → **Update Password**.
- **Logout:** Click your user avatar/menu in the top-right navbar (or mobile menu) → **Sign Out**.

---

## PART 2: Core SaaS — Workspace Administration (`/workspace-admin`)
1. **Organization Profile:** Update name, email, phone, tax/GST number.
2. **Team & Roles:** Invite users, change roles (`Owner`, `Admin`, `Manager`, `Staff`, `Accountant`, `Viewer`), enable/disable members, view Role Permission Matrix.
3. **Subscription & Modules:** View active plan and switch plans.
4. **Settings & Comms:**
   - Configure `Invoice Prefix`, `Fiscal Year Start Month`, **SMTP Email** (`Host`, `Port`, `Username`, `Password`, `Sender Name`, `Sender Email`, `Use SSL/TLS`), SMS & WhatsApp provider names.
   - Click **Send Test Email** to verify SMTP delivery and view **Recent Email Logs** (`Sent` / `Failed`).
   - Create/manage reusable **Notification Templates**.
5. **Usage, API & Sessions:** Check user/branch usage vs. plan limits, generate/revoke **API Keys**, configure **Webhooks**, and view **Recent Login Sessions**.
6. **Audit Logs:** Search organization-wide activity logs.

---

## PART 3: Garage Management (`/customers`, `/garage`, `/garage/workshop`)
1. **Customers & Vehicles (`/customers`):**
   - Click **Add Customer**, enter Name, Phone, Email, Address, Notes.
   - Open a customer → **Register Vehicle** (Registration Number auto-uppercased, Make, Model, Year, Fuel Type) → click **Service History** to view past jobs.
2. **Job Cards (`/garage` & `/garage/job-cards/:id`):**
   - Click **New Job Card** → choose Branch, Customer, Vehicle, Complaint, Technician, Expected Delivery → add **Labour** and **Spare Parts** items → **Save**.
   - On Job Card Details: update Status (`Open` → `In Progress` → `Waiting for Parts` → `Completed` → `Delivered` / `Cancelled`), click **Generate Invoice**, click **Print Invoice**, and record **Full or Partial Payments** (`Cash`, `UPI`, `Card`, `Bank Transfer`).
3. **Garage Workshop Pro (`/garage/workshop`):**
   - **Overview:** Active/waiting jobs, pending estimates, billed total, technician workload.
   - **Service Packages:** Add canned jobs with default labour/parts pricing.
   - **DVI Inspections:** Record multi-point Digital Vehicle Inspections (`Pass` / `Attention` / `Urgent`).
   - **Estimates & Approvals:** Create estimates and mark `Sent` / `Approved` / `Declined`.
   - **Service Reminders:** Track upcoming vehicle service due dates and odometer alerts.

---

## PART 4: Tuition Centre Management (`/tuition/*`)
1. **Institute Profile (`/tuition/institute-profile`):** Set institute name, phone, address, receipt header/footer, and signature text for PDF receipts.
2. **Masters (`/tuition/masters`, `/tuition/subjects`):** Manage Classes (1–12), Subjects, Course Categories, Academic Years, Batch Types, Fee Types, Payment Methods, Exam Types, Grade Scales, Guardian Relationships, and Student Types (soft delete `Status=0` & restore `Status=1`).
3. **Students & Guardians (`/tuition/students`, `/tuition/students/:id`, `/tuition/guardians`):**
   - Admit school students (guardian mandatory) or adult exam students (guardian optional).
   - Search by name/admission/phone, filter by class/course/batch, edit inline, deactivate/restore, and inspect 7 tabs on Student Details.
4. **Courses, Teachers, Batches & Enrollments (`/tuition/courses`, `/tuition/teachers`, `/tuition/batches`, `/tuition/enrollments`):**
   - Create courses & batches, assign teachers, enroll students into multiple courses/batches, and perform **Batch Transfers** with audit history.
5. **Attendance & Absent Alerts (`/tuition/attendance`):**
   - Schedule batch session → mark `Present` / `Absent` / `Late` / `Leave` → save → click **Absent Alerts** to open pre-filled WhatsApp messages for parents.
6. **Fees, Invoices, Scholarships & Payments (`/tuition/fees`, `/tuition/payments`):**
   - Generate separate or consolidated monthly invoices, configure scholarships, record partial/full payments, download **PDF Receipts**, and send WhatsApp fee reminders.
7. **Exams, Notices & Dashboard Reports (`/tuition/exams`, `/tuition/notices`, `/tuition`):**
   - Create exams, enter marks (auto grade & rank), view exam timetable & student progress, publish notices, and export **PDF / Excel (CSV)** reports.

---

## PART 5: Inventory & Purchase (`/inventory`, `/purchase`)
1. **Inventory (`/inventory`):**
   - Create Categories, Brands, Units, Warehouses, and Products (SKU, Barcode, Cost/Selling Price, Tax, Reorder Level).
   - View **Warehouse Stock**, post **Stock Adjustments**, execute **Stock Transfers**, and inspect the immutable **Stock Ledger**.
2. **Purchase (`/purchase`):**
   - Create Suppliers → **Purchase Requisitions** → **Purchase Orders (PO)** → Approve PO → record **Goods Receipts (GRN)** (auto-increases Inventory Stock) → create **Purchase Bills** → record **Supplier Payments** & **Purchase Returns**.

---

## PART 6: Sales & POS, CRM & Appointments (`/sales`, `/crm`, `/appointments`)
1. **Sales & POS (`/sales`):**
   - Manage Sales Customers, **Quotations**, **Sales Orders**, and **Sales Invoices** (auto-deducts Inventory Stock), record partial/full payments, open/close **POS Cashier Shifts** with cash reconciliation, and process **Sales Returns**.
2. **CRM (`/crm`):**
   - Add Leads, move stages (`New` → `Contacted` → `Qualified` → `Proposal` → `Won` / `Lost`), manage **Deals**, log activities, and convert won leads to customers.
3. **Appointments (`/appointments`):**
   - Define Services, set **Staff Working Schedules** & **Holidays**, check conflict-free **Available Slots**, create Bookings, reschedule, and update status (`Scheduled`, `Confirmed`, `Completed`, `Cancelled`).

---

## PART 7: Accounting, HR, Projects, Documents & Reports
1. **Accounting (`/accounting`):**
   - Manage Chart of Accounts, post balanced double-entry **Journal Entries** and reversals, view **Trial Balance**, **Profit & Loss**, **Balance Sheet**, **AR/AP Aging**, and **Expense Claims**.
2. **HR & Payroll (`/hr`):**
   - Manage Employees, Departments, **Attendance & Shifts**, **Leave Requests**, **Employee Loans**, generate & approve **Payroll Runs** (posts salary journal to Accounting), and view Payslips.
3. **Projects (`/projects`):**
   - Create Projects, add Tasks with priority/assignee, log hours, track **Milestones**, **Timesheets**, and **Budget Summary**.
4. **Documents (`/documents`):**
   - Upload files (max 10 MB), organize with Folders/Tags/Expiry, click **Send Email** to attach and email via SMTP, or **Archive** (soft delete).
5. **Reports (`/reports`) & Operations Pro (`/operations-pro`):**
   - View Executive KPIs (`/reports`) and use **Global Search**, Inventory Valuation, Reorder Alerts, CRM Forecast, Financial Statements, and Expiring Documents (`/operations-pro`).
