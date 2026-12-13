param([switch]$Test, [string]$Compiler)
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$payload = Join-Path $project 'KarMasali.exe'
$release = Join-Path $project 'release'
$result = Join-Path $release 'KarMasali-Setup.exe'
$version = [version](Get-Item -LiteralPath $payload).VersionInfo.FileVersion
$payloadHash = (Get-FileHash -LiteralPath $payload -Algorithm SHA256).Hash
$cache = Join-Path ([IO.Path]::GetTempPath()) 'KarMasali.Compiler.3.13'
$scratch = Join-Path $cache ([guid]::NewGuid().ToString('N'))
New-Item -Path $scratch -ItemType Directory -Force | Out-Null

function Get-PortableNsis {
    # Official NSIS 3.13 zip and SHA-256 from SourceForge's NSIS 3/3.13 file list.
    $zip = Join-Path $cache 'nsis-3.13.zip'
    $sha = 'BA63DFFC4410EE89193E1CB5A41989991BD77C61068DA17E3156D136B7B0B3D8'
    if (!(Test-Path -LiteralPath $zip) -or (Get-FileHash -LiteralPath $zip).Hash -ne $sha) {
        $url = 'https://downloads.sourceforge.net/project/nsis/NSIS%203/3.13/nsis-3.13.zip'
        $download = Join-Path $scratch 'compiler.zip'
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $download -TimeoutSec 60
        if ((Get-FileHash -LiteralPath $download).Hash -ne $sha) {
            # SourceForge may return an HTML download page first.
            $page = [IO.File]::ReadAllText($download)
            $match = [regex]::Match($page,'data-release-url="(https://downloads\.sourceforge\.net/[^"]+)"')
            if ($match.Success) {
                $next = [System.Net.WebUtility]::HtmlDecode($match.Groups[1].Value)
                Invoke-WebRequest -UseBasicParsing -Uri $next -OutFile $download -TimeoutSec 60
            }
        }
        if ((Get-FileHash -LiteralPath $download).Hash -ne $sha) {
            throw 'NSIS SHA-256 mismatch. Use -Compiler with a trusted local makensis.exe.'
        }
        Copy-Item -LiteralPath $download -Destination $zip -Force
    }
    Expand-Archive -LiteralPath $zip -DestinationPath $scratch
    return Join-Path $scratch 'nsis-3.13\Bin\makensis.exe'
}

function New-Setup([string]$Path, [string[]]$Options = @()) {
    $argsNsis = @('/V2','/WX','/NOCONFIG','/INPUTCHARSET','UTF8',"/DVERSION=$($version.ToString(3))",
        "/DFILEVERSION=$version","/DART=$art","/DOUTPUT=$Path")
    & $Compiler @argsNsis @Options (Join-Path $PSScriptRoot 'KarMasali.nsi')
    if ($LASTEXITCODE -ne 0) { throw "NSIS build failed ($LASTEXITCODE)." }
}

function Invoke-SandboxSetup([string]$Path, [bool]$ExpectFailure = $false) {
    $run = Start-Process -FilePath $Path -ArgumentList '/S' -WindowStyle Hidden -Wait -PassThru
    if (($run.ExitCode -ne 0) -ne $ExpectFailure) { throw "Unexpected exit $($run.ExitCode) from $Path." }
}

