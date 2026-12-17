# Rebuilds the Word documents in the Docs folder from the generators here.
#
#   .\MakeDocs.ps1                       writes into the Docs folder
#   .\MakeDocs.ps1 -OutFolder C:\temp    writes somewhere else, to compare first
#
# Edit the Content() method of a generator to change its document, then run
# this script. Build the solution in Visual Studio first: the generators use the
# Open XML SDK from the app's output folder (ContestLogAnalyzer\bin\Debug).
# Each document is checked with the Open XML validator; "valid" means Word will
# open it.

param(
    [string]$OutFolder = (Split-Path $PSScriptRoot -Parent),
    [string]$AppFolder = (Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) 'ContestLogAnalyzer\bin\Debug')
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path (Join-Path $AppFolder 'DocumentFormat.OpenXml.dll'))) {
    throw "DocumentFormat.OpenXml.dll isn't in $AppFolder. Build the solution in Visual Studio first, or pass -AppFolder."
}

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
$csc = Join-Path (Split-Path $msbuild -Parent) 'Roslyn\csc.exe'

# build in a temporary folder next to copies of the app's libraries
$work = Join-Path ([IO.Path]::GetTempPath()) ('MakeDocs-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $work | Out-Null

try {
    Copy-Item (Join-Path $AppFolder '*.dll') $work
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $refs = @(
        ('-r:' + (Join-Path $work 'DocumentFormat.OpenXml.dll')),
        ('-r:' + (Join-Path $work 'DocumentFormat.OpenXml.Framework.dll')),
        ('-r:' + (Join-Path $framework 'WPF\WindowsBase.dll')),
        ('-r:' + (Join-Path $framework 'netstandard.dll'))
    )

    $documents = [ordered]@{
        'MakeHQPLogChecking'    = 'HQP log checking.docx'
        'MakeCWOpenLogChecking' = 'CW Open log checking.docx'
        'MakeWhatsNew'          = "What's new in 3.0.docx"
        'MakeProgramFlow'       = 'Program flow.docx'
        'MakeComparison'        = 'HQP 2026 compared with the official run.docx'
        'MakeUserManual'        = 'User manual.docx'
    }

    foreach ($name in $documents.Keys) {
        $exe = Join-Path $work ($name + '.exe')
        & $csc -nologo -nowarn:1701,1702 ('-out:' + $exe) $refs (Join-Path $PSScriptRoot ($name + '.cs'))
        if ($LASTEXITCODE -ne 0) { throw "$name didn't build." }

        # the app's binding redirects, so the Open XML SDK finds its dependencies
        Copy-Item (Join-Path $AppFolder 'ContestLogAnalyzer.exe.config') ($exe + '.config')

        $out = Join-Path $OutFolder $documents[$name]
        Write-Host ($documents[$name] + ': ') -NoNewline
        if ($name -eq 'MakeComparison') { & $exe $out (Join-Path (Split-Path $PSScriptRoot -Parent) 'HQP 2026 compared with the official run.md') }
        elseif ($name -eq 'MakeUserManual') { & $exe $out (Join-Path (Split-Path $PSScriptRoot -Parent) 'Images') }
        else { & $exe $out }
        if ($LASTEXITCODE -ne 0) { throw "$name failed." }
    }
}
finally {
    Remove-Item $work -Recurse -Force
}
