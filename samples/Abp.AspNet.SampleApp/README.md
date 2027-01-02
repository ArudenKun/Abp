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
  Abp.AspNet.SampleApp.Web                (MVC 5 host + OWIN + SignalR, Basic Theme + Font Awesome)
  Abp.AspNet.SampleApp.Web.AdminLte       (AdminLTE 4 + Bootstrap Icons host sharing the same backend projects and database)
```

The default `Abp.AspNet.SampleApp.Web` sample uses the Basic Theme + Font Awesome. The separate `Abp.AspNet.SampleApp.Web.AdminLte` project demonstrates the AdminLTE 4 theme with Bootstrap Icons (`wwwroot/abp/themes/adminlte`, `wwwroot/libs/admin-lte`, `wwwroot/libs/bootstrap-icons`, `wwwroot/css/bootstrap-icons-compat.css`) and the same Books, Authors, administration, BlobStoring, VirtualFiles, RealTime and Jobs pages, including the same template-parity Books/Authors card headers, action-first tables, localized UI, server-POST modals and Excel exports. Host it on a separate IIS Express port (for example `60723`) while reusing the same database; the template exposes the same choices through `-UiTheme basic|adminlte` and `-IconPack font-awesome|bootstrap-icons|both`.

Related reusable packages in the repository (`../../src`):

- `Volo.Abp.AspNet*` and `Volo.Abp.EntityFramework` - ASP.NET/OWIN/MVC/Web API/SignalR/EF6 integration
- `Volo.Abp.AspNet.Bundling` - modern ABP bundling/minification infrastructure ported to net48 on top of official `Volo.Abp.Minify` 11.0.1
- `Volo.Abp.AspNet.Identity` - ASP.NET Identity 2.2.4 user/role entities, stores, managers and login manager
- `Volo.Abp.AspNet.Identity.Application` - modern `IdentityUserAppService` / `IdentityRoleAppService` API
- `Volo.Abp.AspNet.Identity.Owin` - OWIN cookie authentication and `IdentitySignInManager`
- `Volo.Abp.AspNet.Identity.EntityFramework` - `AbpIdentityDbContext<TDbContext>` and EF6 repositories
- `Volo.Abp.AspNet.PermissionManagement` - net48 adapter module over the official `Volo.Abp.PermissionManagement.Domain` / `.Domain.Identity` packages (official cached stores, managers and user/role resource permission providers; static permissions only)
- `Volo.Abp.AspNet.PermissionManagement.Application` - modern `IPermissionAppService` implementation (including resource permission management APIs)
- `Volo.Abp.AspNet.HangFire` - net48/OWIN compatible Hangfire core integration (`AbpHangfireModule`, options, DI job activator, OWIN authorization filter); names prefixed with `AspNet` to distinguish them from the official ASP.NET Core `Volo.Abp.*HangFire` NuGet packages
- `Volo.Abp.AspNet.BackgroundJobs.HangFire` - `HangfireBackgroundJobManager`, job execution adapter, dashboard options and OWIN `UseAbpHangfireDashboard()` extension
- `Volo.Abp.AspNet.BackgroundWorkers.Hangfire` - `HangfireBackgroundWorkerManager`, recurring worker adapter and `IHangfireBackgroundWorker`
- `Volo.Abp.AspNet.FluentValidation` - net48 port of ABP's FluentValidation object validation contributor (using FluentValidation 11.12.0 netstandard2.0 because official `Volo.Abp.FluentValidation` 11.0.1 targets net8+ only)
- `Volo.Abp.AspNet.Validly` - Validly 1.3.0 validation integration (`ValidlyObjectValidationContributor` bridging source-generated `IValidatable.ValidateAsync` into ABP validation)
- `Volo.Abp.AspNet.RealTime` - online client tracking (`IOnlineClientManager`, `InMemoryOnlineClientStore`), `AbpHubBase` / `AbpCommonHub`, and SignalR `IRealTimeNotifier` / `SignalRRealTimeNotifier`
- `Volo.Abp.Log4Net` - log4net `Microsoft.Extensions.Logging` adapter
- `Volo.Abp.AspNet.Serilog` - net48/OWIN Serilog integration (`AbpAspNetCoreSerilogModule`, `AbpAspNetCoreSerilogOptions`, `UseAbpSerilogEnrichers()`)

Serilog uses the official `Serilog`, `Serilog.Extensions.Hosting` (`AddSerilog` and `ReadFrom.Services`), `Serilog.Extensions.Logging`, `Serilog.Settings.Configuration` and sink NuGet packages directly plus the repository's `Volo.Abp.AspNet.Serilog` OWIN integration package (request enrichers). The sample also uses the official `Volo.Abp.MailKit` (MailKit 4.17.0) and `Volo.Abp.Mapperly` (Riok.Mapperly 4.3.1, netstandard2.0) packages directly on net48; Hangfire uses `Hangfire.Core` + `Hangfire.SqlServer` 1.8.25 (without the ASP.NET Core-only `Volo.Abp.HangFire` NuGet package).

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

Third-party browser libraries are managed with pnpm and copied into `wwwroot/libs` by Gulp, replacing the ABP CLI `abp install-libs` command. The configuration lives in the Web project:

- `package.json` / `pnpm-lock.yaml` - pinned third-party packages plus ABP 11.0.1 client packs (`@abp/core`, `@abp/jquery`, `@abp/jquery-validation`, `@abp/jquery-validation-unobtrusive`, `@abp/bootstrap`, `@abp/bootstrap-datepicker`, `@abp/bootstrap-daterangepicker`, `@abp/timeago`, `@abp/luxon`, `@abp/select2`, `@abp/sweetalert2`, `@abp/datatables.net`, `@abp/datatables.net-bs5`, `@abp/font-awesome`, `@abp/moment`, `@abp/signalr`, `@abp/swiper`)
- `abp.resourcemapping.js` - ABP-compatible aliases (`@node_modules`, `@libs` -> `./wwwroot/libs`, `@wwwroot` -> `./wwwroot`), `clean` globs and file `mappings`
- `gulpfile.js` - resolves aliases, cleans generated libraries, and copies the mapped files to `wwwroot/libs`

Run from `samples/Abp.AspNet.SampleApp/src/Abp.AspNet.SampleApp.Web`:

```powershell
pnpm install       # install packages from pnpm-lock.yaml
pnpm libs          # clean + copy mapped files into wwwroot/libs
pnpm libs:install  # pnpm install --frozen-lockfile + pnpm libs
pnpm libs:clean    # remove generated libraries only
```

Frontend assets live under the ASP.NET Core-style `wwwroot` web root and are served from application-root URLs: `wwwroot/css/site.css` is requested as `/css/site.css`, and `wwwroot/libs/...` as `/libs/...` (the physical `/wwwroot/...` path is not exposed as a URL). Frontend assets follow this layout:

- `wwwroot/abp/` - files copied from ABP 11.0.1 `@abp/*` packages (`core`, `jquery`, `jquery-validation`, `jquery-validation-unobtrusive`, `timeago`, `luxon`, `bootstrap`, `bootstrap-datepicker`, `bootstrap-daterangepicker`). These managed folders are cleaned and re-copied by Gulp.
- `wwwroot/abp/theme-shared/` - upstream ABP 11.0.1 Theme.Shared client files vendored unchanged: `jquery-extensions.js`, `jquery-form-extensions.js`, `abp-sweetalert2.js`, `abp-toast.js`, `abp-toast.css`, `dom-event-handlers.js`, `datatables-extensions.js`, `datatables-styles.css`, `ui-extensions.js`, `modal-manager.js`, `date-range-picker-extensions.js`, `date-range-picker-styles.css`, `widget-manager.js`, `authentication-state-listener.js`, plus the local `datatables-extensions.css` action-button companion override.
- `wwwroot/abp/mvc5/` - System.Web MVC 5 compatibility/glue only (`abp.mvc5.js`, `abp.ajax.js`, `abp.validation.js`). This folder is never touched by `gulp clean`.
- `wwwroot/abp/themes/basic/` - ABP Basic Theme assets and self-hosted Lexend fonts.
- `wwwroot/libs/` - pure third-party vendor libraries copied from npm.
- `wwwroot/css/` and `wwwroot/js/` - application custom code (for example `wwwroot/css/sample-book-count-widget.css`); page-specific scripts are co-located under `Views/**/*.cshtml.js`.

`pnpm-workspace.yaml` allows the Font Awesome postinstall attribution script.

## Database, migrations and DbMigrator

The sample uses **SQL Server** through EF6 Code First migrations. It no longer uses Effort at runtime; Effort remains only in the automated test projects.

Connection strings are resolved through modern ABP data infrastructure (`AbpDbConnectionOptions`, `IConnectionStringResolver`, `UseSqlServer()`), not by calling `IConfiguration.GetConnectionString` manually. `SampleDbContext` is marked `[DisableConventionalRegistration]` because `AbpDbContext<TDbContext>` implements `ITransientDependency`; without the attribute, conventional registration would also register the context with its default constructor instead of the explicit `AddAbpDbContext<SampleDbContext>(o => o.UseSqlServer())` factory registration. `ConnectionStrings:Default` is configured in both `Web/appsettings.json` and `DbMigrator/appsettings.json`. The Web project also configures `ConnectionStrings:Hangfire` (resolved through `IConnectionStringResolver` and falling back to `ConnectionStrings:Default`); Hangfire uses the same `AbpSample` database and creates/updates its own `HangFire.*` tables on startup (`PrepareSchemaIfNecessary = true`). The job/worker/dashboard demo is intentionally not part of `DbMigrator`.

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
2. Applies EF6 migrations from `Abp.AspNet.SampleApp.EntityFramework/Migrations` (`InitialCreate`, `AddAuthors`, `AddAuditLogsAndSettings`, `AddResourcePermissionGrants`, `DropPermissionGrantAuditColumns`)
3. Runs `IDataSeeder.SeedAsync(new DataSeedContext())`
4. Executes `SampleAppDataSeedContributor`, which seeds two authors and two linked books, the `admin` role/user, and grants all defined permissions to `admin`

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

## EF6 bulk operations

`Volo.Abp.EntityFramework` provides `BulkInsert`, `BulkUpdate`, `BulkMerge`, `BulkDelete` and `BulkSaveChanges` on `DbContext` and repository bulk extensions on `IBasicRepository<TEntity>`, using built-in `System.Data.SqlClient.SqlBulkCopy` (no extra package). Inserts stream directly to SQL Server when no generated values need mapping and use a staging table + `MERGE ... OUTPUT` when identity/computed values must be assigned back to entities. Repository methods support `autoSave: false` (queued until `SaveChanges`/UoW completion) and `autoSave: true` (immediate within the active transaction). `InsertManyAsync` remains the normal tracked EF path; raw bulk operations bypass EF change tracking and change events, while `BulkSaveChanges` applies ABP concepts to tracked entities before batching the inserts/updates/deletes.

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

## Object Extension

Modern `Volo.Abp.ObjectExtending` 11.0.1 is used directly (`Volo.Abp.ObjectExtending.Modularity` APIs, `ExtraProperties`, `ExtensibleObject`, `ExtensibleEntityDto`, `[MapExtraProperties]`, validation attributes/validators and `ObjectExtensionManager`). Entity base classes already inherit `ExtraProperties` support from modern ABP's `AggregateRoot`.

Sample configuration in `SampleAppApplicationModule`:

```csharp
ObjectExtensionManager.Instance.Modules().ConfigureModule<ModuleExtensionConfiguration>(
    ModuleName,
    module =>
    {
        module.ConfigureEntity(
            BookEntityName,
            entity =>
            {
                entity.AddOrUpdateProperty<string>(
                    "Isbn",
                    property =>
                    {
                        property.DisplayName = new FixedLocalizableString("ISBN");
                        property.Attributes.Add(new StringLengthAttribute(32));
                        property.UI.OnTable.IsVisible = true;
                    }
                );
            }
        );
    }
);

