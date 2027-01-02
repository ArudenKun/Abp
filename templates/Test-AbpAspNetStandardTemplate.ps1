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
    $OutputPath = Join-Path ([System.IO.Path]::GetTempPath()) ("AbpStandardTemplateTests_" + [Guid]::NewGuid().ToString('N'))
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

function Assert-Contains {
    param([string]$Content, [string]$Pattern, [string]$Message)
    Assert-Condition ($Content -match $Pattern) $Message
}

$combinations = @(
    @{ Name = 'Acme.StandardBasicFa'; Theme = 'basic'; Icon = 'font-awesome' },
    @{ Name = 'Acme.StandardBasicBi'; Theme = 'basic'; Icon = 'bootstrap-icons' },
    @{ Name = 'Acme.StandardBasicBoth'; Theme = 'basic'; Icon = 'both' },
    @{ Name = 'Acme.StandardAdminFa'; Theme = 'adminlte'; Icon = 'font-awesome' },
    @{ Name = 'Acme.StandardAdminBi'; Theme = 'adminlte'; Icon = 'bootstrap-icons' },
    @{ Name = 'Acme.StandardAdminBoth'; Theme = 'adminlte'; Icon = 'both' }
)

$failures = New-Object 'System.Collections.Generic.List[string]'
$passed = 0
$node = Get-Command node -ErrorAction SilentlyContinue

