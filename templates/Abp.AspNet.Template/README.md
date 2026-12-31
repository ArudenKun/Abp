# TemplateApp

Layered ABP application on **ASP.NET MVC 5 + Web API 2 + OWIN + Entity Framework 6 + ASP.NET Identity 2.2.4**, targeting `.NET Framework 4.8` and hosted with `MSBuild.SDK.SystemWeb`.

The template keeps the ABP-compatible browser base and client package workflow while trimming the sample administration surface to the essentials.

## Included features

- Cookie authentication with login and logout
- Books CRUD with DataTables, Bootstrap modals, ASP.NET MVC validation, FluentValidation and Validly
- Administration pages for Users, Roles and Permissions backed by ASP.NET Identity and ABP permissions
- EF6 Code First migrations plus a `DbMigrator` console application with seed data
- Basic Theme layout with self-hosted Lexend fonts (no external Google Fonts requests)
- Ported ABP JavaScript/CSS base in `Content/libs/abp` and `Content/js/abp.validation.js`
- Client package management with pnpm, Gulp, `pnpm-lock.yaml`, `abp.resourcemapping.js` and `gulpfile.js`

The template intentionally omits Home, Jobs/Hangfire, BlobStoring pages, VirtualFiles, RealTime/SignalR pages, MailKit and localization UI. The reusable framework modules for those features remain in the repository if you want to add them back.

## Layered structure

The application projects are generated under `src/`:

```text
src/
  TemplateApp.Domain.Shared
  TemplateApp.Domain
  TemplateApp.Application.Contracts
  TemplateApp.Application
  TemplateApp.EntityFramework
  TemplateApp.HttpApi
  TemplateApp.DbMigrator
  TemplateApp.Web
```

There are two output modes:

**Linked mode (inside the repository by default)**

```text
samples/TemplateApp/
  src/
    TemplateApp.Domain.Shared/
    ...
    TemplateApp.Web/
```

Application projects reference the repository's reusable framework projects directly through relative paths. The generated projects are added to the repository's `Abp.slnx`.

**Standalone mode (outside the repository, or with `-CopyFramework`)**

```text
TemplateApp/
  Directory.Build.props
  Directory.Packages.props
  TemplateApp.slnx
  framework/
    Volo.Abp.AspNet/
    ...
  src/
    TemplateApp.Domain.Shared/
    ...
    TemplateApp.Web/
```

All framework projects from the repository's `src/` folder are copied to `framework/` so additional framework modules are available for later use. The repository build props are copied to the output root, and application project references are rewritten to `..\..\framework\...`. A local `TemplateApp.slnx` is created containing both `/framework/` and `/src/`. Standalone output is an independent snapshot and is not added to the repository's `Abp.slnx`.

## Prerequisites

- .NET SDK
- .NET Framework 4.8 targeting pack / Developer Pack and MSBuild (Visual Studio or Build Tools)
- SQL Server, SQL Server Express or SQL Server LocalDB
- Node.js with pnpm (Corepack can enable it with `corepack enable`)

## Generate an application

From the repository root:

```powershell
./templates/New-AbpAspNetApp.ps1 -Name Acme.BookStore
```

This creates a linked application under `samples/Acme.BookStore`.

`-OutputPath` specifies the **parent directory**, not the final application directory. The wrapper appends `<Name>` to it:

```powershell
# Creates C:\Projects\Acme.BookStore in standalone mode
./templates/New-AbpAspNetApp.ps1 -Name Acme.BookStore -OutputPath C:\Projects

# Creates samples/Experiments/Acme.BookStore in linked mode
./templates/New-AbpAspNetApp.ps1 -Name Acme.BookStore -OutputPath samples/Experiments

# Creates samples/Experiments/Acme.BookStore in standalone mode
./templates/New-AbpAspNetApp.ps1 -Name Acme.BookStore -OutputPath samples/Experiments -CopyFramework
```

The wrapper:

1. validates the namespace-style name,
2. derives the C#-safe class prefix (`AcmeBookStore`),
3. installs the local `dotnet new` template from `templates/Abp.AspNet.Template`,
4. generates the application under `<OutputPath>/<Name>` (or `samples/<Name>` when omitted),
5. produces linked or standalone output depending on location and `-CopyFramework`,
6. creates the appropriate local or repository solution entry,
7. restores and builds the generated web project unless `-NoBuild` is passed.

Useful switches:

```powershell
# Skip building after generation
./templates/New-AbpAspNetApp.ps1 -Name Acme.BookStore -NoBuild

# Overwrite an existing output directory
./templates/New-AbpAspNetApp.ps1 -Name Acme.BookStore -OutputPath samples/Experiments -Force

# Force a standalone framework snapshot even though the output is inside the repository
./templates/New-AbpAspNetApp.ps1 -Name Acme.BookStore -OutputPath samples/Experiments -CopyFramework
```

