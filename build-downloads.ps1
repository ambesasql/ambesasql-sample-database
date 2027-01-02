<#
.SYNOPSIS
    Builds the copies of the sample database, writes artifacts/downloads/manifest.json with the size and SHA-256 of each one, and writes the
    downloads pages of the site (site/downloads.html and site/es/downloads.html) with those values.

.DESCRIPTION
    Community is always built; each paid edition is built only when its license is given. With -SkipBuild nothing is built: the manifest and
    the pages are written from the copies already in artifacts/downloads. Either way, the copies are restored first and every example query
    runs on them (the paid ones, with their license), and nothing is written if one fails. A full build takes about one hour for each
    edition, and the four of them about 4 hours and 40 minutes, with the antivirus off.

.EXAMPLE
    ./build-downloads.ps1 -RemansoLicense C:\Licenses\remanso.ambesalic -MareaLicense C:\Licenses\marea.ambesalic -PleamarLicense C:\Licenses\pleamar.ambesalic

.EXAMPLE
    ./build-downloads.ps1 -SkipBuild
#>
param(
    [string] $RemansoLicense,
    [string] $MareaLicense,
    [string] $PleamarLicense,
    [ValidateSet('small', 'full')]
    [string] $Scale = 'full',
    [switch] $SkipBuild
)

$ErrorActionPreference = 'Stop'
$repositoryFolder = $PSScriptRoot
$downloadsFolder = Join-Path $repositoryFolder 'artifacts/downloads'
$generatorProject = Join-Path $repositoryFolder 'src/DrUalcman.SampleDatabase.Generator'
$officialDownloadAddress = 'https://ambesasql.com/download/files/'

$editions = @(
    [ordered]@{ Key = 'community'; Name = 'Community'; License = $null; TrialDays = 0 },
    [ordered]@{ Key = 'remanso'; Name = 'Remanso'; License = $RemansoLicense; TrialDays = 180 },
    [ordered]@{ Key = 'marea'; Name = 'Marea'; License = $MareaLicense; TrialDays = 90 },
    [ordered]@{ Key = 'pleamar'; Name = 'Pleamar'; License = $PleamarLicense; TrialDays = 30 }
)

# The time to restore each copy, measured by hand on the restored copies (07 Implementation/91); a copy not measured yet shows none.
$restoreMinutesOfEachFile = @{
    'DrUalcman-Community-DrUalcman.zip' = 12
    'DrUalcman-Remanso-Store.zip' = 10
    'DrUalcman-Remanso-Warehouse.zip' = 2
    'DrUalcman-Marea-Store.zip' = 10
    'DrUalcman-Marea-Warehouse.zip' = 2
    'DrUalcman-Pleamar-Store.zip' = 10
    'DrUalcman-Pleamar-Warehouse.zip' = 2
    'DrUalcman-Pleamar-Headquarters.zip' = 1
}

function Invoke-EditionBuild([System.Collections.Specialized.OrderedDictionary] $edition) {
    $generatorArguments = @('run', '--project', $generatorProject, '-c', 'Release', '--', '--edition', $edition.Key, '--scale', $Scale)
    if ($edition.License) {
        $generatorArguments += @('--license', $edition.License)
    }
    Write-Host "Building $($edition.Name) ($Scale)..."
    & dotnet @generatorArguments
    if ($LASTEXITCODE -ne 0) {
        throw "The build of $($edition.Name) failed with exit code $LASTEXITCODE"
    }
}

# Restores the finished copies and runs every example query on them, also the ones that write, before their SHA-256 reach the pages: a copy
# built before a change of the engine or of the scripts may be restored and read, and still reject every write.
function Test-FinishedCopies {
    $env:DRUALCMAN_DOWNLOADS_FOLDER = $downloadsFolder
    $env:DRUALCMAN_REMANSO_LICENSE = $RemansoLicense
    $env:DRUALCMAN_MAREA_LICENSE = $MareaLicense
    $env:DRUALCMAN_PLEAMAR_LICENSE = $PleamarLicense
    try {
        & dotnet test (Join-Path $repositoryFolder 'tests/DrUalcman.SampleDatabase.Generator.Tests') -c Release --filter 'FullyQualifiedName~EveryExampleQueryGivesItsResult'
        if ($LASTEXITCODE -ne 0) {
            throw "The example queries failed on the finished copies: exit code $LASTEXITCODE"
        }
    }
    finally {
        Remove-Item Env:DRUALCMAN_DOWNLOADS_FOLDER, Env:DRUALCMAN_REMANSO_LICENSE, Env:DRUALCMAN_MAREA_LICENSE, Env:DRUALCMAN_PLEAMAR_LICENSE -ErrorAction SilentlyContinue
    }
}