// Applies entity, get/create/update API and form metadata to your types.
ModuleExtensionConfigurationHelper.ApplyEntityConfigurations(
    ModuleName,
    BookEntityName,
    entityType: typeof(Book),
    getApiTypes: new[] { typeof(BookDto) },
    createApiTypes: new[] { typeof(CreateUpdateBookDto) },
    updateApiTypes: new[] { typeof(CreateUpdateBookDto) }
);
```

`BookDto` derives from `ExtensibleEntityDto<Guid>`, `CreateUpdateBookDto` derives from `ExtensibleObject`, and `BookToBookDtoMapper` uses `[MapExtraProperties]`. `BookAppService` calls `input.MapExtraPropertiesTo(book)` on create/update. The same integration applies to Identity:

- `IdentityUserDto` / `IdentityRoleDto` already derive from extensible modern ABP DTOs.
- `IdentityUserCreateOrUpdateDtoBase`, `IdentityUserCreateDto` and `IdentityRoleCreateDto` / `UpdateDto` are `ExtensibleObject` types from `Volo.Abp.Identity.Application.Contracts`.
- `AbpAspNetIdentityModule.PostConfigureServices` applies `Identity` module extension configuration to `IdentityUser` and `IdentityRole`; `AbpAspNetIdentityApplicationModule.PostConfigureServices` applies API metadata to the user/role DTO types.
- `IdentityUserAppService` and `IdentityRoleAppService` copy extra properties with `MapExtraPropertiesTo`; map `ExtraProperties` with `[MapExtraProperties]` in the Identity mappers.

Configure Identity extensions with the standard modern API (for example in your module's `ConfigureServices`):

```csharp
ObjectExtensionManager.Instance.Modules().ConfigureIdentity(identity =>
{
    identity.ConfigureUser(user =>
    {
        user.AddOrUpdateProperty<string>("Title");
    });
});
```

### EF6 persistence

EF Core uses value converters and shadow properties for `MapEfCoreProperty` / `MapEfCoreEntity` / `MapEfCoreDbContext`. EF6 has no value converters or shadow properties, so the net48 integration persists extra properties as a JSON column named `ExtraPropertiesJson` on opted-in entities:

- `Book`, `IdentityUser` and `IdentityRole` expose `ExtraPropertiesJson` mapped as `nvarchar(max)`.
- The property setter calls `this.LoadExtraPropertiesFromJson(value)`, which hydrates `ExtraProperties` during EF6 materialization and applies newly configured defaults.
- `AbpDbContext` ignores the in-memory `ExtraProperties` dictionary in the EF model and calls `SyncExtraProperties()` before every `SaveChanges` / `SaveChangesAsync`. It serializes the dictionary into `ExtraPropertiesJson` and marks the column modified only when the JSON changed, so extra-property-only updates participate in auditing, entity change events and entity-cache invalidation.
- Existing migration `InitialCreate` was regenerated with the `ExtraPropertiesJson` columns on `Books`, `AbpUsers` and `AbpRoles` (and updated `Target` metadata).

To make another entity extensible on EF6, add the same `ExtraPropertiesJson` property/setter pattern (`using Volo.Abp.AspNet.ObjectExtending;`). Limitations compared to EF Core:

- Extra properties are not separate SQL columns; they cannot be queried, filtered, indexed or related to other tables directly. Promote frequently queried properties to declared CLR properties/columns.
- There is no EF Core `MapEfCoreProperty` / `MapEfCoreEntity` / `MapEfCoreDbContext` parity and no shadow-property mapping. Use the JSON column convention instead.
- JSON values are normalized back to CLR primitives/enums/Guid/date-time/collections when read; configured extension property types are converted on bind/read.

### MVC, Web API and client integration

- MVC 5 registers `AbpExtraPropertiesDictionaryModelBinderProvider` for `ExtraProperties[...]` form/query keys and `AbpMvcValidationFilter` also binds/converts nested request values. `@using Volo.Abp.AspNet.Mvc.ObjectExtending` and `@Html.AbpExtensionProperties("SampleApp", "Book", editForm: true)` render configured extension properties; the Books, Users and Roles create/edit modals already call this helper. `AbpMvcModelStateValidator` reports conversion errors.
- Web API 2 registers `AbpApiExtraPropertiesFilter` before validation. It normalizes Newtonsoft `JToken` values in `ExtraProperties`, converts them to configured CLR types and adds model-state errors for invalid values before `AbpApiValidationFilter` runs.
- `CachedObjectExtensionsDtoService` (using `Volo.Abp.AspNetCore.Mvc.Contracts`'s `ObjectExtensionsDto`) exposes metadata in `abp.configuration.objectExtensions` and in the `/Abp/ApplicationConfigurationScript` script. The upstream `wwwroot/abp/theme-shared/ui-extensions.js` consumes it to populate `abp.ui.extensions.tableColumns` and `abp.ui.extensions.entityActions` (for example `abp.ui.extensions.tableColumns.get('sampleApp.book').columns.toArray()`), replacing the old local table-column helper. `wwwroot/abp/mvc5/abp.mvc5.js` keeps only the MVC 5 configuration/metadata adapter plus `abp.objectExtensions.serializeForm(...)` and the `abp.utils.common.LinkedList` shim required by `ui-extensions.js`. `wwwroot/abp/mvc5/abp.validation.js` resolves server member names such as `ExtraProperties.Isbn` / `ExtraProperties[Isbn]` to the matching input.
- Remote-lookup extension properties render as upstream `.auto-complete-select` markup with `data-autocomplete-*` attributes; `wwwroot/abp/theme-shared/dom-event-handlers.js` initializes Select2 and creates the hidden `_Text` field.

## Dynamic Forms

`Volo.Abp.AspNet.Mvc` provides an MVC 5 HTML Helper equivalent of modern ABP's `abp-dynamic-form` tag helper. Because MVC 5 has no Tag Helpers, pass the model explicitly:

```razor
@using Volo.Abp.AspNet.Mvc.DynamicForms

@* Render only the fields inside an existing form (modals/custom JS) *@
@Html.AbpDynamicFormFields(Model, new AbpDynamicFormOptions
{
    ModuleName = "SampleApp",
    EntityName = "Book",
    IsEditForm = true,
    ExcludedProperties = { "Id" },
    ColumnSize = 6
})

