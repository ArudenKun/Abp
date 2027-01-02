# ABP ASP.NET MVC 5 on .NET Framework 4.8

Modern **ABP Framework 11.0.1** developer experience and UI parity for classic **ASP.NET MVC 5 / Web API 2 / OWIN / IIS** on **.NET Framework 4.8**.

The repository contains reusable `net48` framework packages, a complete layered sample application in two UI themes, a `dotnet new` application template with pruning/checks, and unit/integration tests.

## Repository structure

```text
src/                                   Reusable net48 framework projects
  Volo.Abp.AspNet                      OWIN/hosting/accessors/auditing/JSON/validation foundation
  Volo.Abp.AspNet.Owin                 OWIN request pipeline (scope, tenancy, culture, auditing, UoW, security)
  Volo.Abp.AspNet.Mvc                  MVC 5 integration, UI components, theming, widgets, VFS integration
  Volo.Abp.AspNet.Bundling             Bundling/minification (official Volo.Abp.Minify 11.0.1 based)
  Volo.Abp.AspNet.WebApi               Web API 2 integration, conventional controllers, Swagger, JS proxies
  Volo.Abp.AspNet.Identity*            ASP.NET Identity 2.2.4 over ABP repositories/contracts/Owin
  Volo.Abp.AspNet.PermissionManagement* Permission management application and UI support
  Volo.Abp.AspNet.SettingManagement    Settings management
  Volo.Abp.AspNet.AuditLogging         Audit log persistence module
  Volo.Abp.AspNet.BackgroundJobs       EF6-backed background job store and worker integration
  Volo.Abp.AspNet.FeatureManagement    Feature definition/value persistence
  Volo.Abp.AspNet.FeatureManagement.Application Feature management application service
  Volo.Abp.AspNet.BlobStoring.Database Database blob-store persistence
  Volo.Abp.AspNet.SignalR / RealTime   SignalR 2 hubs and real-time notifications
  Volo.Abp.AspNet.HangFire / BackgroundJobs / BackgroundWorkers
  Volo.Abp.AspNet.FluentValidation     FluentValidation 11 integration
  Volo.Abp.AspNet.Validly              Validly integration
  Volo.Abp.EntityFramework             EF6 UoW/context/migration helpers
  Volo.Abp.DistributedLocking.SystemSqlServer Optional System.Data.SqlClient distributed lock provider for official Volo.Abp.DistributedLocking
  Volo.Abp.AspNet.Imaging              Optional MVC 5 / Web API 2 [ResizeImage] and [CompressImage] action attributes
  Volo.Abp.AspNet.Serilog              Serilog request enrichers (AddSerilog/ReadFrom.Services come from Serilog.Extensions.Hosting)
  Volo.Abp.Log4Net                     Log4Net logging integration
test/                                  xUnit test projects for the framework modules
samples/Abp.AspNet.SampleApp/          Full showcase sample (Basic Theme + AdminLTE 4 variant)
samples/StandardSample/                Sample generated from the strict `abp-aspnet-standard` template
templates/                             `dotnet new abp-aspnet` and `abp-aspnet-standard` templates, generator and validation scripts
```

### Dependency injection conventions

Framework classes in ABP modules use ABP conventional registration (`ITransientDependency`, `ISingletonDependency`, `IScopedDependency`, `[Dependency]`, `[ExposeServices]`) for normal services. Module `ConfigureServices` manual registration is reserved for factory/configuration-dependent services, open generics, external types, replacements and filters/middleware that do not implement a dependency marker. Classes resolved from module-assembly type registrations receive DI properties such as `IAbpLazyServiceProvider` through Autofac property injection. Factory-created or fallback-activated objects (MVC default controllers, Web API/SignalR `ActivatorUtilities` fallbacks, conventional app-service fallbacks and `AddAbpDbContext(...UseSqlServer())` contexts) are populated through `IInjectPropertiesService.InjectUnsetProperties`, with a scoped `IAbpLazyServiceProvider`/`IServiceProvider` fallback for non-Autofac providers. Concrete DbContexts inheriting `AbpDbContext<TDbContext>` should be marked `[DisableConventionalRegistration]` when registered explicitly with `AddAbpDbContext<TDbContext>()` (required for `UseSqlServer()`), because `AbpDbContext<TDbContext>` implements `ITransientDependency` and would otherwise also be conventionally registered with its default constructor.

## UI parity phases

The MVC UI work is delivered in phases:

1. **Foundations** – error page mappings, `IViewRenderer`, tag-helper-parity components and Bootstrap/Lodash frontend alignment.
2. **UI composition** – theming (`IThemeManager`, Basic/AdminLTE), branding, scoped page layout/header/breadcrumbs, toolbars, layout hooks.
3. **Widgets and resources** – `[Widget]` abstraction, `AbpWidget`, page widget tracking, widget wrapper/resources, request-level resource deduplication, contributor-type bundle helpers.
4. **Embedded/virtual modular UI** – MVC 5 virtual path provider for embedded views, virtual static file middleware/IIS handlers, web-root/VFS composition for bundling, configurable virtual file options.
5. **Bundling parity** – global assets generation, style preload, script defer prefixes, dynamic multi-item bundles, missing-file handling.
6. **Testing and docs** – sample smoke test automation and documentation (static proxy *generation* is intentionally not included).

### Intentionally not included

- Static proxy file generation (runtime `/Abp/ServiceProxyScript` dynamic proxies remain supported).
- External login provider UI/middleware, TOTP, single-use export tokens/upload allowlists.
- CORS/bearer token authentication (OWIN cookie auth is used).
- Localization management UI.
- OpenIddict auth middleware and distributed EventBus/outbox/Redis infrastructure.

## Static web root

The MVC 5 integration follows ASP.NET Core's `wwwroot` web-root convention:

- Physical static assets live under `Web/wwwroot/...` and are served from application-root URLs. For example, `wwwroot/css/site.css` is requested as `/css/site.css`; `/wwwroot/css/site.css` is not a public URL.
- Module static assets are embedded under `wwwroot/...` in the module assembly (for example `Domain.Shared/wwwroot/abp/modules/...`) and are served from the same root URLs (`/abp/modules/...`).
- IIS static extension handlers and the OWIN `UseAbpVirtualFiles` middleware map root URLs to physical `wwwroot` files and embedded `/wwwroot` assets. View-only scripts remain supported under `/Views/**/*.js`.
- The web-root folder is configurable through `AbpWebRootOptions.WebRootPath` (default `wwwroot`).
- Raw web-root assets are emitted without cache-busting query strings; view-specific scripts keep their last-write version query.

## URL-based localization

Setting `Configure<AbpRequestLocalizationOptions>(options => options.UseRouteBasedCulture = true)` enables modern ABP route-based request localization on `net48`:

- Registers the `{culture}/{controller}/{action}/{id}` MVC route guarded by `AbpCultureRouteConstraint`, which only matches cultures configured in `AbpLocalizationOptions.Languages`.
- Resolves request culture in modern priority (`culture`/`ui-culture` query string or legacy culture key, route culture, legacy header, cookie, `Accept-Language`, default language setting, fallback) and persists route/query culture in both `Abp.Localization.CultureName` and `.AspNetCore.Culture` cookies.
- Makes `Url.Action`/`Url.RouteUrl` culture-aware in `AbpController` and Razor views (`AbpWebViewPage`/`AbpWebViewPage<TModel>`), and prefixes menu/breadcrumb links with the active route culture.
- Provides protected `L(...)`/`Ls(...)` localization helpers on `AbpController` and both `AbpWebViewPage` base classes, with `LocalizationResource`/`LocalizationSourceName` overrides and fallback to `AbpLocalizationOptions.DefaultResourceType`.
- Provides `/Abp/Languages/Switch` (culture validation, cookie update, culture segment/query-string replacement and local redirect) without requiring a language-switcher UI.

The sample and templates enable route-based localization with English-only language lists for the existing template/sample and the full standard CLI language list for the strict standard template, so `/en/...` URLs work out of the box; add `LanguageInfo` entries to support more cultures.

## Dynamic Claims and Resource-based Authorization

