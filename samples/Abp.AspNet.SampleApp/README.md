# Abp.AspNet.SampleApp

A full layered ABP sample application on **ASP.NET MVC 5 + Web API 2 + SignalR 2 + OWIN + Entity Framework 6**, targeting **.NET Framework 4.8** and hosted with **`MSBuild.SDK.SystemWeb`**.

The UI mirrors the ABP **Basic Theme** look (`Volo.Abp.AspNetCore.Mvc.UI.Theme.Basic` 11.0.1). Because that NuGet package targets `net11.0` / ASP.NET Core and cannot be referenced by System.Web, its layouts, components, CSS, SVG assets and front-end stack are ported one-to-one into MVC 5 Razor views and local static files.

**Autofac with `Volo.Abp.Autofac` is the default DI provider** for the ASP.NET integration (`AbpAspNetModule` depends on `AbpAutofacModule` and registers the Autofac service provider factory automatically), so Castle proxies and interception work out of the box without calling `UseAutofac()`.

> EF6 naming note: the reusable EF6 integration package and project are named `Volo.Abp.EntityFramework`; legacy migration metadata (`ContextKey`) stays `Volo.Abp.AspNet.SampleApp.SampleDbContext` for existing database compatibility.

## Solution structure

```
src/
  Abp.AspNet.SampleApp.Domain.Shared
  Abp.AspNet.SampleApp.Domain
  Abp.AspNet.SampleApp.Application.Contracts
  Abp.AspNet.SampleApp.Application
  Abp.AspNet.SampleApp.EntityFramework   (SQL Server EF6 DbContext, migrations, data seed contributor)
  Abp.AspNet.SampleApp.HttpApi            (conventional Web API endpoints)
  Abp.AspNet.SampleApp.DbMigrator         (console migrator: apply migrations, seed data, generate SQL scripts)
  Abp.AspNet.SampleApp.Web                (MVC 5 host + OWIN + SignalR)
```

Related reusable packages in the repository (`../../src`):

- `Volo.Abp.AspNet*` and `Volo.Abp.EntityFramework` - ASP.NET/OWIN/MVC/Web API/SignalR/EF6 integration
- `Volo.Abp.AspNet.Identity` - ASP.NET Identity 2.2.4 user/role entities, stores, managers and login manager
- `Volo.Abp.AspNet.Identity.Application` - modern `IdentityUserAppService` / `IdentityRoleAppService` API
- `Volo.Abp.AspNet.Identity.Owin` - OWIN cookie authentication and `IdentitySignInManager`
- `Volo.Abp.AspNet.Identity.EntityFramework` - `AbpIdentityDbContext<TDbContext>` and EF6 repositories
- `Volo.Abp.AspNet.PermissionManagement` - `PermissionGrant` entity and `IPermissionStore` implementation
- `Volo.Abp.AspNet.PermissionManagement.Application` - modern `IPermissionAppService` implementation
- `Volo.Abp.AspNet.HangFire` - net48/OWIN compatible Hangfire core integration (`AbpHangfireModule`, options, DI job activator, OWIN authorization filter); names prefixed with `AspNet` to distinguish them from the official ASP.NET Core `Volo.Abp.*HangFire` NuGet packages
- `Volo.Abp.AspNet.BackgroundJobs.HangFire` - `HangfireBackgroundJobManager`, job execution adapter, dashboard options and OWIN `UseAbpHangfireDashboard()` extension
- `Volo.Abp.AspNet.BackgroundWorkers.Hangfire` - `HangfireBackgroundWorkerManager`, recurring worker adapter and `IHangfireBackgroundWorker`
- `Volo.Abp.AspNet.FluentValidation` - net48 port of ABP's FluentValidation object validation contributor (using FluentValidation 11.12.0 netstandard2.0 because official `Volo.Abp.FluentValidation` 11.0.1 targets net8+ only)
- `Volo.Abp.AspNet.Validly` - Validly 1.3.0 validation integration (`ValidlyObjectValidationContributor` bridging source-generated `IValidatable.ValidateAsync` into ABP validation)
- `Volo.Abp.AspNet.RealTime` - online client tracking (`IOnlineClientManager`, `InMemoryOnlineClientStore`), `AbpHubBase` / `AbpCommonHub`, and SignalR `IRealTimeNotifier` / `SignalRRealTimeNotifier`
- `Volo.Abp.Log4Net` - log4net `Microsoft.Extensions.Logging` adapter

Serilog uses the official `Serilog`, `Serilog.Extensions.Logging`, `Serilog.Settings.Configuration` and sink NuGet packages directly. The sample also uses the official `Volo.Abp.MailKit` (MailKit 4.17.0) and `Volo.Abp.Mapperly` (Riok.Mapperly 4.3.1, netstandard2.0) packages directly on net48; Hangfire uses `Hangfire.Core` + `Hangfire.SqlServer` 1.8.25 (without the ASP.NET Core-only `Volo.Abp.HangFire` NuGet package).

## Build