@* Render a complete form with antiforgery token and optional submit button *@
@Html.AbpDynamicForm(Model, new AbpDynamicFormOptions
{
    Action = "Create",
    Controller = "Books",
    SubmitButton = true,
    SubmitButtonText = "Save",
    ColumnSize = 6
})
```

Supported attributes:

- `[DisplayOrder]` (default `10000`), `[DynamicFormIgnore]`, `[Display]`
- `[Required]`, `[StringLength]`, `[MinLength]`, `[MaxLength]`, `[Range]`, `[RegularExpression]`, `[DataType]`
- `[Placeholder]`, `[TextArea(Rows = 4)]`, `[InputInfoText]`
- `[SelectItems(nameof(Options))]`, `[AbpRadioButton]`
- `[AutoCompleteSelect]` for Select2 AJAX lookups
- `[DatePicker]` and `[DateRangePicker]` (including `[DateRangePicker("PickerId", isStart)]`)
- `[DisabledInput]`, `[ReadOnlyInput]`, `[FormControlSize]`, `[AutoFocus]`, `[DisplayFormat]`

`@Html.AbpFormContent(Model, options)` is the MVC 5 equivalent of `<abp-form-content />` and renders the dynamic fields at a chosen location; `AbpDynamicFormOptions.BeforeFieldsHtml` / `AfterFieldsHtml` place custom content around the generated fields. Generated fields include unobtrusive `data-val-*` attributes, `disabled`/`readonly` state, `autofocus`, custom `id`/`name`, and display formatting.

The Books and Authors create/edit modals in this sample use `@Html.AbpDynamicFormFields(...)`, including the configured `Book` `Isbn` object-extension property and the Book author selector. They are standard MVC partial forms posting to `BooksController`/`AuthorsController` `CreateModal`/`EditModal` actions with antiforgery tokens; upstream `modal-manager.js` and `jquery-form-extensions.js` submit them with `abpAjaxForm`, and `dom-event-handlers.js` attaches unobtrusive validation to the AJAX-loaded modal content, so no custom modal scripts are required. Date fields render modern ABP `<abp-date-picker>` / `<abp-date-range-picker>` markup with hidden ISO inputs, initialized by the upstream `date-range-picker-extensions.js`; `[DatePicker]` and DateTime/DateTimeOffset properties use this widget, while plain `<input type="date">` elements are enhanced by `dom-event-handlers.js`. Enum selects use `[Display]` labels and required selects omit the empty placeholder.

Client widgets are self-hosted through pnpm + Gulp under `wwwroot/libs`:

| Library | Purpose |
| --- | --- |
| `select2` + `select2-bootstrap-5-theme` | `[AutoCompleteSelect]` AJAX lookups (initialized by upstream `dom-event-handlers.js`) |
| `bootstrap-datepicker` | plain `input[type=date]` / legacy `input.datepicker` inputs (initialized by upstream `dom-event-handlers.js`) |
| `bootstrap-daterangepicker` + `moment` | `<abp-date-picker>` / `<abp-date-range-picker>` widgets (initialized by upstream `date-range-picker-extensions.js`) |
| `luxon` | modern ABP date formatting compatibility (`abp.luxon.js`) |
| `@abp/swiper` + `swiper` | ABP 11 client pack parity (`swiper-bundle.min.js` / `.css` mapped to `wwwroot/libs/swiper`) |

Widget initialization is entirely upstream: `wwwroot/abp/theme-shared/dom-event-handlers.js` initializes tooltips, popovers, timeago, forms, bootstrap-datepicker inputs and `.auto-complete-select` Select2 lookups on page load and for AJAX-loaded modal content via `abp.dom.onNodeAdded`; `date-range-picker-extensions.js` initializes `<abp-date-picker>` and `<abp-date-range-picker>` elements; the local `abp.dynamic-forms.js` JavaScript fork was removed. Advanced widgets such as file uploads and fully localized date formats require custom renderers/options; the framework exposes field metadata hooks for those cases.

The individual modern ABP Bootstrap form tag helpers are also available as MVC 5 `HtmlHelper` extensions in `Volo.Abp.AspNet.Mvc.UI`:

```razor
@using Volo.Abp.AspNet.Mvc.UI

@Html.AbpInputFor(m => m.Name, new AbpFieldOptions { Placeholder = "Book name" })
@Html.AbpTextAreaFor(m => m.Description, new AbpFieldOptions { Rows = 4 })
@Html.AbpSelectFor(m => m.Type)
@Html.AbpSelectFor(m => m.Tags, items, new AbpFieldOptions { Multiple = true })
@Html.AbpCheckboxFor(m => m.IsActive)
@Html.AbpRadioGroupFor(m => m.Status, items, new AbpFieldOptions { InlineRadio = true })
@Html.AbpDatePickerFor(m => m.PublishDate)
@Html.AbpDateRangePickerFor(m => m.DateRange)
@Html.AbpDateRangePickerFor(m => m.StartDate, m => m.EndDate, new AbpFieldOptions { Label = "Period" })
@Html.AbpAutoCompleteSelectFor(m => m.Lookup, new AbpAutoCompleteSelectOptions { ApiUrl = "/api/lookup" })
```

Non-typed overloads such as `AbpInput`, `AbpSelect`, `AbpCheckbox`, `AbpTextArea`, `AbpDatePicker`, `AbpDateRangePicker` (single value and `startName`/`endName` pair), and `AbpAutoCompleteSelect` are available for extension properties or raw field names (for example `"ExtraProperties[Isbn]"`). `AbpDatePickerFor` / `AbpDatePicker` emit `<abp-date-picker>` markup with hidden ISO inputs, and `AbpDateRangePickerFor` / `AbpDateRangePicker` emit `<abp-date-range-picker>` markup compatible with upstream `date-range-picker-extensions.js`. `AbpFieldOptions` supports `Format`, `AutoFocus`, `Id`, `Name`, `Size`, `ReadOnly`, `Disabled`, `Required`, `Placeholder`, `InfoText`, `CssClass`, `ColumnSize`, and `HtmlAttributes`. Dynamic Forms, these helpers, and `AbpExtensionProperties` share the same `TagBuilder`-based field renderer for consistent labels, validation attributes, encoding, and widget hooks. AngleSharp is intentionally not used at runtime.

### Tag Helper components

The modern ABP Bootstrap tag-helper components are available as MVC 5 HtmlHelper components in `Volo.Abp.AspNet.Mvc.UI`:

- Leaf helpers: `AbpAlert`, `AbpBadge`, `AbpButton`, `AbpLinkButton`, `AbpProgressBar`, `AbpBreadcrumb`, `AbpPagination`, `AbpTooltip`, `AbpPopover`, `AbpFigure`, `AbpBlockquote`.
- Containers and groups: `AbpCard`, `AbpModal`, `AbpTabs`, `AbpAccordion` / `AbpAccordionItem` / `AbpCollapse`, `AbpDropdown`, `AbpListGroup`, `AbpButtonGroup`, `AbpButtonToolbar`, `AbpNav` / `AbpNavItem`, `AbpNavbar`, `AbpTable`, `AbpContainer` / `AbpRow` / `AbpColumn`, and `AbpCarousel`.

`AbpCarousel` mirrors modern ABP's `abp-carousel`/`abp-carousel-item` tag helpers: it emits Bootstrap 5 carousel markup with `data-bs-ride="carousel"`, defaults `controls`/`indicators`/`crossfade` to `false`, generates `C{Guid:N}` when `id` is omitted, and supports `Src`, `Alt`, `CaptionTitle`, `Caption` and `Active` items (the first item becomes active when none is selected). `@abp/swiper` is included in the client package set for parity with ABP 11 packs, but the MVC carousel helper remains the upstream Bootstrap-based `abp-carousel` implementation.

Disposable container helpers write to the Razor view output (`using (Html.AbpCard(...)) { ... }`); list-based helpers return `IHtmlString` (for example `@Html.AbpAlert("Saved", AbpAlertType.Success)`). All output is built with MVC `TagBuilder` without a runtime AngleSharp dependency.

Additional tag-helper parity includes `AbpBorder` / `AbpBorderClass` (all `AbpBorderType` directional/color/subtractive values), `AbpAlertLink`, button `busyText` (`data-busy-text`), card `Background` / `TextColor` / `Border` colors and `AddMarginBottomClass`, modal fullscreen sizes, `StaticBackdrop` (`data-bs-backdrop="static"`), `Buttons` (`AbpModalButtons.Save|Cancel|Close`) and `ButtonAlignment`, and table `Responsive*` breakpoints, `DarkTheme`, `BorderStyle`, `StripedRows` and `HoverableRows`.

## Anti-forgery protection

MVC and Web API controllers use automatic anti-forgery validation by default (`AbpAntiForgeryOptions`, `AbpMvcAntiForgeryFilter`, `AbpApiAntiForgeryFilter`). `GET`/`HEAD`/`OPTIONS`/`TRACE` are ignored; unsafe methods are validated for browser requests carrying the auth cookie or the `__RequestVerificationToken` cookie, while requests with neither cookie are skipped. `AbpAntiForgeryManager` (`IAbpAntiForgeryManager`) generates the ASP.NET MVC validation cookie plus the modern JavaScript-readable `XSRF-TOKEN` cookie (10-year default lifetime, not `HttpOnly`) automatically from `/Abp/ApplicationConfigurationScript`; the configuration script also propagates configured cookie/header names to `abp.security.antiForgery`. Layouts still render `@Html.AntiForgeryToken()` for normal form posts, `abp.ajax.js`/`abp.jquery.js` read `XSRF-TOKEN` through `abp.security.antiForgery.getToken()` and send it as `RequestVerificationToken` (falling back to the hidden token when needed), and `[DisableAbpAntiForgeryTokenValidation]` / `[ValidateAbpAntiForgeryToken]` provide per-action overrides. Configure `AbpAntiForgeryOptions.TokenCookie` (`Name`, `Expiration`, `Path`, `Domain`, `Secure`, `HttpOnly`) and `TokenHeaderName` as needed.
## Typed lambda-expression helpers

`Volo.Abp.AspNet.Mvc.Expressions` provides strongly typed controller-action lambda helpers (no external NuGet package): `Url.Action<TController>`, `Html.ActionLink/BeginForm/RenderAction/Action<TController>`, `Ajax.ActionLink/BeginForm<TController>`, `RedirectToAction` / `RedirectToActionPermanent<TController>`, and `ModelState.AddModelError<TModel>` for properties, nested properties and indexers. The namespace is imported in `Views/Web.config`; the sample `AccountController` uses `Url.Action<HomeController>` and `RedirectToAction<HomeController>` as examples.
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
| `/Books` | Books CRUD page with author selection (requires authentication and `SampleApp.Books` permission) |
| `/Authors` | Authors CRUD page (requires `SampleApp.Authors` permission) |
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
| `GET /api/app/author` | List authors (`PagedResultDto<AuthorDto>`) - authenticated + `SampleApp.Authors` |
| `GET /api/app/author/{id}` | Get an author - authenticated + `SampleApp.Authors` |
| `POST /api/app/author` | Create an author - `SampleApp.Authors.Create` |
| `PUT /api/app/author/{id}` | Update an author - `SampleApp.Authors.Update` |
| `DELETE /api/app/author/{id}` | Delete an author (blocked while books reference it) - `SampleApp.Authors.Delete` |
| `GET/POST/PUT/DELETE /api/app/IdentityUser...` | Identity user endpoints protected by `AbpIdentity.Users*` permissions |
| `GET/POST/PUT/DELETE /api/app/IdentityRole...` | Identity role endpoints protected by `AbpIdentity.Roles*` permissions |
| `GET/PUT /api/app/Permission...` | Permission management endpoints protected by `AbpIdentity.Roles.ManagePermissions` |
| `/signalr` | SignalR hub endpoint (`NotificationHub`) |

## Testing

```powershell
# Static web root: wwwroot/foo.css is served at /foo.css; /wwwroot/foo.css returns 404.
# The smoke script also verifies root asset URLs, embedded module assets and legacy /Content 404s.
# Framework build and unit/integration tests
dotnet build Abp.slnx --no-restore -warnaserror
dotnet test Abp.slnx --no-build

