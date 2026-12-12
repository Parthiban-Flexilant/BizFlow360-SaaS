# BizFlow360 — Known Issues & Technical Debt

1. **Dropdown Lookup Scalability (`pageSize: 100`):**
   - Tuition selector dropdowns fetch up to `pageSize: 100` active records; centres with >100 records per selector can introduce async typeahead search in a future UX iteration.
2. **Pre-existing Vitest `act(...)` stderr warnings:**
   - `tokenFamilySync.test.tsx` and `hardeningPhase891.test.tsx` emit non-fatal React `act(...)` warnings on stderr.
3. **Production Deployment Prerequisites:**
   - Configure production `Jwt:Secret`, production SQL Server connection string, HTTPS/TLS termination, and external payment/SMTP credentials before deploying outside local development.
