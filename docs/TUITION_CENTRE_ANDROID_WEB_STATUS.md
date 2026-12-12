# BizFlow360 — Tuition Centre Android vs Web / PWA Status

- **Current Verified Delivery Model:** **Responsive Web Application + Progressive Web App (PWA) Shell** (`manifest.webmanifest`, `icon.svg`, and static-only `sw.js`).
- **Native Android / APK Status:** No native Android project (`android/`) or `.apk` build artifact exists in this repository.
- **Offline Safety Rule:** `public/sw.js` caches only static UI shell assets and explicitly bypasses `/api/*` requests so financial payments, invoices, and attendance marks are never stale or conflicted offline.
- **Packaging as Android App (Next Steps if Requested):**
  1. **Trusted Web Activity (TWA / Bubblewrap):** Wrap the deployed HTTPS PWA URL using `@bubblewrap/cli` to generate a Play Store-ready `.aab`/`.apk`.
  2. **Capacitor:** Run `npx cap init` + `npx cap add android` against `frontend/bizflow360-ui/dist` to build a hybrid Android APK in Android Studio.