# Generate and validate all template/theme/icon combinations
pwsh -NoProfile -File templates/Test-AbpAspNetTemplate.ps1
pwsh -NoProfile -File templates/Test-AbpAspNetTemplate.ps1 -Build

# Start IIS Express for the Basic and AdminLTE samples and run HTTP smoke checks
pwsh -NoProfile -File samples/Abp.AspNet.SampleApp/Test-SampleAppSmoke.ps1 -EnvironmentName Development
```

`Test-SampleAppSmoke.ps1` verifies login/anti-forgery, application layouts and branding, the sample widget, embedded module views/assets, physical and virtual static files, Books/Authors/Jobs/VirtualFiles pages, the dynamic Web API and not-found handling. Use `-SkipBasic` / `-SkipAdminLte`, custom ports, credentials, or `-EnvironmentName` as needed. Pass `-TestReportEmail <address>` (optionally with `-MailpitApiUrl http://<mailpit-host>`) to enqueue a MailKit report job and verify delivery through SMTP/Mailpit.

To test against an external SQL Server/SMTP server without committing credentials, create ignored `appsettings.Development.json` files (never commit them) in `Web`, `Web.AdminLte` and `DbMigrator` based on the `.example` files, point `ConnectionStrings:Default`/`Hangfire` and `Settings:Abp.Mailing.*` at your test servers, run the DbMigrator, then run the smoke script with `-EnvironmentName Development`. `appsettings.Development.json` is ignored by Git. Development identity emails are written under `App_Data/Emails`; the MailKit-backed `/Jobs` report flow sends through `Settings:Abp.Mailing.*` SMTP settings regardless of environment.

Static proxy generation is intentionally omitted from this port; runtime `/Abp/ServiceProxyScript` dynamic proxy generation remains supported.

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

# Create an author, then a book linked to it
$authorBody = '{"name":"Andrew Hunt","birthDate":"1958-11-01T00:00:00","shortBio":"The Pragmatic Programmer co-author"}'
$author = Invoke-RestMethod -Method Post -Uri http://localhost:60722/api/app/author -ContentType 'application/json' -Body $authorBody -WebSession $session
$body = @{ name = 'The Pragmatic Programmer'; type = 4; publishDate = '1999-10-30T00:00:00'; price = 39.95; authorId = $author.id } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri http://localhost:60722/api/app/book -ContentType 'application/json' -Body $body -WebSession $session

# Validation error (400 + RemoteServiceErrorResponse)
Invoke-WebRequest -Method Post -Uri http://localhost:60722/api/app/book -ContentType 'application/json' -WebSession $session `
  -Body '{"name":"","type":4,"publishDate":"1999-10-30T00:00:00","price":39.95,"authorId":"00000000-0000-0000-0000-000000000000"}'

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
- `Volo.Abp.AspNet.PermissionManagement` is a net48 adapter over the official `Volo.Abp.PermissionManagement.Domain` / `.Domain.Identity` packages: it uses the official `PermissionGrant` / `ResourcePermissionGrant` entities, cached `PermissionStore` / `ResourcePermissionStore`, managers and Identity providers, disables dynamic permission definition storage and replaces the dynamic definition store with the official `NullDynamicPermissionDefinitionStore`. `Volo.Abp.AspNet.PermissionManagement.Application` preserves the modern `IPermissionAppService` contract (`GetAsync`, `GetByGroupAsync`, `UpdateAsync` and resource permission methods).

Implemented behavior:

- Login accepts user name or email, validates the ASP.NET Identity password hash, checks active/lockout state, increments failed attempts and locks for 5 minutes after 5 failures.
- `admin` cannot be renamed or deleted; static roles cannot be renamed or deleted; duplicate user name/email and role name are rejected.
- Role permissions are stored in `AbpPermissionGrants` (provider `R`, key = role name); user-specific grants use provider `U`, key = user id. Modern ABP `PermissionChecker` and value providers evaluate them for MVC/Web API authorization, application-service authorization and `/Abp/ApplicationConfigurationScript` (`abp.auth.grantedPolicies`).
- Sample permissions are defined in `SampleAppPermissionDefinitionProvider` (`SampleApp.Books` and `SampleApp.Authors`, each with `.Create`, `.Update`, `.Delete`), while Identity permissions come from the modern `Volo.Abp.Identity.Application.Contracts` package.
- Users/Roles pages use server-side DataTables and modal CRUD; Permissions page manages role/user grants for all permission groups.
- The Books UI hides create/edit/delete actions based on granted permissions and the API enforces the child permissions server-side.

## DataTables integration

The Books page uses ABP-style server-side DataTables over the generated client proxy:

```js
var dataTable = $('#BooksTable').DataTable(
    abp.libs.datatables.normalizeConfiguration({
        serverSide: true,
        processing: true,
        paging: true,
        order: [[1, 'asc']],
        searching: false,
        scrollX: true,
        ajax: abp.libs.datatables.createAjax(abp.services.app.book.getList),
        columnDefs: [
            {
                title: l('Actions'),
                rowAction: {
                    items: [
                        { text: l('Edit'), iconClass: window.appIcons.edit, action: function (data) { /* ... */ } },
                        {
                            text: l('Delete'),
                            iconClass: window.appIcons.trash,
                            confirmMessage: function (data) { return l('BookDeletionConfirmationMessage', data.record.name); },
                            action: function (data) { /* ... */ }
                        }
                    ]
                }
            },
            { title: l('Name'), data: 'name' },
            { title: l('AuthorName'), data: 'authorName' },
            { title: l('Type'), data: 'type', render: function (data) { return l('Enum:BookType.' + data); } },
            { title: l('PublishDate'), data: 'publishDate', dataFormat: 'datetime' },
            { title: l('Price'), data: 'price' },
            { title: l('CreationTime'), data: 'creationTime', dataFormat: 'datetime' }
        ].concat(abp.ui.extensions.tableColumns.get('sampleApp.book').columns.toArray())
    })
);
```

`wwwroot/abp/theme-shared/datatables-extensions.js` is the upstream ABP 11.0.1 shared DataTables script used directly with DataTables 2 and ABP/DataTables processing support:

- `abp.libs.datatables.createAjax(serverMethod, inputAction, responseCallback, cancelPreviousRequest)` maps DataTables paging/search/order to `maxResultCount`, `skipCount`, `filter` and `sorting` (for example `"name asc,price desc"`), and maps `PagedResultDto` to `{ recordsTotal, recordsFiltered, data }`. It attaches cancellation through the `jqXHR` exposed by `abp.ajax`.
- `abp.libs.datatables.normalizeConfiguration(config)` applies defaults (`scrollX`, `responsive`, English `language`, `dom`), default text rendering for columns, `targets`, `dataFormat` renderers and `rowAction` columns.
- `abp.libs.datatables.defaultRenderers` provides `boolean`, `date`, `time` and `datetime` renderers using `abp.clock.normalizeToLocaleString`.
- `rowAction` supports single-button and Bootstrap 5 dropdown actions with `text`, `icon` / `iconClass`, `visible`, `enabled`, `confirmMessage`, `divider`, `displayNameHtml` and `element`.
- `dataTable.ajax.reloadEx()` reloads server-side data and moves back one page when the last row of the current page was removed.
- Local assets: DataTables 2.3.8, Bootstrap 5 integration, Responsive 3.0.8, upstream `wwwroot/abp/theme-shared/datatables-styles.css` and local companion `wwwroot/abp/theme-shared/datatables-extensions.css` action-button styles. Books and Authors enable DataTables `processing: true` so the built-in DataTables 2 Bootstrap 5 spinner is shown while server-side requests run.
- `wwwroot/abp/theme-shared/ui-extensions.js` supplies `abp.ui.extensions.tableColumns` and `abp.ui.extensions.entityActions` with upstream `LinkedList` contributors; object-extension columns are appended via `tableColumns.get('sampleApp.book').columns.toArray()` (and `identity.user` / `identity.role` on Users/Roles).

