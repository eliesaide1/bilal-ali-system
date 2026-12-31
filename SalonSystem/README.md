# Salon System (Windows, .NET 10, SQL Server)

A Windows desktop program (`SalonSystem.exe`) for a salon: reservations, checkout with receipts,
clients, stylists, services, products with stock, daily and monthly money reports, users,
complaints sent from the website, and a full activity log. English and Arabic.

## Projects

| Project | Layer | What is in it |
|---|---|---|
| `src/Salon.Domain` | Domain | Entities and enums. No dependencies. |
| `src/Salon.Application` | Application | The use cases (auth, catalog, reservations, sales, reports, logs), validation, error messages. |
| `src/Salon.Infrastructure` | Infrastructure | EF Core mapping for SQL Server, the audit log, password hashing, login tokens. |
| `src/Salon.Api` | API | ASP.NET Core Web API: controllers, authentication, the request-log middleware. |
| `src/Salon.Contracts` | (shared) | The request/response shapes used by both the API and the desktop program. |
| `src/Salon.Desktop` | (UI) | The WPF program, `SalonSystem.exe`. It only talks to the API. |
| `Database/createDatabase.sql` | | Creates the database, tables, constraints and indexes. |
| `Doc/Users.md` | | The two kinds of user and how their accounts are created. |

## Deploy on the salon's PC

Needed on the PC: SQL Server (the free Express edition is enough). Nothing else.

1. On your development PC run `.\publish.ps1`. It creates the `publish` folder.
2. Copy the `publish` folder to the salon's PC, for example to `C:\SalonSystem`.
3. Create the database (once). The script is safe to run again; it never deletes data.

   ```
   sqlcmd -S .\SQLEXPRESS -E -i C:\SalonSystem\Database\createDatabase.sql
   ```

   The Windows user who runs this needs permission to create databases on that SQL Server.
4. Open `Api\appsettings.json` and check `ConnectionStrings:Salon`. The default is the local
   `.\SQLEXPRESS` instance with Windows authentication.
5. Start `SalonSystem.exe`. The first time it asks you to create the admin account.
   Then add stylists, services and products, and create the cashier users on the Users page.

`SalonSystem.exe` starts `Api\Salon.Api.exe` by itself when it is not already running, and stops it
when you close the program.

### Settings

`appsettings.json` (next to `SalonSystem.exe`):

| Setting | Meaning |
|---|---|
| `SalonName` | Shown in the window, the side bar and on receipts. |
| `Currency` | Symbol put before amounts. |
| `ApiBaseUrl` | Where the API is. `http://localhost:5080` for one PC. |
| `AutoStartApi` | `true`: start `Api\Salon.Api.exe` when the API does not answer. |

`Api\appsettings.json`:

| Setting | Meaning |
|---|---|
| `ConnectionStrings:Salon` | The SQL Server database. |
| `Database:CompatibilityLevel` | `0` for SQL Server 2019 or newer. For an older server set its level: `120` for 2014, `130` for 2016, `140` for 2017. |
| `Urls` | The address the API listens on. |
| `Jwt:Key` | Leave empty: a secret is generated once in `Api\App_Data\jwt.key`. |
| `Feedback:Url`, `Feedback:Key`, `Feedback:PollSeconds` | The website the feedback is collected from. See "Complaints from the website". |
| `RequestLog:MaxBodyLength` | Longest request/response body kept in the log (characters). |

### More than one PC

Run the API on one PC (the one with SQL Server) and point the others at it:

- On the main PC set `Urls` in `Api\appsettings.json` to `http://0.0.0.0:5080`, allow port 5080 in
  Windows Firewall, and keep the API running. It can be installed as a Windows service:
  `sc create SalonApi binPath= "C:\SalonSystem\Api\Salon.Api.exe" start= auto`
  A service runs under its own Windows account, so either give that account access to the
  database or use a SQL login in the connection string.