When the destination is inside the repository and `-CopyFramework` is not set, framework projects remain linked to the repository. Any output outside the repository automatically uses standalone mode because repository-relative references would not resolve.

The wrapper installs the template locally before generating. You can also install and invoke it directly for in-repository linked output:

```powershell
dotnet new install ./templates/Abp.AspNet.Template --force
dotnet new abp-aspnet -n Acme.BookStore --safeName AcmeBookStore -o samples/Acme.BookStore
```

When invoking `dotnet new` directly, pass `--safeName` whenever the application name contains dots; the wrapper does this for you. Direct invocation does not create the standalone `framework/` snapshot or local solution.

## Updating a standalone framework snapshot

Standalone applications contain their own copy of the framework under `framework/`. To refresh that snapshot from the repository after framework changes, run:

```powershell
./templates/Update-AbpAspNetFramework.ps1 -Path C:\Projects\Acme.BookStore
```

The update script:

1. validates that the target is a standalone application with `src/` and `framework/` folders,
2. replaces `framework/` with a fresh copy of all framework projects from the repository's `src/`, excluding `bin/`, `obj/`, `.vs/`, and `node_modules/`,
3. refreshes `Directory.Build.props` and `Directory.Packages.props` from the repository root,
4. updates the `/framework/` project list in the local `.slnx` solution while preserving the rest of the solution.

Useful switches:

```powershell
# Keep existing root build props (for example if they contain local package versions)
./templates/Update-AbpAspNetFramework.ps1 -Path C:\Projects\Acme.BookStore -SkipProps

# Build the local solution after updating
./templates/Update-AbpAspNetFramework.ps1 -Path C:\Projects\Acme.BookStore -Build
```

Linked in-repository applications do not need this script because they reference the repository's framework projects directly. The script updates a single standalone application at a time.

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

// In TemplatePrefixDbContext:
protected override void OnModelCreating(DbModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder); // Required: registers the built-in filters.

    // Predicate filter
    modelBuilder.AddAbpDataFilter<IIsActive>(
        "IsActive",
        (IIsActive entity) => entity.IsActive);

    // Parameterized filter; the value is re-evaluated for each query
    modelBuilder.AddAbpDataFilter<IHasCategory, TemplatePrefixDbContext, int>(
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

The template registers `AddEntityCache<Book, BookDto, Guid>()` in `TemplatePrefixApplicationModule` and uses it in `BookAppService.GetAsync`. The DTO mapping uses the existing Mapperly `BookToBookDtoMapper`.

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

## Database

The generated `appsettings.json` files default to SQL Server LocalDB:

```text
Server=(localdb)\MSSQLLocalDB;Database=Acme.BookStore;Trusted_Connection=True;MultipleActiveResultSets=true
```

Update `ConnectionStrings:Default` in both:

- `src/TemplateApp.Web/appsettings.json`
- `src/TemplateApp.DbMigrator/appsettings.json`

Then apply migrations and seed the database:

```powershell
dotnet run --project src/TemplateApp.DbMigrator/TemplateApp.DbMigrator.csproj -c Release
```

The migrator creates the schema, seeds two sample books, creates the `admin` role and user, and grants all defined permissions to the `admin` role. The default administrator credentials are:

```text
User name: admin
Password:  1q2w3E*
```

Host `src/TemplateApp.Web` with IIS or IIS Express. The root route and the post-login redirect open the Books page.

## Client-side packages

The frontend base is checked into `Content/libs`, but it can be rebuilt from `package.json` and `pnpm-lock.yaml`:

```powershell
cd src/TemplateApp.Web
pnpm libs:install
```

`pnpm libs:install` runs `pnpm install --frozen-lockfile` and then the Gulp `install-libs` task. The Gulp task copies the configured packages from `node_modules` to `Content/libs` using the mappings in `abp.resourcemapping.js`. The copy is binary-safe, so Font Awesome webfonts are preserved byte-for-byte.

Other scripts:

```powershell
pnpm libs        # run Gulp copy into Content/libs
pnpm libs:clean  # remove generated Content/libs files
```

## Frontend notes

- Static frontend assets under `Content/` use plain `Url.Content` URLs because they are served as versioned library files. View-specific `Views/**/*.cshtml.js` scripts, including modal scripts, use the shared `Url.AssetUrl` helper to append a last-write timestamp for cache busting.
- `Content/themes/basic/fonts/lexend/` contains the self-hosted Lexend WOFF2 files used by `googlefonts.css`. No external font service is requested at runtime.
- Page scripts live next to their views as `Views/**/*.cshtml.js`; shared ABP-style frontend code remains in `Content/libs/abp`.
- Localization is disabled in the template (`EnableRequestLocalization = false`), and the UI is English-only.
