# API and SQL Server integration checks

From the repository root, start the Compose `mssql` service and restore the local `dotnet-ef` tool, then run:

```sh
dotnet tool restore
node backend/tests/integration.mjs
```

Requires Node.js, .NET 9, Docker Compose, and a SQL Server account from the Compose configuration with permission to create and drop databases. Set `NORDENT_DOTNET` to the path of the `dotnet` executable if it is not on `PATH`. The runner obtains the connection settings from Compose; it does not print the password. It creates a uniquely named temporary database, applies migrations twice, runs the API on a local temporary port, and drops that database on exit. On cleanup failure it prints the exact disposable database name for manual removal.

The checks cover migrations, doctor and service filtering, booking input validation, appointment creation, availability boundaries, cancelled bookings, overlap handling for bulk writes and updates, adjacent intervals, and concurrent SQL and HTTP requests. They do not cover Redis holds, recovery after network errors, or all possible concurrency interleavings.
