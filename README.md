Aether is a community and messaging platform I'm building with ASP.NET Core. Users can create realms, invite other people, organize channels into categories and communicate in text channels.

The project is still a work in progress, so this README describes what is actually implemented right now, not everything I might add later.

## What Aether currently does

- Users can register, sign in and confirm their accounts through ASP.NET Core Identity.
- Users can create private or public realms.
- Other users can join a realm using an invitation code or invite link.
- The dashboard shows the user's joined realms and supports searching and pagination.
- Realms can contain categories, text channels and voice channels.
- Categories can be created and deleted, and channels can be created.
- Realm roles and channel-specific permission overrides are used to control access.
- Users can load message history and send text messages in text channels.
- User accounts and realm memberships support soft deletion.
- The database seeder creates a demonstration realm and makes sure active realm members have the default `Member` role.

## Technologies

- **C# / .NET 10**
- **ASP.NET Core MVC and Razor Pages**
- **ASP.NET Core Identity** for accounts and authentication
- **Entity Framework Core 10** for database access
- **Microsoft SQL Server** as the application database
- **Razor, HTML, CSS and JavaScript** for the interface
- **NUnit, Moq and SQLite** for testing

## Project structure

I split the solution into separate projects to keep the web application, business logic and database code apart.

| Project                      | What it contains                                                                                     |
| ---------------------------- | ---------------------------------------------------------------------------------------------------- |
| `Aether.Web`                 | MVC controllers, API controllers, Identity pages, Razor views and static files                       |
| `Services.Core`              | Main application services, including realm, user, category, channel, message and permission services |
| `Services.Core.Data`         | Request and response models used by the services                                                     |
| `Services.Common`            | Shared service validation                                                                            |
| `Aether.Data`                | `AetherDbContext`, repositories, EF Core migrations and database seeding                             |
| `Aether.Data.Models`         | Database entities, enums and default realm-role settings                                             |
| `Aether.Data.Common`         | Shared data-layer interfaces                                                                         |
| `Aether.GCommon`             | Shared validation, pagination and display constants                                                  |
| `Web.Infrastructure`         | Project referenced by the web app; it currently has no source code.                                    |
| `Web.ViewModels`             | View models used by the MVC pages                                                                    |
| `Aether.Services.Core.Tests` | Tests for the core services                                                                          |

A typical request goes through a controller first. The controller calls the relevant service, the service handles validation and business logic, and repositories are used to query or update the database. The service returns a result and the controller decides which view or HTTP response to return.

## Getting started

### Requirements

- .NET 10 SDK
- Microsoft SQL Server or SQL Server LocalDB
- Entity Framework Core command-line tool (`dotnet-ef`) version 10

### 1. Configure the database

The connection string is not stored in the repository. Add it through User Secrets from the repository root:

For example:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=AetherDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True" --project src/Aether.Web
```

This example uses SQL Server LocalDB on Windows. If you're using a different SQL Server instance, replace the connection string with your own.

### 2. Install the EF Core command-line tool

If you don't already have `dotnet-ef` installed:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.16
```

### 3. Create/update the database

Run this from the repository root:

```powershell
dotnet ef database update --project src/Aether.Data --startup-project src/Aether.Web
```

This applies the existing migrations and runs the configured database seeding methods.

### 4. Build and run Aether

```powershell
dotnet build src/Aether.Web
dotnet run --project src/Aether.Web --launch-profile https
```

The HTTPS profile uses `https://localhost:7168`. The HTTP profile is available at `http://localhost:5230`.

## Trying the demo realm

The database seeder creates a private realm with some sample data:

- Realm: `Aether Demo Realm`
- Category: `Getting Started`
- Text channel: `general`
- Voice channel: `Hangout`
- A sample message in `general`
- A default `Member` role with `ViewChannel`, `SendMessages` and `Connect`

To join it:

1. Start the application.
2. Register your own account.
3. Confirm your account using the link shown on the registration confirmation page.
4. Sign in and open the dashboard.
5. Use **Join a realm** and enter this invite code:

```text
aether-demo-evaluator-2026
```

The seeded owner account is only there to own the sample realm. It has no password and cannot be used to sign in.

The invite code is fixed so the demo realm is easy to access during evaluation. Anyone who knows the code can try to join, so it should be changed before using the application as a public service.

A real email sender has not been configured yet. For now, the registration confirmation page displays the confirmation link instead of sending a real email.

## Tests

The test project uses NUnit, Moq and SQLite. The current tests cover `CategoryService` and `PermissionService`.

Run them from the repository root:

```powershell
dotnet test src/Aether.Services.Core.Tests
```

To collect code coverage:

```powershell
dotnet test src/Aether.Services.Core.Tests --collect:"XPlat Code Coverage"
```

The coverage report is generated under the test project's `TestResults` folder.

## Current limitations

Some parts of Aether are not finished yet:

- **No real-time chat:** messages are sent and loaded through HTTP requests. SignalR has not been implemented.
- **Messages reload after sending:** after you send a message, the page reloads the selected channel to show it. Other users see it after they reload too.
- **Voice channels aren't functional voice calls:** they can be created and shown in the channel list, but there is no voice connection or voice communication.
- **Member list is a placeholder:** the members panel currently says that the member list is unavailable.
- **Category renaming is unfinished:** the menu and modal exist, but there is no service/API action that saves the new name.
- **Channel editing and deletion are not implemented.**
- **Role management has no interface yet:** roles and permissions are used by the application, but users cannot manage roles through a dedicated role-management page.
- **No public realm browser:** realms can be marked public, but there is no page for discovering public realms.
- **No message attachment upload.**
- **No real email delivery:** confirmation links are displayed in the application during development.

## More documentation

The `docs` folder contains more detailed notes about specific parts of the project:

- [Database design](docs/database-design.md) — entities, relationships and deletion behaviour.
- [Database seeding](docs/seeding.md) — the demo realm and default `Member` role setup.
- [Validation and permissions](docs/validation.md) — validation rules, permission checks and response statuses.
