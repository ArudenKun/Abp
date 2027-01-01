param(
    [Parameter(Mandatory = $true)]
    [string]$Name,

    [string]$OutputPath,

    [ValidateSet('basic', 'adminlte')]
    [string]$UiTheme = 'basic',

    [ValidateSet('font-awesome', 'bootstrap-icons', 'both')]
    [string]$IconPack = 'font-awesome',

    [switch]$CopyFramework,

    [switch]$NoBuild,

    [switch]$Force
)

$ErrorActionPreference = 'Stop'

function Save-SolutionXml {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Path,

        [Parameter(Mandatory = $true)]
        [System.Xml.XmlDocument]$Document
    )

    $settings = New-Object System.Xml.XmlWriterSettings
    $settings.OmitXmlDeclaration = $true
    $settings.Indent = $true
    $settings.NewLineChars = "`n"
    $settings.Encoding = New-Object System.Text.UTF8Encoding($false)
    $writer = [System.Xml.XmlWriter]::Create($Path, $settings)
    try {
        $Document.Save($writer)
    } finally {
        $writer.Dispose()
    }

    $content = [System.IO.File]::ReadAllText($Path)
    if (-not $content.EndsWith("`n")) {
        [System.IO.File]::AppendAllText($Path, "`n", (New-Object System.Text.UTF8Encoding($false)))
    }
}

function Copy-ProjectDirectory {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Source,

        [Parameter(Mandatory = $true)]
        [string]$Destination
    )

    $excludedDirectories = @('bin', 'obj', '.vs', 'node_modules')
    $sourceFull = [System.IO.Path]::GetFullPath($Source).TrimEnd('\', '/')
    $destinationFull = [System.IO.Path]::GetFullPath($Destination)

    $stack = New-Object 'System.Collections.Generic.Stack[string]'
    $stack.Push($sourceFull)

    while ($stack.Count -gt 0) {
        $currentDirectory = $stack.Pop()
        $relativeDirectory = $currentDirectory.Substring($sourceFull.Length).TrimStart('\', '/')
        $targetDirectory = if ($relativeDirectory) {
            Join-Path $destinationFull $relativeDirectory
        } else {
            $destinationFull
        }

        New-Item -ItemType Directory -Force -Path $targetDirectory | Out-Null

        foreach ($file in [System.IO.Directory]::GetFiles($currentDirectory)) {
            $fileName = [System.IO.Path]::GetFileName($file)
            Copy-Item -LiteralPath $file -Destination (Join-Path $targetDirectory $fileName) -Force
        }

        foreach ($subdirectory in [System.IO.Directory]::GetDirectories($currentDirectory)) {
            $directoryName = [System.IO.Path]::GetFileName($subdirectory)
            if ($excludedDirectories -contains $directoryName) {
                continue
            }

            $stack.Push($subdirectory)
        }
    }
}

function Remove-GeneratedPath {
    param([Parameter(Mandatory = $true)][string]$Path)

    if (Test-Path -LiteralPath $Path) {
        Remove-Item -LiteralPath $Path -Recurse -Force
    }
}

function Remove-GeneratedLinesMatching {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [string[]]$Patterns = @()
    )

    if ($Patterns.Count -eq 0 -or -not (Test-Path -LiteralPath $Path)) {
        return
    }

    $kept = New-Object 'System.Collections.Generic.List[string]'
    foreach ($line in [System.IO.File]::ReadAllLines($Path)) {
        $drop = $false
        foreach ($pattern in $Patterns) {
            if ($line -match $pattern) {
                $drop = $true
                break
            }
        }

        if (-not $drop) {
            $kept.Add($line)
        }
    }

    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($Path, (($kept -join "`n") + "`n"), $utf8NoBom)
}