- **Dynamic Claims**: `AbpAspNetOwinModule` provides `UseAbpDynamicClaims()` (also available as `UseDynamicClaims()`). The Identity module contributes `IdentityDynamicClaimsPrincipalContributor`, `IdentityDynamicClaimsPrincipalContributorCache` and cache invalidation on user, role and claim updates. The sample and template enable `AbpClaimsPrincipalFactoryOptions.IsDynamicClaimsEnabled` and run the middleware after `UseAbp()`.
- **External login storage**: `IdentityUserLogin` maps to `AbpUserLogins` with `IdentityUser.Logins`, `IUserLoginStore<IdentityUser, Guid>` and `IdentityUserManager` support for linking, finding, listing and removing external logins. EF6 migrations in the sample and templates create the table; provider middleware/UI and company-specific SSO flows remain application-level.
- **Standard-template persistence parity (Phase 1)**: the strict standard template and sample include EF-backed `AbpBackgroundJobs` with the official BackgroundJobs/BackgroundWorkers worker infrastructure, persisted permission/setting/feature definition tables with EF6 repositories, dynamic permission definitions enabled in the Web host, feature-definition persistence, `AbpAuditLogExcelFiles`, and database blob storing via `AbpBlobContainers`/`AbpBlobs`. App tables use the standard `App` prefix (`AppAuthors`/`AppBooks`), setting definitions use `AbpSettingDefinitions`, and extra-properties columns use `ExtraProperties`. The parity port also includes the reference constants class usage, author constants, password policy provider, schema-migrator/migration-service files, base app service/controller classes, health check hooks, and login-link partial. Phase 2 adds the remaining standard table schema: extended Identity tables, Tenant tables, and OpenIddict persistence tables. The schema-parity migration aligns all 42 reference application/framework tables to the modern migration: table/column names, types, maximal lengths, nullability, composite primary-key column sets, exact index names/columns/uniqueness, foreign-key names/delete behavior, and standard module `ExtraProperties`/`ConcurrencyStamp` columns (module dictionary columns are added explicitly because EF6 cannot map them directly); `Author`/`Book` now match the standard audited bases and are non-multi-tenant. A schema manifest test verifies both the sample and strict template migrations. Extended Identity runtime is implemented with EF6 repositories and domain managers for claim types, organization units and memberships, security logs, sessions, link users, user delegations, user tokens, passkeys and password histories; OWIN login/logout/session-cookie validation and password-history recording are wired into the authentication lifecycle. Tenant administration (`Tenants` list/create/edit/delete/features) and the per-tenant migration/seeding loop are implemented; the tenant UI follows modern ABP 11 and does not expose a connection-string modal, while the entity/schema and application-service connection-string methods remain for parity. Feature Management (`IFeatureAppService`, host Settings section and per-tenant Features modal with toggle/free-text/selection inputs, hierarchy rules, provider policies and reset-to-default) is implemented in Phase 4. OpenIddict auth middleware remains intentionally out of scope.
- **Permission management and resource-based authorization**: `Volo.Abp.AspNet.PermissionManagement` is a net48 adapter over the official netstandard2.0 `Volo.Abp.PermissionManagement.Domain` and `Volo.Abp.PermissionManagement.Domain.Identity` packages, using the official `PermissionGrant`/`ResourcePermissionGrant` entities, cached `PermissionStore`/`ResourcePermissionStore`, managers, cache invalidators and Identity user/role providers. It disables dynamic permission definition persistence (`SaveStaticPermissionsToDatabase = false`, `IsDynamicPermissionStoreEnabled = false`) and uses the official `NullDynamicPermissionDefinitionStore`; static permission definitions remain code-defined. `Volo.Abp.AspNet.Identity.EntityFramework` preserves the EF6 permission repositories and `AbpIdentityDbContext` mapping, while `Volo.Abp.AspNet.PermissionManagement.Application` preserves `IPermissionAppService` including resource permission methods. EF6 persists grants in `AbpPermissionGrants` and `AbpResourcePermissionGrants`; sample/template migrations include `DropPermissionGrantAuditColumns` to align the existing table with the official `PermissionGrant` entity. `IPermissionDefinitionContext.AddResourcePermission(...)` definitions work with `IResourcePermissionChecker` / keyed-object requirements, and permission/resource caches invalidate on grant changes.
- **FluentValidation API metadata**: `Volo.Abp.AspNet.FluentValidation` registers `FluentValidationPropertyApiDescriptionModelContributor` for `IPropertyApiDescriptionModelContributor`; `IApiDescriptionModelProvider` in Web API applies its metadata when `IncludeTypes` is requested.
- **HybridCache and options validation**: the official `Volo.Abp.Caching` 11.0.1 `IHybridCache` / `AbpHybridCache` APIs and `AddAbpDynamicOptions` / `IValidateOptions` support are available and covered by net48 tests.
- **Connection strings**: `AddAbpDbContext<TContext>(o => o.UseSqlServer())` falls back to `[ConnectionStringName]` on the context type before the `Default` connection string.
- **EF6 bulk operations**: `Volo.Abp.EntityFramework` adds `BulkInsert`, `BulkUpdate`, `BulkMerge`, `BulkDelete` and `BulkSaveChanges` (sync/async, options/configure and repository overloads) using built-in `System.Data.SqlClient.SqlBulkCopy` with no extra package. Bulk inserts use a direct streaming fast path and stage only when generated identity/computed values must be mapped back; repository overloads support `autoSave` (`false` queues until `SaveChanges`/UoW completion). Bulk operations bypass EF change tracking/change events unless invoked through `BulkSaveChanges`.
- **Error handling and routing**: `AbpMvcWebErrorHandler` follows the MVC/Web API exception filters' logging and notification behavior. Missing MVC controllers/actions on HTML requests render the configured 404 page directly with a warning log instead of throwing an exception (while JSON/API/static requests keep their existing behavior), and correlation response-header writes are guarded when headers were already sent. `RouteTable.Routes.IgnoreAbpStaticFiles()` (used by the sample/template `Global.asax`) keeps source-map (`.map`), static files and DevTools well-known paths out of MVC routes and HTML error pages.
- **Infrastructure parity (Phase 1)**: `OwinCancellationTokenProvider` supplies the OWIN request cancellation token (with System.Web fallback) and ambient overrides. MVC and Web API filters enforce `[RequiresFeature]` and class-level `[RequiresGlobalFeature]` (404 when disabled); controller registrations skip the generic feature interceptors so these filters own controller enforcement. MVC `ToolbarItem` implements the simple state checker model with permission, authentication, feature and global-feature helpers. `AppUrlOptions` binds `App:SelfUrl` and `App:RedirectAllowedUrls`, with tenant-aware URLs, account callback links preferring the configured MVC root URL, and redirect allow-list checks falling back to local URLs.
- **EF6 concurrency check**: entities implementing `IHasConcurrencyStamp` get an EF6 concurrency token on `ConcurrencyStamp`. `AbpDbContext` fills it on insert when empty, rotates it on tracked updates (including soft deletes), and translates `DbUpdateConcurrencyException` to `AbpDbConcurrencyException` (HTTP 409 via the existing status finder). `BulkSaveChanges` falls back to EF `SaveChanges` when concurrency-stamped entities are tracked, preserving normal concurrency checks. Direct `BulkInsert` fills a missing stamp, while direct `BulkUpdate`/`BulkMerge` rotate the stamp but intentionally bypass original-stamp concurrency checks, matching direct-bulk semantics. Sample/template Book and Author DTOs, edit controllers and edit modal forms round-trip the stamp.
- **Infrastructure services (Phase 3)**: String encryption is already available through `Volo.Abp.Security` / `AbpSecurityModule` (`IStringEncryptionService` and `StringEncryption:*` options). SMS uses official `Volo.Abp.Sms` directly with the default `NullSmsSender`; no adapter project is required. Text templating uses official `Volo.Abp.TextTemplating` with the Scriban engine (transitively available in the sample through `Volo.Abp.Emailing`; no Razor integration). The optional `Volo.Abp.DistributedLocking.SystemSqlServer` project provides a built-in `System.Data.SqlClient` `IDistributedLockProvider` for official `Volo.Abp.DistributedLocking` using SQL Server session-owned `sp_getapplock` / `sp_releaseapplock` locks; configure `AbpDistributedLocking:SystemSqlServer:ConnectionString` or `:ConnectionStringName` (default `Default`). The optional `Volo.Abp.AspNet.Imaging` project adds MVC 5 and Web API 2 `[ResizeImage]` / `[CompressImage]` action attributes on top of official `Volo.Abp.Imaging.Abstractions`; use a `net48`-compatible provider such as `MagickNet` or `SkiaSharp` (`Volo.Abp.Imaging.ImageSharp` 11.0.1 targets `net11.0` only). Both optional projects are excluded from the default sample/template references.
- **Hangfire integration (Phase 4)**: The net48/OWIN Hangfire port is kept under the no-ASP.NET-Core-dependency policy and uses `Hangfire.Core` + `Hangfire.SqlServer` directly. Official `Volo.Abp.*HangFire` packages depend on `Hangfire.AspNetCore` and cannot run on System.Web/OWIN. `Hangfire.AspNet` is the official IIS always-running/preload lifecycle helper (`IRegisteredObject`, `IProcessHostPreloadClient`), not an ABP job/worker integration; the port does not reference it because `Hangfire.Core` already provides the OWIN dashboard middleware and ABP manages the `BackgroundJobServer` lifecycle. `Volo.Abp.AspNet.HangFire` supplies options/queue prefixing, DI job activation, logging bridging, dashboard authorization (`AbpHangfireAuthorizationFilter` evaluates the OWIN request principal through `IAuthorizationService`) and OWIN dashboard mapping; the BackgroundJobs/BackgroundWorkers projects replace `IBackgroundJobManager`/`IBackgroundWorkerManager` and integrate recurring workers. Hosts needing IIS always-running preloading can opt into `Hangfire.AspNet` separately.
- **Coverage and hygiene (Phase 5)**: Dedicated xUnit projects cover the EF6-backed AuditLogging (`test/Volo.Abp.AspNet.AuditLogging.Tests`) and SettingManagement (`test/Volo.Abp.AspNet.SettingManagement.Tests`) integrations, including persistence, redaction, filters, caching, display-name fallback and provider validation. Serilog request-enricher coverage includes partial context, exception cleanup and module registration; bundling coverage includes contributor/file validation, missing/minified assets, cache/store behavior, global-asset building, OWIN middleware initialization and `AbpBundleHttpHandler` conditional caching (which uses `HttpResponse.Cache`/`AppendHeader` so it works in classic and integrated ASP.NET pipelines).
- **Remote stream results**: `IRemoteStreamContent` / `RemoteStreamContent` results are converted to streamed file responses by the net48 integrations: Web API 2 responses use `StreamContent` with `Content-Type`/`Content-Disposition` headers, and MVC 5 actions use `FileStreamResult` (including async actions and `Content-Disposition` filenames).
- **Feature management parity (Phase 4)**: `Volo.Abp.AspNet.FeatureManagement.Application` adapts the official netstandard `Volo.Abp.FeatureManagement.Application.Contracts` over the EF6-backed `AbpAspNetFeatureManagementModule` domain adapter, preserving provider policies, host/tenant feature availability and allowed providers, definition groups/hierarchy/depth, update ordering and delete/reset behavior. Sample and strict template expose a permission-gated host Feature Management section on Settings and a tenant **Features** action; the MVC 5 modal renders toggle, free-text/numeric and selection feature types, honors inherited provider overrides and enforces parent/child checkbox dependencies. Conventional feature controllers are registered in the Web API layer, with application-service and authorization tests covering host and tenant provider policies.
- **Single-database tenant management parity (Phase 5)**: Tenant resolution supports current user, query string, route, header, cookie and optional domain formats using the modern `__tenant` key. The single-database architecture is covered by host/multi-tenant isolation tests for `IMultiTenant` entities, permission grants, security logs and feature provider values, plus idempotent permission seeding tests. Permission grants are seeded by the official `PermissionDataSeedContributor` rather than the sample/template data seeder contributor, so repeated `DbMigrator` runs add newly defined permissions without duplicate-key failures. The Tenants UI matches modern ABP 11 (list/create/edit/delete and Features). Database-per-Tenant/Hybrid deployment, tenant connection-string UI, OpenIddict/JWT bearer auth and CORS are intentionally not required for the single-server cookie-auth deployment model.
- **Optional method-level caching (`Volo.Abp.AspNet.Cache.Method`)**: The optional `src/Volo.Abp.AspNet.Cache.Method` project adds attribute-based method result caching over ABP's `IDistributedCache<T>` and the existing Newtonsoft JSON serializer, without a Redis dependency. Add `AbpAspNetCacheMethodModule` to a module's `[DependsOn]` and decorate virtual methods with `[Cache(typeof(SomeEntity), Scope = AutoCacheScope.Global)]` (scopes: `Global`, `CurrentUser`, `AuthenticatedUser`, `Entity`). Results are written/removed after a successful UoW commit by default (`ConsiderUow = true`), invalidated through an in-memory tenant-aware key store (single-server deployment; replaceable through `IAutoCacheKeyStore`), and support `Task<T>` and synchronous `T` methods. Method exceptions are never swallowed or cached; cache failures log/fallback unless `AutoCacheOptions.ThrowOnError` is enabled. Tenant isolation uses ABP's cache key normalizer, automatic handler discovery covers entity types from `[Cache]` attributes (plus explicit `AddAutoCache<TEntity>()`), and `IAutoCacheManager.InvalidateAsync` supports bulk/raw-SQL scenarios. Use `[AutoCacheKeyIgnore]` or `CancellationToken` parameters to exclude values from keys; long keys are SHA-256 compressed. The optional project is excluded from the default sample/template references, and a distributed key store for multi-server deployments is not included by default.