Using the dotnet CLI (the project uses a small `MSBuildRuntimeType=Core` stub for Visual Studio's `WebApplications.targets`):

```powershell
dotnet build samples/Abp.AspNet.SampleApp/src/Abp.AspNet.SampleApp.Web/Abp.AspNet.SampleApp.Web.csproj -c Release -warnaserror
```

Or with Visual Studio's MSBuild (includes Razor view compilation in Release):

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' `
  samples/Abp.AspNet.SampleApp/src/Abp.AspNet.SampleApp.Web/Abp.AspNet.SampleApp.Web.csproj `
  /t:Restore,Build /p:Configuration=Release
```

## Client-side packages (pnpm + Gulp)

Third-party browser libraries are managed with pnpm and copied into `Content/libs` by Gulp, replacing the ABP CLI `abp install-libs` command. The configuration lives in the Web project:

- `package.json` / `pnpm-lock.yaml` - pinned npm packages and pnpm scripts (`bootstrap`, `jquery`, `datatables.net`, `@fortawesome/fontawesome-free`, `jquery-validation`, `jquery-validation-unobtrusive`, `signalr`, `sweetalert2`, `timeago.js`)
- `abp.resourcemapping.js` - ABP-compatible aliases (`@node_modules`, `@libs` → `./Content/libs`), `clean` globs and file `mappings`
- `gulpfile.js` - resolves aliases, cleans generated libraries, and copies the mapped files to `Content/libs`

Run from `samples/Abp.AspNet.SampleApp/src/Abp.AspNet.SampleApp.Web`:

```powershell
pnpm install       # install packages from pnpm-lock.yaml
pnpm libs          # clean + copy mapped files into Content/libs
pnpm libs:install  # pnpm install --frozen-lockfile + pnpm libs
pnpm libs:clean    # remove generated libraries only
```

No `wwwroot` folder is used. Hand-written ABP-compatible framework scripts under `Content/libs/abp` and the custom `Content/libs/datatables/datatables-extensions.css` are intentionally excluded from `clean`. Page-specific scripts are co-located with their views under `Views/**/*.cshtml.js`; sample-specific shared helpers live under `Content/js`. `pnpm-workspace.yaml` allows the Font Awesome postinstall attribution script.

## Database, migrations and DbMigrator

The sample uses **SQL Server** through EF6 Code First migrations. It no longer uses Effort at runtime; Effort remains only in the automated test projects.

Connection strings are resolved through modern ABP data infrastructure (`AbpDbConnectionOptions`, `IConnectionStringResolver`, `UseSqlServer()`), not by calling `IConfiguration.GetConnectionString` manually. `ConnectionStrings:Default` is configured in both `Web/appsettings.json` and `DbMigrator/appsettings.json`. The Web project also configures `ConnectionStrings:Hangfire` (resolved through `IConnectionStringResolver` and falling back to `ConnectionStrings:Default`); Hangfire uses the same `AbpSample` database and creates/updates its own `HangFire.*` tables on startup (`PrepareSchemaIfNecessary = true`). The job/worker/dashboard demo is intentionally not part of `DbMigrator`.

```json
"ConnectionStrings": {
  "Default": "Server=(localdb)\\MSSQLLocalDB;Database=SampleApp;Trusted_Connection=True;MultipleActiveResultSets=true"
}
```

### Apply migrations and seed the database

Start LocalDB/SQL Server, then run the DbMigrator console project:

```powershell
dotnet run --project samples/Abp.AspNet.SampleApp/src/Abp.AspNet.SampleApp.DbMigrator/Abp.AspNet.SampleApp.DbMigrator.csproj -c Release
```

Or run the built executable:

```powershell
& 'samples/Abp.AspNet.SampleApp/src/Abp.AspNet.SampleApp.DbMigrator/bin/Release/net48/Abp.AspNet.SampleApp.DbMigrator.exe'
```

DbMigrator:

1. Initializes the ABP application and reads `ConnectionStrings:Default` through `IConnectionStringResolver`
2. Applies EF6 migrations from `Abp.AspNet.SampleApp.EntityFramework/Migrations` (`InitialCreate`)
3. Runs `IDataSeeder.SeedAsync(new DataSeedContext())`
4. Executes `SampleAppDataSeedContributor`, which seeds two books, the `admin` role/user, and grants all defined permissions to `admin`

The migrator and seed contributor are idempotent and can be run repeatedly.

The Web application does **not** create or seed the database at startup; run DbMigrator first.

### Generate SQL scripts

Pass `--script` (or `--script-only`) to generate the EF6 migration SQL script without applying migrations or seeding:

```powershell
# Full schema creation script from the initial empty database to the latest migration
& 'samples/Abp.AspNet.SampleApp/src/Abp.AspNet.SampleApp.DbMigrator/bin/Release/net48/Abp.AspNet.SampleApp.DbMigrator.exe' --script

# Custom output path
& 'samples/Abp.AspNet.SampleApp/src/Abp.AspNet.SampleApp.DbMigrator/bin/Release/net48/Abp.AspNet.SampleApp.DbMigrator.exe' `
  --script --output scripts\SampleApp-Full.sql

# Script between specific migrations
& 'samples/Abp.AspNet.SampleApp/src/Abp.AspNet.SampleApp.DbMigrator/bin/Release/net48/Abp.AspNet.SampleApp.DbMigrator.exe' `
  --script --from 202612301146588_InitialCreate --to 2026xxxx_AddSomething

# Generate the script and then apply migrations + seed data
& 'samples/Abp.AspNet.SampleApp/src/Abp.AspNet.SampleApp.DbMigrator/bin/Release/net48/Abp.AspNet.SampleApp.DbMigrator.exe' `
  --script --apply
```

| Option | Description |
| --- | --- |
| `--script`, `--script-only` | Generates SQL with `MigratorScriptingDecorator`; does not apply migrations or seed the database |
| `--apply` | With `--script`, applies migrations and seeds after generating the script |
| `--output`, `-o <path>` | Output file path; defaults to `scripts/SampleApp.sql` relative to the current working directory |
| `--from <migration>` | Source migration; defaults to `0` (initial empty database) |
| `--to <migration>` | Target migration; defaults to the latest migration |
| `--help`, `-h` | Prints usage information |

The generated script contains schema creation, indexes/constraints and `__MigrationHistory` updates. Sample data seeded by `IDataSeeder` (`SampleAppDataSeedContributor`) is application data, not an EF6 migration, so it is only executed in normal apply mode (or with `--script --apply`).

## Data filters

EF6 data filters are implemented with `EntityFramework.DynamicFilters` at the query layer, so they apply to repositories, direct `DbContext.Set<T>()` queries, `Include(...)` navigation queries, and related child collections.

`AbpDbContext<TDbContext>` registers two built-in filters:

| Filter | Applied to | Behavior |
| --- | --- | --- |
| `ISoftDelete` | Entities implementing `ISoftDelete` | Hides rows where `IsDeleted` is `true` |
| `IMultiTenant` | Entities implementing `IMultiTenant` | Matches `TenantId` to the current tenant; in host context only rows with `TenantId == null` match |

Both are enabled by default and use modern ABP's ambient `IDataFilter`:

```csharp
using Volo.Abp.Data;

using (_dataFilter.Disable<ISoftDelete>())
{
    // Deleted books are included, including for direct dbContext.Set<Book>() queries.
}

using (_dataFilter.Disable<IMultiTenant>())
{
    // Rows from all tenants are included.
}
```

### Custom filters

Define a marker interface (or use an existing entity interface) and register the filter in your DbContext's `OnModelCreating` override. The filter is controlled by `IDataFilter.Disable<TFilter>()` / `Enable<TFilter>()`.

```csharp
public interface IIsActive
{
    bool IsActive { get; set; }
}

// In your DbContext (for example SampleDbContext):
protected override void OnModelCreating(DbModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder); // Required: registers the built-in filters.

    // Predicate filter
    modelBuilder.AddAbpDataFilter<IIsActive>(
        "IsActive",
        (IIsActive entity) => entity.IsActive);

    // Parameterized filter; the value is re-evaluated for each query
    modelBuilder.AddAbpDataFilter<IHasCategory, MyDbContext, int>(
        "Category",
        (IHasCategory entity, int categoryId) => entity.CategoryId == categoryId,
        context => context.CurrentCategoryId);

    // Parameterized filter with an ambient value source
    modelBuilder.AddAbpDataFilter<IHasCategory, int>(
        "Category",
        (IHasCategory entity, int categoryId) => entity.CategoryId == categoryId,
        () => currentCategoryId);
}
```

```csharp
using (_dataFilter.Disable<IIsActive>())
{
    var allBooks = await dbContext.Set<Book>().ToListAsync();
}
```

Filter names must be unique per DbContext model (custom names must not collide with `AbpDataFilterNames.SoftDelete` or `AbpDataFilterNames.MultiTenant`). Custom DbContexts must call `base.OnModelCreating(modelBuilder)`. Filter enablement is synchronized with `IDataFilter` scopes, including `AbpDataFilterOptions.DefaultStates`, and changes take effect on already-created DbContexts. DynamicFilters metadata is removed from the store model, so built-in and custom filters do not create pending EF6 migration model changes.

## Entity caching

Entity caching uses modern ABP's `Volo.Abp.Domain.Entities.Caching` APIs (`AddEntityCache`, `IEntityCache<TEntityCacheItem, TKey>`) on top of `Volo.Abp.Caching`'s `IDistributedCache`. The EF6 integration supplies the missing piece for .NET Framework 4.8: automatic cache invalidation when entities are inserted, updated, soft-deleted or hard-deleted through `AbpDbContext`.

Register an entity cache in a module:

```csharp
using Volo.Abp.Domain.Entities.Caching;

