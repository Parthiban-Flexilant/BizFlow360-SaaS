# BizFlow360 — Complete End-User Guide (New Screens & Flows)

**Updated:** 2026-12-12  
**Languages:** Simple English + Tamil (தமிழ்)

---

## 1. Registration & Password Rules (`/register`)
- **English:** Enter First Name, Last Name, Email, Password, and Confirm Password. Passwords must be **at least 8 characters** and include **1 uppercase letter (A-Z)**, **1 lowercase letter (a-z)**, and **1 number (0-9)**. Live green checkmarks show which rules are satisfied before clicking **Create Account**.
- **தமிழ்:** புதிய Account உருவாக்கும்போது Password குறைந்தது **8 எழுத்துக்கள்**, **1 பெரிய எழுத்து (A-Z)**, **1 சிறிய எழுத்து (a-z)**, மற்றும் **1 எண் (0-9)** கொண்டிருக்க வேண்டும். Password type செய்யும்போதே கீழே பச்சை நிற ✓ குறியீடு காட்டும்.

---

## 2. Workspace Administration — Settings, SMTP Email & Security (`/workspace-admin`)
### A. Settings & Comms Tab
1. **Operational & SMTP Setup:**
   - **English:** Enter `Invoice Prefix`, `Fiscal Year Start Month`, `SMTP Host` (e.g., `smtp.gmail.com`), `SMTP Port` (`587`), `SMTP Username`, `SMTP Password / App Password`, `Sender Name`, `Sender Email`, and check **Use SSL / TLS**, then click **Save Settings**.
   - **தமிழ்:** `Settings & Comms` tab-ல் உங்கள் email server விவரங்களை (`SMTP Host`, `Port`, `Username`, `App Password`, `Sender Email`) கொடுத்து **Save Settings** click செய்யவும். Password பாதுகாப்பாக சேமிக்கப்படும்.
2. **Send Test Email & Email Delivery Logs:**
   - **English:** Enter a recipient email in **Test SMTP Delivery** and click **Send Test Email**. Check the **Recent Email Logs** list below for `Sent` or `Failed` status.
   - **தமிழ்:** **Send Test Email** மூலம் உடனே test mail அனுப்பி, கீழே உள்ள logs-ல் `Sent` ஆனதா என்று பார்க்கலாம்.
3. **Notification Templates:** Create reusable templates (e.g. `INVOICE_ISSUED`) for Email/SMS/WhatsApp.

### B. Usage, API & Sessions Tab
- **Plan Usage & Limits:** View active users vs. `MaxUsers`, active branches vs. `MaxBranches`, and remaining trial days.
- **Organization API Keys:** Generate API keys (raw secret shown once) or revoke existing keys.
- **Outbound Webhooks:** Add webhook URLs and enable/disable event delivery.
- **Recent Login Sessions:** Monitor recent user logins and IP addresses.

---

## 3. Document Management — Upload & Send via Email (`/documents`)
- **English:**
  1. Click **Upload Document** to store PDF, PNG, JPG, CSV, XLSX, or DOCX files (max 10 MB).
  2. Click **Send Email** on any document row.
  3. Enter **Recipient Email**, **Subject**, and **Message**, then click **Send Email**. The stored file is attached automatically and logged in Email Delivery Logs.
  4. Click **Archive** to soft-delete a document without losing audit history.
- **தமிழ்:**
  1. **Upload Document** மூலம் file-ஐ சேமிக்கவும்.
  2. எந்த document-ஐயும் email அனுப்ப அதன் அருகில் உள்ள **Send Email** button-ஐ click செய்யவும்.
  3. பெறுநர் Email, Subject, Message கொடுத்து அனுப்பினால் file attachment-உடன் mail போகும்.

---

## 4. Garage Workshop Pro (`/garage/workshop`)
- **Workshop Overview:** View Open/In-Progress jobs, Waiting for Parts count, Pending Estimates, Total Workshop Billed, and per-technician workload.
- **Service Packages:** Create standardized labour + parts packages (canned jobs) with active/inactive status.
- **DVI Inspections:** Record Digital Vehicle Inspections linked to a Job Card (`Pass` / `Attention` / `Urgent` check items).
- **Estimates & Approvals:** Create customer estimates for a Job Card and mark them `Sent`, `Approved`, or `Declined`.
- **Service Reminders:** Track upcoming vehicle service due dates and odometer reminders.

---

## 5. Operations Pro Analytics & Global Search (`/operations-pro`)
- **Global Organization Search:** Search across Garage customers, Tuition students, Inventory SKUs, CRM leads, Projects, and Documents from one search bar and jump directly to the record.
- **Inventory Valuation & Reorder Alerts:** View total stock value and low-stock products below reorder level.
- **CRM Pipeline & Forecast:** View total pipeline value and probability-weighted sales forecast by deal stage.
- **Financial Statements & Aging:** View live **Net Profit (P&L)**, **Total Assets (Balance Sheet)**, and **AR / AP Net Position**.
- **Expiring Documents:** Track documents expiring within the next 30 days.

---

## 6. Tuition Centre — Additional Flows
- **Batch Transfers:** Transfer an active student enrollment to another batch of the same course with effective date and reason (`POST /api/tuition/batch-transfers`).
- **Scholarships & Discounts:** Create percentage or fixed scholarship rules (`POST /api/tuition/scholarships`).
- **Exam Timetable & Student Progress:** View upcoming exam schedules and track student percentage/grade progression across exams.
