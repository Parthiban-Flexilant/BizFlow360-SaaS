# BizFlow360 — Tuition Centre Database Status

- **Server:** `VASS\SQL2022`
- **Database:** `BizFlow360_Dev`
- **Pre-Migration Backup:** `C:\Program Files\Microsoft SQL Server\MSSQL16.SQL2022\MSSQL\Backup\BizFlow360_Dev_PreTuitionEnh_20261211.bak`
- **Applied Tuition Migrations:**
  - `20261209071421_AddTuitionCentreModule` (`32` tables)
  - `20261211055357_AddTuitionCentreEnhancements` (`3` new tables: `TuitionInstituteProfiles`, `TuitionNotices`, `TuitionCommunicationLogs`; `4` nullable columns: `TuitionTeachers.UserId`, `TuitionStudents.AlternatePhone`, `TuitionStudents.EmergencyContact`, `TuitionStudents.Notes`)
- **Total Tables in `BizFlow360_Dev`:** `99` (`35` `Tuition*` tables).
- **Restore Procedure:** Restore from `.bak` using `RESTORE DATABASE [BizFlow360_Dev] FROM DISK = '...' WITH REPLACE` in `master` context after closing active connections.