public override void ConfigureServices(ServiceConfigurationContext context)
{
    // Cache a DTO mapped from the entity through ObjectMapper.
    context.Services.AddEntityCache<Book, BookDto, Guid>();

    // Or cache the entity directly (it must be JSON-serializable).
    context.Services.AddEntityCache<Book, Guid>();
}
```

Inject `IEntityCache<TEntityCacheItem, TKey>`:

```csharp
private readonly IEntityCache<BookDto, Guid> _bookCache;

public BookAppService(IEntityCache<BookDto, Guid> bookCache)
{
    _bookCache = bookCache;
}

public virtual Task<BookDto> GetAsync(Guid id)
{
    return _bookCache.GetAsync(id);
}
```

The sample registers `AddEntityCache<Book, BookDto, Guid>()` in `SampleAppApplicationModule` and uses it in `BookAppService.GetAsync`. The DTO mapping uses the existing Mapperly `BookToBookDtoMapper`.

| API | Behavior |
| --- | --- |
| `GetAsync(id)` | Returns the cached item or loads it from the repository; throws `EntityNotFoundException` when missing |
| `FindAsync(id)` | Returns the cached item or `null` when missing |
| `GetManyAsync(ids)` / `GetManyAsDictionaryAsync(ids)` | Batch get; throws when any id is missing; result preserves input order for the list overload |
| `FindManyAsync(ids)` / `FindManyAsDictionaryAsync(ids)` | Batch find; missing entries are `null` (the list overload preserves input order) |

The three-generic overload `AddEntityCache<TEntity, TEntityCacheItem, TKey>()` maps entities with `IObjectMapper`; the two-generic overload caches the entity itself. `AddEntityCache<TObjectMapperContext, TEntity, TEntityCacheItem, TKey>()` uses a specific mapper context, and `ReplaceEntityCache` replaces a registered cache implementation. Pass `DistributedCacheEntryOptions` to customize expiration (the default is a 2-minute absolute expiration):

```csharp
context.Services.AddEntityCache<Book, BookDto, Guid>(
    new DistributedCacheEntryOptions
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
    }
);
```

How invalidation works with EF6:

- `AbpDbContext.SaveChanges` / `SaveChangesAsync` applies ABP concepts and publishes `EntityCreatedEventData<TEntity>`, `EntityUpdatedEventData<TEntity>` or `EntityDeletedEventData<TEntity>` through `IEntityChangeEventHelper`. Soft-delete updates publish a deleted event.
- Events are queued on the current unit of work and published only when the unit of work completes successfully, so rolled-back changes do not run invalidation handlers.
- `IEntityCache` handlers remove the affected key from the distributed cache immediately and again when the unit of work completes (the same double-remove strategy as modern ABP).
- Cache keys are normalized with the current tenant by `Volo.Abp.Caching`, so host and tenant cache entries are isolated. Repository lookups still respect the `IMultiTenant` and `ISoftDelete` data filters.
- Reading from the cache does not query EF6; only cache misses call the default repository. Use the DTO overload when an entity contains navigation properties or large object graphs that should not be serialized into the cache.

## Run with IIS Express

```powershell
$web = (Resolve-Path 'samples/Abp.AspNet.SampleApp/src/Abp.AspNet.SampleApp.Web').Path
& 'C:\Program Files (x86)\IIS Express\iisexpress.exe' /path:$web /port:60722 /clr:v4.0
```

Then open <http://localhost:60722/>. Data persists in SQL Server across application restarts.

The Visual Studio IIS Express profile is already configured in `Properties/launchSettings.json` on port `60722`.

### Default admin account

| Field | Value |
| --- | --- |
| User name | `admin` |
| Password | `1q2w3E*` |
| Email | `admin@abp.io` |
| Role | `admin` (static) |

## Endpoints

| URL | Description |
| --- | --- |
| `/` | Home page using the Basic Theme application layout |
| `/Account/Login` | Login page using OWIN cookie authentication |
| `/Account/Logout` | Signs out the current user |
| `/Books` | Books CRUD page (requires authentication and `SampleApp.Books` permission) |
| `/Users` | Users CRUD page (requires `AbpIdentity.Users`) |
| `/Roles` | Roles CRUD page (requires `AbpIdentity.Roles`) |
| `/Permissions` | Permission management page (requires `AbpIdentity.Roles.ManagePermissions`) |
| `/Jobs` | Hangfire jobs demo page: enqueue `BookReportJob`, optional email field, worker statistics (requires `AbpIdentity.Users`) |
| `/hangfire` | Hangfire Dashboard (protected by `AbpHangfireAuthorizationFilter`, requires authenticated `admin` role) |
| `/Blob` | BlobStoring demo page: upload/download/delete files through `IBlobContainer<SampleBlobContainer>` (requires `SampleApp.Books`) |
| `/VirtualFiles` | Virtual File System demo page: lists, previews, opens and downloads embedded virtual files through `IVirtualFileProvider` (requires `SampleApp.Books`) |
| `/RealTime` | RealTime demo page: online clients, SignalR connection to `AbpCommonHub`, and test real-time notifications (requires `SampleApp.Books`) |
| `GET /api/app/book` | List books (`PagedResultDto<BookDto>`) - authenticated + `SampleApp.Books` |
| `GET /api/app/book/{id}` | Get a book - authenticated + `SampleApp.Books` |
| `POST /api/app/book` | Create a book - `SampleApp.Books.Create` |
| `PUT /api/app/book/{id}` | Update a book - `SampleApp.Books.Update` |
| `DELETE /api/app/book/{id}` | Delete a book - `SampleApp.Books.Delete` |
| `GET/POST/PUT/DELETE /api/app/IdentityUser...` | Identity user endpoints protected by `AbpIdentity.Users*` permissions |
| `GET/POST/PUT/DELETE /api/app/IdentityRole...` | Identity role endpoints protected by `AbpIdentity.Roles*` permissions |
| `GET/PUT /api/app/Permission...` | Permission management endpoints protected by `AbpIdentity.Roles.ManagePermissions` |
| `/signalr` | SignalR hub endpoint (`NotificationHub`) |

## Quick smoke test

Anonymous requests to `/Books` redirect to `/Account/Login?ReturnUrl=%2FBooks`; anonymous API calls return `401`.

```powershell
# Home + Basic Theme layout
Invoke-WebRequest http://localhost:60722/Home/Index

