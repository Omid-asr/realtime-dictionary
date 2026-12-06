# Installs the Realtime Dictionary tray app for this Windows user, in one step:
#   1. builds it as one program that carries its own .NET;
#   2. closes the copy that is running, if any;
#   3. puts the program in this user's programs folder, with the licences of what it is made of;
#   4. makes its shortcuts in the Start menu and on the desktop;
#   5. starts it. From then on, Windows starts it at sign-in.
# No administrator rights are needed. Run it again to put a newer build in place: the reader's
# Notebook, settings and API key are in another folder (%LOCALAPPDATA%\RealtimeDictionary),
# which this never touches. The build is made in a temporary folder, so the project's own
# build folders stay as they were.
#
# Needs the .NET 10 SDK. The easiest way to run it is install.cmd, in the project's folder.
#
# -TrialDataFolder installs a trial copy instead, for trying a build without touching the
# reader's own copy: it keeps its data in that folder, runs beside the reader's copy, is out of
# the extension's reach, and is started in the background (AppCopy, in Program.cs). Its program
# and shortcuts go in that folder too, unless -InstallFolder and -ShortcutFolders say where.
[CmdletBinding()]
param(
    [string]$TrialDataFolder,
    [string]$InstallFolder,
    [string[]]$ShortcutFolders
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$programName = 'RealtimeDictionary.exe'
$shortcutName = 'Realtime Dictionary.lnk'
$trialOption = '--trial-data-folder'

function Find-Dotnet {
    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet\dotnet.exe'),
        (Get-Command dotnet -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -First 1)
    )
    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path $candidate) -and (@(& $candidate --list-sdks) -match '^10\.')) { return $candidate }
    }
    throw 'The .NET 10 SDK is not installed. Install it from https://dot.net, then run this again.'
}

# A command line's arguments, each in quotes when it has a space. Backslashes just before a
# closing quote are doubled, as Windows programs read them.
function Join-Arguments([string[]]$arguments) {
    ($arguments | ForEach-Object { if ($_ -match '\s') { '"' + ($_ -replace '(\\+)$', '$1$1') + '"' } else { $_ } }) -join ' '
}

function Start-Program([string]$path, [string[]]$arguments) {
    [Diagnostics.Process]::Start($path, (Join-Arguments $arguments))
}

# Runs the program, waits for it to end, and gives back the number it ended with.
function Invoke-Program([string]$path, [string[]]$arguments) {
    $process = Start-Program $path $arguments
    $process.WaitForExit()
    $process.ExitCode
}

# Stops the reader's own copy in this Windows session, whatever its build. A trial copy has the
# trial option on its command line, and is left alone.
function Stop-ReadersCopy {
    $session = (Get-Process -Id $PID).SessionId
    $copies = @(Get-CimInstance Win32_Process -Filter "Name = '$programName'" |
        Where-Object { $_.SessionId -eq $session -and $_.CommandLine -notlike "*$trialOption*" })
    foreach ($copy in $copies) {
        Stop-Process -Id $copy.ProcessId -Force -ErrorAction SilentlyContinue
        Wait-Process -Id $copy.ProcessId -Timeout 10 -ErrorAction SilentlyContinue
    }
}

# Copies the program over the one in place. The program that just closed can hold its file for
# a moment, so a copy that fails is tried again for ten seconds.
function Copy-Program([string]$from, [string]$to) {
    for ($try = 1; ; $try++) {
        try {
            Copy-Item -LiteralPath $from -Destination $to -Force
            return
        }
        catch {
            if ($try -ge 20) { throw }
            Start-Sleep -Milliseconds 500
        }
    }
}