function Test-Installer([string]$Language, [string]$Title, [switch]$Desktop) {
    # Never execute the release installer. These builds have literal sandbox
    # paths and omit all registry operations and prerequisite checks.
    $sandbox = Join-Path $scratch "Test $Language"
    $testExe = Join-Path $scratch "Test-$Language.exe"
    $options = @("/DTESTROOT=$sandbox", "/DTESTLANG=$Language")
    if ($Desktop) { $options += '/DTESTDESKTOP' }
    New-Setup $testExe $options
    $appDir = Join-Path $sandbox 'Programs\KarMasali'
    $exe = Join-Path $appDir 'KarMasali.exe'
    $startLink = Join-Path $sandbox "Start\$Title.lnk"
    $deskLink = Join-Path $sandbox "Desktop\$Title.lnk"
    New-Item -ItemType Directory -Path (Join-Path $sandbox 'Desktop') | Out-Null
    $portable = Join-Path $sandbox "Desktop\$Title.exe"
    [IO.File]::WriteAllText($portable, 'portable')
    Invoke-SandboxSetup $testExe
    Invoke-SandboxSetup $testExe
    if ((Get-FileHash -LiteralPath $exe).Hash -ne $payloadHash) { throw 'Payload hash mismatch.' }
    $license = Join-Path $appDir 'LICENSE'
    if ((Get-FileHash -LiteralPath $license).Hash -ne (Get-FileHash -LiteralPath (Join-Path $project 'LICENSE')).Hash) { throw 'License mismatch.' }
    $shell = New-Object -ComObject WScript.Shell
    if (!(Test-Path -LiteralPath $startLink) -or $shell.CreateShortcut($startLink).TargetPath -ne $exe) {
        throw 'Invalid Start menu link.'
    }
    if ((Test-Path -LiteralPath $deskLink) -ne [bool]$Desktop) { throw 'Unexpected desktop shortcut choice.' }
    if ($Desktop -and $shell.CreateShortcut($deskLink).TargetPath -ne $exe) { throw 'Invalid desktop shortcut.' }
    $other = Join-Path $appDir 'unrelated.txt'
    [IO.File]::WriteAllText($other, 'keep')
    Invoke-SandboxSetup (Join-Path $appDir 'Uninstall.exe')
    foreach ($file in @($exe,$license,$startLink,$deskLink,(Join-Path $appDir 'Uninstall.exe'),(Join-Path $appDir 'install.ini'))) {
        if (Test-Path -LiteralPath $file) { throw "Uninstall left $file." }
    }
    if ([IO.File]::ReadAllText($portable) -ne 'portable' -or [IO.File]::ReadAllText($other) -ne 'keep') {
        throw 'Unrelated files changed.'
    }
    [IO.File]::WriteAllText($exe, 'existing portable copy')
    Invoke-SandboxSetup $testExe $true
    if ([IO.File]::ReadAllText($exe) -ne 'existing portable copy') { throw 'Portable app overwritten.' }
    Write-Host "$Language passed install, upgrade, hash, shortcuts, uninstall and collision checks."
}

try {
    if (!$Compiler) { $Compiler = Get-PortableNsis }
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
    $renderer = Join-Path $scratch 'Artwork.exe'
    $art = Join-Path $scratch 'Sidebar.bmp'
    $sources = @((Join-Path $PSScriptRoot 'Artwork.cs'),(Join-Path $project 'src\SnowmanArt.cs'),(Join-Path $project 'src\DozerArt.cs'))
    & $csc /nologo /optimize+ /warnaserror+ /codepage:65001 /r:System.Drawing.dll "/out:$renderer" @sources
    if ($LASTEXITCODE -ne 0) { throw 'Wizard artwork compilation failed.' }
    & $renderer $art
    if ($LASTEXITCODE -ne 0) { throw 'Wizard artwork rendering failed.' }
    $candidate = Join-Path $scratch 'KarMasali-Setup.exe'
    New-Setup $candidate
    if ($Test) {
        Test-Installer 1033 'Snow Tale'
        Test-Installer 1055 ("Kar Masal" + [char]0x131) -Desktop
    }
    if ((Get-FileHash -LiteralPath $payload).Hash -ne $payloadHash) { throw 'App changed. Rebuild the setup.' }
    New-Item -ItemType Directory -Path $release -Force | Out-Null
    Copy-Item -LiteralPath $candidate -Destination $result -Force
    $checksum = Get-FileHash -LiteralPath $result -Algorithm SHA256
    Set-Content -LiteralPath (Join-Path $release 'SHA256SUMS.txt') -Encoding ascii -Value ($checksum.Hash.ToLowerInvariant() + '  KarMasali-Setup.exe')
    Write-Host "Built $result ($version)"
    $checksum
}
finally {
    $work = (Resolve-Path -LiteralPath $scratch).Path
    if ((Split-Path -Parent $work) -eq (Resolve-Path -LiteralPath $cache).Path -and
        (Split-Path -Leaf $work) -match '^[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $work -Recurse -Force
    }
}
