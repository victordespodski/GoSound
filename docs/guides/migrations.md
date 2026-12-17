# Database setup and migrations

Production application data uses SQL Server. LocalDB is a Windows development option; a Docker or remote SQL Server needs its own host, port and credentials.

From the solution directory:

```powershell
dotnet restore GoSound.sln
dotnet tool restore
dotnet ef database update --project GoSound.Data --startup-project GoSound.Web
```

Configure `ConnectionStrings:DefaultConnection` first through user-secrets in Development or `ConnectionStrings__DefaultConnection` in the environment. The root README contains a LocalDB example. Never put a real SQL password in source control.

`InitialCreate` creates the initial Identity and domain schema and category data. `Stage2Roles` inserts Listener, Creator and Admin role records. An existing Stage 1 database must receive the second migration before author/listener registration is used.

For an intentional model change, create a new migration, inspect it and apply it against a disposable database before updating your working database. Do not remove the initial migration or recreate the database just to resolve an application configuration problem.

`docs/GoSound_InitialSchema.sql` is an idempotent SQL script generated for the schema through Stage 2. Prefer the normal migration workflow unless you intentionally administer schema deployment with SQL scripts.