if ($TrialDataFolder) {
    $TrialDataFolder = [IO.Path]::GetFullPath($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($TrialDataFolder))
    if (-not $InstallFolder) { $InstallFolder = Join-Path $TrialDataFolder 'Program' }
    if (-not $ShortcutFolders) { $ShortcutFolders = @(Join-Path $TrialDataFolder 'Shortcuts') }
    $trial = @($trialOption, $TrialDataFolder)
    $start = @('--background') + $trial
}
else {
    if (-not $InstallFolder) { $InstallFolder = Join-Path $env:LOCALAPPDATA 'Programs\Realtime Dictionary' }
    if (-not $ShortcutFolders) { $ShortcutFolders = @([Environment]::GetFolderPath('Programs'), [Environment]::GetFolderPath('Desktop')) }
    $trial = @()
    $start = @()
}
$program = Join-Path $InstallFolder $programName

$build = Join-Path ([IO.Path]::GetTempPath()) ('RealtimeDictionary-install-' + [Guid]::NewGuid().ToString('N'))
try {
    # 1. Build, in the temporary folder.
    $dotnet = Find-Dotnet
    $runtime = if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64') { 'win-arm64' } else { 'win-x64' }
    Write-Host 'Building the app. The first time this takes a few minutes...'
    & $dotnet publish (Join-Path $PSScriptRoot 'src\RealtimeDictionary') --nologo -v quiet -c Release -r $runtime `
        --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:DebugType=none -p:IsTransformWebConfigDisabled=true `
        --artifacts-path (Join-Path $build 'work') -o (Join-Path $build 'program')
    if ($LASTEXITCODE -ne 0) { throw 'The build failed. Nothing was installed.' }
    $built = Join-Path $build "program\$programName"

    # 2. Close the running copy: the new program asks it to exit and waits until it has
    #    (Program.cs, "--exit"). A build from before the install step doesn't hear the request:
    #    the reader's own copy is then stopped.
    Write-Host 'Closing the app if it is running. This can take half a minute...'
    $closed = (Invoke-Program $built (@('--exit') + $trial)) -eq 0
    if (-not $closed -and -not $TrialDataFolder) {
        Stop-ReadersCopy
        $closed = (Invoke-Program $built (@('--exit') + $trial)) -eq 0
    }
    if (-not $closed) { throw 'The running app did not close. Exit it from its icon by the clock, then run this again.' }

    # 3. Put the program in place, with the licences. If it can't be, the one that was there starts again.
    New-Item -ItemType Directory -Path $InstallFolder -Force | Out-Null
    try {
        Copy-Program $built $program
    }
    catch {
        if (Test-Path $program) { [void](Start-Program $program $start) }
        throw "The new program could not be put in place, so the app that was there was started again. $($_.Exception.Message)"
    }
    $licenses = Join-Path $InstallFolder 'licenses'
    New-Item -ItemType Directory -Path $licenses -Force | Out-Null
    Copy-Item -Path (Join-Path $repo 'THIRD-PARTY-NOTICES.md') -Destination $InstallFolder -Force
    Copy-Item -Path (Join-Path $PSScriptRoot 'licenses\*') -Destination $licenses -Force
    Copy-Item -Path (Join-Path $repo 'extension\src\fonts\Vazirmatn-OFL.txt') -Destination $licenses -Force

    # 4. The shortcuts.
    $shell = New-Object -ComObject WScript.Shell
    foreach ($folder in $ShortcutFolders) {
        New-Item -ItemType Directory -Path $folder -Force | Out-Null
        $shortcut = $shell.CreateShortcut((Join-Path $folder $shortcutName))
        $shortcut.TargetPath = $program
        $shortcut.Arguments = Join-Arguments $trial
        $shortcut.WorkingDirectory = $InstallFolder
        $shortcut.IconLocation = "$program,0"
        $shortcut.Description = 'Realtime Dictionary'
        $shortcut.Save()
    }

    # 5. Start it: with its main window; a trial copy in the background.
    [void](Start-Program $program $start)
}
finally {
    Remove-Item -LiteralPath $build -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host ''
Write-Host "Installed in $InstallFolder, and started."
if ($TrialDataFolder) { Write-Host "A trial copy, with its data in $TrialDataFolder. It doesn't start with Windows." }
else { Write-Host 'It has shortcuts in the Start menu and on the desktop, and Windows starts it when you sign in.' }