- **Other parity notes**: Static proxy file generation, external login provider UI/middleware, TOTP, single-use export tokens/upload allowlists, CORS/bearer auth, localization management UI, OpenIddict auth middleware and distributed EventBus/outbox/Redis infrastructure remain intentionally out of scope unless separately prioritized.

## Requirements

- .NET SDK compatible with `net48` builds and the repository `Abp.slnx`
- .NET Framework 4.8 Developer Pack / targeting pack
- IIS Express (or IIS) for hosting the sample/template
- Node.js + pnpm + Gulp only when regenerating `wwwroot/libs`
- SQL Server (LocalDB for defaults, or an external SQL Server for real integration tests)
- Optional SMTP server (for example Mailpit) for email-flow tests

## Build and test

```powershell
dotnet build Abp.slnx --no-restore -warnaserror
dotnet test Abp.slnx --no-build
```

Generate and validate all template/theme/icon combinations:

```powershell
pwsh -NoProfile -File templates/Test-AbpAspNetTemplate.ps1
pwsh -NoProfile -File templates/Test-AbpAspNetTemplate.ps1 -Build
pwsh -NoProfile -File templates/Test-AbpAspNetStandardTemplate.ps1
pwsh -NoProfile -File templates/Test-AbpAspNetStandardTemplate.ps1 -Build
```