`BookAppService.GetListAsync` handles DataTables sorting (`name asc`, `type desc`, `publishDate`, `price`, `authorId`, `authorName`, comma-separated fields) as well as `filter`, `skipCount` and `maxResultCount`. `BookDto.AuthorName` is derived from the related `Author`; `BookAppService.GetAsync` fills it from `IAuthorRepository` after reading the cached `BookDto` so author renames are reflected, while the `Authors` page uses the same server-side DataTables and Dynamic Forms modal pattern.

## JavaScript API

The sample layouts include a complete ABP-compatible JavaScript API surface for MVC 5 (jQuery / Bootstrap 5):

| Area | APIs |
| --- | --- |
| AJAX | `abp.ajax(options)`, `abp.ajax.defaultOpts/defaultError*`, `handleResponse`, `handleAbpErrorResponse`, `handleNonAbpErrorResponse`, `showError`, `buildErrorMessage`; modern `RemoteServiceErrorResponse` + legacy `AjaxResponse` + `_AbpErrorFormat`, validation errors, 401/403 handling, anti-forgery token, and `promise.jqXHR` for abort/cancel |
| Auth | `abp.auth.grantedPolicies`, `hasPermission`, `isGrantedPolicy`, `isGranted`, `isAnyGranted(...names)`, `areAllGranted(...names)`, `isAuthenticated` |
| Clock | `abp.clock.kind`, `toLocaleStringOptions`, `normalize(value)`, `normalizeToString(value)`, `normalizeToLocaleString(value, options)` |
| CurrentUser | `abp.currentUser` (`isAuthenticated`, `id`, `tenantId`, `userName`, `name`, `surName`, `email`, `emailVerified`, `phoneNumber`, `phoneNumberVerified`, `roles`) plus `abp.currentTenant`, `abp.multiTenancy` |
| DOM | Upstream `abp.dom.onNodeAdded(callback)`, `onNodeRemoved(callback)`, `initializers.initializeForms`, `initializeScript`, `initializeToolTips`, `initializePopovers`, `initializeTimeAgos`, `initializeAutocompleteSelects`, `initializeDatepickers`, `initializeAbpCspStyles` and `date-range-picker-extensions.js` `initializeDateRangePickers`; MutationObserver-backed initialization for `data-ajaxForm`, `data-confirm`, `data-script-class`, `.timeago`, date pickers, Select2 autocomplete and tooltips/popovers; `$.fn.findWithSelf` |
| Events | `abp.event.on`, `off`, `once`, `trigger` |
| Features | `abp.features.values`, `get`, `getValue`, `isEnabled` |
| Global Features | `abp.globalFeatures.enabledFeatures`, `isEnabled` |
| Logging | `abp.log.debug`, `info`, `warn`, `error` with console fallback |
| ResourceLoader | `abp.ResourceLoader.loadScript(url, callback)` and `loadStyle(url, callback)` with once-only loading and callback queuing |
| Settings | `abp.setting.values`, `get`, `getInt`, `getBoolean`; alias `abp.settings` |
| UI Block/Busy | `abp.ui.block(optionsOrSelector)`, `unblock`, `setBusy(elmOrPromise, optionsOrPromise)`, `clearBusy`; supports `{ elm, busy, promise }`, automatic unblock on `always`/`finally`/`then`, nested block counting and page/element overlays |
| UI Message | `abp.message.info`, `success`, `warn`, `error`, `confirm`, `prompt` (ABP 11 SweetAlert2 wrapper with `abp.libs.sweetAlert.config` and English button defaults) |
| UI Notification | `abp.notify.info`, `success`, `warn`, `error(message, title, options)` using ABP 11's own upstream `wwwroot/abp/theme-shared/abp-toast.js` / `abp-toast.css` implementation (`closable`, `sticky`, `life`, `tapToDismiss`, `iconClass`, `containerKey`, `position`, per-call options) |
| Timeago | `abp.timeago.format`, `render`, `cancel`, `getLocale`, `localeMap`, `$.timeago`, `$.fn.timeago`; automatically renders `.timeago` elements via `datetime` or `title` and cancels timers for removed DOM nodes |
| UI Extensions | Upstream `abp.ui.extensions.ActionList`, `ColumnList`, `entityActions`, `tableColumns`; object-extension columns are contributed automatically (`sampleApp.book` includes `ISBN`) and pages can add contributors with `addContributor(callback, order)` |
| Widgets | Upstream `abp.WidgetManager`, `abp.widgets`, `.abp-widget-wrapper` auto-initialization via `data-widget-auto-init="true"`, `data-widget-filter`, `init` / `refresh`, `getFilters`, and AJAX `data-refresh-url` re-rendering |
| Date pickers | Upstream `date-range-picker-extensions.js` for `<abp-date-picker>` / `<abp-date-range-picker>` (single and range) with `data-date` / `data-start-date` / `data-end-date`, hidden ISO inputs, open/clear buttons, `Today`/`Clear`/`Apply` localization keys and optional `data-*` options |
| Modal manager | Upstream `abp.ModalManager` / `abp.modals` with `viewUrl`, `scriptUrl`, `modalClass`, `focusElement`, `initModal` / `init`, `getForm` / `getModal` / `getArgs`, callbacks and `data-check-form-on-close`; works with Bootstrap 5's jQuery `.modal()` bridge |
| Authentication state | Upstream `authentication-state-listener.js` cross-tab login/logout synchronization using `localStorage` |

Additional client APIs and infrastructure:

- `/Abp/ApplicationConfigurationScript` - current user, current tenant, multi-tenancy, client-visible settings, features, auth granted policies, clock/timing and application info.
- URL-based request localization is enabled through `Configure<AbpRequestLocalizationOptions>(options => options.UseRouteBasedCulture = true)`. The `{culture}/{controller}/{action}/{id}` route (guarded by `AbpCultureRouteConstraint`), culture-aware `Url.Action`/`Url.RouteUrl`, `/Abp/Languages/Switch`, route-culture cookie persistence and menu/breadcrumb URL prefixes are active; the configured language list only contains `en`, so localized URLs use `/en/...` and the UI remains English-only with no language-switcher UI. Add more `LanguageInfo` entries to `AbpLocalizationOptions.Languages` to support more cultures.

- Dynamic claims are enabled (`AbpClaimsPrincipalFactoryOptions.IsDynamicClaimsEnabled = true`) and `Startup` calls `app.UseAbpDynamicClaims()` after `UseAbp()`. User, role and claim updates clear the identity dynamic claims cache so the authenticated principal is refreshed on the next request.
- Resource-based authorization is stored in `AbpResourcePermissionGrants` and managed through the resource methods of `PermissionAppService` (`GetResourceDefinitionsAsync`, `GetResourceProviderKeyLookupServicesAsync`, `SearchResourceProviderKeyAsync`, `GetResourceAsync`, `GetResourceByProviderAsync`, `UpdateResourceAsync`, `DeleteResourceAsync`) as well as `IResourcePermissionChecker` / `IResourcePermissionManager`. Both regular permission and resource permission checks use the official ABP distributed caches and are invalidated when grants change through managers, the application service or EF6 entity change events.
- `Global.asax.cs` calls `RouteTable.Routes.IgnoreAbpStaticFiles()` so missing source maps (`.map`) and DevTools well-known paths (`/.well-known/...`, `/devtools/...`) are not routed to MVC controllers or rendered as HTML error pages.
- The FluentValidation metadata contributor is registered for Web API API description models, and the sample uses `AddAbpDbContext<SampleDbContext>(o => o.UseSqlServer())` (which honors `[ConnectionStringName]` if added).
- The sample is English-only: there is no language switcher UI. `/Abp/ApplicationLocalizationScript` is loaded with the English `SampleApp` resource strings from `Domain.Shared/Localization/SampleApp/en.json` (menus, columns, actions, enum labels, confirmation/success messages) plus the `AbpUi` strings (including `DefaultErrorMessage*`, pager/DataTables labels, dialog buttons, date-picker `Today`/`Clear`/`Apply` and validation messages) so the reused upstream ABP Theme.Shared scripts work unchanged; the localization script builder falls back from the current culture (for example `en-US`) to the available language (`en`).
- `abp.utils.common.LinkedList` / `ListNode` - MVC bridge for the documented `@abp/utils` doubly-linked-list API (`addTail`, `addManyTail`, `addAfter`, `dropHead`, `find`, `toArray`, iterable, etc.) used by upstream `ui-extensions.js`.
- `$.fn.buttonBusy`, `$.fn.abpAjaxForm`, `$.fn.serializeFormToObject`, `$.fn.needConfirmationOnUnsavedClose`, `$.fn.focusEndOfText`, `$.fn.findWithSelf` from upstream Theme.Shared.
- `abp.utils.createNamespace`, `formatString`, `htmlEscape`, `trim`, `buildQueryString`, `getQueryStringValue`, `isString`, `isFunction`.

