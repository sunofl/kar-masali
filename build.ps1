param([switch]$Test, [switch]$Benchmark)
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
Push-Location -LiteralPath $PSScriptRoot
try {
    $options = @('/nologo','/optimize+','/warnaserror+','/codepage:65001','/platform:anycpu',
        '/win32manifest:app.manifest','/win32icon:assets\KarMasali.ico',
        '/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll')
    $sources = (Get-ChildItem -File -Path 'src\*.cs').FullName
    & $compiler @options '/target:winexe' '/out:KarMasali.exe' @sources
    if ($LASTEXITCODE) { throw 'Build failed.' }
    if ($Test) {
        & $compiler @options '/target:exe' '/main:KisMasali.Tests' '/out:KarTest.exe' @sources 'tests\Tests.cs'
        if ($LASTEXITCODE) { throw 'Test build failed.' }
        & .\KarTest.exe
        if ($LASTEXITCODE) { throw 'Test failed.' }
    }
    if ($Benchmark) {
        & $compiler @options '/target:exe' '/main:KisMasali.Performance' '/out:KarBench.exe' @sources 'tests\Performance.cs'
        if ($LASTEXITCODE) { throw 'Benchmark build failed.' }
        & .\KarBench.exe
        if ($LASTEXITCODE) { throw 'Benchmark failed.' }
    }
}
finally { Pop-Location }