Run the sample smoke test against a migrated database (Basic Theme + AdminLTE variant):

```powershell
pwsh -NoProfile -File samples/Abp.AspNet.SampleApp/Test-SampleAppSmoke.ps1 -EnvironmentName Development
# Optional MailKit SMTP/Mailpit delivery check:
pwsh -NoProfile -File samples/Abp.AspNet.SampleApp/Test-SampleAppSmoke.ps1 -EnvironmentName Development `
  -SkipAdminLte -TestReportEmail smoke@example.test -MailpitApiUrl http://mailpit.example.test
```

## Samples and template

- [Sample application README](samples/Abp.AspNet.SampleApp/README.md) - feature walkthrough, database/migrations, APIs, BlobStoring, Virtual File System, MailKit, Hangfire, RealTime, bundling, widgets, embedded module UI, testing.
- [Standard sample README](samples/StandardSample/README.md) - the sample generated from the strict standard port, CRUD/API/excel smoke flow and naming.
- [Existing template README](templates/Abp.AspNet.Template/README.md) - generation options (`-UiTheme basic|adminlte`, `-IconPack font-awesome|bootstrap-icons|both`), layered/standalone output, features and verification.
- [Strict standard template README](templates/Abp.AspNet.Standard.Template/README.md) and [parity matrix](templates/Abp.AspNet.Standard.Template/STANDARD_PARITY.md) - ABP CLI 4.0.2 MVC standard template port, platform deviations and JavaScript validation record.

Generate a new application:

```powershell
# Existing abp-aspnet template (default)
pwsh -NoProfile -File templates/New-AbpAspNetApp.ps1 -Name Acme.BookStore -UiTheme adminlte

