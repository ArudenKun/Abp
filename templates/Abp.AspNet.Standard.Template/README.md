# TemplateApp

Strict **ABP CLI/Studio 4.0.2 MVC standard template port** for **ASP.NET MVC 5 + Web API 2 + OWIN + Entity Framework 6 + ASP.NET Identity 2.2.4** on `.NET Framework 4.8`.

The template is generated from the open-source ABP MVC application template with `--sample-crud-page` (`Books` / `Authors` sample CRUD), SQL Server/EF6 hosting, Basic Theme as the default reference theme, and the repository's net48 infrastructure. It keeps the standard layered layout and naming so an application generated with `abp-aspnet-standard` matches a standard ABP application as closely as the net48/System.Web platform allows.

See [STANDARD_PARITY.md](STANDARD_PARITY.md) for the itemized parity mapping, unavoidable platform deviations, and the standard JavaScript review decisions.

## Included projects and structure

```text
src/
  TemplateApp.Domain.Shared             Consts, enums, errors, localization, permissions' resource
  TemplateApp.Domain                    Entities, settings providers, data seeder contributor
  TemplateApp.Application.Contracts     DTOs, app-service interfaces, permissions, DTO extensions
  TemplateApp.Application               App services, Mapperly mappers, Excel exports
  TemplateApp.EntityFramework       EF6 DbContext, module, extension mappings, migrations
  TemplateApp.HttpApi                   Web API module, conventional controllers, Excel endpoints
  TemplateApp.HttpApi.Client            AddHttpClientProxies client module (RemoteServiceName = Default)
  TemplateApp.DbMigrator                EF6 migrator console application
  TemplateApp.Web                       MVC 5 UI, OWIN startup, menus, views, scripts and assets
```

The template mirrors the standard module composition and registrations:

- `TemplatePrefixDomainSharedModule`: VFS embedded resources, `TemplatePrefixResource` localization with all 22 standard CLI languages, exception localization namespaces, audit/identity/permission/setting shared module dependencies, global feature and module-extension configurators.
- `TemplatePrefixDomainModule`: multi-tenancy toggle (`MultiTenancyConsts`), caching/emailing, identity/permission/setting/audit adapter modules, `DEBUG` null email sender.
- `TemplatePrefixApplicationContractsModule`: standard `DtoExtensions.Configure()` plus identity/permission/tenant/feature contracts.
- `TemplatePrefixApplicationModule`: DDD application, identity/permission/setting/audit/feature/tenant adapters, Mapperly, in-memory distributed cache for Excel download tokens.
- `TemplatePrefixEntityFrameworkModule`: EF6 `AddAbpDbContext<TemplatePrefixDbContext>(UseSqlServer())` with `AddDefaultRepositories(includeAllEntities: true)`, extension-mapping preconfiguration, and explicit adapter repositories for Identity, PermissionManagement, SettingManagement, AuditLogging, FeatureManagement, BackgroundJobs, and database BlobStoring.
- `TemplatePrefixHttpApiModule`: standard `ConfigureLocalization()` adding `AbpUiResource` as a base type, plus conventional controllers for the application, identity, permission, audit, setting, feature and tenant services.
- `TemplatePrefixHttpApiClientModule`: `RemoteServiceName = "Default"` and `AddHttpClientProxies(...)`.
- `TemplatePrefixWebModule` / `Startup`: OWIN composition, cookie authentication, Dynamic Claims, route-based localization, bundling, theming, menus/toolbars and MVC + Web API 2 hosting.

## Standard sample CRUD and UI

- Home page mirrors the standard Getting Started page (header, hero, support/blog/community cards and links).
- `Book Store` menu group with `Books` and `Authors`; `Administration` provides Users, Roles, Permissions, Settings, Audit Logs and Tenants backed by the net48 adapters. Settings includes a host Feature Management section, and Tenants rows expose a Features action for tenant feature values. The Tenants UI matches modern ABP 11 (list/create/edit/delete and Features, no connection-string modal) and uses the single-database multi-tenant architecture (`__tenant` query string/route/header/cookie, domain and current-user resolution).
- Books and Authors CRUD with DataTables (Actions column first), Bootstrap modals posting to MVC controller actions, Dynamic Forms, server-side validation, localized messages/enum labels and permission checks.
- `BookDto`/`AuthorDto` mirror the standard fields, with the standard route-permission names (`TemplatePrefix.Books.*`, `TemplatePrefix.Authors.*`).
- Permissions are defined in `TemplateApp.Application.Contracts/Permissions` and grouped under `TemplatePrefix`.
- Excel export for Books and Authors uses MiniExcel and returns the standard `IRemoteStreamContent`/`RemoteStreamContent` (streamed as an attachment by the net48 Web API/MVC result handling), with short-lived download tokens via `GET /api/app/{book|author}/download-token` and download endpoints `GET /api/app/{book|author}/as-excel-file?downloadToken=...`.
- Feature Management uses the official netstandard contracts with the net48 `Volo.Abp.AspNet.FeatureManagement.Application` adapter and EF6 persistence; the MVC 5 modal supports toggle, free-text/numeric and selection inputs, hierarchy dependency handling, provider locks and reset-to-default for host and tenant scopes.
- Seed data contains George Orwell, Douglas Adams, `1984` and `The Hitchhiker's Guide to the Galaxy`; the net48 contributor also seeds the default admin role/user and grants because IdentityDataSeedContributor is not supplied by the ASP.NET Identity 2.2.4 adapter.
- Standard schema names/constants: `AppAuthors`/`AppBooks` via `TemplatePrefixConsts.DbTablePrefix`, `AbpSettingDefinitions`, and `ExtraProperties` columns backed by the EF6 serialized extra-properties property.