function Remove-JsonDependencies {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [string[]]$Dependencies = @()
    )

    if ($Dependencies.Count -eq 0 -or -not (Test-Path -LiteralPath $Path)) {
        return
    }

    $json = [System.IO.File]::ReadAllText($Path) | ConvertFrom-Json
    if ($null -eq $json.dependencies) {
        return
    }

    foreach ($dependency in $Dependencies) {
        $property = $json.dependencies.PSObject.Properties[$dependency]
        if ($null -ne $property) {
            $json.dependencies.PSObject.Properties.Remove($dependency)
        }
    }

    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText(
        $Path,
        (($json | ConvertTo-Json -Depth 20) + "`n"),
        $utf8NoBom
    )
}

function Remove-LockfileImporterDependency {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][string]$DependencyName
    )

    if (-not (Test-Path -LiteralPath $Path)) {
        return
    }

    $escapedName = [regex]::Escape($DependencyName)
    $kept = New-Object 'System.Collections.Generic.List[string]'
    $lines = [System.IO.File]::ReadAllLines($Path)

    for ($i = 0; $i -lt $lines.Length; $i++) {
        $line = $lines[$i]
        if ($line -match "^      '?$escapedName'?:\s*$") {
            $i++
            while ($i -lt $lines.Length -and $lines[$i] -match '^        ') {
                $i++
            }
            $i--
            continue
        }

        $kept.Add($line)
    }

    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($Path, (($kept -join "`n") + "`n"), $utf8NoBom)
}

function Remove-LockfilePackageEntries {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][string]$PackageName
    )

    if (-not (Test-Path -LiteralPath $Path)) {
        return
    }

    $escapedName = [regex]::Escape($PackageName)
    $kept = New-Object 'System.Collections.Generic.List[string]'
    $lines = [System.IO.File]::ReadAllLines($Path)

    for ($i = 0; $i -lt $lines.Length; $i++) {
        $line = $lines[$i]
        if ($line -match "^  '?$escapedName@") {
            $i++
            while ($i -lt $lines.Length -and ($lines[$i] -match '^    ' -or $lines[$i] -eq '')) {
                $i++
            }
            $i--
            continue
        }

        $kept.Add($line)
    }

    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($Path, (($kept -join "`n") + "`n"), $utf8NoBom)
}