# Strict ABP standard template port
pwsh -NoProfile -File templates/New-AbpAspNetApp.ps1 -Name Acme.BookStore -Template abp-aspnet-standard
```

The template supports linked in-repository output or standalone output with a copied framework snapshot. `-Template` accepts `abp-aspnet` (default, preserves the existing template) or `abp-aspnet-standard` (mirrors the CLI standard structure and last-segment naming). See the template READMEs for all options.

## Configuration and secrets

- Committed `appsettings.json` files contain only local non-sensitive defaults (LocalDB and localhost SMTP).
- Local secrets/connection strings override them in `appsettings.Development.json`, which is ignored by Git (`**/appsettings.Development.json`). Copy the provided `appsettings.Development.json.example` files and adjust values.
- Set the environment with `ASPNETCORE_ENVIRONMENT` / `DOTNET_ENVIRONMENT`, Web.config `Environment`, or default `Production`.
- Never commit real database passwords or SMTP credentials. For live integration tests, use ignored local configuration or ephemeral runtime configuration and remove it afterward.
- In `Development`, identity confirmation/password-reset emails use file delivery under `App_Data/Emails`; set a non-Development environment or use the MailKit-backed `/Jobs` report flow to test real SMTP delivery. `AbpMailKitOptions.SecureSocketOption` uses `StartTlsWhenAvailable`, which works with plain Mailpit-style SMTP servers and TLS-capable servers.
- The template generator prunes files based on selected theme/icon options; see [templates/Abp.AspNet.Template/README.md](templates/Abp.AspNet.Template/README.md) for details.
