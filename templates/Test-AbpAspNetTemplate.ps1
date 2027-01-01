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
            $webRoot = Join-Path (Join-Path $appRoot 'src') "$name.Web"
            $sharedViews = Join-Path $webRoot 'Views\Shared'
            $content = Join-Path $webRoot 'Content'

            Assert-PathExists $webRoot
            Assert-PathExists (Join-Path $appRoot '.gitignore')
            Assert-PathExists (Join-Path $webRoot 'Controllers\ErrorController.cs')
            Assert-PathExists (Join-Path $webRoot "Menus\$($name)MenuContributor.cs")
            Assert-PathExists (Join-Path $sharedViews 'Error.cshtml')
            Assert-PathExists (Join-Path $sharedViews 'NotFound.cshtml')
            Assert-PathExists (Join-Path $sharedViews '_PageAlerts.cshtml')
            Assert-PathMissing (Join-Path $appRoot '.template.config')
            $errorView = Get-Content (Join-Path $sharedViews 'Error.cshtml') -Raw
            $notFoundView = Get-Content (Join-Path $sharedViews 'NotFound.cshtml') -Raw
            $menuContributor = Get-Content (Join-Path $webRoot "Menus\$($name)MenuContributor.cs") -Raw
            Assert-Condition ($errorView -notmatch 'TemplatePrefix') "Error view still contains TemplatePrefix: $name"
            Assert-Condition ($notFoundView -notmatch 'TemplatePrefix') "NotFound view still contains TemplatePrefix: $name"
            Assert-Condition ($menuContributor -notmatch 'TemplatePrefix') "Menu contributor still contains TemplatePrefix: $name"
            Assert-Condition ($menuContributor -notmatch 'TemplateApp') "Menu contributor still contains TemplateApp: $name"
            Assert-PathMissing (Join-Path $webRoot 'Views\Shared\_Layout.Basic.cshtml')
            Assert-PathMissing (Join-Path $webRoot 'Views\Shared\_Layout.AdminLte.cshtml')
            Assert-PathMissing (Join-Path $webRoot 'Views\Shared\_IconStyles.Both.cshtml')

            $layout = Get-Content (Join-Path $sharedViews '_Layout.cshtml') -Raw
            Assert-Condition ($layout -notmatch 'IsAdminLte|HasFontAwesome|HasBootstrapIcons|NeedsFontAwesome') "Layout still contains runtime theme/icon conditionals: $name"
            Assert-PathExists (Join-Path $sharedViews '_IconStyles.cshtml')
            $iconStyles = Get-Content (Join-Path $sharedViews '_IconStyles.cshtml') -Raw

            $themeHelper = Get-ChildItem -LiteralPath $webRoot -Filter '*Theme.cs' -File | Select-Object -First 1
            Assert-Condition ($null -ne $themeHelper) "Theme helper was not found for $name"
            $helperText = Get-Content -LiteralPath $themeHelper.FullName -Raw
            Assert-Condition ($helperText -notmatch 'IsAdminLte|HasFontAwesome|HasBootstrapIcons|NeedsFontAwesome|UiTheme|IconPack') "Theme helper still contains unused branches: $name"

            $packageJson = Get-Content (Join-Path $webRoot 'package.json') -Raw
            $mapping = Get-Content (Join-Path $webRoot 'abp.resourcemapping.js') -Raw
            $lockfile = Get-Content (Join-Path $webRoot 'pnpm-lock.yaml') -Raw

            if ($theme -eq 'basic') {
                Assert-PathExists (Join-Path $content 'abp\themes\basic')
                Assert-PathMissing (Join-Path $content 'abp\themes\adminlte')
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
                Assert-Condition ($helperText -notmatch 'bi bi-') "Bootstrap Icons mapping remains in theme helper: $name"
                Assert-Condition ($packageJson -notmatch 'bootstrap-icons') "bootstrap-icons remains in package.json: $name"
                Assert-Condition ($mapping -notmatch 'bootstrap-icons') "bootstrap-icons remains in abp.resourcemapping.js: $name"
                Assert-Condition ($lockfile -notmatch "bootstrap-icons@|      bootstrap-icons:") "bootstrap-icons remains in pnpm-lock.yaml: $name"
            } elseif ($icon -eq 'bootstrap-icons') {
                Assert-PathExists (Join-Path $content 'libs\bootstrap-icons')
                Assert-PathMissing (Join-Path $content 'libs\font-awesome')
                Assert-PathExists $compatPath
                Assert-Condition ($iconStyles -notmatch 'font-awesome') "Font Awesome link remains in _IconStyles.cshtml: $name"
                Assert-Condition ($iconStyles -match 'bootstrap-icons-compat\.css') "Compatibility shim is not linked: $name"
                Assert-Condition ($helperText -notmatch 'fa fa-') "Font Awesome mapping remains in theme helper: $name"
                Assert-Condition ($packageJson -notmatch 'fontawesome|@abp/font-awesome') "Font Awesome dependency remains in package.json: $name"
                Assert-Condition ($mapping -notmatch 'font-awesome|@fortawesome') "Font Awesome mapping remains in abp.resourcemapping.js: $name"
                Assert-Condition ($lockfile -notmatch "fontawesome|@abp/font-awesome|font-awesome@") "Font Awesome entry remains in pnpm-lock.yaml: $name"
            } else {
                Assert-PathExists (Join-Path $content 'libs\font-awesome')
                Assert-PathExists (Join-Path $content 'libs\bootstrap-icons')
                Assert-PathMissing $compatPath
                Assert-Condition ($iconStyles -match 'font-awesome') "Font Awesome link missing: $name"
                Assert-Condition ($iconStyles -match 'bootstrap-icons') "Bootstrap Icons link missing: $name"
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
