# Saved as UTF-8 with a byte order mark, so Windows PowerShell 5.1 reads the Kurmanji text right.
# Runs the app installer silently and checks that it installs the app and its Start menu entry,
# that the Kurmanji voice it brings speaks through System.Speech (the API the app uses), and that
# uninstalling the app removes the app but leaves the voice for screen readers.
#   installer.ps1 -Setup <dengjen-...-setup.exe>
param(
    [Parameter(Mandatory)][string]$Setup
)
$ErrorActionPreference = 'Stop'

function Assert([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw "FAILED: $Message" }
    Write-Host "ok: $Message"
}

function Invoke-Silently([string]$Path, [string]$Log) {
    $process = Start-Process -FilePath $Path -ArgumentList @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LOG=`"$Log`"") -Wait -PassThru
    if ($process.ExitCode -ne 0) {
        Get-Content $Log -ErrorAction SilentlyContinue | Select-Object -Last 40 | Write-Host
        throw "$Path failed with exit code $($process.ExitCode)"
    }
}

function Get-DengjenVoices {
    Add-Type -AssemblyName System.Speech
    $synthesizer = New-Object System.Speech.Synthesis.SpeechSynthesizer
    try {
        @($synthesizer.GetInstalledVoices() | Where-Object { $_.VoiceInfo.Name -like 'Dengjen*' } | ForEach-Object { $_.VoiceInfo.Name })
    } finally {
        $synthesizer.Dispose()
    }
}

$app = Join-Path $env:ProgramFiles 'Dengjen\App'
$shortcut = Join-Path $env:ProgramData 'Microsoft\Windows\Start Menu\Programs\Dengjen.lnk'

Invoke-Silently $Setup (Join-Path $env:TEMP 'dengjen-install.log')
Assert (Test-Path (Join-Path $app 'Dengjen.exe')) "the app is installed in $app"
Assert (Test-Path (Join-Path $app 'libdengjen_app.dll')) 'the native text library is installed beside it'
Assert (Test-Path $shortcut) 'the Start menu has a Dengjen entry'
$voices = @(Get-DengjenVoices)
Assert ($voices.Count -gt 0) "System.Speech lists $($voices[0])"

# Saving loads the voice DLL, which stays loaded for the life of the process, so it happens in a
# child process.
$wav = Join-Path $env:TEMP 'dengjen-app-smoke.wav'
# The voice appends one line per SAPI call here, which shows why speech went wrong if it did.
$env:DENGJEN_SAPI_LOG = Join-Path $env:TEMP 'dengjen-sapi.log'
$bytes = Start-Job -ArgumentList $voices[0], $wav -ScriptBlock {
    param($Voice, $Path)
    Add-Type -AssemblyName System.Speech
    $synthesizer = New-Object System.Speech.Synthesis.SpeechSynthesizer
    $synthesizer.SelectVoice($Voice)
    $synthesizer.SetOutputToWaveFile($Path)
    $synthesizer.Speak("Rojba$([char]0x15F), ez deng$([char]0xEA) Dengjen im.")
    $synthesizer.Dispose()
    (Get-Item $Path).Length
} | Wait-Job | Receive-Job
if ($bytes -le 16000) { Get-Content $env:DENGJEN_SAPI_LOG -ErrorAction SilentlyContinue | Write-Host }
Assert ($bytes -gt 16000) "the voice saves speech to a WAV file ($bytes bytes)"
Remove-Item Env:DENGJEN_SAPI_LOG

$uninstaller = Join-Path $app 'unins000.exe'
Assert (Test-Path $uninstaller) 'the uninstaller is installed'
Invoke-Silently $uninstaller (Join-Path $env:TEMP 'dengjen-uninstall.log')
# The uninstaller copies itself to a temporary folder and returns before that copy finishes.
$deadline = (Get-Date).AddSeconds(60)
while ((Test-Path $uninstaller) -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 500 }
Assert (-not (Test-Path (Join-Path $app 'Dengjen.exe'))) 'uninstalling removes the app'
Assert (-not (Test-Path $shortcut)) 'uninstalling removes the Start menu entry'
Assert (@(Get-DengjenVoices).Count -gt 0) 'the voice stays installed for screen readers'
