# API and SQL Server integration checks

The runner adapts the disposable-database approach from `origin/work` to the current catalog schema. It creates and drops a uniquely named database in the Compose SQL Server; it never targets `NordentDb`. It requires Node.js, Docker Compose, a running `mssql` service, the configured SQL Server credentials, and a .NET SDK/runtime able to run the project and its local EF tool.

From the repository root:

```sh
dotnet tool restore
node backend/tests/integration.mjs
```

If only a newer .NET runtime is available, set `DOTNET_ROLL_FORWARD=Major` for both commands. Set `NORDENT_DOTNET` to the executable path if necessary. The SQL account must be allowed to create and drop databases. On cleanup failure the runner prints the disposable database name.

The checks apply all migrations twice and exercise doctor filtering, doctor-specific duration, response codes, duplicate links and a foreign key. They do not cover appointment creation, slots, Redis, scheduling conflicts or concurrent writes. The former experiments remain in the `origin/work` history and require redesign against the current model.
