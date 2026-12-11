# Rebuilds ContestLogAnalyzer\AppIcon.ico from MakeIcon.cs.
#   .\MakeIcon.ps1                  writes the icon
#   .\MakeIcon.ps1 -PngFolder C:\x  also writes each size as a PNG, to look at

param([string]$PngFolder)

$ErrorActionPreference = 'Stop'
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
$csc = Join-Path (Split-Path $msbuild -Parent) 'Roslyn\csc.exe'

$exe = Join-Path ([IO.Path]::GetTempPath()) ('MakeIcon-' + [Guid]::NewGuid().ToString('N') + '.exe')
try {
    & $csc -nologo ('-out:' + $exe) -r:System.Drawing.dll (Join-Path $PSScriptRoot 'MakeIcon.cs')
    if ($LASTEXITCODE -ne 0) { throw "MakeIcon didn't build." }
    $out = Join-Path (Split-Path $PSScriptRoot -Parent) 'AppIcon.ico'
    if ($PngFolder) { & $exe $out $PngFolder } else { & $exe $out }
    if ($LASTEXITCODE -ne 0) { throw "MakeIcon failed." }
}
finally {
    Remove-Item $exe -ErrorAction SilentlyContinue
}
