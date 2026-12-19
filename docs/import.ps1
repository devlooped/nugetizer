#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Imports the documents and images of the repository that the site shows but does not own.

.DESCRIPTION
    Documents and images in the repository are written for GitHub, where their links are relative
    to their own folder. The site shows them as pages without keeping a second copy in git: this
    script writes each one, with a front matter and with its links rewritten, into
    .lunet/extends/repo (ignored by git), the local Lunet extension that config.scriban loads with
    `extend "repo"`. Lunet lays that folder under the site, so project/changelog.md there is the
    page /project/changelog/ as if it were in docs/project/.

    Run it before `lunet build` or `lunet serve`, and again after changing an imported document.
    build.ps1 does both.
#>
[CmdletBinding()]
param(
    # The branch the links to files of the repository point to.
    [string] $Branch = 'main'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$layer = Join-Path $PSScriptRoot '.lunet/extends/repo'
$github = 'https://github.com/devlooped/nugetizer'

# The imported documents: where each one is in the repository, the page it becomes, and its title.
$pages = @(
    @{ Source = 'changelog.md'; Target = 'project/changelog.md'; Title = 'Changelog' }
)

$aliases = @{}

# Files copied as they are into the site's /img/ folder.
$assets = @{
    'img/nugetizer.svg'             = 'img/logo.svg'
    'img/nugetizer-32.png'          = 'img/favicon.png'
    'img/quickstart.png'            = 'img/quickstart.png'
    'img/complete.png'              = 'img/complete.png'
    'img/dotnet-nugetize.png'       = 'img/dotnet-nugetize.png'
    'img/dotnet-nugetize-xplat.png' = 'img/dotnet-nugetize-xplat.png'
    'img/nugetize-authoring-1.png'  = 'img/nugetize-authoring-1.png'
    'img/nugetize-authoring-2.png'  = 'img/nugetize-authoring-2.png'
}

$targets = @{}
foreach ($page in $pages) { $targets[$page.Source] = $page.Target }
foreach ($alias in $aliases.GetEnumerator()) { $targets[$alias.Key] = $alias.Value }

function Get-RepoPath([string] $directory, [string] $link) {
    $segments = [System.Collections.Generic.List[string]]::new()
    foreach ($segment in "$directory/$link".Split('/')) {
        if ($segment -eq '..') {
            if ($segments.Count -eq 0) { return $null }
            $segments.RemoveAt($segments.Count - 1)
        }
        elseif ($segment -ne '' -and $segment -ne '.') { $segments.Add($segment) }
    }
    $segments -join '/'
}

function Get-RelativeLink([string] $from, [string] $to) {
    $fromDirectory = @($from.Split('/') | Select-Object -SkipLast 1)
    $toSegments = @($to.Split('/'))
    $common = 0
    while ($common -lt $fromDirectory.Count -and $common -lt $toSegments.Count - 1 -and
        $fromDirectory[$common] -eq $toSegments[$common]) { $common++ }
    (@('..') * ($fromDirectory.Count - $common) + @($toSegments | Select-Object -Skip $common)) -join '/'
}

function Convert-Link([string] $link, [string] $source, [string] $target) {
    if ($link -match '^(#|[a-zA-Z][a-zA-Z0-9+.-]*:|//)') { return $link }
    $path, $fragment = $link -split '#', 2
    $fragment = if ($fragment) { "#$fragment" } else { '' }
    $resolved = Get-RepoPath (Split-Path $source -Parent).Replace('\', '/') $path
    if ($null -eq $resolved) { throw "$source links outside the repository: $link" }
    $imported = $targets.Keys | Where-Object { $_ -ieq $resolved } | Select-Object -First 1
    if ($imported) { return (Get-RelativeLink $target $targets[$imported]) + $fragment }
    $full = Join-Path $repo $resolved
    if (-not (Test-Path $full)) { throw "$source links to a file that does not exist: $link" }
    $kind = if (Test-Path $full -PathType Container) { 'tree' } else { 'blob' }
    "$github/$kind/$Branch/$resolved$fragment"
}

function Convert-Line([string] $line, [string] $source, [string] $target) {
    $parts = $line -split '(`+[^`]*`+)'
    for ($i = 0; $i -lt $parts.Count; $i += 2) {
        $parts[$i] = [regex]::Replace($parts[$i], '(?<=\]\()([^()\s]+)(?=(\s+"[^"]*")?\))', {
                param($match) Convert-Link $match.Value $source $target
            })
    }
    $parts -join ''
}

function Convert-Document([hashtable] $page) {
    $lines = [System.IO.File]::ReadAllLines((Join-Path $repo $page.Source))
    $output = [System.Collections.Generic.List[string]]::new()
    $output.Add('---')
    $output.Add("title: `"$($page.Title)`"")
    $output.Add('---')
    $output.Add('')
    $fence = $null
    $noted = -not $page.ContainsKey('Note')
    foreach ($line in $lines) {
        if ($fence) {
            if ($line.TrimStart().StartsWith($fence)) { $fence = $null }
        }
        elseif ($line -match '^\s*(```+|~~~+)') { $fence = $Matches[1] }
        else { $line = Convert-Line $line $page.Source $page.Target }
        # A page is a Scriban template: braces that would open or close a code block are written as text.
        $output.Add([regex]::Replace($line, '\{\{|\}\}', { param($match) '{{ "' + $match.Value + '" }}' }))
        if (-not $noted -and -not $fence -and $line -match '^# ') {
            $output.Add('')
            $output.AddRange([string[]] ($page.Note.Trim() -split "\r?\n"))
            $noted = $true
        }
    }
    $file = Join-Path $layer $page.Target
    New-Item -ItemType Directory -Force (Split-Path $file -Parent) | Out-Null
    [System.IO.File]::WriteAllText($file, ($output -join "`n") + "`n")
}

if (Test-Path $layer) { Remove-Item $layer -Recurse -Force }
New-Item -ItemType Directory -Force $layer | Out-Null
foreach ($page in $pages) { Convert-Document $page }
foreach ($asset in $assets.GetEnumerator()) {
    $file = Join-Path $layer $asset.Value
    New-Item -ItemType Directory -Force (Split-Path $file -Parent) | Out-Null
    Copy-Item (Join-Path $repo $asset.Key) $file
}
Write-Host "Imported $($pages.Count) documents and $($assets.Count) files into $layer"
