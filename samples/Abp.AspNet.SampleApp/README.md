# Abp.AspNet.SampleApp

A full layered ABP sample application on **ASP.NET MVC 5 + Web API 2 + SignalR 2 + OWIN + Entity Framework 6**, targeting **.NET Framework 4.8** and hosted with **`MSBuild.SDK.SystemWeb`**.

The UI mirrors the ABP **Basic Theme** look (`Volo.Abp.AspNetCore.Mvc.UI.Theme.Basic` 11.0.1). Because that NuGet package targets `net11.0` / ASP.NET Core and cannot be referenced by System.Web, its layouts, components, CSS, SVG assets and front-end stack are ported one-to-one into MVC 5 Razor views and local static files.

**Autofac with `Volo.Abp.Autofac` is the default DI provider** for the ASP.NET integration (`AbpAspNetModule` depends on `AbpAutofacModule` and registers the Autofac service provider factory automatically), so Castle proxies and interception work out of the box without calling `UseAutofac()`.

## Solution structure

```
src/
  Abp.AspNet.SampleApp.Domain.Shared
  Abp.AspNet.SampleApp.Domain
  Abp.AspNet.SampleApp.Application.Contracts
  Abp.AspNet.SampleApp.Application
  Abp.AspNet.SampleApp.EntityFramework6   (Effort in-memory database)
  Abp.AspNet.SampleApp.HttpApi            (conventional Web API endpoints)
  Abp.AspNet.SampleApp.Web                (MVC 5 host + OWIN + SignalR)
```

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

## Run with IIS Express

```powershell
$web = (Resolve-Path 'samples/Abp.AspNet.SampleApp/src/Abp.AspNet.SampleApp.Web').Path
& 'C:\Program Files (x86)\IIS Express\iisexpress.exe' /path:$web /port:60722 /clr:v4.0
```

Then open <http://localhost:60722/>. The first request initializes the ABP application and the Effort in-memory database (seeded with two books) and can take a few seconds.

The Visual Studio IIS Express profile is already configured in `Properties/launchSettings.json` on port `60722`.

## Endpoints

| URL | Description |
| --- | --- |
| `/` | Home page using the Basic Theme application layout |
| `/Books` | Books list, create/edit modal, delete (calls the Web API) |
| `/Account/Login` | Login page using the Basic Theme account layout (demo cookie) |
| `GET /api/app/book` | List books (`PagedResultDto<BookDto>`) |
| `GET /api/app/book/{id}` | Get a book |
| `POST /api/app/book` | Create a book |
| `PUT /api/app/book/{id}` | Update a book |
| `DELETE /api/app/book/{id}` | Delete a book |
| `/signalr` | SignalR hub endpoint (`NotificationHub`) |

## Quick smoke test

```powershell
# Home + Basic Theme layout
Invoke-WebRequest http://localhost:60722/Home/Index

# Books page
Invoke-WebRequest http://localhost:60722/Books

# Web API list
Invoke-RestMethod http://localhost:60722/api/app/book

# Create a book
$body = '{"name":"The Pragmatic Programmer","type":4,"publishDate":"1999-10-30T00:00:00","price":39.95,"authorName":"Andrew Hunt"}'
Invoke-RestMethod -Method Post -Uri http://localhost:60722/api/app/book -ContentType 'application/json' -Body $body

# Validation error (400 + RemoteServiceErrorResponse)
Invoke-WebRequest -Method Post -Uri http://localhost:60722/api/app/book -ContentType 'application/json' `
  -Body '{"name":"","type":4,"publishDate":"1999-10-30T00:00:00","price":39.95,"authorName":"Andrew Hunt"}'

# SignalR negotiate
Invoke-WebRequest -Method Post 'http://localhost:60722/signalr/negotiate?clientProtocol=1.5&connectionData=%5B%5D'
```

## JavaScript API & modal system

The MVC 5 sample includes a client-side ABP JavaScript API and modal system:

- `/Abp/ApplicationConfigurationScript` — current user, current tenant, multi-tenancy, client-visible settings, features, auth granted policies, clock/timing and application info.
- `/Abp/ApplicationLocalizationScript?cultureName=...` — languages, current culture and localization resource values (`AbpUi`, etc.).
- `abp.ajax` — jQuery AJAX wrapper handling modern `RemoteServiceErrorResponse` and legacy `AjaxResponse`, `_AbpErrorFormat`, validation errors, 401/403 handling and anti-forgery tokens.
- `abp.currentUser`, `abp.currentTenant`, `abp.multiTenancy`, `abp.setting` (`abp.settings` alias), `abp.features`, `abp.globalFeatures`, `abp.auth`, `abp.localization`, `abp.clock`, `abp.timing`.
- `abp.message` (SweetAlert2-backed info/success/warn/error/confirm/prompt), `abp.notify` (Toastr-backed notifications).
- `abp.ModalManager` / `abp.modal` / `abp.modals` — AJAX-loaded Bootstrap 5 modals with `open/close/reopen`, `onOpen/onClose/onResult`, `modalClass` init scripts, form AJAX submission, dirty-form close confirmation and nested modal support.

The Books page uses `abp.ModalManager` with AJAX-loaded `CreateModal`/`EditModal` partial views, `abp.ajax` for saving/deleting, `abp.message.confirm` for deletes and `abp.notify` for feedback. The Home page shows live values read from `abp.currentUser`, `abp.setting` and `abp.auth`.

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

## Basic Theme port

- Theme assets: `Web/Content/themes/basic/{layout.css,layout.js,googlefonts.css,favicon.svg,logo.svg}` from ABP 11.0.1 Basic Theme.
- Local front-end packages: Bootstrap 5.3.3, Font Awesome 6.5.2, jQuery 3.7.1, jQuery Validation/Unobtrusive, DataTables 1.13.8 (Bootstrap 5 integration).
- Layouts: `_Layout.cshtml` (Application), `_AccountLayout.cshtml` (Account), `_EmptyLayout.cshtml` (Empty).
- Components as partials: `_MainNavbar.cshtml`, `_PageAlerts.cshtml`.
- Branding/assets are served from `Content/` and wired in layouts exactly in the Basic Theme style.
