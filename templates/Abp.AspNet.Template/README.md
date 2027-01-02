# TemplateApp

Layered ABP application on **ASP.NET MVC 5 + Web API 2 + OWIN + Entity Framework 6 + ASP.NET Identity 2.2.4**, targeting `.NET Framework 4.8` and hosted with `MSBuild.SDK.SystemWeb`.

The template keeps the ABP-compatible browser base and client package workflow while trimming the sample administration surface to the essentials.

## Included features

- Cookie authentication with login and logout, with Dynamic Claims enabled (`IsDynamicClaimsEnabled = true` and `app.UseAbpDynamicClaims()`)
- Permission management and resource-based authorization persistence/API support via official `Volo.Abp.PermissionManagement.Domain` / `.Domain.Identity` packages (cached permission stores, `AbpPermissionGrants` / `AbpResourcePermissionGrants`, `IResourcePermissionChecker`, `IResourcePermissionManager` and resource methods on `IPermissionAppService`)
- Reference-parity Getting Started Home page and Book Store navigation group (Home, Books, Authors) plus Administration
- Books and Authors CRUD with a Book-Author relationship, DataTables (Actions column first), reference card headers with Export to Excel and New actions, Bootstrap modals posting to MVC controller actions, Dynamic Forms, ASP.NET MVC validation, FluentValidation and Validly
- Excel export for Books and Authors using MiniExcel with short-lived download tokens and Web API endpoints
- Localized UI strings (menus, columns, modals, confirmations, notifications and enum labels) through the `TemplatePrefixResource` JSON resource
- Administration pages for Users, Roles and Permissions backed by ASP.NET Identity and ABP permissions
- EF6 Code First migrations plus a `DbMigrator` console application with seed data
- Selectable UI theme: Basic Theme (default) or AdminLTE 4, with self-hosted Lexend fonts (no external Google Fonts requests)
- Selectable icon pack: Font Awesome (default), Bootstrap Icons, or both
- ABP-provided JavaScript/CSS from `@abp/*` 11.0.1 packs in `wwwroot/abp` and MVC 5 compatibility/glue in `wwwroot/abp/mvc5`
- Client package management with pnpm, Gulp, `pnpm-lock.yaml`, `abp.resourcemapping.js` and `gulpfile.js`
- Standard ABP base client libraries including Bootstrap, jQuery, DataTables, jQuery Validation/Unobtrusive, Font Awesome / Bootstrap Icons, SweetAlert2, Luxon, moment, bootstrap-datepicker, Select2, timeago.js and Lodash 4.17.21
- Modern ABP bundling and minification through `Volo.Abp.AspNet.Bundling` and the official `Volo.Abp.Minify` 11.0.1 package

The template intentionally omits Jobs/Hangfire, BlobStoring pages, VirtualFiles, RealTime/SignalR pages, MailKit, multi-language UI and a language switcher, distributed EventBus/outbox infrastructure, and static proxy file generation (runtime `/Abp/ServiceProxyScript` dynamic proxies are still available); the English localization resource is still used by Razor views and client scripts. The reusable framework modules for the omitted application features remain in the repository if you want to add them back.

## ABP Studio 4.0.2 MVC template parity

The template mirrors the portable UI and behavior of the ABP Studio 4.0.2 MVC standard template with the `books_sample` option: Getting Started Home page, Book Store menu group, reference Books/Authors tables and modals, localized confirmation/success messages and enum labels, Excel export buttons and download endpoints, `AuthorLookupDto`/`AuthorConsts`, permissions grouped as `TemplatePrefix`, and audit `CreationTime` values exposed on the DTOs. The template keeps its additive features (Selectable Basic/AdminLTE theme, icon pack choice, `Isbn` object-extension demo, Dynamic Forms, FluentValidation/Validly). Platform-specific pieces of the Studio template are mapped or omitted: Razor Pages are MVC 5 controllers/views, modern ABP packages for AuthServer/OpenIddict, Blazor, MAUI and tenant/SaaS modules are not applicable to this single-tenant MVC 5 + OWIN + Web API 2 host. MiniExcel replaces `IRemoteStreamContent` with a `byte[]` response written by an attribute-routed Web API controller (`GET /api/app/book/as-excel-file?downloadToken=...` and `/api/app/author/as-excel-file`).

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

# AdminLTE 4 theme with Bootstrap Icons
./templates/New-AbpAspNetApp.ps1 -Name Acme.BookStore -UiTheme adminlte -IconPack bootstrap-icons

