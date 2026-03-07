# DevMVC

Modern ASP.NET Core MVC workspace for managing hardware inventory, software licenses, operational history, and admin-managed access in a cleaner, more minimal interface.

## Highlights

- Minimalized login and workspace shell
- Dashboard, inventory, licenses, and history flows redesigned with a more consistent design system
- Bottom-right preferences drawer for theme, accent, density, and motion
- Admin-only account provisioning through `/users`
- SQLite-backed local persistence for fast setup

## Tech stack

- .NET 10
- ASP.NET Core MVC
- Entity Framework Core + SQLite
- Vanilla JavaScript + custom CSS design system

## Repository layout

```text
DevMVC.sln
DevToolsManager/
```

## Prerequisites

- .NET 10 SDK

## First run

On a fresh database, the application requires bootstrap admin credentials via environment variables. They are only used when no users exist yet.

```bash
export BootstrapAdmin__Username=admin
export BootstrapAdmin__Password='choose-a-strong-password'
dotnet run --project DevToolsManager
```

After the first start:

- the initial admin account is created
- seed inventory, licenses, and history data are inserted
- new accounts should be created inside the app by an admin at `/users`

## Useful environment variables

```bash
# Optional: store the SQLite file somewhere else
export ConnectionStrings__DefaultConnection='Data Source=/full/path/devtools.db'

# Optional: override the default port without using launchSettings.json
export ASPNETCORE_URLS='http://127.0.0.1:5080'
```

If you want the custom URL to take precedence over the launch profile, run:

```bash
dotnet run --project DevToolsManager --no-launch-profile
```

## Development notes

- Local SQLite databases and WAL/SHM files are ignored by git.
- Build output (`bin/`, `obj/`) is ignored by git.
- Runtime uploads under `wwwroot/uploads/products/` are ignored, except for the placeholder `.gitkeep`.
