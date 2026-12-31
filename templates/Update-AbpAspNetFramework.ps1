param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$Path,

    [switch]$SkipProps,

    [switch]$Build
)

$ErrorActionPreference = 'Stop'

function Save-SolutionXml {
    param(
        [Parameter(Mandatory = $true)]
        [string]$SolutionPath,

        [Parameter(Mandatory = $true)]
        [System.Xml.XmlDocument]$Document
    )

    $settings = New-Object System.Xml.XmlWriterSettings
    $settings.OmitXmlDeclaration = $true
    $settings.Indent = $true
    $settings.NewLineChars = "`n"
    $settings.Encoding = New-Object System.Text.UTF8Encoding($false)
    $writer = [System.Xml.XmlWriter]::Create($SolutionPath, $settings)
    try {
        $Document.Save($writer)
    } finally {
        $writer.Dispose()
    }

    $content = [System.IO.File]::ReadAllText($SolutionPath)
    if (-not $content.EndsWith("`n")) {
        [System.IO.File]::AppendAllText($SolutionPath, "`n", (New-Object System.Text.UTF8Encoding($false)))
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

function Add-FolderWithProjects {
    param(
        [Parameter(Mandatory = $true)]
        [System.Xml.XmlDocument]$Document,

        [Parameter(Mandatory = $true)]
        [System.Xml.XmlElement]$SolutionNode,

        [Parameter(Mandatory = $true)]
        [string]$FolderName,

        [Parameter(Mandatory = $true)]
        [string]$ProjectRoot,

        [Parameter(Mandatory = $true)]
        [string]$TargetRoot,

        [switch]$InsertFirst
    )

    $folderNode = $Document.CreateElement('Folder')
    $folderNode.SetAttribute('Name', $FolderName)

    if (Test-Path -LiteralPath $ProjectRoot) {
        $projectFiles = @(Get-ChildItem -LiteralPath $ProjectRoot -Recurse -Filter '*.csproj' -File | Sort-Object FullName)
        foreach ($projectFile in $projectFiles) {
            $relativePath = $projectFile.FullName.Substring($TargetRoot.Length).TrimStart('\', '/').Replace('\', '/')
            $projectNode = $Document.CreateElement('Project')
            $projectNode.SetAttribute('Path', $relativePath)
            [void]$folderNode.AppendChild($projectNode)
        }
    }

    if ($InsertFirst -and $SolutionNode.HasChildNodes) {
        [void]$SolutionNode.InsertBefore($folderNode, $SolutionNode.FirstChild)
    } else {
        [void]$SolutionNode.AppendChild($folderNode)
    }
}

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = [System.IO.Path]::GetFullPath((Split-Path -Parent $scriptRoot))
$repoSrcRoot = Join-Path $repoRoot 'src'

if (-not [System.IO.Path]::IsPathRooted($Path)) {
    $Path = Join-Path (Get-Location).Path $Path
}

$targetRoot = [System.IO.Path]::GetFullPath($Path).TrimEnd('\', '/')
if (-not (Test-Path -LiteralPath $targetRoot -PathType Container)) {
    throw "Target application directory '$targetRoot' was not found."
}

$targetSrcRoot = Join-Path $targetRoot 'src'
$targetFrameworkRoot = Join-Path $targetRoot 'framework'
if (-not (Test-Path -LiteralPath $targetSrcRoot -PathType Container)) {
    throw "Target directory '$targetRoot' is missing the 'src' folder."
}
if (-not (Test-Path -LiteralPath $targetFrameworkRoot -PathType Container)) {
    throw "Target directory '$targetRoot' is missing the 'framework' folder. This script updates standalone applications that have a framework snapshot."
}

$frameworkProjectDirectories = @(
    Get-ChildItem -LiteralPath $repoSrcRoot -Directory |
        Where-Object { @(Get-ChildItem -LiteralPath $_.FullName -Filter '*.csproj' -File).Count -gt 0 } |
        Sort-Object Name
)

if ($frameworkProjectDirectories.Count -eq 0) {
    throw "No framework projects were found under '$repoSrcRoot'."
}

Write-Host "Updating framework snapshot in '$targetFrameworkRoot'..."
Remove-Item -LiteralPath $targetFrameworkRoot -Recurse -Force
New-Item -ItemType Directory -Force -Path $targetFrameworkRoot | Out-Null

foreach ($frameworkProjectDirectory in $frameworkProjectDirectories) {
    Copy-ProjectDirectory `
        -Source $frameworkProjectDirectory.FullName `
        -Destination (Join-Path $targetFrameworkRoot $frameworkProjectDirectory.Name)
}

Write-Host "Updated $($frameworkProjectDirectories.Count) framework projects."

if ($SkipProps) {
    Write-Host "Keeping existing root build props."
} else {
    foreach ($propFileName in @('Directory.Build.props', 'Directory.Packages.props')) {
        $sourcePropFile = Join-Path $repoRoot $propFileName
        if (-not (Test-Path -LiteralPath $sourcePropFile)) {
            throw "Required repository file '$sourcePropFile' was not found."
        }
        Copy-Item -LiteralPath $sourcePropFile -Destination (Join-Path $targetRoot $propFileName) -Force
    }
    Write-Host "Updated root Directory.Build.props and Directory.Packages.props."
}

$targetName = Split-Path -Leaf $targetRoot
$solutionPath = Join-Path $targetRoot "$targetName.slnx"
if (-not (Test-Path -LiteralPath $solutionPath)) {
    $solutionCandidates = @(Get-ChildItem -LiteralPath $targetRoot -Filter '*.slnx' -File)
    if ($solutionCandidates.Count -eq 1) {
        $solutionPath = $solutionCandidates[0].FullName
    } elseif ($solutionCandidates.Count -gt 1) {
        throw "Multiple .slnx files were found in '$targetRoot'. Rename the application solution to '$targetName.slnx' or keep only one."
    }
}

if (Test-Path -LiteralPath $solutionPath) {
    [xml]$solutionDocument = Get-Content -Raw -LiteralPath $solutionPath
    $solutionNode = $solutionDocument.DocumentElement
    foreach ($existingFolder in @($solutionNode.SelectNodes('Folder') | Where-Object { $_.Name -eq '/framework/' })) {
        [void]$solutionNode.RemoveChild($existingFolder)
    }

    Add-FolderWithProjects `
        -Document $solutionDocument `
        -SolutionNode $solutionNode `
        -FolderName '/framework/' `
        -ProjectRoot $targetFrameworkRoot `
        -TargetRoot $targetRoot `
        -InsertFirst
} else {
    $solutionDocument = New-Object System.Xml.XmlDocument
    $solutionNode = $solutionDocument.CreateElement('Solution')
    [void]$solutionDocument.AppendChild($solutionNode)

    Add-FolderWithProjects `
        -Document $solutionDocument `
        -SolutionNode $solutionNode `
        -FolderName '/framework/' `
        -ProjectRoot $targetFrameworkRoot `
        -TargetRoot $targetRoot

    Add-FolderWithProjects `
        -Document $solutionDocument `
        -SolutionNode $solutionNode `
        -FolderName '/src/' `
        -ProjectRoot $targetSrcRoot `
        -TargetRoot $targetRoot
}

Save-SolutionXml -SolutionPath $solutionPath -Document $solutionDocument
Write-Host "Updated solution '$solutionPath'."

if ($Build) {
    Write-Host "Building '$solutionPath'..."
    & dotnet build $solutionPath -c Release
    if ($LASTEXITCODE -ne 0) {
        throw "Build failed after updating the framework snapshot."
    }
}