The Books and Authors pages follow the ABP Studio 4.0.2 MVC template layout: card headers contain the localized Export to Excel and New actions, the Actions ray column is first and rows sort by the second column (`order: [[1, "asc"]]`), create/edit modals post to MVC controller actions through `abp.ModalManager` + `abpAjaxForm`, and deletes use localized `abp.message.confirm` dialogs, service proxies, `abp.ui.setBusy`/`clearBusy` and `abp.notify` success messages. Export buttons call `getDownloadToken()` and redirect to `api/app/book/as-excel-file?downloadToken=...` or the author equivalent, where MiniExcel writes the `.xlsx` file. The sample still keeps its extra showcase pages and live Home dashboard values read from `abp.currentUser`, `abp.setting`, `abp.auth`, `abp.clock` and `abp.ResourceLoader`.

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

Serilog is configured with the official NuGet packages and the repository's `Volo.Abp.AspNet.Serilog` OWIN integration (because the official `Volo.Abp.AspNetCore.Serilog` package targets net11 only):

- `Serilog`
- `Serilog.Extensions.Hosting` (`AddSerilog` and `ReadFrom.Services`)
- `Serilog.Extensions.Logging` (the `ILoggerProvider` bridge for `Microsoft.Extensions.Logging`)
- `Serilog.Settings.Configuration`
- `Serilog.Sinks.Console`
- `Serilog.Sinks.File`

`SampleAppWebModule` depends on `AbpAspNetCoreSerilogModule` (`Volo.Abp.AspNet.Serilog`) and `Startup` calls `abpApp.UseAbpSerilogEnrichers()` after `UseAbp()`. The middleware pushes `TenantId`, `UserId`, `ClientId` and `CorrelationId` into Serilog `LogContext` for each request; property names are configurable through `AbpAspNetCoreSerilogOptions.EnricherPropertyNames`. The OWIN pipeline also runs `AbpOwinCorrelationIdMiddleware`, which reads or generates `X-Correlation-Id` (`AbpCorrelationIdOptions.HttpHeaderName`), exposes it through `ICorrelationIdProvider` to audit/logging code and writes it to the response header when `SetResponseHeader` is enabled (default `true`).

ABP automatically registers `IConfiguration` from `AbpApplicationCreationOptions.Configuration` (`ConfigurationHelper.BuildConfiguration`). The sample sets `options.Configuration.BasePath` to `AppDomain.CurrentDomain.BaseDirectory` and `Optional = false` in `ConfigureBootstrapper(...)` so `Web/appsettings.json` is loaded consistently under IIS Express and Visual Studio.

The sample uses the official `Serilog.Extensions.Hosting` 11.0.1 package directly for `IServiceCollection.AddSerilog(...)` and `ReadFrom.Services(IServiceProvider)`; `Volo.Abp.AspNet.Serilog` supplies only the OWIN request enricher module, middleware and options. `Global.asax.cs` calls `options.Services.AddSerilog((serviceProvider, loggerConfiguration) => ...)`; the callback resolves ABP's `IConfiguration` from DI and configures `ReadFrom.Configuration(configuration)` plus `ReadFrom.Services(serviceProvider)`, registering `ILoggerFactory`/`Serilog.ILogger` through DI and applying DI-registered Serilog sinks, enrichers, filters, policies, level switches and settings.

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

The repository provides net48/OWIN ports of ABP's Hangfire integration using `Hangfire.Core` and `Hangfire.SqlServer` 1.8.25 (the official `Volo.Abp.*.HangFire` NuGet packages depend on `Hangfire.AspNetCore` and cannot run on System.Web/OWIN). The port uses `Hangfire.Core`'s OWIN dashboard middleware and ABP-managed `BackgroundJobServer` lifecycle. The official `Hangfire.AspNet` package is not referenced because it is an IIS always-running/preload helper (`IRegisteredObject` / `IProcessHostPreloadClient`), not an ABP integration; it would duplicate server lifecycle handling and lacks ABP DI/options, job/worker adapters and permission/tenant-aware dashboard authorization. Hosts that need IIS always-running preloading can opt into `Hangfire.AspNet` separately while keeping this port.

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
| `BookToBookDtoMapper` | `SampleApp.Application/Books` | maps `Book` to `BookDto` with `[MapExtraProperties]`; `BookAppService.MapToDto` calls `ObjectMapper.Map<Book, BookDto>` |
| `IdentityUserToIdentityUserDtoMapper` | `Volo.Abp.AspNet.Identity.Application` | maps `IdentityUser` to `IdentityUserDto` with `[MapExtraProperties]`; ignores audit targets and `EntityVersion` with `[MapperIgnoreTarget]` |
| `IdentityRoleToIdentityRoleDtoMapper` | `Volo.Abp.AspNet.Identity.Application` | maps `IdentityRole` to `IdentityRoleDto` with `[MapExtraProperties]` |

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
- Sample: `CreateUpdateBookDto` is a `[Validatable] partial` class and uses Validly's `MinLength(3)` on `Name` in addition to DataAnnotations and FluentValidation rules. `POST /api/app/book` with `name = "AB"` returns HTTP 400 with `Must be at least 3 characters long.` in `validationErrors`; existing FluentValidation messages remain intact. `CreateUpdateAuthorDto` is also `[Validatable]` and adds FluentValidation rules for name, birth date and bio.
- Modal forms display validation messages inline via `wwwroot/abp/mvc5/abp.validation.js`: HTML5 constraint errors appear under the relevant field, and server-side `validationErrors` from DataAnnotations, FluentValidation and Validly are mapped by member name (for example `name`, `price`, `publishDate`, `authorId`) to the matching input. Unmatched errors appear in a form-level alert. The modal stays open on validation failure and field errors clear as the user edits.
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
- The sample `/RealTime` page connects with the official SignalR 2 JS client (local `wwwroot/libs/signalr/jquery.signalR.min.js` copied from the npm `signalr` 2.4.3 package via `abp.resourcemapping.js`), invokes `AbpCommonHub.Register`, displays server-rendered online clients, and appends received notifications delivered via `SendTest` → `IRealTimeNotifier` → `getNotification`. The sample `NotificationHub` now derives from `AbpHubBase`.
- `AbpSignalRHubActivator` was fixed to return the concrete hub instance from the root provider when there is no OWIN request scope (for long-lived WebSocket hub invocations), because SignalR's method dispatcher requires the actual hub type rather than an `IHub` proxy.
- Tests in `test/Volo.Abp.AspNet.RealTime.Tests` cover the store/manager events, tenant/user filtering, `AbpCommonHub` connect/reconnect/disconnect and DI resolution.

## Basic Theme port

