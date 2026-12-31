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
