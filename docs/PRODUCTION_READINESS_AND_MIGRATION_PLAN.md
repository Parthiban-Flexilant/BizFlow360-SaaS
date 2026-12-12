# BizFlow360 — Production Readiness & Database Migration Approval Gate

## 1. Database Change Approval Gate (REQUIRED BEFORE LIVE TUITION USE)

- **Proposed Migration Name:** `AddTuitionCentreModule`
- **Target SQL Server Instance:** `VASS\SQL2022`
- **Target Database:** `BizFlow360_Dev` *(No other databases touched)*
- **Affected Tables (32 New Tables, Zero Changes to Existing Core/Garage Tables):**
  - **13 Master Tables (`Status BIT NOT NULL DEFAULT 1`):** `TuitionCourseCategories`, `TuitionCourseLevels`, `TuitionClassGrades`, `TuitionAcademicYears`, `TuitionBatchTypes`, `TuitionFeeTypes`, `TuitionPaymentMethods`, `TuitionExamTypes`, `TuitionGradeScales`, `TuitionGuardianRelationships`, `TuitionStudentTypes`, `TuitionAttendanceStatuses`, `TuitionSubjects`.
  - **9 Phase 1 Tables:** `TuitionStudents`, `TuitionGuardians`, `TuitionStudentGuardians`, `TuitionCourses`, `TuitionCourseSubjects`, `TuitionTeachers`, `TuitionBatches`, `TuitionBatchSubjects`, `TuitionEnrollments`.
  - **3 Phase 2 Tables:** `TuitionBatchSessions`, `TuitionAttendances`, `TuitionAttendanceAudits`.
  - **5 Phase 3 Tables:** `TuitionFeePlans`, `TuitionInvoices`, `TuitionInvoiceItems`, `TuitionPayments`, `TuitionPaymentAllocations`.
  - **2 Phase 4 Tables:** `TuitionExams`, `TuitionExamResults`.
- **Data Risk:** **Zero destructive changes** — purely additive `CREATE TABLE`, `CREATE INDEX`, and `FOREIGN KEY` statements. Existing Auth, Organization, Branch, and Garage tables/data are untouched.
- **Action Required:** Approve generating `AddTuitionCentreModule`, reviewing the SQL script, and applying it to `BizFlow360_Dev`.

---

## 2. Production Deployment & Operations Checklist
1. **Configuration & Secrets:** Ensure `ConnectionStrings:DefaultConnection`, `Jwt:Secret` (>= 32 bytes), and `Cors:AllowedOrigins` are supplied via environment variables / secret manager (never committed in `appsettings.json`, which is `.gitignore`d).
2. **Backend Release Build:** `dotnet publish backend/BizFlow360.API/BizFlow360.API.csproj -c Release`.
3. **Frontend Production Build:** `npm --prefix frontend/bizflow360-ui run build` (outputs `dist/` with route-split chunks < 500 kB).
4. **Database Backup & Recovery:** Take a full SQL Server backup of `BizFlow360_Dev` (or target production DB) before applying migrations; verify point-in-time recovery and migration rollback scripts.
5. **Health & Monitoring:** Monitor `GET /api/health` (`sqlserver-database` health check) and structured application logs via `LoggingBehaviour` / `GlobalExceptionMiddleware`.
