# Adds Android support to Unity 6000.7.1f1, so Slip Trainer can be built as a headset app.
# Needs administrator rights, because Unity lives in Program Files.
# Every address and folder below comes from Unity's own modules.json.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$unity = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1'
$android = "$unity\Editor\Data\PlaybackEngines\AndroidPlayer"
$sdk = "$android\SDK"
$downloads = Join-Path $PSScriptRoot 'downloads'
$google = 'https://dl.google.com/android/repository'

# Into: where the zip is unpacked. From/To: the unpacked folder and its final name.
$parts = @(
    @{ Name = 'NDK';                File = 'android-ndk-r27c-windows.zip';                   Size = 781511249; Into = $android;              From = 'android-ndk-r27c'; To = 'NDK' }
    @{ Name = 'CMake';              File = 'cmake-3.22.1-windows.zip';                       Size = 16116742;  Into = "$sdk\cmake\3.22.1";   From = '';                 To = '' }
    @{ Name = 'Build tools';        File = 'build-tools_r36_windows.zip';                    Size = 58699878;  Into = "$sdk\build-tools";    From = 'android-16';       To = '36.0.0' }
    @{ Name = 'Platform tools';     File = 'platform-tools_r37.0.1-win.zip';                 Size = 8044989;   Into = $sdk;                  From = '';                 To = '' }
    @{ Name = 'Platform 34';        File = 'platform-34-ext7_r02.zip';                       Size = 63180079;  Into = "$sdk\platforms";      From = '';                 To = '' }
    @{ Name = 'Platform 36';        File = 'platform-36_r02.zip';                            Size = 65878410;  Into = "$sdk\platforms";      From = '';                 To = '' }
    @{ Name = 'Platform 37';        File = 'platform-37.0_r02.zip';                          Size = 67281901;  Into = "$sdk\platforms";      From = '';                 To = '' }
    @{ Name = 'Command line tools'; File = 'commandlinetools-win-15641748_latest.zip';       Size = 151965705; Into = "$sdk\cmdline-tools";  From = 'cmdline-tools';    To = '21.0' }
)

function Expand-Zip($zip, $into) {
    New-Item -ItemType Directory -Force $into | Out-Null
    & "$env:SystemRoot\System32\tar.exe" -xf $zip -C $into
    if ($LASTEXITCODE -ne 0) { throw "Could not unpack $zip" }
}

Start-Transcript -Path (Join-Path $PSScriptRoot 'install-log.txt') -Force | Out-Null
try {
    $admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    if (-not $admin) { throw 'This needs administrator rights. Start it with the command Claude gave you.' }
    if (Get-Process Unity -ErrorAction SilentlyContinue) { throw 'Unity is open. Close it and run this again.' }

    Write-Host ''
    Write-Host 'Google''s Android SDK and NDK have licence terms. Read them here:'
    Write-Host '  https://developer.android.com/studio/terms'
    if ((Read-Host 'Type YES if you accept them').Trim() -ne 'YES') { throw 'Not accepted, so nothing was installed.' }

    Write-Host '1/3  Installing Unity Android support. This takes several minutes...'
    $setup = Join-Path $downloads 'UnityAndroidSupport.exe'
    $signature = Get-AuthenticodeSignature $setup
    if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'Unity Technologies') { throw 'The Unity installer is not correctly signed.' }
    $run = Start-Process $setup -ArgumentList "/S /D=$unity" -Wait -PassThru
    if ($run.ExitCode -ne 0 -or -not (Test-Path $android)) { throw "The Unity installer failed (code $($run.ExitCode))." }

    Write-Host '2/3  Installing Java...'
    if (-not (Test-Path "$android\OpenJDK\bin\java.exe")) { Expand-Zip (Join-Path $downloads 'openjdk.zip') "$android\OpenJDK" }

    Write-Host '3/3  Downloading and installing Google''s Android tools (about 1.2 GB)...'
    foreach ($part in $parts) {
        $final = if ($part.To) { Join-Path $part.Into $part.To } else { $null }
        if ($final -and (Test-Path $final)) { Write-Host "     $($part.Name): already there"; continue }
        Write-Host "     $($part.Name)"
        $zip = Join-Path $downloads $part.File
        if (-not (Test-Path $zip) -or (Get-Item $zip).Length -ne $part.Size) {
            & "$env:SystemRoot\System32\curl.exe" -fL --retry 5 -sS -o $zip "$google/$($part.File)"
            if ($LASTEXITCODE -ne 0 -or (Get-Item $zip).Length -ne $part.Size) { throw "Could not download $($part.Name)." }
        }
        Expand-Zip $zip $part.Into
        if ($final) { Rename-Item (Join-Path $part.Into $part.From) $part.To }
    }

    Write-Host ''
    Write-Host 'Done. Go back to Claude and say the tools are installed.' -ForegroundColor Green
}
catch {
    Write-Host ''
    Write-Host "Stopped: $($_.Exception.Message)" -ForegroundColor Red
}
Stop-Transcript | Out-Null
Read-Host 'Press Enter to close'
