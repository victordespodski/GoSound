# Verification strategy

## Local integration checks

```powershell
dotnet test GoSound.sln -c Release
```

NUnit runs both test projects. The unit tests use Moq for Identity and temporary directories for audio. The integration tests instantiate the actual MVC application with `WebApplicationFactory` and replace SQL Server with a separate SQLite database per test application. They exercise registration, cookies, antiforgery-protected forms, author ownership, show and episode CRUD, audio byte ranges, follows and progress. They also reject invalid category IDs, fake audio and publication without a file.

The SQLite checks prove the tested application flows in that relational test environment. They do not prove that SQL Server migrations or a user's Windows configuration work.

## SQL Server verification
GitHub Actions starts temporary SQL Server 2022, applies both migrations and runs the HTTP smoke and Stage 2 workflow scripts. The workflow verifies creation, upload, reading, updating and deletion with real SQL-backed requests. The server and credentials belong to the temporary CI run.

See [the recorded Stage 2 checks](../Stage2Checks.md) for the exact tested commit and successful run. Do not claim that a later code version was verified by an earlier run. Browser/mobile usability and load testing remain separate tasks.