function Update-GeneratedIconClasses {
    param(
        [Parameter(Mandatory = $true)][string]$OutputPath,
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][string]$SafeName,
        [Parameter(Mandatory = $true)][string]$IconPack
    )

    $webProjectDirectory = Join-Path (Join-Path $OutputPath 'src') "$Name.Web"
    $themeHelperPath = Join-Path $webProjectDirectory (($SafeName) + 'Theme.cs')
    if (-not (Test-Path -LiteralPath $themeHelperPath)) {
        throw "Generated theme helper was not found at '$themeHelperPath'."
    }

    $existing = [System.IO.File]::ReadAllText($themeHelperPath)
    $classMatch = [regex]::Match($existing, 'public\s+static\s+class\s+(\w+)')
    if (-not $classMatch.Success) {
        throw "Could not detect the theme helper class in '$themeHelperPath'."
    }

    $fontAwesomeIcons = [ordered]@{
        plus = 'fa fa-plus'
        edit = 'fa fa-edit'
        trash = 'fa fa-trash'
        users = 'fa fa-users'
        userTag = 'fa fa-user-tag'
        key = 'fa fa-key'
        book = 'fa fa-book'
        signIn = 'fa fa-sign-in-alt'
        signOut = 'fa fa-sign-out-alt'
        home = 'fa fa-home'
        save = 'fa fa-save'
        gauge = 'fa fa-gauge'
        upload = 'fa fa-upload'
        download = 'fa fa-download'
        bell = 'fa fa-bell'
        paperPlane = 'fa fa-paper-plane'
        check = 'fa fa-check'
        externalLink = 'fa fa-arrow-up-right-from-square'
        chevronRight = 'fa fa-chevron-right'
        menu = 'fa fa-bars'
        user = 'fa fa-user-circle'
        cloud = 'fa fa-cloud-arrow-up'
        folder = 'fa fa-folder-open'
        broadcast = 'fa fa-broadcast-tower'
        bolt = 'fa fa-bolt'
    }
    $bootstrapIcons = [ordered]@{
        plus = 'bi bi-plus-lg'
        edit = 'bi bi-pencil-square'
        trash = 'bi bi-trash'
        users = 'bi bi-people-fill'
        userTag = 'bi bi-person-badge'
        key = 'bi bi-key-fill'
        book = 'bi bi-book'
        signIn = 'bi bi-box-arrow-in-right'
        signOut = 'bi bi-box-arrow-right'
        home = 'bi bi-house-door-fill'
        save = 'bi bi-save'
        gauge = 'bi bi-speedometer2'
        upload = 'bi bi-upload'
        download = 'bi bi-download'
        bell = 'bi bi-bell-fill'
        paperPlane = 'bi bi-send'
        check = 'bi bi-check'
        externalLink = 'bi bi-box-arrow-up-right'
        chevronRight = 'bi bi-chevron-right'
        menu = 'bi bi-list'
        user = 'bi bi-person-circle'
        cloud = 'bi bi-cloud-arrow-up'
        folder = 'bi bi-folder2-open'
        broadcast = 'bi bi-broadcast'
        bolt = 'bi bi-lightning-charge-fill'
    }

    # For "both", Font Awesome remains the primary class used by views (matching previous behavior).
    $selectedIcons = if ($IconPack -eq 'bootstrap-icons') { $bootstrapIcons } else { $fontAwesomeIcons }
    $className = $classMatch.Groups[1].Value
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    $iconPattern = [regex]::Escape($className) + '\.Icon\("([^"]+)"\)'
    $sourceFiles = Get-ChildItem -LiteralPath $webProjectDirectory -Recurse -File | Where-Object {
        $_.FullName -notmatch '\\(bin|obj)\\' -and
        $_.FullName -ne $themeHelperPath -and
        ($_.Extension -eq '.cshtml' -or $_.Extension -eq '.cs')
    }

    foreach ($sourceFile in $sourceFiles) {
        $content = [System.IO.File]::ReadAllText($sourceFile.FullName)
        $before = $content
        if ($sourceFile.Extension -eq '.cshtml') {
            $content = [regex]::Replace($content, '@\(' + $iconPattern + '\)', {
                param($match)
                $icon = $selectedIcons[$match.Groups[1].Value]
                if ($null -eq $icon) { throw "Unknown icon key '$($match.Groups[1].Value)'." }
                return $icon
            })
            $content = [regex]::Replace($content, '@' + $iconPattern, {
                param($match)
                $icon = $selectedIcons[$match.Groups[1].Value]
                if ($null -eq $icon) { throw "Unknown icon key '$($match.Groups[1].Value)'." }
                return $icon
            })
        } else {
            $content = [regex]::Replace($content, $iconPattern, {
                param($match)
                $icon = $selectedIcons[$match.Groups[1].Value]
                if ($null -eq $icon) { throw "Unknown icon key '$($match.Groups[1].Value)'." }
                return '"' + $icon + '"'
            })
        }

        if ($content -ne $before) {
            [System.IO.File]::WriteAllText($sourceFile.FullName, $content, $utf8NoBom)
        }
    }

    Remove-Item -LiteralPath $themeHelperPath -Force

    $remainingReferences = Get-ChildItem -LiteralPath $webProjectDirectory -Recurse -File | Where-Object {
        $_.FullName -notmatch '\\(bin|obj)\\'
    } | Select-String -Pattern ([regex]::Escape($className)) -List
    if ($remainingReferences) {
        throw "Generated files still reference the removed theme helper '$className': $($remainingReferences.Path -join ', ')"
    }
}

