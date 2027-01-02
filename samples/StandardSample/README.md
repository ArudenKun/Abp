# StandardSample

`StandardSample` is the reference sample generated from the strict **`abp-aspnet-standard`** template (`templates/Abp.AspNet.Standard.Template`). It is a layered ABP application on **ASP.NET MVC 5 + Web API 2 + OWIN + Entity Framework 6 + ASP.NET Identity 2.2.4**, targeting `.NET Framework 4.8` and hosted with `MSBuild.SDK.SystemWeb`.

The project layout, module classes, `[DependsOn]` graph, registrations, sample CRUD pages and localization follow the ABP CLI 4.0.2 open-source MVC template with `--sample-crud-page` and the Basic Theme reference; the net48 adaptations are documented in [the standard parity matrix](../../templates/Abp.AspNet.Standard.Template/STANDARD_PARITY.md).

## Projects

```text
src/
  StandardSample.Domain.Shared
  StandardSample.Domain
  StandardSample.Application.Contracts
  StandardSample.Application
  StandardSample.EntityFramework
  StandardSample.HttpApi
  StandardSample.HttpApi.Client
  StandardSample.DbMigrator
  StandardSample.Web
```

Because `StandardSample` has no namespace dots, the generated class prefix is `StandardSample` (for `Acme.BookStore` the standard convention is the last segment, `BookStore`). All projects reference the repository framework projects directly in linked mode.

## Included behavior

- OWIN cookie authentication with login/logout, registration, forgot/reset password, email confirmation, profile, change password and two-factor flows; Dynamic Claims enabled. External login storage is available through `IdentityUserLogin` / `AbpUserLogins`; provider UI and custom SSO remain application-level.
- Standard `Book Store` menu group with `Books` and `Authors` CRUD, plus Administration pages for Users, Roles, Permissions, Settings, Audit Logs and Tenants. The Settings page includes a permission-gated host Feature Management section, and each tenant row exposes a Features action for tenant-scoped feature values. The tenant UI follows modern ABP 11 (no connection-string modal); all tenants share the single database and are isolated by `TenantId` filters. Tenant resolution accepts current user, `__tenant` query string/route/header/cookie and optional domain formats.
- Books/Authors tables with Actions first, localized labels, permission filters, Bootstrap modals, Dynamic Forms, anti-forgery validation and Excel export.
- Standard seed data: George Orwell, Douglas Adams, `1984` and `The Hitchhiker's Guide to the Galaxy`; the net48 data seeder also creates the admin role/user and grants.
- API endpoints including:
  - `GET/POST /api/app/book`, `GET/PUT/DELETE /api/app/book/{id}`
  - `GET /api/app/book/author-lookup`, `GET /api/app/book/download-token`
  - `GET /api/app/book/as-excel-file?downloadToken=...` (streams an `IRemoteStreamContent` attachment)
  - corresponding `/api/app/author` endpoints
- Localization resource `StandardSample` with English plus the standard language list from the template.
- EF6 Code First migrations and `StandardSample.DbMigrator`, including optional SQL script generation (`--script`).
- Standard-template persistence parity: EF-backed background jobs (`AbpBackgroundJobs`) and worker infrastructure, permission/setting/feature definition stores, dynamic permission definitions in the Web host, database blob storing (`AbpBlobContainers`/`AbpBlobs`), `AbpAuditLogExcelFiles`, standard `AppAuthors`/`AppBooks` and `AbpSettingDefinitions` names, `ExtraProperties` columns, plus Phase 2 extended Identity, Tenant, and OpenIddict schema tables. `AlignStandardSchemaParity` aligns all 42 tables with the reference migration (columns, types, lengths, nullability, composite primary keys, index names, foreign keys, and module extra/concurrency columns); `Author` and `Book` use the standard non-multi-tenant audited aggregate bases. Extended Identity runtime adds EF6 repositories and managers for claim types, organization units/memberships, security logs, sessions, link users, delegations, tokens, passkeys and password histories, with OWIN login/logout/session cookie validation and security logging wired into authentication. Feature Management provides `IFeatureAppService` over the official netstandard contracts and an MVC 5 modal supporting toggle, free-text/numeric and selection features, hierarchy dependency rules, provider locking, host/tenant permissions and reset-to-default. Single-database multi-tenancy is covered by host/multi-tenant isolation and idempotent permission-seeding tests; database-per-tenant and OpenIddict/JWT/CORS are not enabled for this deployment model.

## Run locally

Default connection string (`appsettings.json`) uses `(localdb)\MSSQLLocalDB` database `StandardSample`. Local overrides belong in ignored `appsettings.Development.json` copies based on `appsettings.Development.json.example` (never commit credentials).

```powershell
# Apply migrations and seed sample data
dotnet run --project samples/StandardSample/src/StandardSample.DbMigrator/StandardSample.DbMigrator.csproj

# Default admin account
# user name: admin
# password: 1q2w3E*
```

Host `src/StandardSample.Web` with IIS Express or IIS and sign in. The smoke test below hosts it with IIS Express on port 60724:

```powershell
pwsh -NoProfile -File samples/StandardSample/Test-StandardSampleSmoke.ps1 -EnvironmentName Development
```

The smoke covers the login page/branding/correlation header, auth redirect, login, application configuration/permissions, Getting Started Home, menus, Books/Authors pages, `/en` route culture, admin permission-resource data, seeded APIs, create/edit book and author modals, the standard `author-lookup` endpoint, download-token + Excel file endpoints for both entities, API deletes, and the 404 page. Run the DbMigrator first if the database does not exist yet.

For template and standalone regeneration details, see [templates/Abp.AspNet.Standard.Template/README.md](../../templates/Abp.AspNet.Standard.Template/README.md).
