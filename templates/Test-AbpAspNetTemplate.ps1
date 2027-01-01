param(
    [string]$OutputPath,
    [switch]$Build,
    [switch]$KeepOutput
)

$ErrorActionPreference = 'Stop'
$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$generator = Join-Path $scriptRoot 'New-AbpAspNetApp.ps1'
$cleanupRoot = $false

if (-not $OutputPath) {
    $OutputPath = Join-Path ([System.IO.Path]::GetTempPath()) ("AbpTemplateTests_" + [Guid]::NewGuid().ToString('N'))
    $cleanupRoot = $true
}

$OutputPath = [System.IO.Path]::GetFullPath($OutputPath)
if (-not (Test-Path -LiteralPath $OutputPath)) {
    New-Item -ItemType Directory -Force -Path $OutputPath | Out-Null
}

function Assert-Condition {
    param([bool]$Condition, [string]$Message)

    if (-not $Condition) {
        throw $Message
    }
}

function Assert-PathExists {
    param([string]$Path)
    Assert-Condition (Test-Path -LiteralPath $Path) "Expected path to exist: $Path"
}

function Assert-PathMissing {
    param([string]$Path)
    Assert-Condition (-not (Test-Path -LiteralPath $Path)) "Expected path to be removed: $Path"
}

$combinations = @(
    @{ Name = 'TemplateTestBasicFa'; Theme = 'basic'; Icon = 'font-awesome' },
    @{ Name = 'TemplateTestBasicBi'; Theme = 'basic'; Icon = 'bootstrap-icons' },
    @{ Name = 'TemplateTestBasicBoth'; Theme = 'basic'; Icon = 'both' },
    @{ Name = 'TemplateTestAdminFa'; Theme = 'adminlte'; Icon = 'font-awesome' },
    @{ Name = 'TemplateTestAdminBi'; Theme = 'adminlte'; Icon = 'bootstrap-icons' },
    @{ Name = 'TemplateTestAdminBoth'; Theme = 'adminlte'; Icon = 'both' }
)

$failures = New-Object 'System.Collections.Generic.List[string]'
$passed = 0