function Update-GeneratedTemplateSelections {
    param(
        [Parameter(Mandatory = $true)][string]$OutputPath,
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][string]$SafeName,
        [Parameter(Mandatory = $true)][string]$UiTheme,
        [Parameter(Mandatory = $true)][string]$IconPack
    )

    $webProjectDirectory = Join-Path (Join-Path $OutputPath 'src') "$Name.Web"
    if (-not (Test-Path -LiteralPath $webProjectDirectory)) {
        throw "Generated web project directory was not found at '$webProjectDirectory'."
    }

    $contentDirectory = Join-Path $webProjectDirectory 'Content'
    $themeDirectory = Join-Path $contentDirectory 'abp\themes'
    $libsDirectory = Join-Path $contentDirectory 'libs'
    $cssDirectory = Join-Path $contentDirectory 'css'
    $sharedViewsDirectory = Join-Path $webProjectDirectory 'Views\Shared'

    $layoutSuffix = if ($UiTheme -eq 'basic') { 'Basic' } else { 'AdminLte' }
    foreach ($layoutBase in @('_Layout', '_AccountLayout', '_EmptyLayout')) {
        $variantPath = Join-Path $sharedViewsDirectory "$layoutBase.$layoutSuffix.cshtml"
        if (-not (Test-Path -LiteralPath $variantPath)) {
            throw "Generated layout variant was not found at '$variantPath'."
        }

        Copy-Item -LiteralPath $variantPath -Destination (Join-Path $sharedViewsDirectory "$layoutBase.cshtml") -Force
    }

    Get-ChildItem -LiteralPath $sharedViewsDirectory -Filter '_Layout.*.cshtml' -File | Remove-Item -Force
    Get-ChildItem -LiteralPath $sharedViewsDirectory -Filter '_AccountLayout.*.cshtml' -File | Remove-Item -Force
    Get-ChildItem -LiteralPath $sharedViewsDirectory -Filter '_EmptyLayout.*.cshtml' -File | Remove-Item -Force

    $iconStyleVariant = switch ($IconPack) {
        'font-awesome' { '_IconStyles.FontAwesome.cshtml' }
        'bootstrap-icons' { '_IconStyles.BootstrapIcons.cshtml' }
        'both' { '_IconStyles.Both.cshtml' }
        default { throw "Unsupported icon pack '$IconPack'." }
    }
    $iconVariantPath = Join-Path $sharedViewsDirectory $iconStyleVariant
    if (-not (Test-Path -LiteralPath $iconVariantPath)) {
        throw "Generated icon style variant was not found at '$iconVariantPath'."
    }
    Copy-Item -LiteralPath $iconVariantPath -Destination (Join-Path $sharedViewsDirectory '_IconStyles.cshtml') -Force
    Get-ChildItem -LiteralPath $sharedViewsDirectory -Filter '_IconStyles.*.cshtml' -File | Remove-Item -Force

    $removeNpmDependencies = @()
    $mappingPatterns = @()

    if ($UiTheme -eq 'basic') {
        Remove-GeneratedPath (Join-Path $themeDirectory 'adminlte')
        Remove-GeneratedPath (Join-Path $libsDirectory 'admin-lte')
        Remove-GeneratedPath (Join-Path $sharedViewsDirectory '_AdminLteColorMode.cshtml')
        Remove-GeneratedPath (Join-Path $sharedViewsDirectory '_AdminLteHeader.cshtml')
        Remove-GeneratedPath (Join-Path $sharedViewsDirectory '_AdminLteMenuItem.cshtml')
        Remove-GeneratedPath (Join-Path $sharedViewsDirectory '_AdminLteSidebar.cshtml')
        $removeNpmDependencies += 'admin-lte'
        $mappingPatterns += '^\s*"@libs/admin-lte",?\s*$'
        $mappingPatterns += '^\s*"@node_modules/admin-lte/'
    } else {
        Remove-GeneratedPath (Join-Path $themeDirectory 'basic')
        Remove-GeneratedPath (Join-Path $sharedViewsDirectory '_MainNavbar.cshtml')
    }

    if ($IconPack -eq 'font-awesome') {
        Remove-GeneratedPath (Join-Path $libsDirectory 'bootstrap-icons')
        Remove-GeneratedPath (Join-Path $cssDirectory 'bootstrap-icons-compat.css')
        $removeNpmDependencies += 'bootstrap-icons'
        $mappingPatterns += '^\s*"@libs/bootstrap-icons",?\s*$'
        $mappingPatterns += '^\s*"@node_modules/bootstrap-icons/'
    } elseif ($IconPack -eq 'bootstrap-icons') {
        Remove-GeneratedPath (Join-Path $libsDirectory 'font-awesome')
        $removeNpmDependencies += '@fortawesome/fontawesome-free'
        $removeNpmDependencies += '@abp/font-awesome'
        $mappingPatterns += '^\s*"@libs/font-awesome",?\s*$'
        $mappingPatterns += '^\s*"@node_modules/@fortawesome/fontawesome-free/'
    } else {
        Remove-GeneratedPath (Join-Path $cssDirectory 'bootstrap-icons-compat.css')
    }

    $packageJsonPath = Join-Path $webProjectDirectory 'package.json'
    Remove-JsonDependencies -Path $packageJsonPath -Dependencies $removeNpmDependencies

    $lockfilePath = Join-Path $webProjectDirectory 'pnpm-lock.yaml'
    foreach ($dependency in $removeNpmDependencies) {
        Remove-LockfileImporterDependency -Path $lockfilePath -DependencyName $dependency
        Remove-LockfilePackageEntries -Path $lockfilePath -PackageName $dependency
    }

    Remove-GeneratedLinesMatching -Path (Join-Path $webProjectDirectory 'abp.resourcemapping.js') -Patterns $mappingPatterns

    Update-GeneratedIconClasses `
        -OutputPath $OutputPath `
        -Name $Name `
        -SafeName $SafeName `
        -IconPack $IconPack
}