- Theme assets: `wwwroot/abp/themes/basic/{layout.css,layout.js,googlefonts.css,favicon.svg,logo.svg}` from ABP 11.0.1 Basic Theme.
- Fonts are self-hosted: each theme's `googlefonts.css` defines local `@font-face` rules for the Lexend variable font using WOFF2 files under `wwwroot/abp/themes/basic/fonts/lexend/` and `wwwroot/abp/themes/adminlte/fonts/lexend/`. No Google Fonts or other external font requests are made at runtime.
- Local front-end packages: Bootstrap 5.3.3, Font Awesome 6.5.2, jQuery 3.7.1, Lodash 4.17.21, jQuery Validation/Unobtrusive, DataTables 2.3.8 (Bootstrap 5 integration + Responsive 3.0.8), SweetAlert2 11, timeago.js 4.3.1, and Swiper 14.5.0 (`@abp/swiper` 11.0.1 pack mapped to `wwwroot/libs/swiper`).
- ABP-provided client files: `wwwroot/abp/core/{abp.js,abp.css}`, `wwwroot/abp/jquery/abp.jquery.js`, `wwwroot/abp/jquery-validation/abp.jquery.validate.js`, `wwwroot/abp/jquery-validation-unobtrusive/jquery.validate.unobtrusive.js`, `wwwroot/abp/timeago/abp.timeago.js`, `wwwroot/abp/luxon/abp.luxon.js`, `wwwroot/abp/bootstrap/bootstrap.enable.{tooltips,popovers}.everywhere.js`, ABP-patched `wwwroot/abp/bootstrap-datepicker/bootstrap-datepicker.js`, `wwwroot/abp/bootstrap-daterangepicker/{daterangepicker.js,daterangepicker.css}`, and all upstream Theme.Shared files under `wwwroot/abp/theme-shared/` (`jquery-extensions.js`, `jquery-form-extensions.js`, `abp-sweetalert2.js`, `abp-toast.js`/`.css`, `dom-event-handlers.js`, `datatables-extensions.js`, `datatables-styles.css`, `ui-extensions.js`, `modal-manager.js`, `date-range-picker-extensions.js`/`.css`, `widget-manager.js`, `authentication-state-listener.js`). The AdminLTE sample additionally uses `wwwroot/abp/themes/adminlte`, `wwwroot/libs/admin-lte`, `wwwroot/libs/bootstrap-icons` and `wwwroot/css/bootstrap-icons-compat.css`.
- MVC 5 compatibility/glue under `wwwroot/abp/mvc5/` only: `abp.mvc5.js` (application-configuration/object-extension metadata adapter and `LinkedList` shim), `abp.ajax.js` (System.Web antiforgery and legacy/MVC 5 error-envelope bridge) and `abp.validation.js` (service-proxy modal validation mapping). Upstream Theme.Shared scripts replace the previous local ports of jQuery extensions, SweetAlert messages, toasts, DOM event handlers, DataTables extensions, modal manager, dynamic forms/widget initialization, UI extensions, date range picker and widget manager.
- Page-specific scripts are co-located with views following the modern ABP convention: `Views/Books/Index.cshtml.js`, `Views/Authors/Index.cshtml.js`, and the equivalent Roles, Users, Home, Permissions, RealTime, Blob, Jobs and VirtualFiles scripts. Book/Author create/edit modals are standard partial views submitted to MVC POST actions and need no modal script; Users/Roles modals still load their co-located modal scripts through `scriptUrl`. URLs that require Razor routing are passed through `data-*` attributes. `wwwroot/abp/mvc5/abp.validation.js` remains the validation mapping helper for those modal scripts, not an ABP framework script.
- `Views/Web.config` routes `.js` and `.css` requests under `Views` through `AbpVirtualFilesHttpHandler` (which serves both physical files and embedded module view assets); Razor `.cshtml` files remain blocked by `BlockViewHandler`. `Views/**/*.js` are included as Web project content so they are served and published in Release builds.
- When Bootstrap Icons is selected without Font Awesome (the AdminLTE sample/template), `wwwroot/css/bootstrap-icons-compat.css` maps the handful of Font Awesome classes used internally by the unmodified upstream Theme.Shared scripts (toasts, button spinner, date-range picker, DataTables action/cog icons) to Bootstrap Icons glyphs. It is not linked when Font Awesome is present.
- ABP 11 frontend alignment: Toastr was removed (ABP now uses its own toast implementation), and legacy jQuery timeago was replaced by `timeago.js` plus `@abp/timeago` (`abp.timeago.js`). The Jobs page renders worker/report timestamps with `<time class="timeago">`, and the RealTime online-client table renders and refreshes relative connection times through the DOM MutationObserver integration.
- Theme layouts: `Views/Themes/Basic/{Application,Account,Empty}.cshtml` in the Basic sample and `Views/Themes/AdminLte/{Application,Account,Empty}.cshtml` in the AdminLTE sample, resolved through `IThemeManager` / `ITheme` (`BasicTheme`, `AdminLteTheme`) and `AbpThemingOptions` (`DefaultThemeName`, `AddTheme`); `_ViewStart.cshtml` and account/error views use `Html.GetThemeLayout(StandardLayouts.*)` instead of hard-coded layout paths.
- Branding: `IBrandingProvider` / official `DefaultBrandingProvider` is replaced by `SampleAppBrandingProvider` (`AppName`, `LogoUrl`, `LogoReverseUrl`); layouts and navigation resolve branding via `Html.GetBranding()` and `Url.ResolveBrandingUrl(...)` / `ResolveBrandingCssUrl(...)`.
- Page header: scoped `IPageLayout` (`PageLayoutContent.Title`, `MenuItemName`, `BreadCrumb`) is exposed through `AbpController.PageLayout`; layouts render the page title, breadcrumbs via `Html.AbpPageBreadcrumb()`, and `Html.IsMenuActive(...)` honors `MenuItemName`.
- Toolbars: `IToolbarContributor` / `IToolbarManager` / `StandardToolbars.Main` render contributed view items through `IViewRenderer`; `SampleAppToolbarContributor` registers the theme user menu partial, and layouts render `@Html.AbpToolbar(StandardToolbars.Main)` (the user menu remains top-right).
- Layout hooks: `AbpLayoutHookOptions` (`LayoutHooks.Head.First/Last`, `Body.First/Last`, `PageContent.First/Last`) and `ILayoutHookManager` are rendered in all theme layouts with `@Html.AbpLayoutHook(...)`; items can be partial views or `IAbpViewItemRenderer` components.
- Widgets: `[Widget]` classes derive from `AbpWidget` (or implement `IAbpViewItemRenderer`); `WidgetDefinition` supports `StyleFiles`/`StyleTypes`, `ScriptFiles`/`ScriptTypes`, `RequiredPolicies`, `RequiresAuthentication`, `RefreshUrl` and `AutoInitialize`. Views render widgets with `@(Html.RenderWidget<SampleBookCountWidget>(model))`; `IPageWidgetManager` tracks widgets used by the page and `@Html.AbpWidgetStyles()` / `@Html.AbpWidgetScripts()` emit their resources in the theme layouts. The widget wrapper uses the upstream `.abp-widget-wrapper` markup consumed by `wwwroot/abp/theme-shared/widget-manager.js`.
- Resource pipeline: `IWebRequestResources` deduplicates bundle files across bundles/widgets within the current request path; bundle helpers also accept contributor types (`Html.AbpStyle(typeof(...))`, `Html.AbpScript(typeof(...))`) for widget resources.
- Embedded/virtual module UI: `AbpMvcVirtualPathProvider` exposes module-embedded `.cshtml` views from `IVirtualFileProvider` with physical views taking precedence (registered automatically for hosted IIS apps); `UseAbpVirtualFiles()` and `AbpVirtualFilesHttpHandler` serve physical `wwwroot` and embedded `/wwwroot` static assets, and `AbpVirtualFileSystemWebRootFileProvider` composes the physical web root with `IVirtualFileProvider` for bundling. The sample embeds `Views/Shared/Components/ModuleInfo/Default.cshtml` and `wwwroot/abp/modules/SampleModule/module-ui.{css,js}` in `Abp.AspNet.SampleApp.Domain.Shared` and consumes them from `Views/Home/Index.cshtml` at `/abp/modules/*`; root static extension handlers in `Web.config` map root URLs to physical `wwwroot` files and embedded `/wwwroot` assets, while `/Views/*.{css,js}` remains available for co-located view scripts.
- Components as partials: `_MainNavbar.cshtml`, `_PageAlerts.cshtml`, `_AdminLteHeader.cshtml`, `_AdminLteSidebar.cshtml`; widget views live under `Views/Shared/Components/{WidgetName}/Default.cshtml`.
- Assets are stored in `wwwroot/` (plus embedded `/wwwroot` module assets) and served from root URLs into theme layouts.

## Bundling and minification

- Frontend assets are combined and minified by the ported modern ABP bundling stack: `Volo.Abp.AspNet.Bundling` (bundle configuration, contributors, bundle manager/cache/store and official `Volo.Abp.Minify` 11.0.1 integration) and MVC 5 helpers/middleware in `Volo.Abp.AspNet.Mvc.UI.Bundling`.
- Bundles are configured in the Web module through `Configure<AbpBundlingOptions>(...)`: `StandardBundles.Scripts.Global` (`GlobalScripts`) and `StandardBundles.Styles.Global` (`GlobalStyles`) for application layouts, plus `AccountStyles` and `EmptyStyles` for the account/empty layouts. Contributors can add files, base bundles, external URLs or dynamic resources, and `ExistingFilesBundleContributor` skips files pruned from a generated template.
- Razor layouts use `@Html.AbpScriptBundle(...)` and `@Html.AbpStyleBundle(...)`; page scripts use `@Html.AbpScript("~/Views/...cshtml.js")` and modal script URLs use `@Url.AbpScriptUrl(...)`.
- `AbpBundlingOptions.Mode` defaults to `Auto` (`None` in Development, `BundleAndMinify` in other environments); explicit `None`, `Bundle` and `BundleAndMinify` modes are supported. `DeferScripts`/`DeferScriptsByDefault` (exact bundle/file names or prefixes), `PreloadStyles`/`PreloadStylesByDefault` (emits `<link rel="preload" as="style" onload="this.rel='stylesheet'">`), `MinificationIgnoredFiles`, `WatchSourceFiles` and custom bundle folder names are honored.
- Combined helpers group arbitrary items into deterministic dynamic bundles: `Html.AbpScriptBundle(IEnumerable<BundleFile|string|Type>)` and `Html.AbpStyleBundle(IEnumerable<BundleFile|string|Type>)`, alongside single-file/contributor helpers. Missing or empty local bundle files are skipped with a console error message instead of emitting broken tags.
- `AbpBundlingOptions.GlobalAssets` can generate `/global.css` and `/global.js` (configurable names) at startup from configured style/script bundles using `IDynamicFileProvider`; in non-bundling mode CSS relative URLs are adjusted to the global file location and JS files receive a trailing semicolon. Root static extension handlers in `Web.config` serve `/global.css`/`/global.js` through the web-root resolver.
- Generated assets are served from `/__bundles/...` with ETag/conditional `304` and long-lived caching by `AbpBundleMiddleware` (`app.UseAbpBundling()` in `Startup`) and `AbpBundleHttpHandler` (registered in `Web.config` for IIS direct routing). CSS `url(...)` references are rewritten relative to the bundle location, source file watching invalidates cached bundles, and minification failures fall back to the original content.
- In `None`/Development mode raw web-root (`wwwroot`) assets are emitted without cache-busting query strings; view-specific scripts keep their last-write version query.

## Development configuration and secrets