try {
    foreach ($combination in $combinations) {
        $name = $combination.Name
        $theme = $combination.Theme
        $icon = $combination.Icon
        Write-Host "Checking $name (theme=$theme, icons=$icon)..."

        try {
            & $generator -Name $name -OutputPath $OutputPath -UiTheme $theme -IconPack $icon -Force -NoBuild 2>&1 | Out-Null
            if ($LASTEXITCODE -ne 0) {
                throw "Generator exited with code $LASTEXITCODE."
            }

            $appRoot = Join-Path $OutputPath $name
            $safeName = $name.Replace('.', '')
            $webRoot = Join-Path (Join-Path $appRoot 'src') "$name.Web"
            $sharedViews = Join-Path $webRoot 'Views\Shared'
            $content = Join-Path $webRoot 'wwwroot'

            Assert-PathExists $webRoot
            Assert-PathExists $content
            Assert-PathMissing (Join-Path $webRoot 'Content')
            Assert-PathExists (Join-Path $appRoot '.gitignore')
            Assert-PathExists (Join-Path $webRoot 'Controllers\ErrorController.cs')
            Assert-PathExists (Join-Path $webRoot "Menus\$($name)MenuContributor.cs")
            Assert-PathExists (Join-Path $sharedViews 'Error.cshtml')
            Assert-PathExists (Join-Path $sharedViews 'NotFound.cshtml')
            Assert-PathExists (Join-Path $sharedViews '_PageAlerts.cshtml')
            Assert-PathMissing (Join-Path $appRoot '.template.config')
            $errorViewContent = Get-Content (Join-Path $sharedViews 'Error.cshtml') -Raw
            $notFoundViewContent = Get-Content (Join-Path $sharedViews 'NotFound.cshtml') -Raw
            $menuContributor = Get-Content (Join-Path $webRoot "Menus\$($name)MenuContributor.cs") -Raw
            Assert-Condition ($errorViewContent -notmatch 'TemplatePrefix') "Error view still contains TemplatePrefix: $name"
            Assert-Condition ($notFoundViewContent -notmatch 'TemplatePrefix') "NotFound view still contains TemplatePrefix: $name"
            Assert-Condition ($menuContributor -notmatch 'TemplatePrefix') "Menu contributor still contains TemplatePrefix: $name"
            Assert-Condition ($menuContributor -notmatch 'TemplateApp') "Menu contributor still contains TemplateApp: $name"
            Assert-PathMissing (Join-Path $webRoot 'Views\Shared\_Layout.Basic.cshtml')
            Assert-PathMissing (Join-Path $webRoot 'Views\Shared\_Layout.AdminLte.cshtml')
            Assert-PathMissing (Join-Path $webRoot 'Views\Shared\_IconStyles.Both.cshtml')
            Assert-PathMissing (Join-Path $webRoot 'Views\Shared\_Layout.cshtml')
            Assert-PathMissing (Join-Path $webRoot 'Views\Shared\_AccountLayout.cshtml')
            Assert-PathMissing (Join-Path $webRoot 'Views\Shared\_EmptyLayout.cshtml')

            $themeViewsName = if ($theme -eq 'basic') { 'Basic' } else { 'AdminLte' }
            $themeViews = Join-Path $webRoot "Views\Themes\$themeViewsName"
            Assert-PathExists $themeViews
            Assert-PathExists (Join-Path $themeViews 'Application.cshtml')
            Assert-PathExists (Join-Path $themeViews 'Account.cshtml')
            Assert-PathExists (Join-Path $themeViews 'Empty.cshtml')
            Assert-PathExists (Join-Path $themeViews 'Partials\UserMenu.cshtml')
            $viewStart = Get-Content (Join-Path $webRoot 'Views\_ViewStart.cshtml') -Raw
            Assert-Condition ($viewStart -match 'Html\.GetThemeLayout\(StandardLayouts\.Application\)') "ViewStart does not resolve the Application layout from the theme: $name"

            $layout = Get-Content (Join-Path $themeViews 'Application.cshtml') -Raw
            Assert-Condition ($layout -notmatch 'IsAdminLte|HasFontAwesome|HasBootstrapIcons|NeedsFontAwesome') "Layout still contains runtime theme/icon conditionals: $name"
            Assert-Condition ($layout -match 'Html\.AbpStyleBundle') "Layout does not use the style bundle helper: $name"
            Assert-Condition ($layout -match 'Html\.AbpScriptBundle\(StandardBundles\.Scripts\.Global\)') "Layout does not use the global script bundle helper: $name"
            Assert-Condition ($layout -match 'Html\.AbpLayoutHook\(LayoutHooks\.Head\.First') "Layout does not render layout hooks: $name"
            Assert-Condition ($layout -match 'Html\.AbpWidgetStyles\(\)') "Layout does not render widget styles: $name"
            Assert-Condition ($layout -match 'Html\.AbpWidgetScripts\(\)') "Layout does not render widget scripts: $name"
            Assert-Condition ($layout -match 'Html\.GetBranding\(\)') "Layout does not use branding: $name"
            Assert-Condition ($layout -notmatch '<link[^>]*rel="stylesheet"') "Layout still contains raw stylesheet links: $name"
            Assert-Condition ($layout -notmatch '~/Content/') "Layout still references the legacy Content folder: $name"
            Assert-PathExists (Join-Path $sharedViews '_IconStyles.cshtml')
            $iconStyles = Get-Content (Join-Path $sharedViews '_IconStyles.cshtml') -Raw
            Assert-Condition ($iconStyles -match 'Html\.AbpStyle\(') "Icon stylesheet partial does not use the bundling helper: $name"

            $accountLayout = Get-Content (Join-Path $themeViews 'Account.cshtml') -Raw
            $emptyLayout = Get-Content (Join-Path $themeViews 'Empty.cshtml') -Raw
            Assert-Condition ($accountLayout -match 'Html\.AbpStyleBundle\("AccountStyles"\)') "Account layout does not use AccountStyles: $name"
            Assert-Condition ($emptyLayout -match 'Html\.AbpStyleBundle\("EmptyStyles"\)') "Empty layout does not use EmptyStyles: $name"

            $webModuleFile = Get-ChildItem -LiteralPath $webRoot -Filter '*WebModule.cs' -File | Select-Object -First 1
            Assert-Condition ($null -ne $webModuleFile) "Web module was not found for $name"
            $webModule = Get-Content -LiteralPath $webModuleFile.FullName -Raw
            Assert-Condition ($webModule -match 'Configure<AbpBundlingOptions>') "Web module does not configure bundling: $name"
            Assert-Condition ($webModule -match 'ScriptBundles\.Add\(StandardBundles\.Scripts\.Global') "Global script bundle is not configured: $name"
            Assert-Condition ($webModule -match 'StyleBundles\.Add\(StandardBundles\.Styles\.Global') "Global style bundle is not configured: $name"
            Assert-Condition ($webModule -match 'ExistingFilesBundleContributor') "Template bundle configuration does not skip pruned files: $name"
            Assert-Condition ($webModule -match 'Configure<AbpThemingOptions>') "Web module does not configure UI themes: $name"
            Assert-Condition ($webModule -match "DefaultThemeName\s*=\s*`"$theme`"") "Web module does not select the generated UI theme: $name"
            $unselectedThemeClass = if ($theme -eq 'basic') { 'AdminLteTheme' } else { 'BasicTheme' }
            $selectedThemeClass = if ($theme -eq 'basic') { 'BasicTheme' } else { 'AdminLteTheme' }
            Assert-Condition ($webModule -match "AddTheme\(new $selectedThemeClass\(\)\)") "Web module does not register the generated UI theme: $name"
            Assert-Condition ($webModule -notmatch "AddTheme\(new $unselectedThemeClass\(\)\)") "Web module still registers the unselected UI theme: $name"
            Assert-Condition ($webModule -match 'IBrandingProvider') "Web module does not register the branding provider: $name"
            Assert-Condition ($webModule -match 'Configure<AbpToolbarOptions>') "Web module does not configure toolbars: $name"
            $brandingProviderFile = Get-ChildItem -LiteralPath $webRoot -Filter '*BrandingProvider.cs' -File | Select-Object -First 1
            Assert-Condition ($null -ne $brandingProviderFile) "Branding provider was not found for $name"
            $brandingProvider = Get-Content -LiteralPath $brandingProviderFile.FullName -Raw
            Assert-Condition ($brandingProvider -notmatch 'TemplatePrefix') "Branding provider still contains TemplatePrefix: $name"
            $toolbarContributorFile = Get-ChildItem -LiteralPath (Join-Path $webRoot 'Menus') -Filter '*ToolbarContributor.cs' -File | Select-Object -First 1
            Assert-Condition ($null -ne $toolbarContributorFile) "Toolbar contributor was not found for $name"
            $toolbarContributor = Get-Content -LiteralPath $toolbarContributorFile.FullName -Raw
            Assert-Condition ($toolbarContributor -notmatch 'TemplatePrefix') "Toolbar contributor still contains TemplatePrefix: $name"
            Assert-Condition ($toolbarContributor -match "Views/Themes/$theme/Partials/UserMenu\.cshtml") "Toolbar contributor does not render the generated theme user menu: $name"
            $toolbarHost = if ($theme -eq 'basic') {
                Get-Content (Join-Path $sharedViews '_MainNavbar.cshtml') -Raw
            } else {
                Get-Content (Join-Path $sharedViews '_AdminLteHeader.cshtml') -Raw
            }
            Assert-Condition ($toolbarHost -match 'Html\.AbpToolbar\(StandardToolbars\.Main\)') "Navigation does not render the main toolbar: $name"
            $widgetFile = Get-ChildItem -LiteralPath (Join-Path $webRoot 'Widgets') -Filter '*HomeWidget.cs' -File -ErrorAction SilentlyContinue | Select-Object -First 1
            Assert-Condition ($null -ne $widgetFile) "Home widget was not found for $name"
            $widgetSource = Get-Content -LiteralPath $widgetFile.FullName -Raw
            Assert-Condition ($widgetSource -notmatch 'TemplatePrefix') "Home widget still contains TemplatePrefix: $name"
            Assert-Condition ($widgetSource -match ':\s*AbpWidget') "Home widget does not derive from AbpWidget: $name"
            Assert-Condition ($widgetSource -match 'RenderPartial\(') "Home widget does not render its partial view: $name"
            Assert-PathExists (Join-Path $webRoot "Views\Shared\Components\$($safeName)HomeWidget\Default.cshtml")
            Assert-PathExists (Join-Path $webRoot 'wwwroot\css\template-home-widget.css')
            Assert-PathExists (Join-Path $webRoot 'wwwroot\abp\widgets\template-home-widget.js')
            $widgetJs = Get-Content (Join-Path $webRoot 'wwwroot\abp\widgets\template-home-widget.js') -Raw
            Assert-Condition ($widgetJs -notmatch 'TemplatePrefix') "Home widget script still contains TemplatePrefix: $name"
            Assert-Condition ($widgetJs -match "abp\.widgets\.$($safeName)Home\s*=") "Home widget script does not register the generated widget: $name"
            $homeView = Get-Content (Join-Path $webRoot 'Views\Home\Index.cshtml') -Raw
            Assert-Condition ($homeView -match 'RenderWidget<') "Home view does not render the generated widget: $name"

            $webConfigPath = Join-Path $webRoot 'Web.config'
            $webConfig = Get-Content $webConfigPath -Raw
            Assert-Condition ($webConfig -match 'AbpBundleHandler') "Bundle HTTP handler is not registered for IIS: $name"
            Assert-Condition ($webConfig -match 'AbpVirtualThemesHandler') "Virtual themes HTTP handler is not registered for IIS: $name"
            Assert-Condition ($webConfig -match 'AbpStaticCssHandler' -and $webConfig -match 'AbpStaticJsHandler') "Root web-root static HTTP handlers are not registered for IIS: $name"
            $viewsConfig = Get-Content (Join-Path $webRoot 'Views\Web.config') -Raw
            Assert-Condition ($viewsConfig -match 'Volo\.Abp\.AspNet\.Mvc\.UI\.Bundling') "Views Web.config is missing the bundling namespace: $name"
            Assert-Condition ($viewsConfig -match 'AbpVirtualFilesHttpHandler') "Views Web.config does not serve virtual view scripts/styles: $name"
            $startup = Get-Content (Join-Path $webRoot 'Startup.cs') -Raw
            Assert-Condition ($startup -match 'UseAbpVirtualFiles\(\)') "Startup does not register the virtual files middleware: $name"
            Assert-Condition ($homeView -match 'Html\.Partial\("~/Views/Shared/Components/ModuleInfo/Default\.cshtml"\)') "Home view does not render the embedded module partial: $name"
            Assert-Condition ($homeView -match '~/abp/modules/TemplateModule/module-ui\.css' -and $homeView -match '~/abp/modules/TemplateModule/module-ui\.js') "Home view does not load embedded module assets from the web root: $name"
            $domainSharedRoot = Join-Path (Join-Path $appRoot 'src') "$name.Domain.Shared"
            Assert-PathExists (Join-Path $domainSharedRoot 'Views\Shared\Components\ModuleInfo\Default.cshtml')
            Assert-PathExists (Join-Path $domainSharedRoot 'wwwroot\abp\modules\TemplateModule\module-ui.css')
            Assert-PathExists (Join-Path $domainSharedRoot 'wwwroot\abp\modules\TemplateModule\module-ui.js')
            $domainSharedProject = Get-ChildItem -LiteralPath (Join-Path $appRoot 'src') -Recurse -Filter "$name.Domain.Shared.csproj" | Select-Object -First 1
            Assert-Condition ($null -ne $domainSharedProject) "Domain.Shared project was not found for $name"
            $domainSharedProjectText = Get-Content -LiteralPath $domainSharedProject.FullName -Raw
            Assert-Condition ($domainSharedProjectText -match 'EmbeddedResource Include="Views') "Domain.Shared does not embed module views: $name"
            Assert-Condition ($domainSharedProjectText -match 'EmbeddedResource Include="wwwroot') "Domain.Shared does not embed module web-root content: $name"

            $usersIndex = Get-Content (Join-Path $webRoot 'Views\Users\Index.cshtml') -Raw
            Assert-Condition ($usersIndex -match 'Url\.AbpScriptUrl' -and $usersIndex -match 'Html\.AbpScript') "Page/modal scripts do not use the bundling helpers: $name"
            $booksIndex = Get-Content (Join-Path $webRoot 'Views\Books\Index.cshtml') -Raw
            Assert-Condition ($booksIndex -match 'Html\.AbpScript') "Page script does not use the bundling helper: $name"

            $themeHelper = Get-ChildItem -LiteralPath $webRoot -Filter '*Theme.cs' -File | Select-Object -First 1
            Assert-Condition ($null -eq $themeHelper) "Custom theme helper was not removed for $name"
            Assert-Condition ($menuContributor -notmatch '\.Icon\("') "Menu contributor still uses a custom icon helper: $name"
            Assert-Condition ($booksIndex -notmatch '\.Icon\("') "View still uses a custom icon helper: $name"
            Assert-Condition ($booksIndex -match 'fa fa-download' -or $booksIndex -match 'bi bi-download') "View is missing direct official icon classes: $name"

            $packageJson = Get-Content (Join-Path $webRoot 'package.json') -Raw
            $mapping = Get-Content (Join-Path $webRoot 'abp.resourcemapping.js') -Raw
            $lockfile = Get-Content (Join-Path $webRoot 'pnpm-lock.yaml') -Raw
            Assert-PathExists (Join-Path $content 'libs\lodash\lodash.min.js')
            Assert-Condition ($packageJson -match '"lodash"') "lodash missing from package.json: $name"
            Assert-Condition ($mapping -match 'lodash') "lodash missing from abp.resourcemapping.js: $name"
            Assert-Condition ($mapping -match '@wwwroot') "abp.resourcemapping.js does not target wwwroot: $name"
            Assert-Condition ($lockfile -match 'lodash@') "lodash missing from pnpm-lock.yaml: $name"

            if ($theme -eq 'basic') {
                Assert-PathExists (Join-Path $content 'abp\themes\basic')
                Assert-PathMissing (Join-Path $content 'abp\themes\adminlte')
                Assert-PathMissing (Join-Path $webRoot 'Views\Themes\AdminLte')
                Assert-PathMissing (Join-Path $content 'libs\admin-lte')
                Assert-PathExists (Join-Path $sharedViews '_MainNavbar.cshtml')
                Assert-PathMissing (Join-Path $sharedViews '_AdminLteHeader.cshtml')
                Assert-PathMissing (Join-Path $sharedViews '_AdminLteMenuItem.cshtml')
                Assert-PathMissing (Join-Path $sharedViews '_AdminLteSidebar.cshtml')
                Assert-PathMissing (Join-Path $sharedViews '_AdminLteColorMode.cshtml')
                Assert-Condition ($packageJson -notmatch '"admin-lte"') "admin-lte remains in package.json: $name"
                Assert-Condition ($mapping -notmatch 'admin-lte') "admin-lte remains in abp.resourcemapping.js: $name"
                Assert-Condition ($lockfile -notmatch "admin-lte@|      '?admin-lte'?:") "admin-lte remains in pnpm-lock.yaml: $name"
            } else {
                Assert-PathExists (Join-Path $content 'abp\themes\adminlte')
                Assert-PathExists (Join-Path $content 'libs\admin-lte')
                Assert-PathMissing (Join-Path $content 'abp\themes\basic')
                Assert-PathMissing (Join-Path $webRoot 'Views\Themes\Basic')
                Assert-PathMissing (Join-Path $sharedViews '_MainNavbar.cshtml')
                Assert-PathExists (Join-Path $sharedViews '_AdminLteHeader.cshtml')
                Assert-PathExists (Join-Path $sharedViews '_AdminLteMenuItem.cshtml')
                Assert-PathExists (Join-Path $sharedViews '_AdminLteSidebar.cshtml')
                Assert-PathExists (Join-Path $sharedViews '_AdminLteColorMode.cshtml')
            }

            $compatPath = Join-Path $content 'css\bootstrap-icons-compat.css'
            if ($icon -eq 'font-awesome') {
                Assert-PathExists (Join-Path $content 'libs\font-awesome')
                Assert-PathMissing (Join-Path $content 'libs\bootstrap-icons')
                Assert-PathMissing $compatPath
                Assert-Condition ($iconStyles -notmatch 'bootstrap-icons') "Bootstrap Icons link remains in _IconStyles.cshtml: $name"
                Assert-Condition ($menuContributor -notmatch 'bi bi-') "Bootstrap Icons classes remain in menu markup: $name"
                Assert-Condition ($booksIndex -notmatch 'bi bi-') "Bootstrap Icons classes remain in view markup: $name"
                Assert-Condition ($menuContributor -match 'fa fa-home') "Font Awesome classes missing from menu markup: $name"
                Assert-Condition ($booksIndex -match 'fa fa-download') "Font Awesome classes missing from view markup: $name"
                Assert-Condition ($packageJson -notmatch 'bootstrap-icons') "bootstrap-icons remains in package.json: $name"
                Assert-Condition ($mapping -notmatch 'bootstrap-icons') "bootstrap-icons remains in abp.resourcemapping.js: $name"
                Assert-Condition ($lockfile -notmatch "bootstrap-icons@|      bootstrap-icons:") "bootstrap-icons remains in pnpm-lock.yaml: $name"
            } elseif ($icon -eq 'bootstrap-icons') {
                Assert-PathExists (Join-Path $content 'libs\bootstrap-icons')
                Assert-PathMissing (Join-Path $content 'libs\font-awesome')
                Assert-PathExists $compatPath
                Assert-Condition ($iconStyles -notmatch 'font-awesome') "Font Awesome link remains in _IconStyles.cshtml: $name"
                Assert-Condition ($iconStyles -match 'bootstrap-icons-compat\.css') "Compatibility shim is not linked: $name"
                Assert-Condition ($menuContributor -notmatch 'fa fa-') "Font Awesome classes remain in menu markup: $name"
                Assert-Condition ($booksIndex -notmatch 'fa fa-') "Font Awesome classes remain in view markup: $name"
                Assert-Condition ($menuContributor -match 'bi bi-house-door-fill') "Bootstrap Icons classes missing from menu markup: $name"
                Assert-Condition ($booksIndex -match 'bi bi-download') "Bootstrap Icons classes missing from view markup: $name"
                Assert-Condition ($packageJson -notmatch 'fontawesome|@abp/font-awesome') "Font Awesome dependency remains in package.json: $name"
                Assert-Condition ($mapping -notmatch 'font-awesome|@fortawesome') "Font Awesome mapping remains in abp.resourcemapping.js: $name"
                Assert-Condition ($lockfile -notmatch "fontawesome|@abp/font-awesome|font-awesome@") "Font Awesome entry remains in pnpm-lock.yaml: $name"
            } else {
                Assert-PathExists (Join-Path $content 'libs\font-awesome')
                Assert-PathExists (Join-Path $content 'libs\bootstrap-icons')
                Assert-PathMissing $compatPath
                Assert-Condition ($iconStyles -match 'font-awesome') "Font Awesome link missing: $name"
                Assert-Condition ($iconStyles -match 'bootstrap-icons') "Bootstrap Icons link missing: $name"
                Assert-Condition ($menuContributor -match 'fa fa-home') "Font Awesome classes missing from menu markup: $name"
                Assert-Condition ($booksIndex -match 'fa fa-download') "Font Awesome classes missing from view markup: $name"
            }

            if ($Build) {
                $webProject = Get-ChildItem (Join-Path $appRoot 'src') -Recurse -Filter "$name.Web.csproj" | Select-Object -First 1
                Assert-Condition ($null -ne $webProject) "Web project was not found for $name"
                & dotnet build $webProject.FullName -c Release --nologo -warnaserror | Out-Null
                if ($LASTEXITCODE -ne 0) {
                    throw "Build failed for $name."
                }
            }

            Write-Host "  PASS"
            $passed++
        } catch {
            $failures.Add("$name`: $($_.Exception.Message)")
            Write-Host "  FAIL: $($_.Exception.Message)" -ForegroundColor Red
        }
    }
} finally {
    if ($cleanupRoot -and -not $KeepOutput -and (Test-Path -LiteralPath $OutputPath)) {
        Remove-Item -LiteralPath $OutputPath -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Write-Host ''
Write-Host "Template checks passed: $passed/$($combinations.Count)"
if ($failures.Count -gt 0) {
    Write-Host 'Failures:' -ForegroundColor Red
    foreach ($failure in $failures) {
        Write-Host " - $failure" -ForegroundColor Red
    }
    exit 1
}
