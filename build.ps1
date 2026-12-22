param([switch]$WithProbe)

$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw 'The Windows x64 .NET Framework compiler is required.'
}
$build = Join-Path $PSScriptRoot 'build'
if (-not (Test-Path -LiteralPath $build)) {
    New-Item -ItemType Directory -Path $build | Out-Null
}

Push-Location -LiteralPath $build
try {
    & $csc /nologo /target:exe /platform:x64 /out:MakeInterop.exe ..\tools\MakeInterop.cs
    if ($LASTEXITCODE) { throw 'MakeInterop compilation failed' }
    & .\MakeInterop.exe
    if ($LASTEXITCODE) { throw 'Windows UI Automation import failed' }

    $options = @(
        '/nologo', '/codepage:65001', '/warn:4', '/optimize+', '/platform:x64',
        '/target:winexe', '/link:WinUIA.dll', '/out:PasswordLayout.exe',
        '/reference:System.Drawing.dll', '/reference:System.Windows.Forms.dll'
    )
    & $csc @options ..\src\Keyboard.cs ..\src\Switcher.cs ..\src\Tray.cs
    if ($LASTEXITCODE) { throw 'PasswordLayout compilation failed' }
    Write-Output (Join-Path $build 'PasswordLayout.exe')

    if ($WithProbe) {
        & $csc /nologo /codepage:65001 /target:exe /platform:x64 /out:CheckLayout.exe ..\src\Keyboard.cs ..\tests\CheckLayout.cs
        if ($LASTEXITCODE) { throw 'CheckLayout compilation failed' }
        Write-Output (Join-Path $build 'CheckLayout.exe')
    }
} finally {
    Pop-Location
}