# Basic Theme with both Font Awesome and Bootstrap Icons
./templates/New-AbpAspNetApp.ps1 -Name Acme.BookStore -UiTheme basic -IconPack both
```

Supported template options:

| Option | Values | Default | Description |
| --- | --- | --- | --- |
| `-Template` | `abp-aspnet`, `abp-aspnet-standard` | `abp-aspnet` | Selects this existing template or the strict ABP standard template port. |
| `-UiTheme` / `--uiTheme` | `basic`, `adminlte` | `basic` | Basic Theme top navigation or AdminLTE 4 sidebar layout. |
| `-IconPack` / `--iconPack` | `font-awesome`, `bootstrap-icons`, `both` | `font-awesome` | Icon font included by the layouts and used by generated views/scripts. |

AdminLTE uses the npm `admin-lte` 4.x distribution (`wwwroot/libs/admin-lte`) and AdminLTE layouts under `Views/Themes/AdminLte` with theme integration assets in `wwwroot/abp/themes/adminlte`. Basic layouts live under `Views/Themes/Basic`; layouts are selected through `IThemeManager` (`BasicTheme` / `AdminLteTheme`) and unselected theme views are pruned by the generator. Bootstrap Icons uses the npm `bootstrap-icons` distribution under `wwwroot/libs/bootstrap-icons`; when Bootstrap Icons is selected without Font Awesome, a small `wwwroot/css/bootstrap-icons-compat.css` maps the Font Awesome classes used internally by the unmodified upstream ABP Theme.Shared scripts.

Run `./templates/Test-AbpAspNetTemplate.ps1` to generate and validate all theme/icon-pack combinations (add `-Build` to build every generated app). It verifies unused assets, package mappings, lockfile entries and layout/theme-helper references are pruned.

`New-AbpAspNetApp.ps1` prunes the generated app after template expansion: the selected theme keeps only its own layouts, partials, theme assets and `admin-lte` dependency; the selected icon pack keeps only its own library, links and package/resource-mapping entries. Unused admin/theme/icon files and layout conditionals are removed. Icon references in generated Razor views and menu contributors are rewritten to the official icon classes of the selected pack (Font Awesome for `-IconPack both`), and the template-only icon helper file is deleted.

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
3. installs the selected local `dotnet new` template (default `templates/Abp.AspNet.Template`; `-Template abp-aspnet-standard` selects `templates/Abp.AspNet.Standard.Template`),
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

When invoking `dotnet new` directly, pass `--safeName` whenever the application name contains dots; the wrapper does this for you (using the concatenated `AcmeBookStore` prefix for this template and the CLI-style last segment `BookStore` for `abp-aspnet-standard`). Direct invocation does not create the standalone `framework/` snapshot or local solution.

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

## Testing and verification

```powershell
# Framework build and tests
dotnet build Abp.slnx --no-restore -warnaserror
dotnet test Abp.slnx --no-build