if ($Name -notmatch '^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*$') {
    throw "Name '$Name' must be a valid namespace-style name such as 'Acme.BookStore'."
}

$safeName = $Name.Replace('.', '')
$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = [System.IO.Path]::GetFullPath((Split-Path -Parent $scriptRoot))
$repoSrcRoot = Join-Path $repoRoot 'src'
$templateRoot = Join-Path $scriptRoot 'Abp.AspNet.Template'

if (-not $OutputPath) {
    $outputParent = Join-Path $repoRoot 'samples'
} elseif (-not [System.IO.Path]::IsPathRooted($OutputPath)) {
    $outputParent = Join-Path (Get-Location).Path $OutputPath
} else {
    $outputParent = $OutputPath
}

$outputParent = [System.IO.Path]::GetFullPath($outputParent)
$OutputPath = [System.IO.Path]::GetFullPath((Join-Path $outputParent $Name))
$repoPrefix = $repoRoot.TrimEnd('\', '/') + [System.IO.Path]::DirectorySeparatorChar
$isInsideRepo = $OutputPath.StartsWith($repoPrefix, [System.StringComparison]::OrdinalIgnoreCase)
$standalone = $CopyFramework -or -not $isInsideRepo

$repoRootTrimmed = $repoRoot.TrimEnd('\', '/')
$outputTrimmed = $OutputPath.TrimEnd('\', '/')
if ($outputTrimmed.Equals($repoRootTrimmed, [System.StringComparison]::OrdinalIgnoreCase) -or
    $repoRootTrimmed.StartsWith($outputTrimmed + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Output path '$OutputPath' would overwrite the repository root or one of its parents. Choose a child directory instead."
}

if (Test-Path $OutputPath) {
    if (-not $Force) {
        throw "Output path '$OutputPath' already exists. Use -Force to overwrite it, or choose another name."
    }
    Remove-Item $OutputPath -Recurse -Force
}

# Stage a clean template source without local build/dependency caches. The template
# engine walks the whole source tree even when paths are excluded, so installing
# directly from the working tree scans node_modules/bin/obj and can be very slow.
$templateInstallRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("AbpTemplate_" + [Guid]::NewGuid().ToString("N"))
try {
    $templateWatch = [System.Diagnostics.Stopwatch]::StartNew()
    Copy-ProjectDirectory -Source $templateRoot -Destination $templateInstallRoot

    Write-Host "Installing local template '$templateRoot'..."
    & dotnet new install $templateInstallRoot --force | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to install the local dotnet new template."
    }
    $templateWatch.Stop()

    if (-not (Test-Path $outputParent)) {
        New-Item -ItemType Directory -Force -Path $outputParent | Out-Null
    }

    $generateWatch = [System.Diagnostics.Stopwatch]::StartNew()
    Write-Host "Generating '$Name' in '$OutputPath'..."
    & dotnet new abp-aspnet -n $Name --safeName $safeName --uiTheme $UiTheme --iconPack $IconPack -o $OutputPath
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet new abp-aspnet failed."
    }
    $generateWatch.Stop()
    Write-Host ("Template install: {0:N1}s, generation: {1:N1}s" -f $templateWatch.Elapsed.TotalSeconds, $generateWatch.Elapsed.TotalSeconds)
} finally {
    if (Test-Path -LiteralPath $templateInstallRoot) {
        Remove-Item -LiteralPath $templateInstallRoot -Recurse -Force -ErrorAction SilentlyContinue
    }
}

# Template custom symbols replace content, but rename any remaining files/folders that still use the prefix token.
$items = Get-ChildItem $OutputPath -Recurse | Sort-Object { $_.FullName.Length } -Descending
foreach ($item in $items) {
    if ($item.Name -like '*TemplatePrefix*') {
        $newName = $item.Name.Replace('TemplatePrefix', $safeName)
        Rename-Item -LiteralPath $item.FullName -NewName $newName
    }
}

Update-GeneratedTemplateSelections `
    -OutputPath $OutputPath `
    -Name $Name `
    -SafeName $safeName `
    -UiTheme $UiTheme `
    -IconPack $IconPack

$appProjectFiles = Get-ChildItem (Join-Path $OutputPath 'src') -Recurse -Filter '*.csproj' | Sort-Object FullName
$slnxPath = Join-Path $repoRoot 'Abp.slnx'

if ($standalone) {
    $frameworkRoot = Join-Path $OutputPath 'framework'
    Write-Host "Creating standalone snapshot with all framework projects in '$frameworkRoot'..."

    $frameworkProjectDirectories = @(
        Get-ChildItem -LiteralPath $repoSrcRoot -Directory |
            Where-Object { @(Get-ChildItem -LiteralPath $_.FullName -Filter '*.csproj' -File).Count -gt 0 } |
            Sort-Object Name
    )

    if ($frameworkProjectDirectories.Count -eq 0) {
        throw "No framework projects were found under '$repoSrcRoot'."
    }

    foreach ($frameworkProjectDirectory in $frameworkProjectDirectories) {
        Copy-ProjectDirectory `
            -Source $frameworkProjectDirectory.FullName `
            -Destination (Join-Path $frameworkRoot $frameworkProjectDirectory.Name)
    }

    Write-Host "Copied $($frameworkProjectDirectories.Count) framework projects to '$frameworkRoot'."

    foreach ($propFileName in @('Directory.Build.props', 'Directory.Packages.props')) {
        $sourcePropFile = Join-Path $repoRoot $propFileName
        if (-not (Test-Path -LiteralPath $sourcePropFile)) {
            throw "Required repository file '$sourcePropFile' was not found."
        }
        Copy-Item -LiteralPath $sourcePropFile -Destination (Join-Path $OutputPath $propFileName) -Force
    }

    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    foreach ($projectFile in $appProjectFiles) {
        $projectText = [System.IO.File]::ReadAllText($projectFile.FullName)
        $updatedText = $projectText.Replace('..\..\..\..\src\', '..\..\framework\')
        if ($updatedText -ne $projectText) {
            [System.IO.File]::WriteAllText($projectFile.FullName, $updatedText, $utf8NoBom)
        }
        if ($updatedText.Contains('..\..\..\..\src\')) {
            throw "Failed to rewrite all repository project references in '$($projectFile.FullName)'."
        }
    }

    $localSolutionPath = Join-Path $OutputPath "$Name.slnx"
    $solutionDocument = New-Object System.Xml.XmlDocument
    $solutionNode = $solutionDocument.CreateElement('Solution')
    [void]$solutionDocument.AppendChild($solutionNode)

    foreach ($folderDefinition in @(
        @{ Name = '/framework/'; Root = $frameworkRoot },
        @{ Name = '/src/'; Root = (Join-Path $OutputPath 'src') }
    )) {
        $folderNode = $solutionDocument.CreateElement('Folder')
        $folderNode.SetAttribute('Name', $folderDefinition.Name)
        [void]$solutionNode.AppendChild($folderNode)

        if (Test-Path -LiteralPath $folderDefinition.Root) {
            $projectFiles = Get-ChildItem -LiteralPath $folderDefinition.Root -Recurse -Filter '*.csproj' | Sort-Object FullName
            foreach ($projectFile in $projectFiles) {
                $relativePath = $projectFile.FullName.Substring($OutputPath.Length).TrimStart('\', '/').Replace('\', '/')
                $projectNode = $solutionDocument.CreateElement('Project')
                $projectNode.SetAttribute('Path', $relativePath)
                [void]$folderNode.AppendChild($projectNode)
            }
        }
    }

    Save-SolutionXml -Path $localSolutionPath -Document $solutionDocument

    # If this in-repo path was previously generated in linked mode, remove its stale root solution folder.
    if ($isInsideRepo -and (Test-Path -LiteralPath $slnxPath)) {
        [xml]$rootSlnx = Get-Content -Raw -LiteralPath $slnxPath
        $folderName = "/samples/$Name/"
        $folderNodes = @($rootSlnx.Solution.SelectNodes('Folder') | Where-Object { $_.Name -eq $folderName })
        if ($folderNodes.Count -gt 0) {
            foreach ($folderNode in $folderNodes) {
                [void]$rootSlnx.Solution.RemoveChild($folderNode)
            }
            Save-SolutionXml -Path $slnxPath -Document $rootSlnx
        }
    }

    Write-Host "Created standalone solution '$localSolutionPath'."
} elseif (Test-Path -LiteralPath $slnxPath) {
    # Add linked in-repo generated projects to the repository's .slnx solution.
    [xml]$slnx = Get-Content -Raw -LiteralPath $slnxPath
    $solutionNode = $slnx.DocumentElement
    $folderName = "/samples/$Name/"
    $folderNode = $solutionNode.SelectNodes('Folder') | Where-Object { $_.Name -eq $folderName } | Select-Object -First 1

    if (-not $folderNode) {
        $folderNode = $slnx.CreateElement('Folder')
        $folderNode.SetAttribute('Name', $folderName)
        [void]$solutionNode.AppendChild($folderNode)
    }

    foreach ($projectFile in $appProjectFiles) {
        $relativePath = $projectFile.FullName.Substring($repoRoot.Length).TrimStart('\', '/').Replace('\', '/')
        $existing = $folderNode.SelectNodes('Project') | Where-Object { $_.Path -eq $relativePath } | Select-Object -First 1
        if (-not $existing) {
            $projectNode = $slnx.CreateElement('Project')
            $projectNode.SetAttribute('Path', $relativePath)
            [void]$folderNode.AppendChild($projectNode)
        }
    }

    Save-SolutionXml -Path $slnxPath -Document $slnx
}

Write-Host "Generated '$Name' at '$OutputPath'."

if (-not $NoBuild) {
    $webProject = Get-ChildItem (Join-Path $OutputPath 'src') -Recurse -Filter "$Name.Web.csproj" | Select-Object -First 1
    if ($webProject) {
        Write-Host "Restoring and building '$($webProject.FullName)'..."
        & dotnet build $webProject.FullName -c Release
        if ($LASTEXITCODE -ne 0) {
            throw "Build failed for the generated application."
        }
    }
}