try {
    foreach ($combination in $combinations) {
        $name = $combination.Name
        $theme = $combination.Theme
        $icon = $combination.Icon
        Write-Host "Checking $name (template=abp-aspnet-standard, theme=$theme, icons=$icon)..."

        try {
            & $generator -Name $name -Template 'abp-aspnet-standard' -OutputPath $OutputPath -UiTheme $theme -IconPack $icon -Force -NoBuild 2>&1 | Out-Null
            if ($LASTEXITCODE -ne 0) {
                throw "Generator exited with code $LASTEXITCODE."
            }

            $appRoot = Join-Path $OutputPath $name
            $safeName = ($name -split '\.')[-1]
            $srcRoot = Join-Path $appRoot 'src'
            $webRoot = Join-Path $srcRoot "$name.Web"

            foreach ($projectSuffix in @(
                'Domain.Shared', 'Domain', 'Application.Contracts', 'Application',
                'EntityFramework', 'HttpApi', 'HttpApi.Client', 'DbMigrator', 'Web'
            )) {
                Assert-PathExists (Join-Path $srcRoot "$name.$projectSuffix")
            }

            $projectFile = Get-Content (Join-Path $srcRoot "$name.Web\$name.Web.csproj") -Raw
            Assert-Contains $projectFile '<RootNamespace>' 'Generated Web project does not declare a root namespace.'

            Assert-PathExists (Join-Path $srcRoot "$name.Domain\${safeName}Consts.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Domain.Shared\MultiTenancy\MultiTenancyConsts.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Domain\Settings\${safeName}Settings.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Domain\Settings\${safeName}SettingDefinitionProvider.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Domain\${safeName}DataSeederContributor.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Domain.Shared\Authors\AuthorConsts.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Domain\Data\I${safeName}DbSchemaMigrator.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Domain\Data\${safeName}DbMigrationService.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Web\Controllers\TenantsController.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Web\Controllers\FeatureManagementController.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Web\Views\FeatureManagement\FeatureManagementModal.cshtml")
            Assert-PathExists (Join-Path $srcRoot "$name.Web\Views\FeatureManagement\FeatureManagementModal.cshtml.js")
            Assert-PathExists (Join-Path $srcRoot "$name.Web\Views\FeatureManagement\FeatureManagementSettings.cshtml.js")
            Assert-PathExists (Join-Path $srcRoot "$name.Web\Views\Tenants\Index.cshtml")
            Assert-PathExists (Join-Path $srcRoot "$name.Web\Views\Tenants\Index.cshtml.js")
            Assert-PathExists (Join-Path $srcRoot "$name.Web\Views\Tenants\CreateModal.cshtml")
            Assert-PathExists (Join-Path $srcRoot "$name.Web\Views\Tenants\EditModal.cshtml")
            Assert-Condition (-not (Test-Path (Join-Path $srcRoot "$name.Web\Views\Tenants\ConnectionStringModal.cshtml"))) 'Generated app still contains the non-modern tenant connection strings modal.'
            Assert-Condition (-not (Test-Path (Join-Path $srcRoot "$name.Web\Views\Tenants\ConnectionStringModal.cshtml.js"))) 'Generated app still contains the non-modern tenant connection strings modal script.'
            Assert-PathExists (Join-Path $srcRoot "$name.Domain\Identity\ChangeIdentityPasswordPolicySettingDefinitionProvider.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Application\${safeName}AppService.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.HttpApi\Controllers\${safeName}Controller.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.HttpApi\Models\Test\TestModel.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Web\HealthChecks\${safeName}DatabaseCheck.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.EntityFramework\EntityFramework\EntityFramework${safeName}DbSchemaMigrator.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.EntityFramework\EntityFramework\${safeName}DbContext.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.EntityFramework\EntityFramework\${safeName}EntityFrameworkModule.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.EntityFramework\EntityFramework\${safeName}EfCoreEntityExtensionMappings.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Application.Contracts\Permissions\${safeName}Permissions.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Application.Contracts\Permissions\${safeName}PermissionDefinitionProvider.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Web\${safeName}WebMappers.cs")
            Assert-PathExists (Join-Path $srcRoot "$name.Web\Menus\${safeName}Menus.cs")

            $permissions = Get-Content (Join-Path $srcRoot "$name.Application.Contracts\Permissions\${safeName}Permissions.cs") -Raw
            Assert-Contains $permissions "namespace $name\.Permissions;" 'Permissions are not in the standard Permissions namespace.'
            Assert-Contains $permissions 'class Books' 'Permissions do not define the standard Books permission group.'
            Assert-Contains $permissions 'class Authors' 'Permissions do not define the standard Authors permission group.'
            Assert-Contains $permissions 'GroupName \+ "\.Books"' 'Permissions do not define the standard Books default permission.'
            Assert-Contains $permissions 'GroupName \+ "\.Authors"' 'Permissions do not define the standard Authors default permission.'

            $bookDto = Get-Content (Join-Path $srcRoot "$name.Application.Contracts\Books\BookDtos.cs") -Raw
            Assert-Contains $bookDto 'ICrudAppService<' 'IBookAppService does not use the standard ICrudAppService contract.'
            Assert-Contains $bookDto 'AuditedEntityDto<Guid>' 'BookDto does not use the standard audited DTO base type.'
            Assert-Contains $bookDto 'Task<IRemoteStreamContent> GetListAsExcelFileAsync' 'IBookAppService does not return IRemoteStreamContent for Excel export.'

            $bookAppService = Get-Content (Join-Path $srcRoot "$name.Application\Books\BookAppService.cs") -Raw
            Assert-Contains $bookAppService 'IRepository<Book, Guid>' 'BookAppService does not use the standard generic repository.'
            Assert-Contains $bookAppService 'using TemplateApp\.Permissions;|using .*\.Permissions;' 'BookAppService does not import the standard Permissions namespace.'
            Assert-Contains $bookAppService 'new RemoteStreamContent\(' 'BookAppService does not return RemoteStreamContent for Excel export.'
            Assert-Contains $bookAppService '"Books\.xlsx"' 'BookAppService does not use the standard Books.xlsx download file name.'
            Assert-Condition (-not (Test-Path (Join-Path $srcRoot "$name.HttpApi\Controllers\ExcelDownloadControllers.cs"))) 'Generated app still contains the legacy ExcelDownloadController.'

            $bookEntity = Get-Content (Join-Path $srcRoot "$name.Domain\Books\Book.cs") -Raw
            Assert-Contains $bookEntity 'class Book : AuditedAggregateRoot<Guid>' 'Book entity does not use the standard audited aggregate root.'
            Assert-Condition ($bookEntity -notmatch 'IMultiTenant') 'Book entity should not implement IMultiTenant like the standard template.'
            $authorEntity = Get-Content (Join-Path $srcRoot "$name.Domain\Authors\Author.cs") -Raw
            Assert-Contains $authorEntity 'class Author : FullAuditedAggregateRoot<Guid>' 'Author entity does not use the standard full-audited aggregate root.'
            Assert-Condition ($authorEntity -notmatch 'IMultiTenant') 'Author entity should not implement IMultiTenant like the standard template.'

            $dbContext = Get-Content (Join-Path $srcRoot "$name.EntityFramework\EntityFramework\${safeName}DbContext.cs") -Raw
            Assert-Contains $dbContext 'DbTablePrefix \+ "Authors"' 'DbContext does not use Consts.DbTablePrefix for Authors.'
            Assert-Contains $dbContext 'DbTablePrefix \+ "Books"' 'DbContext does not use Consts.DbTablePrefix for Books.'
            Assert-Contains $dbContext 'HasColumnName\("ExtraProperties"\)' 'DbContext does not map the ExtraProperties column name.'
            Assert-Contains $dbContext 'HasName\("IX_AppBooks_AuthorId"\)' 'DbContext does not use the standard AppBooks AuthorId index name.'

            $alignMigration = Get-Content (Join-Path $srcRoot "$name.EntityFramework\Migrations\202701021307363_AlignStandardSchemaNames.cs") -Raw
            Assert-Contains $alignMigration 'newName: "AppAuthors"' 'Align migration does not rename Authors to AppAuthors.'
            Assert-Contains $alignMigration 'newName: "AppBooks"' 'Align migration does not rename Books to AppBooks.'
            Assert-Contains $alignMigration 'newName: "AbpSettingDefinitions"' 'Align migration does not rename setting definitions to AbpSettingDefinitions.'
            Assert-Contains $alignMigration 'newName: "ExtraProperties"' 'Align migration does not rename ExtraPropertiesJson to ExtraProperties.'
            Assert-PathExists (Join-Path $srcRoot "$name.EntityFramework\Migrations\202701021310198_AddAuditLogExcelFiles.cs")
            $alignParityMigration = Get-Content (Join-Path $srcRoot "$name.EntityFramework\Migrations\202701021345251_AlignStandardSchemaParity.cs") -Raw
            Assert-Contains $alignParityMigration 'AddColumn\("dbo\.AbpAuditLogs", "ExtraProperties"' 'Schema parity migration does not add the standard module ExtraProperties columns.'
            Assert-Contains $alignParityMigration 'AddColumn\("dbo\.AbpBackgroundJobs", "ConcurrencyStamp"' 'Schema parity migration does not add the standard BackgroundJobs ConcurrencyStamp column.'
            Assert-Contains $alignParityMigration 'FK_AbpUserRoles_AbpUsers_UserId' 'Schema parity migration does not align standard foreign keys.'
            Assert-Contains $alignParityMigration 'IX_AbpUsers_NormalizedUserName' 'Schema parity migration does not align standard index names.'
            Assert-Contains $alignParityMigration 'DropColumn\("dbo\.AbpUserRoles", "Id"\)' 'Schema parity migration does not remove the non-standard composite-key Id columns.'

            $domainSharedModule = Get-Content (Join-Path $srcRoot "$name.Domain.Shared\${safeName}DomainSharedModule.cs") -Raw
            Assert-Contains $domainSharedModule 'AbpAuditLoggingDomainSharedModule' 'DomainSharedModule does not depend on AbpAuditLoggingDomainSharedModule.'
            Assert-Contains $domainSharedModule 'AbpIdentityDomainSharedModule' 'DomainSharedModule does not depend on AbpIdentityDomainSharedModule.'
            Assert-Contains $domainSharedModule 'AbpPermissionManagementDomainSharedModule' 'DomainSharedModule does not depend on AbpPermissionManagementDomainSharedModule.'
            Assert-Contains $domainSharedModule 'AbpSettingManagementDomainSharedModule' 'DomainSharedModule does not depend on AbpSettingManagementDomainSharedModule.'
            Assert-Contains $domainSharedModule 'AbpTenantManagementDomainSharedModule' 'DomainSharedModule does not depend on AbpTenantManagementDomainSharedModule.'
            Assert-Contains $domainSharedModule 'AbpExceptionLocalizationOptions' 'DomainSharedModule does not configure exception localization.'
            Assert-Contains $domainSharedModule 'new LanguageInfo\("de-DE"' 'DomainSharedModule does not register standard CLI languages.'

            $domainModule = Get-Content (Join-Path $srcRoot "$name.Domain\${safeName}DomainModule.cs") -Raw
            Assert-Contains $domainModule 'AbpAspNetIdentityModule' 'DomainModule does not depend on AbpAspNetIdentityModule.'
            Assert-Contains $domainModule 'AbpAspNetPermissionManagementModule' 'DomainModule does not depend on AbpAspNetPermissionManagementModule.'
            Assert-Contains $domainModule 'AbpAspNetSettingManagementModule' 'DomainModule does not depend on AbpAspNetSettingManagementModule.'
            Assert-Contains $domainModule 'AbpAspNetAuditLoggingModule' 'DomainModule does not depend on AbpAspNetAuditLoggingModule.'
            Assert-Contains $domainModule 'AbpTenantManagementDomainModule' 'DomainModule does not depend on AbpTenantManagementDomainModule.'
            Assert-Contains $domainModule 'MultiTenancyConsts.IsEnabled' 'DomainModule does not configure multi-tenancy.'

            $migrationService = Get-Content (Join-Path $srcRoot "$name.Domain\Data\${safeName}DbMigrationService.cs") -Raw
            Assert-Contains $migrationService 'ITenantRepository' 'DbMigrationService does not load tenants for per-tenant migrations.'
            Assert-Contains $migrationService 'IdentityDataSeedContributor.AdminEmailPropertyName' 'DbMigrationService does not seed tenant admin email.'
            Assert-Contains $migrationService 'migratedDatabaseSchemas' 'DbMigrationService does not track migrated tenant databases.'
            $multiTenancyConsts = Get-Content (Join-Path $srcRoot "$name.Domain.Shared\MultiTenancy\MultiTenancyConsts.cs") -Raw
            Assert-Contains $multiTenancyConsts 'IsEnabled = true' 'Strict template should enable single-database multi-tenancy like the modern standard template.'

            $contractsModule = Get-Content (Join-Path $srcRoot "$name.Application.Contracts\${safeName}ApplicationContractsModule.cs") -Raw
            Assert-Contains $contractsModule 'AbpFeatureManagementApplicationContractsModule' 'ApplicationContractsModule does not depend on AbpFeatureManagementApplicationContractsModule.'
            Assert-Contains $contractsModule 'AbpIdentityApplicationContractsModule' 'ApplicationContractsModule does not depend on AbpIdentityApplicationContractsModule.'
            Assert-Contains $contractsModule 'AbpPermissionManagementApplicationContractsModule' 'ApplicationContractsModule does not depend on AbpPermissionManagementApplicationContractsModule.'
            Assert-Contains $contractsModule 'AbpTenantManagementApplicationContractsModule' 'ApplicationContractsModule does not depend on AbpTenantManagementApplicationContractsModule.'
            Assert-Contains $contractsModule 'DtoExtensions.Configure\(\)' 'ApplicationContractsModule does not configure DTO extensions.'

            $applicationModule = Get-Content (Join-Path $srcRoot "$name.Application\${safeName}ApplicationModule.cs") -Raw
            Assert-Contains $applicationModule 'AbpFeatureManagementApplicationModule' 'ApplicationModule does not depend on AbpFeatureManagementApplicationModule.'
            Assert-Contains $applicationModule 'AbpTenantManagementApplicationModule' 'ApplicationModule does not depend on AbpTenantManagementApplicationModule.'

            $efModule = Get-Content (Join-Path $srcRoot "$name.EntityFramework\EntityFramework\${safeName}EntityFrameworkModule.cs") -Raw
            Assert-Contains $efModule 'AddAbpDbContext<' 'EntityFrameworkModule does not register the DbContext.'
            Assert-Contains $efModule 'AddDefaultRepositories\(includeAllEntities: true\)' 'EntityFrameworkModule does not register default repositories.'
            Assert-Contains $efModule 'EfCoreEntityExtensionMappings.Configure\(\)' 'EntityFrameworkModule does not preconfigure extension mappings.'
            Assert-Contains $efModule 'EfSettingRepository<' 'EntityFrameworkModule does not register the setting repository.'
            Assert-Contains $efModule 'EfIdentityClaimTypeRepository<' 'EntityFrameworkModule does not register the claim type repository.'
            Assert-Contains $efModule 'EfOrganizationUnitRepository<' 'EntityFrameworkModule does not register the organization unit repository.'
            Assert-Contains $efModule 'EfIdentitySecurityLogRepository<' 'EntityFrameworkModule does not register the security log repository.'
            Assert-Contains $efModule 'EfIdentitySessionRepository<' 'EntityFrameworkModule does not register the session repository.'
            Assert-Contains $efModule 'EfTenantRepository<' 'EntityFrameworkModule does not register the tenant repository.'

            $httpApiModule = Get-Content (Join-Path $srcRoot "$name.HttpApi\${safeName}HttpApiModule.cs") -Raw
            Assert-Contains $httpApiModule 'ConfigureLocalization\(\)' 'HttpApiModule does not configure localization.'
            Assert-Contains $httpApiModule 'AbpUiResource' 'HttpApiModule does not inherit the standard AbpUiResource localization base type.'
            Assert-Contains $httpApiModule 'FeatureAppService' 'HttpApiModule does not register the feature conventional controller.'
            Assert-Contains $httpApiModule 'TenantAppService' 'HttpApiModule does not register the tenant conventional controller.'

            $httpApiClientModule = Get-Content (Join-Path $srcRoot "$name.HttpApi.Client\${safeName}HttpApiClientModule.cs") -Raw
            Assert-Contains $httpApiClientModule 'RemoteServiceName = "Default"' 'HttpApiClientModule does not define the standard remote service name.'
            Assert-Contains $httpApiClientModule 'AddHttpClientProxies' 'HttpApiClientModule does not register HTTP client proxies.'

            $webModule = Get-Content (Join-Path $webRoot "${safeName}WebModule.cs") -Raw
            Assert-Contains $webModule 'Configure<AbpBundlingOptions>' 'WebModule does not configure bundling.'
            Assert-Contains $webModule 'global-scripts.js' 'WebModule does not include the standard global-scripts.js bundle file.'
            Assert-Contains $webModule 'global-styles.css' 'WebModule does not include the standard global-styles.css bundle file.'
            Assert-Contains $webModule 'dev-login-helper.js' 'WebModule does not include the standard dev-login-helper.js bundle file.'
            Assert-Contains $webModule 'Configure<AbpThemingOptions>' 'WebModule does not configure UI themes.'

            $menuContributor = Get-Content (Join-Path $webRoot "Menus\${safeName}MenuContributor.cs") -Raw
            Assert-Contains $menuContributor 'AbpTenantManagement\.Tenants\.Create|TenantManagementPermissions\.Tenants\.Default' 'Menu contributor does not define the Tenants administration menu.'
            Assert-Contains $menuContributor 'MultiTenancyConsts\.IsEnabled' 'Menu contributor does not gate the Tenants menu on multi-tenancy.'
            $tenantsIndex = Get-Content (Join-Path $webRoot 'Views\Tenants\Index.cshtml') -Raw
            Assert-Contains $tenantsIndex 'TenantsTable' 'Tenants page does not include the standard TenantsTable.'
            Assert-Contains $tenantsIndex 'AbpTenantManagement\.Tenants\.Create' 'Tenants page does not check the create permission.'
            Assert-Contains $tenantsIndex 'FeatureManagementModal' 'Tenants page does not wire the feature management modal.'
            Assert-Condition ($tenantsIndex -notmatch 'connection-string-modal-url') 'Tenants page still wires the non-modern connection strings modal.'
            $tenantsScript = Get-Content (Join-Path $webRoot 'Views\Tenants\Index.cshtml.js') -Raw
            Assert-Contains $tenantsScript 'abp\.services\.app\.tenant' 'Tenants script does not use the tenant application service proxy.'
            Assert-Contains $tenantsScript 'AbpTenantManagement\.Tenants\.ManageFeatures' 'Tenants script does not gate feature management on ManageFeatures.'
            Assert-Contains $tenantsScript 'FeatureManagementModal' 'Tenants script does not open the feature management modal.'
            Assert-Condition ($tenantsScript -notmatch 'connectionStringModal|ManageConnectionStrings') 'Tenants script still exposes the non-modern tenant connection strings UI.'
            $tenantsController = Get-Content (Join-Path $webRoot 'Controllers\TenantsController.cs') -Raw
            Assert-Condition ($tenantsController -notmatch 'ConnectionStringModal') 'Tenants controller still exposes the non-modern connection strings modal.'

            $settingsIndex = Get-Content (Join-Path $webRoot 'Views\Settings\Index.cshtml') -Raw
            Assert-Contains $settingsIndex 'FeatureManagementSettings' 'Settings page does not render the feature management section.'
            Assert-Contains $settingsIndex 'ManageHostFeatures' 'Settings page does not render the host feature management button.'
            $featureModal = Get-Content (Join-Path $webRoot 'Views\FeatureManagement\FeatureManagementModal.cshtml') -Raw
            Assert-Contains $featureModal 'FeatureManagementForm' 'Feature management modal does not render its form.'
            Assert-Contains $featureModal 'ResetToDefaults' 'Feature management modal does not render the reset-to-default action.'
            $featureModalScript = Get-Content (Join-Path $webRoot 'Views\FeatureManagement\FeatureManagementModal.cshtml.js') -Raw
            Assert-Contains $featureModalScript 'abp\.services\.app\.feature' 'Feature management script does not use the feature application service proxy.'
            $featureSettingsScript = Get-Content (Join-Path $webRoot 'Views\FeatureManagement\FeatureManagementSettings.cshtml.js') -Raw
            Assert-Contains $featureSettingsScript 'ManageHostFeatures' 'Feature settings script does not open the host feature modal.'

            $seedContributor = Get-Content (Join-Path $srcRoot "$name.Domain\${safeName}DataSeederContributor.cs") -Raw
            Assert-Contains $seedContributor 'George Orwell' 'Data seeder contributor does not seed the standard George Orwell author.'
            Assert-Contains $seedContributor 'Douglas Adams' 'Data seeder contributor does not seed the standard Douglas Adams author.'
            Assert-Contains $seedContributor '"1984"' 'Data seeder contributor does not seed the standard 1984 book.'
            Assert-Condition ($seedContributor -notmatch 'IPermissionDataSeeder|SeedPermissionsAsync') 'Data seeder contributor duplicates the official permission data seeding.'
            $localization = Get-Content (Join-Path $srcRoot "$name.Domain.Shared\Localization\$safeName\en.json") -Raw
            Assert-Condition ($localization -notmatch 'Tenants:ConnectionString|Tenants:DefaultConnectionString|Tenants:RemoveConnectionString') 'Localization still exposes the non-modern tenant connection strings UI text.'

            Assert-PathExists (Join-Path $webRoot 'Views\Books\Index.cshtml.js')
            Assert-PathExists (Join-Path $webRoot 'Views\Authors\Index.cshtml.js')
            Assert-PathExists (Join-Path $webRoot 'wwwroot\global-scripts.js')
            Assert-PathExists (Join-Path $webRoot 'wwwroot\global-styles.css')
            Assert-PathExists (Join-Path $webRoot 'wwwroot\dev-login-helper.js')

            if ($node) {
                $jsFiles = Get-ChildItem -LiteralPath $webRoot -Recurse -File -Filter '*.js' |
                    Where-Object {
                        $_.FullName -notmatch '\\(node_modules|bin|obj|wwwroot\\libs|wwwroot\\abp)\\'
                    }
                foreach ($jsFile in $jsFiles) {
                    & $node.Source --check $jsFile.FullName | Out-Null
                    if ($LASTEXITCODE -ne 0) {
                        throw "JavaScript syntax check failed for $($jsFile.FullName)."
                    }
                }
            }

            $selectedThemeView = if ($theme -eq 'basic') { 'Basic' } else { 'AdminLte' }
            $unselectedThemeView = if ($theme -eq 'basic') { 'AdminLte' } else { 'Basic' }
            Assert-PathExists (Join-Path $webRoot "Views\Themes\$selectedThemeView")
            Assert-Condition (-not (Test-Path (Join-Path $webRoot "Views\Themes\$unselectedThemeView"))) "Unselected theme views remain for $name."

            if ($icon -eq 'font-awesome') {
                Assert-Condition (-not (Test-Path (Join-Path $webRoot 'wwwroot\libs\bootstrap-icons'))) "Bootstrap Icons lib remains for $name."
            } elseif ($icon -eq 'bootstrap-icons') {
                Assert-Condition (-not (Test-Path (Join-Path $webRoot 'wwwroot\libs\font-awesome'))) "Font Awesome lib remains for $name."
            }

            if ($Build) {
                $webProject = Get-ChildItem (Join-Path $srcRoot $name.Web) -Filter "$name.Web.csproj" | Select-Object -First 1
                & dotnet build $webProject.FullName -c Release --nologo -warnaserror | Out-Null
                if ($LASTEXITCODE -ne 0) {
                    throw "Build failed for $name."
                }

                $clientProject = Get-ChildItem (Join-Path $srcRoot $name.HttpApi.Client) -Filter "$name.HttpApi.Client.csproj" | Select-Object -First 1
                & dotnet build $clientProject.FullName -c Release --nologo -warnaserror | Out-Null
                if ($LASTEXITCODE -ne 0) {
                    throw "HttpApi.Client build failed for $name."
                }
            }

            Write-Host '  PASS'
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
Write-Host "Standard template checks passed: $passed/$($combinations.Count)"
if ($failures.Count -gt 0) {
    Write-Host 'Failures:' -ForegroundColor Red
    foreach ($failure in $failures) {
        Write-Host " - $failure" -ForegroundColor Red
    }
    exit 1
}