# Generate and validate all theme/icon combinations (add -Build to build each app)
pwsh -NoProfile -File templates/Test-AbpAspNetTemplate.ps1
pwsh -NoProfile -File templates/Test-AbpAspNetTemplate.ps1 -Build
```

Generated template checks verify theme/icon pruning, layouts/theming/branding/toolbars/widgets, embedded module UI, bundling/asset mappings, lockfile pruning and generated application builds. For runtime tests with an external SQL Server or SMTP server, copy/configure ignored `appsettings.Development.json` files in both `Web` and `DbMigrator` (never commit credentials), run `DbMigrator`, then host the generated Web project with IIS Express. In Development, identity emails are delivered to `App_Data/Emails`; use a non-Development environment to exercise SMTP delivery through `AbpIdentityEmailSender`.

## EF6 bulk operations

Concrete DbContexts inheriting `AbpDbContext<TDbContext>` are marked `[DisableConventionalRegistration]` because `AbpDbContext<TDbContext>` implements `ITransientDependency`. Explicit registration with `AddAbpDbContext<TDbContext>(o => o.UseSqlServer())` must own the DbContext lifetime/constructor; otherwise ABP conventional registration would also register it with its default constructor.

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

## Object Extension

The template uses modern `Volo.Abp.ObjectExtending` 11.0.1 directly for entity and DTO extra properties, validation, mapping and client metadata.

- `BookDto` derives from `ExtensibleEntityDto<Guid>`; `CreateUpdateBookDto` derives from `ExtensibleObject`.
- `BookToBookDtoMapper` uses `[MapExtraProperties]`; `BookAppService` calls `input.MapExtraPropertiesTo(book)` on create/update.
- Identity user/role entities and DTOs follow the same modern ABP object-extension conventions. `AbpAspNetIdentityModule` applies `Identity` module extension configuration to `IdentityUser` / `IdentityRole`, and `AbpAspNetIdentityApplicationModule` applies API metadata to their DTO types. Configure Identity extensions with `ObjectExtensionManager.Instance.Modules().ConfigureIdentity(...)`.
- The sample `TemplatePrefixApplicationModule` configures an `Isbn` extra property on the sample `Book` and applies it to the entity/DTO types. The generated Books create/edit modals and table pick it up automatically.

EF6 persistence uses a JSON column named `ExtraPropertiesJson` on `Book`, `IdentityUser` and `IdentityRole`. The property setter calls `LoadExtraPropertiesFromJson`, and `AbpDbContext` syncs the JSON column before `SaveChanges` only when the dictionary changed, so extra-property-only updates participate in auditing, entity events and entity-cache invalidation. To make another entity extensible, add the same `ExtraPropertiesJson` property/setter pattern from `Book`. EF6 has no value converters or shadow properties, so extra properties are not separate queryable SQL columns and EF Core's `MapEfCoreProperty` / `MapEfCoreEntity` / `MapEfCoreDbContext` APIs are not available; promote queried properties to declared CLR properties.

Framework integration:

- MVC 5: `AbpExtraPropertiesDictionaryModelBinderProvider` binds `ExtraProperties[...]` form/query values; `AbpMvcValidationFilter` converts nested request values; `AbpExtensionPropertiesHtmlHelper` (`@Html.AbpExtensionProperties(...)`) renders configured fields; modals in `Views/Books`, `Views/Users` and `Views/Roles` call the helper.
- Web API 2: `AbpApiExtraPropertiesFilter` normalizes JSON tokens and converts extension properties before validation.
- Client metadata: `CachedObjectExtensionsDtoService` adds `objectExtensions` to `/Abp/ApplicationConfigurationScript`; the upstream `wwwroot/abp/theme-shared/ui-extensions.js` exposes `abp.ui.extensions.tableColumns` / `entityActions` from that metadata (for example `abp.ui.extensions.tableColumns.get(abp.utils.toCamelCase('TemplatePrefix') + '.book').columns.toArray()`). `wwwroot/abp/mvc5/abp.mvc5.js` keeps the MVC 5 configuration/metadata adapter, `abp.objectExtensions.serializeForm(...)` and the `abp.utils.common.LinkedList` shim used by `ui-extensions.js`; `wwwroot/abp/mvc5/abp.validation.js` maps `ExtraProperties[...]` server member names to inputs.
- Remote-lookup extension properties render as `.auto-complete-select` markup with `data-autocomplete-*` attributes; upstream `dom-event-handlers.js` initializes Select2 and creates the hidden `_Text` input.

## Anti-forgery protection

Automatic anti-forgery validation matches legacy and modern ABP behavior:

- `AbpMvcAntiForgeryFilter` is registered globally for MVC controllers and `AbpApiAntiForgeryFilter` globally for Web API controllers.
- Defaults: `AbpAntiForgeryOptions.IsEnabled = true`, `AutoValidate = true`; `GET`, `HEAD`, `OPTIONS`, `TRACE` are ignored.
- Unsafe methods (`POST`, `PUT`, `PATCH`, `DELETE`) are validated when the request has the auth cookie (`.AspNet.ApplicationCookie`) or the ASP.NET MVC anti-forgery cookie (`__RequestVerificationToken`); non-browser requests with neither cookie are skipped.
- `AbpAntiForgeryManager` (`IAbpAntiForgeryManager`) generates the validation cookie and the modern JavaScript-readable `XSRF-TOKEN` cookie (10-year default lifetime, not `HttpOnly`) automatically from `/Abp/ApplicationConfigurationScript`. The configuration script also propagates `AbpAntiForgeryOptions.TokenCookie.Name` and `TokenHeaderName` to `abp.security.antiForgery`.
- App layouts render `@Html.AntiForgeryToken()` once so all pages expose the hidden token for normal form posts; `wwwroot/abp/mvc5/abp.ajax.js` and `abp.jquery.js` read `XSRF-TOKEN` through `abp.security.antiForgery.getToken()` and send it as the `RequestVerificationToken` header for Web API/AJAX calls, falling back to the hidden input when needed.
- Use `[DisableAbpAntiForgeryTokenValidation]` to opt an action/controller out and `[ValidateAbpAntiForgeryToken]` to force validation for ignored methods or when automatic validation is disabled. Configure defaults with `Configure<AbpAntiForgeryOptions>(...)`, including `TokenCookie` (`Name`, `Expiration`, `Path`, `Domain`, `Secure`, `HttpOnly`).
## Typed lambda-expression helpers

`Volo.Abp.AspNet.Mvc.Expressions` provides our own strongly typed controller-action lambda helpers inspired by `System.Web.Mvc.Expressions` (MIT, Ivaylo Kenov). No NuGet dependency is required and the namespace is imported in `Views/Web.config`.

```csharp
using Volo.Abp.AspNet.Mvc.Expressions;