# Login with the default admin account and reuse the cookie session
$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$loginPage = Invoke-WebRequest http://localhost:60722/Account/Login -WebSession $session
$token = [regex]::Match($loginPage.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
Invoke-WebRequest -Method Post -Uri http://localhost:60722/Account/Login -WebSession $session `
  -Body @{ UserName = 'admin'; Password = '1q2w3E*'; __RequestVerificationToken = $token } | Out-Null

# Books page and protected Web API
Invoke-WebRequest http://localhost:60722/Books -WebSession $session
Invoke-RestMethod http://localhost:60722/api/app/book -WebSession $session

# Create a book
$body = '{"name":"The Pragmatic Programmer","type":4,"publishDate":"1999-10-30T00:00:00","price":39.95,"authorName":"Andrew Hunt"}'
Invoke-RestMethod -Method Post -Uri http://localhost:60722/api/app/book -ContentType 'application/json' -Body $body -WebSession $session

# Validation error (400 + RemoteServiceErrorResponse)
Invoke-WebRequest -Method Post -Uri http://localhost:60722/api/app/book -ContentType 'application/json' -WebSession $session `
  -Body '{"name":"","type":4,"publishDate":"1999-10-30T00:00:00","price":39.95,"authorName":"Andrew Hunt"}'

# SignalR negotiate
Invoke-WebRequest -Method Post 'http://localhost:60722/signalr/negotiate?clientProtocol=1.5&connectionData=%5B%5D'

# Enqueue a Hangfire book report job from the Jobs page
$jobsPage = Invoke-WebRequest http://localhost:60722/Jobs -WebSession $session
$jobToken = [regex]::Match($jobsPage.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
Invoke-WebRequest -Method Post -Uri http://localhost:60722/Jobs/Enqueue -WebSession $session `
  -Body @{ Email = 'reports@example.com'; __RequestVerificationToken = $jobToken }

# Hangfire Dashboard (same admin session)
Invoke-WebRequest http://localhost:60722/hangfire -WebSession $session
```

## Authentication, users, roles and permissions

The sample uses the .NET Framework **ASP.NET Identity 2.2.4** packages (`Microsoft.AspNet.Identity.Core`, `Microsoft.AspNet.Identity.Owin`) with `Microsoft.Owin.Security.Cookies`. Like legacy ASP.NET Boilerplate Zero, identity stores are implemented over ABP repositories rather than `Microsoft.AspNet.Identity.EntityFramework`/`IdentityDbContext`.

Package-level integration:

- `Volo.Abp.AspNet.Identity` copies the modern ABP Identity API shape (`IdentityUser`, `IdentityRole`, `IdentityUserManager`, `IdentityRoleManager`) adapted to ASP.NET Identity 2.2.4 and ABP repositories.
- `Volo.Abp.AspNet.Identity.Application` implements the modern contracts `IIdentityUserAppService` / `IIdentityRoleAppService` using the official `Volo.Abp.Identity.Application.Contracts` DTOs/permissions (`AbpIdentity.Users*`, `AbpIdentity.Roles*`) and exposes generated proxies `abp.services.app.identityUser` / `abp.services.app.identityRole`.
- `Volo.Abp.AspNet.Identity.Owin` provides `IdentitySignInManager`, `IdentityLogInManager`, `UseAbpIdentityOwin()` cookie authentication, login redirect and AJAX/API `401` handling.
- `Volo.Abp.AspNet.Identity.EntityFramework` provides `AbpIdentityDbContext<TDbContext>` and EF6 repositories for users, roles and permission grants.
- `Volo.Abp.AspNet.PermissionManagement` / `.Application` provide `PermissionGrant`, `AbpPermissionStore : IPermissionStore`, and the modern `IPermissionAppService` contract (`GetAsync`, `GetByGroupAsync`, `UpdateAsync`) with `AbpPermissionStore` replacing ABP's `NullPermissionStore`.

Implemented behavior:

- Login accepts user name or email, validates the ASP.NET Identity password hash, checks active/lockout state, increments failed attempts and locks for 5 minutes after 5 failures.
- `admin` cannot be renamed or deleted; static roles cannot be renamed or deleted; duplicate user name/email and role name are rejected.
- Role permissions are stored in `AbpPermissionGrants` (provider `R`, key = role name); user-specific grants use provider `U`, key = user id. Modern ABP `PermissionChecker` and value providers evaluate them for MVC/Web API authorization, application-service authorization and `/Abp/ApplicationConfigurationScript` (`abp.auth.grantedPolicies`).
- Sample permissions are defined in `SampleAppPermissionDefinitionProvider` (`SampleApp.Books`, `.Create`, `.Update`, `.Delete`), while Identity permissions come from the modern `Volo.Abp.Identity.Application.Contracts` package.
- Users/Roles pages use server-side DataTables and modal CRUD; Permissions page manages role/user grants for all permission groups.
- The Books UI hides create/edit/delete actions based on granted permissions and the API enforces the child permissions server-side.

## DataTables integration

The Books page uses ABP-style server-side DataTables over the generated client proxy:

```js
var dataTable = $('#BooksTable').DataTable(
    abp.libs.datatables.normalizeConfiguration({
        serverSide: true,
        processing: true,
        searching: true,
        order: [[0, 'asc']],
        ajax: abp.libs.datatables.createAjax(abp.services.app.book.getList),
        columnDefs: [
            { title: l('Name'), data: 'name' },
            {
                title: l('Actions'),
                rowAction: {
                    items: [
                        { text: l('Edit'), iconClass: 'fa fa-edit', action: function (data) { /* ... */ } },
                        {
                            text: l('Delete'),
                            iconClass: 'fa fa-trash',
                            confirmMessage: function () { return l('AreYouSureYouWantToDelete'); },
                            action: function (data) { /* ... */ }
                        }
                    ]
                }
            }
        ]
    })
);
```

`Content/libs/abp/abp.datatables.js` is a port of ABP 11.0.1's shared `datatables-extensions.js` adapted to DataTables 1.13 and Bootstrap 5:

- `abp.libs.datatables.createAjax(serverMethod, inputAction, responseCallback, cancelPreviousRequest)` maps DataTables paging/search/order to `maxResultCount`, `skipCount`, `filter` and `sorting` (for example `"name asc,price desc"`), and maps `PagedResultDto` to `{ recordsTotal, recordsFiltered, data }`. It attaches cancellation through the `jqXHR` exposed by `abp.ajax`.
- `abp.libs.datatables.normalizeConfiguration(config)` applies defaults (`scrollX`, `responsive`, English `language`, `dom`), default text rendering for columns, `targets`, `dataFormat` renderers and `rowAction` columns.
- `abp.libs.datatables.defaultRenderers` provides `boolean`, `date`, `time` and `datetime` renderers using `abp.clock.normalizeToLocaleString`.
- `rowAction` supports single-button and Bootstrap 5 dropdown actions with `text`, `icon` / `iconClass`, `visible`, `enabled`, `confirmMessage`, `divider`, `displayNameHtml` and `element`.
- `dataTable.ajax.reloadEx()` reloads server-side data and moves back one page when the last row of the current page was removed.
- Local assets: DataTables 1.13.8, Bootstrap 5 integration, Responsive 2.5.0 and `datatables-extensions.css`.

`BookAppService.GetListAsync` handles DataTables sorting (`name asc`, `type desc`, `publishDate`, `price`, `authorName`, `creationTime`, comma-separated fields) as well as `filter`, `skipCount` and `maxResultCount`.

## JavaScript API

The sample layouts include a complete ABP-compatible JavaScript API surface for MVC 5 (jQuery / Bootstrap 5):

| Area | APIs |
| --- | --- |
| AJAX | `abp.ajax(options)`, `abp.ajax.defaultOpts/defaultError*`, `handleResponse`, `handleAbpErrorResponse`, `handleNonAbpErrorResponse`, `showError`, `buildErrorMessage`; modern `RemoteServiceErrorResponse` + legacy `AjaxResponse` + `_AbpErrorFormat`, validation errors, 401/403 handling, anti-forgery token, and `promise.jqXHR` for abort/cancel |
| Auth | `abp.auth.grantedPolicies`, `hasPermission`, `isGrantedPolicy`, `isGranted`, `isAnyGranted(...names)`, `areAllGranted(...names)`, `isAuthenticated` |
| Clock | `abp.clock.kind`, `toLocaleStringOptions`, `normalize(value)`, `normalizeToString(value)`, `normalizeToLocaleString(value, options)` |
| CurrentUser | `abp.currentUser` (`isAuthenticated`, `id`, `tenantId`, `userName`, `name`, `surName`, `email`, `emailVerified`, `phoneNumber`, `phoneNumberVerified`, `roles`) plus `abp.currentTenant`, `abp.multiTenancy` |
| DOM | `abp.dom.onNodeAdded(callback)`, `onNodeRemoved(callback)`, `initialize($node)`, `initializers.initializeForms`, `initializeScript`, `initializeToolTips`, `initializePopovers`, `initializeTimeAgos`; MutationObserver-backed dynamic initialization for `data-ajax-form`, `data-confirm`, `data-script-class`, `.timeago` and tooltips/popovers; `$.fn.findWithSelf` |
| Events | `abp.event.on`, `off`, `once`, `trigger` |
| Features | `abp.features.values`, `get`, `getValue`, `isEnabled` |
| Global Features | `abp.globalFeatures.enabledFeatures`, `isEnabled` |
| Logging | `abp.log.debug`, `info`, `warn`, `error` with console fallback |
| ResourceLoader | `abp.ResourceLoader.loadScript(url, callback)` and `loadStyle(url, callback)` with once-only loading and callback queuing |
| Settings | `abp.setting.values`, `get`, `getInt`, `getBoolean`; alias `abp.settings` |
| UI Block/Busy | `abp.ui.block(optionsOrSelector)`, `unblock`, `setBusy(elmOrPromise, optionsOrPromise)`, `clearBusy`; supports `{ elm, busy, promise }`, automatic unblock on `always`/`finally`/`then`, nested block counting and page/element overlays |
| UI Message | `abp.message.info`, `success`, `warn`, `error`, `confirm`, `prompt` (ABP 11 SweetAlert2 wrapper with `abp.libs.sweetAlert.config` and English button defaults) |
| UI Notification | `abp.notify.info`, `success`, `warn`, `error(message, title, options)` using ABP 11's own `abp-toast.js` / `abp-toast.css` implementation (`closable`, `sticky`, `life`, `tapToDismiss`, `iconClass`, `containerKey`, `position`, per-call options) |
| Timeago | `abp.timeago.format`, `render`, `cancel`, `getLocale`, `localeMap`, `$.timeago`, `$.fn.timeago`; automatically renders `.timeago` elements via `datetime` or `title` and cancels timers for removed DOM nodes |

Additional client APIs and infrastructure:

- `/Abp/ApplicationConfigurationScript` - current user, current tenant, multi-tenancy, client-visible settings, features, auth granted policies, clock/timing and application info.
- The sample is English-only: no language switcher, request localization, or `ApplicationLocalizationScript` is configured or loaded. The core `abp.localization` compatibility API remains in `abp.js`, while sample scripts use English defaults directly.
- `abp.ModalManager` / `abp.modal` / `abp.modals` - AJAX-loaded Bootstrap 5 modals with `open/close/reopen`, `onOpen/onClose/onResult`, `modalClass` init scripts, form AJAX submission, dirty-form close confirmation, nested modal support and deferred hide during the Bootstrap show transition.
- `$.fn.buttonBusy`, `$.fn.abpAjaxForm`, `$.fn.serializeFormToObject`, `$.fn.needConfirmationOnUnsavedClose`, `$.fn.focusEndOfText`, `$.fn.findWithSelf`.
- `abp.utils.createNamespace`, `formatString`, `htmlEscape`, `trim`, `buildQueryString`, `getQueryStringValue`, `isString`, `isFunction`.

The Books page uses `abp.ModalManager` with AJAX-loaded `CreateModal`/`EditModal` partial views, `abp.services.app.book` proxies for create/update/delete, `abp.message.confirm` for deletes, `abp.ui.setBusy`/`clearBusy` for page busy state, DataTables `rowAction` + `reloadEx()` for refresh and `abp.notify` for feedback. The Home page shows live values read from `abp.currentUser`, `abp.setting`, `abp.auth`, `abp.clock` and `abp.ResourceLoader`.

Sample settings visible to clients are defined in `SampleSettings.cs` (`SampleApp.WelcomeMessage`, `SampleApp.MaxBookCount`, `SampleApp.EnableNotifications`). The demo login cookie is mapped to a `ClaimsPrincipal`, so `abp.currentUser` reflects the signed-in demo user.

## Dynamic Web API & JavaScript proxies

Application services are exposed as dynamic Web API endpoints through `ConventionalControllers.Create(...)`:

- RESTful conventional routes: `/api/app/book`, `/api/app/book/{id}`
- ASP.NET Boilerplate-compatible dynamic service routes: `/api/services/app/book/GetList`, `/api/services/app/book/Get`, `/api/services/app/book/Create`, `/api/services/app/book/Update`, `/api/services/app/book/Delete`
- `[RemoteService(IsEnabled = false)]` excludes a service/action from dynamic Web API exposure; `IsMetadataEnabled = false` excludes it from proxy metadata.
- Proxy namespace format is configurable via `ConventionalControllerSetting.ProxyNamespaceFormat` and defaults to `abp.services.{rootPath}.{controllerName}`.

`GET /Abp/ServiceProxyScript` generates dynamic JavaScript proxies using ABP's jQuery proxy generator, e.g.:

```js
abp.services.app.book.getList(input, ajaxParams)
abp.services.app.book.get(id, ajaxParams)
abp.services.app.book.create(input, ajaxParams)
abp.services.app.book.update(id, input, ajaxParams)
abp.services.app.book['delete'](id, ajaxParams)
```

The script is included in the layouts automatically. Proxies call `abp.ajax`, support the trailing `ajaxParams` object, serialize path/query/body parameters, and return jQuery Deferred promises. The Books page/modal uses these generated proxies for create, update and delete operations. `GET /Abp/ServiceProxyScript?name=app/book` returns only the selected service's proxy script.

## Logging (Serilog via appsettings.json and Log4Net)

Logging uses the standard `Microsoft.Extensions.Logging` pipeline. Because the sample is hosted by System.Web/OWIN rather than a Generic Host, the composition root is `ConfigureBootstrapper(...)` in `Global.asax.cs`, called before `base.Application_Start(...)`.

### Serilog

Serilog is configured with the official NuGet packages, without a custom ABP module or wrapper package:

- `Serilog`
- `Serilog.Extensions.Logging` (the `ILoggerProvider` bridge for `Microsoft.Extensions.Logging`)
- `Serilog.Settings.Configuration`
- `Serilog.Sinks.Console`
- `Serilog.Sinks.File`

ABP automatically registers `IConfiguration` from `AbpApplicationCreationOptions.Configuration` (`ConfigurationHelper.BuildConfiguration`). The sample sets `options.Configuration.BasePath` to `AppDomain.CurrentDomain.BaseDirectory` and `Optional = false` in `ConfigureBootstrapper(...)` so `Web/appsettings.json` is loaded consistently under IIS Express and Visual Studio.

`Web/Serilog/SerilogServiceCollectionExtensions.cs` contains a local copy of the `Serilog.Extensions.Hosting` `IServiceCollection.AddSerilog(Action<IServiceProvider, LoggerConfiguration>, ...)` API, implemented on top of `Serilog.Extensions.Logging` (`SerilogLoggerFactory` and `LoggerProviderCollection`) so no Hosting package is required. The callback resolves ABP's `IConfiguration` from DI, resolves relative `File` sink paths against the web application directory, creates the logger with `ReadFrom.Configuration(configuration, new ConfigurationReaderOptions { SectionName = "Serilog" })`, and registers `ILoggerFactory`/`Serilog.ILogger` through DI.

`Web/appsettings.json` configures minimum levels, console output and a daily rolling file sink at `Web/App_Data/logs/sample-YYYYMMDD.log` (14 files retained). Relative file paths in the `Serilog:WriteTo` section are automatically rooted at the web application directory so IIS Express/Visual Studio working-directory differences do not send logs outside `App_Data/logs`. Changing `appsettings.json` can be done without code changes; startup, database seeding, auditing, exception filters and all `ILogger<T>` consumers share the same provider.

### Log4Net

`log4net` does not ship its own `Microsoft.Extensions.Logging.ILoggerProvider`, so the repository keeps a reusable adapter package:

| Package | Module | Purpose |
| --- | --- | --- |
| `src/Volo.Abp.Log4Net` | `Volo.Abp.Log4Net.AbpLog4NetModule` | log4net-backed `ILoggerProvider`; configures a log4net repository from `AbpLog4NetOptions.ConfigFile` or the `App.config`/`Web.config` `<log4net>` section |

`AbpLog4NetModule` registers the provider via `services.TryAddEnumerable(...)`, so it coexists with other providers and is only added once. You can also call `services.AddAbpLog4Net(...)` directly. Options default to `ConfigFile = "log4net.config"`, `ReloadOnChange = false`, `RepositoryName = "AbpLog4Net"`, `ConfigureFromAppConfig = true` and `ThrowIfConfigFileNotFound = false`; a missing config file safely falls back without crashing startup. `Log4NetLoggerProvider` exposes its `Repository` and maps `Trace/Debug/Information/Warning/Error/Critical` to log4net `Trace/Debug/Info/Warn/Error/Fatal`.

**Switching the sample to Log4Net:** remove the Serilog `ConfigureBootstrapper` block from `Global.asax.cs`, add `AbpLog4NetModule` to `[DependsOn(...)]` in `SampleAppWebModule`, and optionally configure options:

```csharp
Configure<AbpLog4NetOptions>(options =>
{
    options.ConfigFile = "log4net.config";
    options.ReloadOnChange = false;
    options.RepositoryName = "SampleApp";
});
```

`Web/log4net.config` is already provided with console and rolling file appenders writing to `Web/App_Data/logs/sample-log4net.log` (using `log4net` 3.7.0). `test/Volo.Abp.Log4Net.Tests` covers level mapping, category/message/exception capture, level filtering, scopes, missing-config behavior, DI/module registration and duplicate-provider protection.

## Hangfire background jobs and workers

The repository provides net48/OWIN ports of ABP's Hangfire integration using `Hangfire.Core` and `Hangfire.SqlServer` 1.8.25 (the official `Volo.Abp.*.HangFire` NuGet packages depend on `Hangfire.AspNetCore` and cannot run on System.Web/OWIN):

| Package / project | Key types | Purpose |
| --- | --- | --- |
| `src/Volo.Abp.AspNet.HangFire` | `AbpHangfireModule`, `AbpHangfireOptions`, `AbpHangfireOptionsConfiguration`, `AbpHangfireBackgroundJobServer`, `AbpHangfireAuthorizationFilter`, `AbpHangfireJobActivator`, `AbpHangfireLogProvider`, `AbpHangfireServiceCollectionExtensions` | Registers Hangfire through ABP DI (no Hangfire.AspNetCore), supports provider-aware global configuration callbacks, configures queue prefixing, creates/disposes the `BackgroundJobServer`, bridges Hangfire logging to `ILoggerFactory`, and creates a new DI service scope per job activation |
| `src/Volo.Abp.AspNet.BackgroundJobs.HangFire` | `AbpBackgroundJobsHangfireModule`, `HangfireBackgroundJobManager`, `HangfireJobExecutionAdapter<TArgs>`, `AbpDashboardOptionsProvider`, `AbpHangfireOwinAppBuilderExtensions` | Replaces `IBackgroundJobManager` with Hangfire (`EnqueueAsync` / delayed `Schedule`), executes ABP jobs inside `BackgroundJobExecuter`, and adds the OWIN `app.UseAbpHangfireDashboard()` extension |
| `src/Volo.Abp.AspNet.BackgroundWorkers.Hangfire` | `AbpBackgroundWorkersHangfireModule`, `HangfireBackgroundWorkerManager`, `HangfirePeriodicBackgroundWorkerAdapter<TWorker>`, `HangfireBackgroundWorkerBase`, `IHangfireBackgroundWorker` | Replaces `IBackgroundWorkerManager`, registers periodic workers as Hangfire recurring jobs, supports `CronExpression` / `IHangfireBackgroundWorker`, and converts `Period` milliseconds to cron expressions |

Sample configuration in `SampleAppWebModule`:

- `SampleAppWebModule` depends on `AbpHangfireModule`, `AbpBackgroundJobsHangfireModule` and `AbpBackgroundWorkersHangfireModule`.
- `AbpHangfireOptions` sets `DefaultQueuePrefix = "sampleapp"` (queues are prefixed as `sampleapp_default`); `SampleAppWebModule` uses the provider-aware `AddAbpHangfire((serviceProvider, config) => ...)` overload to resolve `IConnectionStringResolver` (`ConnectionStrings:Hangfire`, falling back to `ConnectionStrings:Default`) and configure one `SqlServerStorage` through Hangfire's global configuration with `PrepareSchemaIfNecessary = true`. No `JobStorage` service replacement is needed.
- `BookReportJob : AsyncBackgroundJob<BookReportJobArgs>` is enqueued from `/Jobs` through `IBackgroundJobManager`; it loads all books, logs/builds an HTML report, and when an email is supplied sends the report through `IEmailSender` (MailKit).
- `BookStatisticsWorker : AsyncPeriodicBackgroundWorkerBase` runs every 60 seconds (Hangfire cron `*/1 * * * *`), loads book statistics and updates the `/Jobs` page snapshot. It is registered in `SampleAppWebModule.OnApplicationInitialization` with `context.AddBackgroundWorkerAsync<BookStatisticsWorker>()`.
- `Startup.Configuration` wires `abpApp.UseAbpHangfireDashboard("/hangfire", ...)` after `UseAbp()`; `/hangfire` is excluded from the static-file `MapWhen` branch so Hangfire dashboard CSS/JS assets are routed through the OWIN pipeline as well. Dashboard access requires an authenticated user in the `admin` role via `AbpHangfireAuthorizationFilter` (set on `DashboardOptions.AsyncAuthorization`).
- Enqueue demo: `POST /Jobs/Enqueue` (anti-forgery protected, optional `Email`); dashboard: `GET /hangfire`.

## MailKit email integration

The sample Web project references the official `Volo.Abp.MailKit` 11.0.1 package (`MailKit` 4.17.0 / `MimeKit` 4.17.0 / `BouncyCastle.Cryptography` 2.6.2, restored from NuGet for net48). `SampleAppWebModule` depends on `AbpMailKitModule`; `MailKitSmtpEmailSender` replaces the default `IEmailSender` and reads `ISmtpEmailSenderConfiguration` settings from `appsettings.json`:

```json
"Settings": {
  "Abp.Mailing.Smtp.Host": "localhost",
  "Abp.Mailing.Smtp.Port": "25",
  "Abp.Mailing.Smtp.UserName": "",
  "Abp.Mailing.Smtp.Password": "",
  "Abp.Mailing.Smtp.EnableSsl": "false",
  "Abp.Mailing.Smtp.UseDefaultCredentials": "true",
  "Abp.Mailing.DefaultFromAddress": "noreply@sampleapp.local",
  "Abp.Mailing.DefaultFromDisplayName": "SampleApp"
}
```

`AbpMailKitOptions.SecureSocketOption` overrides `Abp.Mailing.Smtp.EnableSsl` (`SecureSocketOptions`); the sample sets `SecureSocketOptions.StartTlsWhenAvailable` so it works with both TLS-capable and plain local SMTP servers. `IEmailSender.QueueAsync(...)` uses `IBackgroundJobManager` and therefore sends email as a Hangfire job when Hangfire is configured. The sample job uses `IEmailSender.SendAsync(...)` directly from the Hangfire worker; the `/Jobs` page accepts an optional email address for the HTML `BookReportJob` report.

## Mapperly object mapping

DTO mapping uses the official `Volo.Abp.Mapperly` 11.0.1 package (`Riok.Mapperly` 4.3.1 analyzer). Both `AbpAspNetIdentityApplicationModule` and `SampleAppApplicationModule` depend on `AbpMapperlyModule`, which registers `AbpMapperlyConventionalRegistrar` and `MapperlyAutoObjectMappingProvider` so `ObjectMapper.Map<TSource, TDestination>(...)` resolves Mapperly-generated mappers.

| Mapper (source → target) | Location | Notes |
| --- | --- | --- |
| `BookToBookDtoMapper` | `SampleApp.Application/Books` | maps `Book` → `BookDto`; `BookAppService.MapToDto` calls `ObjectMapper.Map<Book, BookDto>` |
| `IdentityUserToIdentityUserDtoMapper` | `Volo.Abp.AspNet.Identity.Application` | maps `IdentityUser` → `IdentityUserDto`; ignores audit targets, `ExtraProperties` and `EntityVersion` with `[MapperIgnoreTarget]` |
| `IdentityRoleToIdentityRoleDtoMapper` | `Volo.Abp.AspNet.Identity.Application` | maps `IdentityRole` → `IdentityRoleDto`; ignores `ExtraProperties` |

`PermissionAppService.MapGroup(...)` stays explicit because permission group/definition mapping has custom logic. Mappers are declared as `[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)] partial class ... : MapperBase<TSource, TDestination>`. Tests in `test/Volo.Abp.AspNet.Identity.Tests/MapperlyMappingTests.cs` verify mapped fields and ignored target members.

## FluentValidation integration

Official `Volo.Abp.FluentValidation` 11.0.1 only targets net8/net9/net10/net11 and depends on FluentValidation 12 (net8-only), so this repo provides the net48-compatible `src/Volo.Abp.AspNet.FluentValidation` package using `FluentValidation` 11.12.0 (netstandard2.0):

- `AbpFluentValidationModule` (`[DependsOn(typeof(AbpValidationModule))]`) registers `AbpFluentValidationConventionalRegistrar`.
- `AbpFluentValidationConventionalRegistrar` registers `AbstractValidator<T>` implementations as transient services and exposes `IValidator<T>`.
- `FluentObjectValidationContributor : IObjectValidationContributor` resolves `IValidator<T>` for the validated object, runs `ValidateAsync`, and maps failures into ABP's `ValidationResult` list so existing validation interceptors/filters and `RemoteServiceErrorResponse` work unchanged.

Sample: `SampleAppApplicationModule` depends on `AbpFluentValidationModule`, and `CreateUpdateBookDtoValidator` adds business rules beyond DataAnnotations (`Price > 0`, `PublishDate` cannot be in the future). `POST /api/app/book` with price `0` or a future publish date returns HTTP 400 with the FluentValidation message in `validationErrors`. Tests are in `test/Volo.Abp.AspNet.FluentValidation.Tests`.

## Validly integration

Validly is available as an alternative/companion to FluentValidation. It uses a C# source generator (`Validly`, `Validly.Extensions.Validators`, `Validly.SourceGenerator` 1.3.0) to generate compile-time validation on `[Validatable] partial` models implementing `IValidatable`.

- `src/Volo.Abp.AspNet.Validly` provides `AbpValidlyModule` and `ValidlyObjectValidationContributor : IObjectValidationContributor`.
- When ABP validates an object implementing `Validly.IValidatable` (generated by `[Validatable]`), the contributor calls `ValidateAsync(serviceProvider, cancellationToken)` and converts Validly global/property messages into `System.ComponentModel.DataAnnotations.ValidationResult` entries (formatting message arguments such as `{0}`), preserving property paths as member names.
- All ABP validation entry points therefore work unchanged: `IObjectValidator`, application-service validation interceptors, MVC/Web API validation filters, `AbpValidationException` and `RemoteServiceErrorResponse`.
- Sample: `CreateUpdateBookDto` is a `[Validatable] partial` class and uses Validly's `MinLength(3)` on `AuthorName` in addition to DataAnnotations and FluentValidation rules. `POST /api/app/book` with `authorName = "AB"` returns HTTP 400 with `Must be at least 3 characters long.` in `validationErrors`; existing FluentValidation messages remain intact.
- Modal forms display validation messages inline via `Content/js/abp.validation.js`: HTML5 constraint errors appear under the relevant field, and server-side `validationErrors` from DataAnnotations, FluentValidation and Validly are mapped by member name (for example `input.Name`, `price`, `publishDate`, `authorName`) to the matching input. Unmatched errors appear in a form-level alert. The modal stays open on validation failure and field errors clear as the user edits.
- Validly's source generator emits unqualified `CancellationToken`/`ValueTask`/`System.ValueTuple` references, so net48 projects with `ImplicitUsings` disabled need global usings for `System`, `System.Threading`, and `System.Threading.Tasks` (see `Application.Contracts/GlobalUsings.cs`).
- Tests are in `test/Volo.Abp.AspNet.Validly.Tests`.

## Blob Storing

BlobStoring uses the official `Volo.Abp.BlobStoring` and `Volo.Abp.BlobStoring.FileSystem` 11.0.1 packages directly (both target netstandard2.0 and run on net48). No custom port is needed.

- `SampleAppApplicationModule` depends on `AbpBlobStoringModule` and defines `SampleBlobContainer` (`[BlobContainerName("samples")]`).
- `SampleAppWebModule` depends on `AbpBlobStoringFileSystemModule` and configures `AbpBlobStoringOptions` with `UseFileSystem`: `BasePath = <web root>/App_Data/blobs`, `AppendContainerNameToBasePath = true`. For the host tenant, files are written under `App_Data/blobs/host/samples/`.
- `/Blob` (`BlobController` + `Views/Blob/Index.cshtml`) demonstrates upload, download and delete using `IBlobContainer<SampleBlobContainer>`. `Upload` uses `[DisableValidation]` because `HttpPostedFileBase` is not a DTO and must not be recursively validated by DataAnnotations.
- Upload size limit: `SampleBlobUploadOptions.MaxFileSizeBytes` defaults to **64 MB**; files above that return a friendly error from `BlobController.Upload`. `Web.config` raises ASP.NET/IIS request limits above the application limit to accommodate multipart overhead: `httpRuntime maxRequestLength="71680"` (70 MB) and `security/requestFiltering/requestLimits maxAllowedContentLength="73400320"` (70 MB). ASP.NET's default `maxRequestLength` is only 4 MB, which causes `Maximum request length exceeded` before the MVC action runs if not configured.
- Tests in `test/Volo.Abp.AspNet.BlobStoring.Tests` cover save/get/exists/delete and container path separation with the FileSystem provider.

## Virtual File System

The sample uses modern ABP's official `Volo.Abp.VirtualFileSystem` 11.0.1 package to expose embedded files from `Abp.AspNet.SampleApp.Domain.Shared`.

- Embedded files live under `Abp.AspNet.SampleApp.Domain.Shared/VirtualFiles/` (`readme.txt`, `docs/getting-started.md`, `data/sample.json`) and are included with `<EmbeddedResource Include="VirtualFiles\**\*.*" />`.
- The project enables `<GenerateEmbeddedFilesManifest>true</GenerateEmbeddedFilesManifest>` and references `Microsoft.Extensions.FileProviders.Embedded` 11.0.0.
- `SampleAppDomainSharedModule` depends on `AbpVirtualFileSystemModule` and registers the files:
  ```csharp
  Configure<AbpVirtualFileSystemOptions>(options =>
  {
      options.FileSets.AddEmbedded<SampleAppDomainSharedModule>();
  });
  ```
- `/VirtualFiles` (`VirtualFilesController` + `Views/VirtualFiles/Index.cshtml`) injects `IVirtualFileProvider`, lists files under `/VirtualFiles` with `GetDirectoryContents`, previews `readme.txt` through `GetFileInfo(...).CreateReadStream()`, and provides inline `Open` and attachment `Download` endpoints.
- The `VirtualFiles` navbar link is available with the `SampleApp.Books` permission.

## RealTime (legacy ASP.NET Boilerplate online clients and SignalR notifications)

ASP.NET Boilerplate's real-time feature is ported in `src/Volo.Abp.AspNet.RealTime` on top of the existing SignalR 2/OWIN integration, adapted to modern ABP `Guid?` user/tenant IDs and services:

- `IOnlineClient`, `OnlineClient`, `IOnlineClientStore`, `InMemoryOnlineClientStore`, `IOnlineClientManager`, `OnlineClientManager` track connected SignalR clients with `ConnectionId`, `IpAddress`, `TenantId`, `UserId`, `ConnectTime` and custom properties. The manager raises `ClientConnected`/`ClientDisconnected` and `UserConnected`/`UserDisconnected` (the latter fire only when a user's first/last connection appears/disappears) and exposes `IsOnlineAsync`, `GetAllClientsAsync`, `GetAllByUserIdAsync` and `GetByConnectionIdOrNullAsync`.
- `OnlineClientInfoProvider` builds an `OnlineClient` from `HubCallerContext`, using `ICurrentUser`, `ICurrentTenant`, `IWebClientInfoProvider` and claim/environment fallbacks.
- `AbpHubBase` mirrors modern `AbpHub` (`LazyServiceProvider`, `CurrentUser`, `CurrentTenant`, `Logger`, `ObjectMapper`, `Clock`, localization helpers). `AbpCommonHub : AbpHubBase` automatically adds clients on `OnConnected`/`OnReconnected` and removes them on `OnDisconnected`.
- `IRealTimeNotifier` / `SignalRRealTimeNotifier` sends a lightweight `RealTimeNotification` (`NotificationName`, `Data`, `TenantId`, `UserId`, `CreationTime`) to every connection of the target user through the `AbpCommonHub` hub context using the legacy `getNotification` client callback. Full legacy Notification System stores/distribution are intentionally out of scope.
- `AbpAspNetRealTimeModule` depends on `AbpAspNetSignalRModule` and registers the online client store/manager/info provider/notifier and `AbpCommonHub`.
- The sample `/RealTime` page connects with the official SignalR 2 JS client (local `Content/libs/signalr/jquery.signalR.min.js` copied from the npm `signalr` 2.4.3 package via `abp.resourcemapping.js`), invokes `AbpCommonHub.Register`, displays server-rendered online clients, and appends received notifications delivered via `SendTest` → `IRealTimeNotifier` → `getNotification`. The sample `NotificationHub` now derives from `AbpHubBase`.
- `AbpSignalRHubActivator` was fixed to return the concrete hub instance from the root provider when there is no OWIN request scope (for long-lived WebSocket hub invocations), because SignalR's method dispatcher requires the actual hub type rather than an `IHub` proxy.
- Tests in `test/Volo.Abp.AspNet.RealTime.Tests` cover the store/manager events, tenant/user filtering, `AbpCommonHub` connect/reconnect/disconnect and DI resolution.

## Basic Theme port

- Theme assets: `Web/Content/themes/basic/{layout.css,layout.js,googlefonts.css,favicon.svg,logo.svg}` from ABP 11.0.1 Basic Theme.
- Fonts are self-hosted: `googlefonts.css` defines local `@font-face` rules for the Lexend variable font using WOFF2 files under `Content/themes/basic/fonts/lexend/`. No Google Fonts or other external font requests are made at runtime.
- Local front-end packages: Bootstrap 5.3.3, Font Awesome 6.5.2, jQuery 3.7.1, jQuery Validation/Unobtrusive, DataTables 1.13.8 (Bootstrap 5 integration + Responsive 2.5.0), SweetAlert2 11, timeago.js 4.3.1.
- Local ABP-compatible client scripts: `abp.js`, `abp.jquery.js`, `abp.ajax.js`, `abp.ui.js`, `abp.dom.js`, `abp.message.js`, `abp-toast.js`, `abp.modal.js`, `abp.datatables.js`, `abp-ui.css`, `abp-toast.css`, `timeago/abp.timeago.js`.
- Page-specific scripts are co-located with views following the modern ABP convention: `Views/Books/Index.cshtml.js`, `Views/Books/CreateModal.cshtml.js`, `Views/Books/EditModal.cshtml.js`, and the equivalent Roles, Users, Home, Permissions, and RealTime scripts. Modal managers load co-located modal scripts through `scriptUrl`; URLs that require Razor routing are passed through `data-*` attributes. `Content/js/abp.validation.js` is the sample-specific modal validation helper, not an ABP framework script.
- `Views/Web.config` allows only `.js` and `.css` static files under `Views` through `System.Web.StaticFileHandler`; Razor `.cshtml` files remain blocked by `BlockViewHandler`. `Views/**/*.js` are included as Web project content so they are served and published in Release builds.
- ABP 11 frontend alignment: Toastr was removed (ABP now uses its own toast implementation), and legacy jQuery timeago was replaced by `timeago.js` plus `@abp/timeago` (`abp.timeago.js`). The Jobs page renders worker/report timestamps with `<time class="timeago">`, and the RealTime online-client table renders and refreshes relative connection times through the DOM MutationObserver integration.
- Layouts: `_Layout.cshtml` (Application), `_AccountLayout.cshtml` (Account), `_EmptyLayout.cshtml` (Empty).
- Components as partials: `_MainNavbar.cshtml`, `_PageAlerts.cshtml`.
- Branding/assets are served from `Content/` and wired in layouts exactly in the Basic Theme style.
