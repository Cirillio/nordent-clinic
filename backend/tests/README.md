# API and SQL Server integration checks

The runner adapts the disposable-database approach from `origin/work` to the current catalog and schedule schema. It creates and drops a uniquely named database in the Compose SQL Server; it never targets `NordentDb`. It requires Node.js, Docker Compose, a running `mssql` service, the configured SQL Server credentials, and a .NET SDK/runtime able to run the project and its local EF tool.

From the repository root:

```sh
dotnet tool restore
node backend/tests/integration.mjs
```

If only a newer .NET runtime is available, set `DOTNET_ROLL_FORWARD=Major` for both commands. Set `NORDENT_DOTNET` to the executable path if necessary. The SQL account must be allowed to create and drop databases. On cleanup failure the runner prints the disposable database name.

The checks apply all migrations twice and exercise:
- doctor catalog filtering, doctor-specific duration, response codes (200/400/404), duplicate links, and foreign keys;
- seeded rooms (`GET /api/rooms`), doctors, and weekly schedules;
- slot calculation (`GET /api/slots` in `Asia/Novosibirsk`, 15-minute grid, break boundary);
- inclusive ValidFrom, exclusive ValidTo, exact UTC instants, inactive rooms, doctors and services, missing doctor-service links;
- SQL rejection of duplicate doctor/date exceptions, invalid foreign keys and empty intervals;
- date exceptions: day-off (0 slots) and extra shift without a weekly version;
- schedule validation conflicts (`409`) for overlapping room assignments and overlapping weekly version periods;
- single-date room transfer preview (`applied: false`) and confirmation (`applied: true`) preserving untouched intervals of the day.

They do not yet cover appointment creation (`Bookings`), Redis holds, or concurrent write races.

Schedule management requires the Staff policy. The integration runner starts the API in Development with an ephemeral bearer token. For local development, configure your own random token (at least 32 characters) via `StaffAccess__DevelopmentToken` and send it in `Authorization: Bearer <token>`. This credential is available only in Development. Outside Development the schedule endpoints reject access until a staff identity provider is wired in.

For room transfer, send `confirm: false` first. Repeat the same request with `confirm: true` and the returned `previewToken` within five minutes. On `409`, request a fresh preview. The API checks the current day and room availability again before saving.

The integration checks cover anonymous access rejection, weekly schedules conflicting with date exceptions, and stale transfer confirmation.