function Get-DownloadEntries {
    $entries = New-Object System.Collections.Generic.List[object]
    foreach ($edition in $editions) {
        $editionFolder = Join-Path $downloadsFolder $edition.Key
        if (Test-Path $editionFolder) {
            foreach ($copy in (Get-ChildItem -Path $editionFolder -Filter '*.zip' | Sort-Object Name)) {
                $restoreMinutes = $null
                if ($restoreMinutesOfEachFile.ContainsKey($copy.Name)) {
                    $restoreMinutes = $restoreMinutesOfEachFile[$copy.Name]
                }
                $entries.Add([ordered]@{
                    edition = $edition.Key
                    file = $copy.Name
                    sizeBytes = $copy.Length
                    sha256 = (Get-FileHash -Path $copy.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
                    restoreMinutes = $restoreMinutes
                    address = $officialDownloadAddress + $copy.Name
                })
            }
        }
    }
    return $entries
}

function Format-Megabytes([long] $sizeBytes, [string] $culture) {
    $megabytes = [math]::Round($sizeBytes / 1MB, 1)
    return $megabytes.ToString('0.0', [System.Globalization.CultureInfo]::GetCultureInfo($culture)) + ' MB'
}

function Get-PageText([string] $language) {
    $texts = @{
        en = @{
            Culture = 'en-GB'; Root = ''; Title = 'Downloads: DrUalcman Judo Enterprises sample database'
            Heading = 'Download a copy'
            Lead = 'Each copy is a zip that <code>RESTORE DATABASE</code> brings back. Download it from the official web, check its SHA-256 and restore it as the <a href="/import">import guide</a> says.'
            File = 'File'; Size = 'Size'; Restore = 'Restore'; Minutes = 'about {0} min'
            NoLicense = 'It needs no license.'
            Trial = 'Ask for the trial of AmbesaSQL® {0}: {1} days'
            Needs = 'It needs AmbesaSQL® {0}, or AmbesaSQL® Developer.'
            Check = 'Check a download'
            CheckText = 'The SHA-256 of the file has to be the one in the table:'
        }
        es = @{
            Culture = 'es-ES'; Root = '/es'; Title = 'Descargas: base de ejemplo DrUalcman Judo Enterprises'
            Heading = 'Descarga una copia'
            Lead = 'Cada copia es un zip que <code>RESTORE DATABASE</code> recupera. Descárgala desde la web oficial, comprueba su SHA-256 y restáurala como dice la <a href="/es/import">guía de importación</a>.'
            File = 'Archivo'; Size = 'Tamaño'; Restore = 'Restaurar'; Minutes = 'unos {0} min'
            NoLicense = 'No necesita licencia.'
            Trial = 'Pide la prueba de AmbesaSQL® {0}: {1} días'
            Needs = 'Necesita AmbesaSQL® {0}, o AmbesaSQL® Developer.'
            Check = 'Comprueba una descarga'
            CheckText = 'El SHA-256 del archivo tiene que ser el de la tabla:'
        }
    }
    return $texts[$language]
}

# The header and the footer are not here: Update-PageShells copies them from the home page of each language.
function Update-PageShells {
    & dotnet run --project (Join-Path $repositoryFolder 'src/DrUalcman.SampleDatabase.LocalSite') -- shell
    if ($LASTEXITCODE -ne 0) {
        throw "The header and the footer of the pages were not written: exit code $LASTEXITCODE"
    }
}

function Write-DownloadsPage([string] $language, $entries) {
    $text = Get-PageText $language
    $page = New-Object System.Text.StringBuilder
    [void]$page.AppendLine('<!DOCTYPE html>')
    [void]$page.AppendLine("<html lang=""$language"">")
    [void]$page.AppendLine('<head>')
    [void]$page.AppendLine('    <meta charset="utf-8">')
    if ($language -eq 'en') {
        [void]$page.AppendLine('    <script src="/js/language.js" data-spanish="/es/downloads"></script>')
    }
    [void]$page.AppendLine('    <meta name="viewport" content="width=device-width, initial-scale=1">')
    [void]$page.AppendLine("    <title>$($text.Title)</title>")
    [void]$page.AppendLine('</head>')
    [void]$page.AppendLine('<body>')
    [void]$page.AppendLine('<main>')
    [void]$page.AppendLine("    <h1>$($text.Heading)</h1>")
    [void]$page.AppendLine("    <p class=""lead"">$($text.Lead)</p>")
    foreach ($edition in $editions) {
        $editionEntries = @($entries | Where-Object { $_.edition -eq $edition.Key })
        if ($editionEntries.Count -gt 0) {
            [void]$page.AppendLine("    <h2><a href=""$($text.Root)/$($edition.Key)"">AmbesaSQL® $($edition.Name)</a></h2>")
            if ($edition.TrialDays -eq 0) {
                [void]$page.AppendLine("    <p>$($text.NoLicense)</p>")
            }
            else {
                [void]$page.AppendLine("    <p>$([string]::Format($text.Needs, $edition.Name))</p>")
                $trialAddress = "$($text.Root)/to/ambesasql/trial/$($edition.Key)"
                [void]$page.AppendLine("    <a class=""trial"" href=""$trialAddress"">$([string]::Format($text.Trial, $edition.Name, $edition.TrialDays))</a>")
            }
            [void]$page.AppendLine('    <table>')
            [void]$page.AppendLine("        <thead><tr><th>$($text.File)</th><th>$($text.Size)</th><th>SHA-256</th><th>$($text.Restore)</th></tr></thead>")
            [void]$page.AppendLine('        <tbody>')
            foreach ($entry in $editionEntries) {
                $restoreText = ''
                if ($null -ne $entry.restoreMinutes) {
                    $restoreText = [string]::Format($text.Minutes, $entry.restoreMinutes)
                }
                [void]$page.AppendLine("        <tr><td><a href=""/to/ambesasql/download/$($entry.file)"" rel=""nofollow"">$($entry.file)</a></td><td>$(Format-Megabytes $entry.sizeBytes $text.Culture)</td><td><code>$($entry.sha256)</code></td><td>$restoreText</td></tr>")
            }
            [void]$page.AppendLine('        </tbody>')
            [void]$page.AppendLine('    </table>')
        }
    }
    [void]$page.AppendLine("    <h2>$($text.Check)</h2>")
    [void]$page.AppendLine("    <p>$($text.CheckText)</p>")
    [void]$page.AppendLine('    <pre><code>Get-FileHash .\DrUalcman-Community-DrUalcman.zip -Algorithm SHA256')
    [void]$page.AppendLine('sha256sum DrUalcman-Community-DrUalcman.zip</code></pre>')
    [void]$page.AppendLine('</main>')
    [void]$page.AppendLine('</body>')
    [void]$page.AppendLine('</html>')
    $pageFile = Join-Path $repositoryFolder "site$($text.Root)/downloads.html"
    [System.IO.File]::WriteAllText($pageFile, $page.ToString().Replace("`r`n", "`n"), (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "Written $pageFile"
}

if (-not $SkipBuild) {
    foreach ($edition in $editions) {
        if ($edition.Key -eq 'community' -or $edition.License) {
            Invoke-EditionBuild $edition
        }
        else {
            Write-Host "Skipping $($edition.Name): no license given"
        }
    }
}

Test-FinishedCopies
$downloadEntries = @(Get-DownloadEntries)
$manifestFile = Join-Path $downloadsFolder 'manifest.json'
New-Item -ItemType Directory -Force -Path $downloadsFolder | Out-Null
$manifestText = ConvertTo-Json -InputObject @($downloadEntries) -Depth 4
[System.IO.File]::WriteAllText($manifestFile, $manifestText, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Written $manifestFile with $($downloadEntries.Count) copies"
Write-DownloadsPage 'en' $downloadEntries
Write-DownloadsPage 'es' $downloadEntries
Update-PageShells