Url.Action<BooksController>(c => c.EditModal(id))
Html.ActionLink<BooksController>("Books", c => c.Index())
Html.BeginForm<BooksController>(c => c.CreateModal(), FormMethod.Post)
Ajax.ActionLink<BooksController>("Books", c => c.Index(), ajaxOptions: new AjaxOptions())
RedirectToAction<HomeController>(c => c.Index())
ModelState.AddModelError<CreateUpdateBookDto>(m => m.Name, "Invalid name.");
```

Supported helpers:

- `UrlHelper.Action<TController>` (`Expression<Action<TController>>` and async `Func<TController, Task>`)
- `HtmlHelper.ActionLink`, `BeginForm`, `RenderAction`, `Action` (sync and async action expressions)
- `AjaxHelper.ActionLink`, `BeginForm` (sync and async action expressions)
- `Controller.RedirectToAction` / `RedirectToActionPermanent` for same-controller and cross-controller redirects
- `ModelStateDictionary.AddModelError<TModel>` for properties, nested properties, indexers and exceptions

The implementation supports `[ActionName]`, `[RouteArea]`, `Areas.<Area>` namespaces, closures/captured variables, enums/nullable parameters and explicit route values. Controller/action/area metadata is cached and simple expression arguments are evaluated without compiling a delegate when possible.
## Dynamic Forms

MVC 5 equivalent of modern ABP's `abp-dynamic-form` tag helper, exposed as an HTML Helper extension in `Volo.Abp.AspNet.Mvc.DynamicForms`:

```razor
@using Volo.Abp.AspNet.Mvc.DynamicForms

