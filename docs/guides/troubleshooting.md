# Local startup troubleshooting

| Symptom | Next check |
| --- | --- |
| Cannot resolve an SDK from global.json | Check whether a local/parent global.json pins an SDK you do not have; the current repository does not pin one |
| Unsupported net10.0 or NU1202 | Open the current net8.0 project and verify EF/Identity package versions remain in series 8 |
| Missing DefaultConnection | Configure user-secrets in Development or set the environment connection string |
| SQL connection/login error | Confirm the selected SQL instance is running, its host/port is correct and credentials are valid |
| Registration says roles are missing | Apply Stage2Roles with the normal migration command |
| Old executable cannot be found | Restore and rebuild; inspect the first build error instead of retrying F5 |
| Audio cannot be played | Confirm the file exists, its permissions are valid and the browser supports its actual encoding |
| SSMS does not open | Verify it is installed; Visual Studio SQL Server Object Explorer is another option |

Preserve the old project and database before replacing files. Extract an updated archive into a new directory instead of combining its source with an old bin/obj tree. For a database error, share the error text with passwords and connection secrets removed.

`Open-GoSound-Workspace.ps1` launches local applications only when you execute it on your Windows computer. Running work in ChatGPT does not open programs on that computer.