- Commit only non-sensitive defaults in `appsettings.json` (LocalDB for the samples/template).
- Local secrets and connection strings override them in `appsettings.Development.json`, which is ignored by Git. Copy the provided `appsettings.Development.json.example` in each project (`Web`, `Web.AdminLte` when present, `DbMigrator`) and adjust values.
- The environment is selected by `ASPNETCORE_ENVIRONMENT`, `DOTNET_ENVIRONMENT`, the Web.config `Environment` app setting, or defaults to `Production`. Set it to `Development` locally (for example via `Properties/launchSettings.json` or an environment variable) so `appsettings.Development.json` is loaded.
- Web and DbMigrator creation options set `ApplicationName` (`SampleApp`) and `Environment` from the hosting environment, so `IApplicationInfoAccessor`, `IAbpHostEnvironment` and audit log application names stay consistent. `AbpOwinBootstrapper` also defaults `Environment` from the ASP.NET hosting environment when not explicitly configured.
- The committed sample/template connection strings contain no passwords; rotate any credentials that were previously committed to Git history.

## Global exception and not-found pages

- MVC/JSON/AJAX and Web API exceptions continue to use the ABP JSON error pipeline (`AbpMvcExceptionFilter` / `AbpApiExceptionFilter`); modern error JSON is the default and `AbpAspNetOptions.UseLegacyAjaxResponse` enables the legacy envelope.
- Non-JSON HTML requests render themed pages through `ErrorController` and `Views/Shared/{Error,NotFound}.cshtml` using the selected theme's `Empty` layout (`Views/Themes/<Theme>/Empty.cshtml`); no `customErrors` setting is required.
- Unhandled action/view exceptions return HTTP 500 with a generic localized message. `UserFriendlyException` / business exceptions show their safe message and details; stack traces and internal exception details remain in logs.
- Unhandled exceptions outside MVC filters (for example missing controllers such as `/TestPage`) are handled by `AbpWebApplication.Application_Error` through `IAbpWebErrorHandler` and `AbpMvcWebErrorHandler`, which internally transfer to `/Error` or `/Error/NotFound` while preserving 404/500 status codes.
- `HttpNotFound()` results on HTML requests are converted to the not-found page by `AbpMvcErrorPageFilter`. API, AJAX, JSON, SignalR, Hangfire, Swagger, static-asset and child-action responses are left unchanged.
- Paths and view names are configurable through `AbpAspNetMvcOptions` (`EnableHtmlErrorPages`, `ErrorViewPath`, `NotFoundViewPath`, `ErrorPagePath`, `NotFoundPagePath`). Per-status view mapping uses `AbpErrorPageOptions.ErrorViewUrls` (for example `options.ErrorViewUrls["404"] = "~/Views/Shared/NotFound.cshtml"`); `ErrorController` resolves the mapped view for `/Error?httpStatusCode=...`, and `AbpMvcErrorPageFilter` / `AbpMvcWebErrorHandler` honor the mapping for HTML status-code results and global transfers.
- Shared MVC 5 view rendering for upcoming UI composition features is available through `IViewRenderer` / `MvcViewRenderer` (renders partial views and child actions to `IHtmlString` with DI-resolved request services).

## Page alerts

- `Volo.Abp.AspNet.Mvc.UI.Alerts` ports modern ABP Page Alerts: `IAlertManager`, `AlertList`, `AlertMessage`, `AlertType` and `AlertTypeExtensions`.
- `AbpController` exposes `Alerts`; controllers can add `Alerts.Success(...)`, `Alerts.Info(...)`, `Alerts.Warning(...)`, `Alerts.Danger(...)` or `Alerts.Add(AlertType..., text, title, dismissible)`.
- `IAlertManager.Alerts` is request-scoped and can be injected into services as well.
- `_PageAlerts.cshtml` renders alerts from `IAlertManager` and remains compatible with existing `TempData` keys (`SuccessMessage`, `ErrorMessage`, `InfoMessage`, `WarningMessage`). Alerts support title, dismissible/sticky behavior and all Bootstrap alert types.
- Page Alerts are intended for full-page requests/redirects; AJAX/partial requests should continue to use `abp.notify` / `abp.message` or exceptions.

## Navigation menu

- The official `Volo.Abp.UI.Navigation` package provides modern ABP navigation (`IMenuContributor`, `IMenuManager`, `AbpNavigationOptions`, `ApplicationMenuItem`, `StandardMenus`, `RequirePermissions`).
- `Menus/SampleAppMenuContributor.cs` contributes the `Main` and `User` menus with localization, icons, ordering, nesting and permission requirements; it is registered through `Configure<AbpNavigationOptions>`.
- `_MainNavbar.cshtml` (Basic) and `_AdminLteSidebar.cshtml` / `_AdminLteHeader.cshtml` (AdminLTE) render menus from `Html.GetMainMenu()` / `Html.GetUserMenu()` and `Html.IsMenuActive(...)` instead of hard-coded link lists.
- Authorized items are filtered by ABP permissions (`RequirePermissions`); parent items disappear automatically when no child is visible. Modules can add items without editing theme views.

## Security hardening and rate limiting

- `AbpIdentityOwinOptions` supports `CookieSecure`, `CookieSameSite` (default `Lax`), `CookieHttpOnly`, sliding expiration and periodic security-stamp validation. Changing a password, email, roles or claims rotates the security stamp and invalidates existing cookies after validation.
- `AbpAspNetSecurityOptions` adds `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`, a framing-only `Content-Security-Policy`, optional HTTPS redirection (HTTP 307) and HSTS. HTTPS redirection and HSTS are opt-in via configuration: `Security:EnableHttpsRedirection` and `Security:EnableHsts` (plus optional `Security:HttpsPort`, `Security:HstsMaxAgeSeconds`, and `Security:TrustForwardedProtoHeader` for trusted TLS-terminating proxies). They are disabled by default so the sample/template runs over plain HTTP IIS Express; enable them for HTTPS deployments.
- Static web-root responses receive the same security headers from `AbpVirtualFilesMiddleware` and `AbpVirtualFilesHttpHandler`.
- `AbpRateLimitingOptions` enables in-memory per-client fixed-window rate limiting on Account POST endpoints and a global request limit. Exceeded requests return HTTP 429 with `Retry-After` and rate-limit headers. The auth rule only counts unsafe methods, so normal GET navigation to the login page is not penalised.

## Account security flows

- Registration, email confirmation/resend, forgot/reset password, profile editing, change password, and email-based two-factor authentication are available under `/Account`.
- Identity token providers use OWIN data protection. In Production, ensure the application pool/machine key (or shared data-protection keys) is stable across restarts and web-farm nodes.
- In Development, emails are written as `.eml` files to `App_Data/Emails` instead of being sent through SMTP. Configure SMTP settings (`Settings:Abp.Mailing.*`) and run in a non-Development environment to send real email.
- Template localization: Account, Settings, Audit Logs, navigation, validation and status messages use the `TemplatePrefix`/`SampleApp` localization resource (`en.json`).
- Account/rate-limit flows require anti-forgery validation: the layouts include the hidden token and the account forms post it automatically.

## Swagger / OpenAPI

- Swagger is enabled in Development via `UseAbpSwagger(httpConfig, ...)`. The Swagger UI is at `/swagger/ui/index` and `/swagger` redirects there; the OpenAPI 2.0 document is at `/swagger/docs/v1`.
- The document includes explicit Web API controllers plus ABP conventional `/api/app/...` application services. Disable or protect Swagger outside Development as appropriate.
- Swagger UI attaches the anti-forgery `RequestVerificationToken` header for unsafe requests by reading the `XSRF-TOKEN` cookie first (falling back to fetching the hidden token from an application page), so authenticated "Try it out" calls work with the global anti-forgery filter.

## Persistent audit logs

- `Volo.Abp.AspNet.AuditLogging` implements ABP's `IAuditingStore` using the official `Volo.Abp.AuditLogging.Domain` entities mapped through EF6 (`AbpAuditLogs`, `AbpAuditLogActions`, `AbpEntityChanges`, `AbpEntityPropertyChanges`).
- Audit logs are saved in a dedicated unit of work. Sensitive action parameter values (`password`/`secret`/`token`/`code` JSON keys) are redacted, and sensitive entity properties (`password`/`secret`/`token`/stamp property names) are omitted before persisting. Tests are in `test/Volo.Abp.AspNet.AuditLogging.Tests`.
- EF6 DbContext saves also record entity created/updated/deleted changes and property diffs; they are available in the audit log details page.
- Administrators with the `AbpAuditLogging` permission can browse `/AuditLogs`, filter by user/method/URL/exception, and inspect action parameters, entity changes and exception details.

## Setting management

- `Volo.Abp.AspNet.SettingManagement` implements `ISettingRepository` for the official setting-management domain store and maps `AbpSettings` through EF6.
- Administrators with `AbpSettingManagement.Settings` can manage global and per-user overrides at `/Settings`; setting values update `ISettingProvider` and the client application-configuration script. Static definitions are code/config based; dynamic database setting definitions are not enabled. Tests are in `test/Volo.Abp.AspNet.SettingManagement.Tests`.

## Event bus and entity change events

- ABP's `AbpEventBusModule` and `EntityChangeEventHelper` are active through the DDD domain module. EF6 `AbpDbContext` publishes `EntityCreatedEventData<T>`, `EntityUpdatedEventData<T>` and `EntityDeletedEventData<T>` (and their base `EntityChangedEventData<T>`) when a unit of work completes successfully; rolled-back units of work publish nothing.
- Local handlers implementing `ILocalEventHandler<EntityChangedEventData<T>>` are auto-registered. The sample/template includes `BookEntityChangeEventHandler` as a working example. Distributed event transport is currently in-process only; broker-backed outbox/inbox is not configured.