- On the other PCs copy only `SalonSystem.exe` and the files next to it (not `Api`), and set
  `ApiBaseUrl` to `http://<main-pc-name>:5080` and `AutoStartApi` to `false`.

The traffic is plain HTTP, which is fine inside the salon's own network. Do not expose the port to
the internet without HTTPS in front of it.

## Users

| Role | Can do |
|---|---|
| Admin | Everything: the daily and monthly reports, complaints from the website, users, the activity log, changing stylists, services, products and prices. |
| Staff (cashier) | Reservations, checkout, clients. Can look at the stylists, services and products lists but not change them, and never sees costs, commissions, reports, complaints or logs. |

The rules are enforced by the API, not only hidden in the screens. Five wrong passwords lock a
user for 15 minutes. Disabling a user or changing a password ends that user's sessions at once.

## Complaints from the website

A client scans the complaints QR code on the counter, which opens
`https://bilalalisalon.com/feedback`. The form needs a first name, a last name, a phone number and
a message; without all four nothing is sent. What they send appears on the admin's **Complaints**
page, with a counter in the side bar and a notice when something arrives. Staff do not see it.

How it travels: the website keeps the message; the API on the salon's PC asks the website every
`PollSeconds` seconds, saves what is waiting in the `Feedback` table, and tells the website to
delete its copy. So the PC only needs ordinary internet access: nothing on it is opened to the
internet. A message sent while the PC is off waits on the website (for up to 90 days) and arrives
when the program is started again.

To connect the two, the website and the API must hold the same secret key:

1. Make a key, any long random text. For example in PowerShell:
   `$b = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)`
   Save it as one line in a file named `feedback.key` next to `publish.ps1` (git ignores that file).
2. Website: Cloudflare dashboard > Workers & Pages > `bilalalisalon` > Settings >
   Variables and Secrets > add a **Secret** named `FEEDBACK_KEY` with that key.
3. Run `.\publish.ps1`: it writes the key into `publish\Api\appsettings.json` (`Feedback:Key`), so nothing
   has to be typed on the salon PC. The published folder then contains the key: copy it to the
   salon PC directly, not through a public link.

The Complaints page says under its title whether the website is connected, and why not if it is not.
The key is a password: do not commit it to git.

## Logging

Both logs are tables in the database, and the admin reads them on the Activity log page.

- `ApiRequestLogs`: one row for every call to the API: time, user, method, path, query, status,
  **execution time in ms**, **request body**, **response body**, IP and a trace id.
  Passwords and tokens are stored as `***`. Each response also carries `X-Execution-Time-Ms`.
  One call is left out: the "any new feedback?" question the program asks every half minute while
  an admin has it open (`GET /api/feedback/summary`). It is kept only when it fails.
- `AuditLogs`: one row for every insert, update and delete, with the old and the new values as
  JSON, who did it and when, plus logins, failed logins and lockouts. The trace id links a change
  to the API call that caused it.

These tables only grow. Delete old rows from time to time, for example:

```sql
DELETE FROM ApiRequestLogs WHERE CreatedAt < DATEADD(MONTH, -6, SYSDATETIME());
```

## Backup

Everything is in the `SalonSystem` database. Back it up regularly:

```
sqlcmd -S .\SQLEXPRESS -E -Q "BACKUP DATABASE SalonSystem TO DISK='C:\Backups\SalonSystem.bak' WITH INIT"
```

## Develop

Needs the .NET SDK 10 or newer.

```
dotnet build SalonSystem.sln
dotnet run --project src/Salon.Api        # the API on http://localhost:5080
dotnet run --project src/Salon.Desktop    # the program
```

To use another SQL Server on your own machine without touching `appsettings.json`, create
`src/Salon.Api/appsettings.Local.json` with just the connection string. It is ignored by git and
is not copied by `publish.ps1`.

The schema is owned by `Database/createDatabase.sql` (there are no EF migrations): when you add a
column, add it to the script in a way that can run on an existing database, and to the mapping in
`src/Salon.Infrastructure/Persistence/AppDbContext.cs`.