## Standard template JavaScript

The standard template's script files were validated and reviewed before porting:

- `Pages/Books/Index.js` and `Pages/Authors/Index.js`: standard static generated proxy namespace `acme.standardRef.*` is not emitted on net48. Their behavior was **ported** into `Views/Books/Index.cshtml.js` and `Views/Authors/Index.cshtml.js` using the runtime `/Abp/ServiceProxyScript` proxies (`abp.services.app.book` / `abp.services.app.author`), preserving DataTables, modal result notifications, permission checks, deletion confirmations and Excel export actions. Icon classes and extra table-column extension handling are additive repository conventions.
- `wwwroot/global-scripts.js`: **kept** as the standard empty placeholder and loaded by the Web module.
- `wwwroot/global-styles.css`: **kept** as the standard global stylesheet and loaded by the Web module.
- `wwwroot/dev-login-helper.js`: **kept** as the standard development helper and included only in Development; its selectors work with the MVC 5 login form.
- MVC 5 admin/account view scripts are existing net48 implementations and were checked with `node --check` alongside the standard files.

## Options

| Generator option | `dotnet new` symbol | Values | Default | Description |
| --- | --- | --- | --- | --- |
| `-Template` | n/a | `abp-aspnet`, `abp-aspnet-standard` | `abp-aspnet` | Selects the existing template or this strict standard port. |
| `-UiTheme` | `--uiTheme` | `basic`, `adminlte` | `basic` | Standard Basic Theme reference or the additive AdminLTE 4 sidebar layout. |
| `-IconPack` | `--iconPack` | `font-awesome`, `bootstrap-icons`, `both` | `font-awesome` | Icon font included in the layouts and generated views. |

For this template the generator derives the class prefix from the **last namespace segment**, matching the ABP CLI: `Acme.BookStore` generates namespace `Acme.BookStore` and class names such as `BookStoreDomainModule`. The existing `abp-aspnet` template keeps its concatenated `AcmeBookStore` prefix behavior.

## Generate an application

From the repository root:

```powershell
# Strict standard template (Basic Theme default)
./templates/New-AbpAspNetApp.ps1 -Name Acme.BookStore -Template abp-aspnet-standard

# Strict template with AdminLTE and Bootstrap Icons
./templates/New-AbpAspNetApp.ps1 -Name Acme.BookStore -Template abp-aspnet-standard -UiTheme adminlte -IconPack bootstrap-icons

# The default selection still generates the existing abp-aspnet template
./templates/New-AbpAspNetApp.ps1 -Name Acme.BookStore
```

`New-AbpAspNetApp.ps1` installs the selected local template, expands it, prunes unused theme/icon assets, creates the linked or standalone solution layout, adds linked output to `Abp.slnx`, and restores/builds unless `-NoBuild` is passed. See the repository root README and `templates/Abp.AspNet.Template/README.md` for the shared generator switches (`-OutputPath`, `-CopyFramework`, `-NoBuild`, `-Force`) and standalone framework snapshot updates.

Direct invocation is also possible for in-repository linked output:

```powershell
dotnet new install ./templates/Abp.AspNet.Standard.Template --force
dotnet new abp-aspnet-standard -n Acme.BookStore --safeName BookStore -o samples/Acme.BookStore
```

Pass `--safeName` with the last name segment (or use the generator script, which does it for you). Direct `dotnet new` invocation does not create the standalone `framework/` snapshot or local solution file.

## Validation

```powershell
# Build framework and generate/check all 6 theme/icon combinations for both template identities
dotnet build Abp.slnx --no-restore -warnaserror
dotnet test Abp.slnx --no-build
pwsh -NoProfile -File templates/Test-AbpAspNetTemplate.ps1
pwsh -NoProfile -File templates/Test-AbpAspNetStandardTemplate.ps1
pwsh -NoProfile -File templates/Test-AbpAspNetStandardTemplate.ps1 -Build

# Generated sample smoke (migrate first if needed)
pwsh -NoProfile -File samples/StandardSample/Test-StandardSampleSmoke.ps1 -EnvironmentName Development
```

The standard template checks generate dotted names, verify the standard project/module/file layout and module registrations, run `node --check` over all non-vendor JavaScript, verify theme/icon pruning, and (with `-Build`) build the generated Web and `HttpApi.Client` projects with warnings as errors. See [STANDARD_PARITY.md](STANDARD_PARITY.md) for the platform deviation matrix.