@Html.AbpDynamicFormFields(Model, new AbpDynamicFormOptions
{
    ModuleName = "TemplateApp",
    EntityName = "Book",
    IsEditForm = true,
    ExcludedProperties = { "Id" },
    ColumnSize = 6
})
```

`@Html.AbpDynamicForm(Model, ...)` renders a complete `<form>` with antiforgery token and optional submit button; `@Html.AbpDynamicFormFields(Model, ...)` renders fields only for existing modal forms; `@Html.AbpFormContent(Model, ...)` is the MVC 5 equivalent of `<abp-form-content />`. `AbpDynamicFormOptions.BeforeFieldsHtml` and `AfterFieldsHtml` place custom content before/after the generated fields. The Books and Authors create/edit modals are standard MVC partial forms that post to `BooksController`/`AuthorsController` `CreateModal`/`EditModal` actions with an antiforgery token; upstream `modal-manager.js` + `jquery-form-extensions.js` submit them through `abpAjaxForm` and `dom-event-handlers.js` attaches unobtrusive client validation, so no custom modal scripts are needed. The Book modals select an author through `AbpDynamicFormOptions.Items["AuthorId"]`, and the `TemplatePrefixApplicationModule` configured `Isbn` extension property is rendered automatically when `ModuleName`/`EntityName` are provided. Date fields render `<abp-date-picker>` / `<abp-date-range-picker>` markup initialized by upstream `date-range-picker-extensions.js`; table extension columns use `abp.ui.extensions.tableColumns.get(abp.utils.toCamelCase('TemplatePrefix') + '.book').columns.toArray()`.

Supported annotations include `[DisplayOrder]`, `[DynamicFormIgnore]`, `[Display]`, `[Required]`, `[StringLength]`, `[MinLength]`, `[MaxLength]`, `[Range]`, `[RegularExpression]`, `[DataType]`, `[Placeholder]`, `[TextArea]`, `[InputInfoText]`, `[SelectItems]`, `[AbpRadioButton]`, `[AutoCompleteSelect]`, `[DatePicker]`, `[DateRangePicker]`, `[DisabledInput]`, `[ReadOnlyInput]`, `[FormControlSize]`, `[AutoFocus]`, and `[DisplayFormat]`. Generated controls include unobtrusive `data-val-*` validation attributes, proper `disabled`/`readonly` state, `autofocus`, custom `id`/`name`, and formatted values.

Client libraries are managed with pnpm/Gulp and self-hosted under `wwwroot/libs`:

- `select2` + `select2-bootstrap-5-theme` (autocomplete selects initialized by upstream `dom-event-handlers.js`)
- `bootstrap-datepicker` (plain `input[type=date]` / `input.datepicker` inputs)
- `bootstrap-daterangepicker` + `moment` (`<abp-date-picker>` / `<abp-date-range-picker>` initialized by upstream `date-range-picker-extensions.js`)
- `luxon` (date formatting compatibility)
- `@abp/swiper` + `swiper` (ABP 11 client pack parity; mapped to `wwwroot/libs/swiper`)

Widget initialization is entirely upstream: `wwwroot/abp/theme-shared/dom-event-handlers.js` initializes tooltips, popovers, timeago, forms, bootstrap-datepicker inputs and `.auto-complete-select` Select2 lookups on page load and for AJAX-loaded modal content via `abp.dom.onNodeAdded`; `date-range-picker-extensions.js` initializes `<abp-date-picker>` and `<abp-date-range-picker>` elements. Date fields render modern ABP custom-element markup with hidden ISO inputs; the local `abp.dynamic-forms.js` JavaScript fork was removed.

Individual form controls are available as MVC 5 `HtmlHelper` extensions in `Volo.Abp.AspNet.Mvc.UI`: `AbpInputFor`, `AbpTextAreaFor`, `AbpSelectFor`, `AbpCheckboxFor`, `AbpRadioGroupFor`, `AbpDatePickerFor`, `AbpDateRangePickerFor` (single value and start/end expression overloads), and `AbpAutoCompleteSelectFor`, plus raw-name overloads such as `AbpInput("ExtraProperties[Isbn]", value, new AbpFieldOptions { Label = "ISBN" })` and `AbpDateRangePicker(startName, endName, startValue, endValue, options)`. `AbpDatePickerFor` / `AbpDatePicker` emit `<abp-date-picker>` markup with hidden ISO inputs, and `AbpDateRangePickerFor` / `AbpDateRangePicker` emit `<abp-date-range-picker>` markup compatible with upstream `date-range-picker-extensions.js`. `AbpFieldOptions` supports `Format`, `AutoFocus`, `Id`, `Name`, `Size`, `ReadOnly`, `Disabled`, `Required`, `Placeholder`, `InfoText`, `CssClass`, `ColumnSize`, and `HtmlAttributes`. Dynamic Forms, these helpers, and `AbpExtensionProperties` share the same `TagBuilder`-based field renderer. AngleSharp is not used at runtime.

The modern ABP Bootstrap tag-helper components are also available as `Volo.Abp.AspNet.Mvc.UI` HtmlHelpers: `AbpAlert`, `AbpBadge`, `AbpButton`, `AbpLinkButton`, `AbpProgressBar`, `AbpBreadcrumb`, `AbpPagination`, `AbpTooltip`, `AbpPopover`, `AbpFigure`, `AbpBlockquote`, `AbpCard`, `AbpModal`, `AbpTabs`, `AbpAccordion` / `AbpAccordionItem` / `AbpCollapse`, `AbpDropdown`, `AbpListGroup`, `AbpButtonGroup`, `AbpButtonToolbar`, `AbpNav` / `AbpNavItem`, `AbpNavbar`, `AbpTable`, `AbpContainer` / `AbpRow` / `AbpColumn`, and `AbpCarousel`. `AbpCarousel` mirrors modern ABP's Bootstrap-based `abp-carousel`/`abp-carousel-item` tag helpers (defaults `controls`/`indicators`/`crossfade` to `false`, generates `C{Guid:N}` when `id` is omitted, supports `Src`/`Alt`/`CaptionTitle`/`Caption`/`Active` items and auto-activates the first item). Disposable container helpers write to the Razor output (`using (Html.AbpCard(...)) { ... }`); list-based helpers return `IHtmlString`. Additional parity includes `AbpBorder`/`AbpBorderClass`, `AbpAlertLink`, button `busyText`, card background/text/border colors, modal fullscreen sizes/static backdrop/footer buttons/alignment, and table responsive breakpoints/dark theme/border style/striped/hoverable rows.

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

The template registers `AddEntityCache<Book, BookDto, Guid>()` in `TemplatePrefixApplicationModule` and uses it in `BookAppService.GetAsync`. The DTO mapping uses the existing Mapperly `BookToBookDtoMapper`; `BookDto.AuthorName` is filled from `IAuthorRepository` after reading the cached DTO so author renames are reflected.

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

The migrator applies the EF6 migrations (`InitialCreate`, `AddAuthors`, `AddAuditLogsAndSettings`, `AddResourcePermissionGrants`, `DropPermissionGrantAuditColumns`), creates the schema, seeds two sample authors and two linked books, creates the `admin` role and user, and grants all defined permissions (`TemplatePrefix.Books*`, `TemplatePrefix.Authors*` and Identity permissions) to the `admin` role. The default administrator credentials are:

```text
User name: admin
Password:  1q2w3E*
```

Host `src/TemplateApp.Web` with IIS or IIS Express. The root route and the post-login redirect open the Books page.

## Client-side packages

The frontend base is checked into `wwwroot/libs`, but it can be rebuilt from `package.json` and `pnpm-lock.yaml`:

```powershell
cd src/TemplateApp.Web
pnpm libs:install
```

`pnpm libs:install` runs `pnpm install --frozen-lockfile` and then the Gulp `install-libs` task. The Gulp task copies the configured packages from `node_modules` to `wwwroot/libs` using the mappings in `abp.resourcemapping.js`. The copy is binary-safe, so Font Awesome webfonts are preserved byte-for-byte.

Other scripts:

```powershell
pnpm libs        # run Gulp copy into wwwroot/libs
pnpm libs:clean  # remove generated wwwroot/libs files
```

## UI composition

- **Theming:** `AbpThemingOptions` registers the generated theme (`BasicTheme` for `-UiTheme basic`, `AdminLteTheme` for `-UiTheme adminlte`) and sets `DefaultThemeName` from `-UiTheme`. Layouts live in `Views/Themes/Basic/{Application,Account,Empty}.cshtml` or `Views/Themes/AdminLte/...`, and `_ViewStart.cshtml` / account / error views resolve layouts through `Html.GetThemeLayout(StandardLayouts.*)`.
- **Branding:** `TemplatePrefixBrandingProvider` (renamed by generation) replaces official `IBrandingProvider` with `AppName`, logo and reverse-logo values; layouts use `Html.GetBranding()` and `Url.ResolveBrandingUrl(...)`.
- **Page header:** scoped `IPageLayout` exposes `Title`, `BreadCrumb` and `MenuItemName`; layouts render title/breadcrumbs via `Html.GetPageLayoutTitle(...)` and `Html.AbpPageBreadcrumb()`, and `Html.IsMenuActive(...)` honors the selected menu item.
- **Toolbars:** `IToolbarContributor` / `IToolbarManager` / `StandardToolbars.Main` render contributed view items through `IViewRenderer`; `TemplatePrefixToolbarContributor` adds the theme user menu partial and layouts render `@Html.AbpToolbar(StandardToolbars.Main)`.
- **Layout hooks:** `AbpLayoutHookOptions` (`LayoutHooks.Head.First/Last`, `Body.First/Last`, `PageContent.First/Last`) and `ILayoutHookManager` are rendered in all theme layouts with `@Html.AbpLayoutHook(...)` for partial views or `IAbpViewItemRenderer` components.
- **Widgets:** `[Widget]` classes derive from `AbpWidget` (or implement `IAbpViewItemRenderer`); `WidgetDefinition` supports `StyleFiles`/`StyleTypes`, `ScriptFiles`/`ScriptTypes`, `RequiredPolicies`, `RequiresAuthentication`, `RefreshUrl` and `AutoInitialize`. The sample `TemplatePrefixHomeWidget` (`Views/Shared/Components/TemplatePrefixHomeWidget/Default.cshtml`) is rendered with `@(Html.RenderWidget<TemplatePrefixHomeWidget>())`; `IPageWidgetManager` tracks widgets used by the page and theme layouts include `@Html.AbpWidgetStyles()` / `@Html.AbpWidgetScripts()`. Widget wrappers use the upstream `.abp-widget-wrapper` markup consumed by `widget-manager.js`.
- **Resource pipeline:** `IWebRequestResources` deduplicates resources across bundles/widgets per request path; bundle helpers also accept contributor types (`Html.AbpStyle(typeof(...))`, `Html.AbpScript(typeof(...))`).
- **Embedded/virtual module UI:** `AbpMvcVirtualPathProvider` serves module-embedded Razor views from `IVirtualFileProvider` with physical views taking precedence; `UseAbpVirtualFiles()` and `AbpVirtualFilesHttpHandler` serve physical `wwwroot` and embedded `/wwwroot` static assets from root URLs; `AbpVirtualFileSystemWebRootFileProvider` lets bundling read embedded CSS/JS. The template embeds `Views/Shared/Components/ModuleInfo/Default.cshtml` and `wwwroot/abp/modules/TemplateModule/module-ui.{css,js}` in `TemplateApp.Domain.Shared` and renders them from the Home view at `/abp/modules/...`; root static extension handlers in `Web.config` map `/...` URLs to `wwwroot` and embedded `/wwwroot` files.

## Frontend notes

- Static frontend assets under `wwwroot/` are served at application-root URLs (for example `wwwroot/css/site.css` -> `/css/site.css`; the `/wwwroot/...` URL is not public) and rendered through the modern ABP bundling helpers instead of plain `Url.Content` links for layouts and pages: layouts use `@Html.AbpStyleBundle(StandardBundles.Styles.Global)` / `@Html.AbpScriptBundle(StandardBundles.Scripts.Global)`, the icon selection partial uses `@Html.AbpStyle(...)`, and view-specific `Views/**/*.cshtml.js` scripts use `@Html.AbpScript(...)` plus `@Url.AbpScriptUrl(...)` for modal script URLs. In `None`/Development mode raw web-root assets are emitted without cache-busting query strings; view-specific scripts keep a last-write version query. Permission-gated UI uses the `Html.IsGranted` extension (`Volo.Abp.AspNet.Mvc.Authorization`) that resolves `IPermissionChecker` from the current OWIN request.
- `wwwroot/abp/themes/{basic,adminlte}/fonts/lexend/` contains the self-hosted Lexend WOFF2 files used by the selected theme's `googlefonts.css`. No external font service is requested at runtime.
- Page scripts live next to their views as `Views/**/*.cshtml.js`; user custom CSS/JS belongs under `wwwroot/css`/`wwwroot/js` and is requested at `/css/...` or `/js/...`.

## Bundling and minification

- The generated Web module configures `AbpBundlingOptions` with `GlobalScripts`, `GlobalStyles`, `AccountStyles` and `EmptyStyles`. Because the template prunes unselected theme/icon assets during generation, bundle file lists are contributed through `ExistingFilesBundleContributor`, which only includes files present in the generated web root.
- `AbpBundlingOptions.Mode` defaults to `Auto`: development (`ASPNETCORE_ENVIRONMENT`/`DOTNET_ENVIRONMENT`/Web.config `Environment` = `Development`) emits raw files, while other environments emit hashed bundles from `/__bundles/...`. `None`, `Bundle` and `BundleAndMinify` can be set explicitly.
- `DeferScripts`/`DeferScriptsByDefault` support exact names and prefixes; `PreloadStyles`/`PreloadStylesByDefault` emit preload links with stylesheet fallback. Combined dynamic bundles are available via `Html.AbpScriptBundle(IEnumerable<BundleFile|string|Type>)` / `Html.AbpStyleBundle(...)`, and missing/empty local files emit a console error or are skipped rather than producing broken tags.
- `AbpBundlingOptions.GlobalAssets` generates `/global.css` and `/global.js` (configurable names) into the dynamic virtual file provider; non-bundled CSS relative URLs and JS semicolons are normalized. Root static extension handlers in `Web.config` serve the default global asset paths through the web-root resolver.
- `Startup` registers `app.UseAbpBundling()` and `Web.config` registers `AbpBundleHttpHandler` for IIS direct requests. Generated bundles support ETag/conditional `304` caching, CSS relative URL rewriting, source file watchers and minifier-failure fallback.
- The icon stylesheet partial (`_IconStyles.cshtml`) is selected by the generator from the chosen `-IconPack` and serves the selected Font Awesome and/or Bootstrap Icons stylesheets through `@Html.AbpStyle(...)`.

## Web root layout

The Web project follows ASP.NET Core's `wwwroot` convention: files under `wwwroot/` are served from application-root URLs (for example `wwwroot/css/site.css` -> `/css/site.css`), and module assets embedded under `wwwroot/` are exposed at the same root URLs. Use `AbpWebRootOptions.WebRootPath` to change the physical folder name; the `/wwwroot/...` URL itself is not served.

- `wwwroot/abp/` - ABP-provided client files copied from `@abp/*` 11.0.1 packs (`core`, `jquery`, `jquery-validation`, `jquery-validation-unobtrusive`, `timeago`, `luxon`, `bootstrap`, `bootstrap-datepicker`, `bootstrap-daterangepicker`) and theme assets under `wwwroot/abp/themes/basic` and `wwwroot/abp/themes/adminlte`. Managed folders are cleaned/re-copied by `pnpm libs`.
- When **Bootstrap Icons only** is selected (`-IconPack bootstrap-icons`), `wwwroot/css/bootstrap-icons-compat.css` maps the handful of Font Awesome classes used internally by the unmodified upstream Theme.Shared scripts (toasts, loading spinner, date-range picker and DataTables action icons) to Bootstrap Icons glyphs. It is pruned when Font Awesome or `both` is selected.
- `wwwroot/abp/theme-shared/` - upstream ABP 11.0.1 Theme.Shared client files (`jquery-extensions.js`, `jquery-form-extensions.js`, `abp-sweetalert2.js`, `abp-toast.js`, `abp-toast.css`, `dom-event-handlers.js`, `datatables-extensions.js`, `datatables-styles.css`, `ui-extensions.js`, `modal-manager.js`, `date-range-picker-extensions.js`, `date-range-picker-styles.css`, `widget-manager.js`, `authentication-state-listener.js`), plus the local `datatables-extensions.css` action-button companion override.
- `wwwroot/abp/mvc5/` - System.Web MVC 5 compatibility/glue only (`abp.mvc5.js`, `abp.ajax.js`, `abp.validation.js`). Never touched by `gulp clean`.
- `wwwroot/libs/` - pure third-party vendor libraries copied from npm.
- `wwwroot/css/` and `wwwroot/js/` - application custom code (`wwwroot/css/template-home-widget.css` is the project-provided custom stylesheet).
- `Global.asax.cs` calls `RouteTable.Routes.IgnoreAbpStaticFiles()` so source-map (`.map`) and DevTools paths do not enter MVC routes; the Web API integration also applies FluentValidation property metadata to `IApiDescriptionModelProvider` models.
- URL-based request localization is enabled through `Configure<AbpRequestLocalizationOptions>(options => options.UseRouteBasedCulture = true)` with the `{culture}/{controller}/{action}/{id}` route, `AbpCultureRouteConstraint`, culture-aware URL and menu generation, `/Abp/Languages/Switch` and culture-cookie persistence. Only `en` is configured in `AbpLocalizationOptions.Languages`, so localized URLs use `/en/...` and the UI remains English-only with no language-switcher UI. `/Abp/ApplicationLocalizationScript` provides the English `TemplatePrefix` resource values (menus, columns, actions, enum labels, confirmations and notifications from `Localization/TemplatePrefix/en.json`) plus `AbpUi` strings required by the upstream Theme.Shared scripts, with culture fallback (for example `en-US` to `en`).

## Logging and correlation IDs

- The template uses Serilog plus the repository's `Volo.Abp.AspNet.Serilog` OWIN integration package (`AbpAspNetCoreSerilogModule`, `AbpAspNetCoreSerilogOptions`, `UseAbpSerilogEnrichers()`); `AddSerilog` and `ReadFrom.Services` come from the official `Serilog.Extensions.Hosting` package. `Startup` calls `UseAbpSerilogEnrichers()` after `UseAbp()`, which pushes `TenantId`, `UserId`, `ClientId` and `CorrelationId` into Serilog `LogContext` for each request. Configure alternative property names through `AbpAspNetCoreSerilogOptions.EnricherPropertyNames`.
- `AbpOwinCorrelationIdMiddleware` reads or generates `X-Correlation-Id` (`AbpCorrelationIdOptions.HttpHeaderName`), makes it available through `ICorrelationIdProvider` (including auditing) and writes it to the response when `SetResponseHeader` is enabled (default `true`).

## Development configuration and secrets

- Commit only non-sensitive defaults in `appsettings.json` (LocalDB for the samples/template).
- Local secrets and connection strings override them in `appsettings.Development.json`, which is ignored by Git. Copy the provided `appsettings.Development.json.example` in each project (`Web`, `Web.AdminLte` when present, `DbMigrator`) and adjust values.
- The environment is selected by `ASPNETCORE_ENVIRONMENT`, `DOTNET_ENVIRONMENT`, the Web.config `Environment` app setting, or defaults to `Production`. Set it to `Development` locally (for example via `Properties/launchSettings.json` or an environment variable) so `appsettings.Development.json` is loaded.
- Web and DbMigrator creation options set `ApplicationName` (`TemplatePrefix`) and `Environment` from the hosting environment, so `IApplicationInfoAccessor`, `IAbpHostEnvironment` and audit log application names stay consistent. `AbpOwinBootstrapper` also defaults `Environment` from the ASP.NET hosting environment when not explicitly configured.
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
- `Menus/TemplatePrefixMenuContributor.cs` contributes the `Main` and `User` menus with localization, icons, ordering, nesting and permission requirements; it is registered through `Configure<AbpNavigationOptions>`.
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
