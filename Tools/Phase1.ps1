# Run in a fresh PowerShell process. Only child processes inherit these cache paths.
[CmdletBinding()]
param(
    [ValidateSet('Check','Prepare','Test','Build','Smoke','Verify','Handling','Race','RaceSoak','City','Playtest','PlayerChecks','Preview','Fleet','Look','Screens','Glance','Tour','Outlook','Weather','Speed','Traffic','Places','Rivals','Night','PresetChecks','RoadChecks','CareerChecks','Open')]
    [string]$Action = 'Check',
    [string]$Editor,
    [string]$Player,
    [ValidateSet('Low','High')]
    [string]$OnlyPreset,
    [switch]$HeavyRain,
    [string]$Views,
    [string]$Routes,
    [switch]$Pauses
)
if ($OnlyPreset -and $Action -ne 'PresetChecks') {
    throw '-OnlyPreset is for PresetChecks. Night always checks both settings.'
}
if ($HeavyRain -and $Action -ne 'PresetChecks') { throw '-HeavyRain is for PresetChecks.' }
if ($Views -and $Action -notin 'Weather','Outlook','Traffic','Places','Rivals') { throw '-Views is for Weather, Outlook, Traffic, Places and Rivals. It takes only the parts whose names match.' }
if ($Pauses -and $Action -ne 'PresetChecks') { throw '-Pauses is for PresetChecks.' }
if ($Routes -and $Action -ne 'PresetChecks') { throw '-Routes is for PresetChecks. It drives only the events whose IDs match.' }
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($root -notlike 'D:\*') { throw 'Use the D: project checkout.' }
$game = Join-Path $root Game
$local = Join-Path $root LocalOnly
$version = '6000.3.30f1'
if (!$Editor) { $Editor = "$local\Tools\Unity\$version\Editor\Unity.exe" }

# Only the four approved originals may enter Resources. Generated copies are ignored.
function Sync-MidnightRadio {
    $order = @(
        '4B3ABEA6F533D98DBCD58B77FBF924471A07181B3CC93785B9153C07A3F464FC',
        '4E9DF5809A13588584B40BA8C8572BFAE33A5A68CE970A6CF95734EE187BDF53',
        '43064A1313D22AB1A441A0B837B41B8AB50137DC17A52EAFD15F13063BE8CDE5',
        '3DDF69F9849821CA063BF6F5980B43343AA41524EC2B80CF5B4F9CA2204A3DB2'
    )
    $tracks = @{}
    foreach ($mp3 in Get-ChildItem -LiteralPath "$root\Music and Audio" -File -Filter *.mp3) {
        $tracks[(Get-FileHash -LiteralPath $mp3.FullName -Algorithm SHA256).Hash] = $mp3.FullName
    }
    for ($i=0; $i -lt $order.Count; $i++) {
        $hash = $order[$i]
        if (!$tracks.ContainsKey($hash)) { throw "Missing approved song $i. Check the originals and Credits.md." }
        $dest = "$game\Assets\Midnight\Content\Resources\NightRadio$i.mp3"
        if (!(Test-Path -LiteralPath $dest)) {
            Copy-Item -LiteralPath $tracks[$hash] -Destination $dest
        }
        if ((Get-FileHash -LiteralPath $dest).Hash -ne $hash) { throw "Unexpected audio file at $dest" }
        if (!(Test-Path -LiteralPath "$dest.meta")) {
            $guid=$hash.Substring(0,32).ToLowerInvariant()
            @("fileFormatVersion: 2","guid: $guid","AudioImporter:","  externalObjects: {}","  serializedVersion: 7","  defaultSettings:","    serializedVersion: 2","    loadType: 2","    sampleRateSetting: 0","    sampleRateOverride: 44100","    compressionFormat: 1","    quality: 0.8","    conversionMode: 0","    preloadAudioData: 0","  platformSettingOverrides: {}","  forceToMono: 0","  normalize: 0","  loadInBackground: 1","  ambisonic: 0","  3D: 0","  userData:","  assetBundleName:","  assetBundleVariant:") | Set-Content -LiteralPath "$dest.meta" -Encoding ASCII
        }
    }
}

function Assert-ProjectSources {
    $pin = Get-Content "$game\ProjectSettings\ProjectVersion.txt" -First 1
    if ($pin -ne "m_EditorVersion: $version") { throw "Wrong editor pin: $pin" }
    $packages = (Get-Content "$game\Packages\manifest.json" -Raw | ConvertFrom-Json).dependencies
    foreach ($package in 'com.unity.inputsystem','com.unity.render-pipelines.universal','com.unity.test-framework') {
        if ($packages.$package -notmatch '^\d+\.\d+\.\d+$') { throw "Check $package" }
    }
    $seen = @{}
    foreach ($asset in Get-ChildItem "$game\Assets" -Recurse -Force) {
        if ($asset.Name.StartsWith('.') -or $asset.Name.EndsWith('.meta')) { continue }
        $meta = Get-Content -LiteralPath ($asset.FullName + '.meta') -Raw
        if ($meta -notmatch '(?m)^guid: ([0-9a-f]{32})\s*$') { throw "Missing GUID: $asset" }
        $guid = $Matches[1]
        if ($seen.ContainsKey($guid)) { throw "Duplicate GUID: $guid" }
        $seen[$guid] = $asset.FullName
        if ($asset.Extension -eq '.asmdef') { Get-Content $asset.FullName -Raw | ConvertFrom-Json | Out-Null }
    }
    if ($seen.Count -lt 11) { throw 'Missing project sources.' }
    Write-Host "Source preflight passed for $($seen.Count) assets. Unity has not run in this step."
}

function Invoke-CheckedProcess([string]$Exe, [string[]]$Arguments, [string]$Log, [string]$Marker, [int]$Seconds) {
    $argLine = ($Arguments | ForEach-Object { '"' + $_ + '"' }) -join ' '
    $watch = [Diagnostics.Stopwatch]::StartNew()
    # Graphics and timing checks require a real swap chain. Keep background builds and AI stress runs hidden.
    $style = 'Hidden'
    if ($Exe -like '*\Midnight.exe' -and $Arguments -notcontains '-quayCheck') { $style = 'Normal' }
    $proc = Start-Process -FilePath $Exe -ArgumentList $argLine -WorkingDirectory $root -PassThru -WindowStyle $style
    $peak = 0L
    while (!$proc.WaitForExit(500)) {
        if ($watch.Elapsed.TotalSeconds -gt $Seconds) {
            throw "Timed out. Check PID $($proc.Id) and $Log before retrying."
        }
        $proc.Refresh()
        if (!$proc.HasExited) { $peak = [Math]::Max($peak,[long]$proc.PeakWorkingSet64) }
    }
    $elapsed = [Math]::Round($watch.Elapsed.TotalSeconds,2)
    "$Log elapsedSeconds=$elapsed peakWorkingSetMiB=$([math]::Round($peak/1MB)) exit=$($proc.ExitCode)" |
        Tee-Object -FilePath "$qa\metrics.txt" -Append | Out-Host
    if ($proc.ExitCode -ne 0 -or !(Test-Path $Log)) { throw "Failed, check $Log" }
    if ($Marker -and !(Select-String -LiteralPath $Log -SimpleMatch $Marker -Quiet)) { throw "Missing $Marker in $Log" }
    if (Select-String -LiteralPath $Log -Pattern 'error CS\d{4}|Shader error in|Unhandled Exception|NullReferenceException|MissingReferenceException|ArgumentException:|InvalidOperationException:|MIDNIGHT SMOKE FAILED|ReadPixels was called|QUAY CHECK FAILED' -Quiet) {
        throw "Compilation or runtime errors in $Log"
    }
}

function Invoke-EditorStage([string]$Name,[string[]]$Flags,[string]$Marker) {
    $log = "$qa\$Name.log"
    $argsForUnity = @('-batchmode','-projectPath',$game,'-buildTarget','StandaloneWindows64',
        '-logFile',$log,'-upmLogFile',"$qa\$Name-upm.log") + $Flags
    Invoke-CheckedProcess $Editor $argsForUnity $log $Marker 1800
}

$free = (Get-PSDrive D).Free
Write-Host "D: $([math]::Round($free/1GB,2)) GiB free. Editor found: $(Test-Path -LiteralPath $Editor)"
if ($free -lt 20GB) { throw 'Recheck D: peak usage and the 15 GiB reserve.' }
if ($Action -notin 'Check','Smoke','PlayerChecks','PresetChecks','RoadChecks','CareerChecks') {
    if ($Editor -notlike 'D:\*' -or !(Test-Path -LiteralPath $Editor -PathType Leaf)) {
        throw "Unity editor required on D: at $Editor or supply -Editor."
    }
    if ((Get-Item -LiteralPath $Editor).VersionInfo.ProductVersion -notlike "$version*") {
        throw "Use the pinned Unity Editor $version"
    }
    if (Test-Path "$game\Temp\UnityLockfile") { throw 'Close the Unity project before command-line runs.' }
}
if ($Action -notin 'Check','Smoke','PlayerChecks','PresetChecks','RoadChecks','CareerChecks') { Sync-MidnightRadio }
Assert-ProjectSources
if ($Action -eq 'Check') { return }
$qa = "$local\QA\$(Get-Date -Format yyyyMMdd-HHmmss-fff)"
$paths = @{
    TEMP = "$local\Temp"
    TMP = "$local\Temp"
    UPM_CACHE_ROOT = "$local\Cache\UPM"
    ASSETSTORE_CACHE_PATH = "$local\Cache\AssetStore"
    BEE_CACHE_DIRECTORY = "$local\Cache\Bee"
}
$previous = @{}
New-Item -ItemType Directory -Path $qa | Out-Null
try {
    foreach ($key in $paths.Keys) {
        $previous[$key] = [Environment]::GetEnvironmentVariable($key,'Process')
        New-Item -ItemType Directory -Force -Path $paths[$key] | Out-Null
        [Environment]::SetEnvironmentVariable($key,$paths[$key],'Process')
    }
    $paths | ConvertTo-Json | Set-Content "$qa\paths.json"
    if ($Action -eq 'Open') {
        Start-Process -FilePath $Editor -ArgumentList ('-projectPath "' + $game + '" -logFile "' + $qa + '\Editor.log" -upmLogFile "' + $qa + '\UPM.log"')
        return
    }
    if ($Action -in 'Prepare','Verify','Handling','Race','RaceSoak','City','Playtest','Night') {
        Invoke-EditorStage Prepare @('-executeMethod','Midnight.Editor.PhaseOneBuild.Prepare','-quit') 'MIDNIGHT PREPARE PASS'
        foreach ($item in 'Packages\packages-lock.json','Assets\Midnight\Scenes\Bootstrap.unity','Assets\Midnight\Scenes\TestTrack.unity','Assets\Midnight\Content\MidnightURP.asset') {
            if (!(Test-Path "$game\$item")) { throw "Setup did not produce $item" }
        }
        $bytes = (Get-ChildItem "$game\Library" -Recurse -File | Measure-Object Length -Sum).Sum
        "LibraryBytes=$bytes" | Add-Content "$qa\metrics.txt"
    }
    if ($Action -in 'Test','Verify','Handling','Race','RaceSoak','City','Playtest','Night') {
        $xml = "$qa\results.xml"
        Invoke-EditorStage Test @('-runTests','-testPlatform','EditMode','-assemblyNames','Midnight.Tests','-testResults',$xml) ''
        $tests = ([xml](Get-Content $xml -Raw)).'test-run'
        if ($tests.result -ne 'Passed' -or [int]$tests.passed -lt 24 -or [int]$tests.failed -ne 0) { throw "Check $xml" }
    }
    # Glance can repeat its views on an existing development player.
    if ($Action -in 'Build','Preview','Fleet','Look','Verify','Handling','Race','RaceSoak','City','Playtest','Night' -or ($Action -in 'Glance','Tour','Outlook','Weather','Speed','Traffic','Places','Rivals','Screens' -and !$Player)) {
        $method = if ($Action -eq 'Preview') { 'Preview' } else { 'Build' }
        Invoke-EditorStage Build @('-executeMethod',"Midnight.Editor.PhaseOneBuild.$method",'-quit') 'MIDNIGHT BUILD PASS'
        $line = (Select-String "$qa\Build.log" -Pattern 'MIDNIGHT BUILD PASS (.+?\.exe)' | Select-Object -Last 1)
        $Player = $line.Matches[0].Groups[1].Value.Replace('/','\')
        Write-Host "Windows $method output: $Player"
    }
    if ($Action -in 'Smoke','Preview','Verify','Handling','Race','RaceSoak','City','Playtest','Night','PlayerChecks') {
        if (!$Player -or !(Test-Path -LiteralPath $Player -PathType Leaf)) { throw 'Specify -Player with the built Midnight.exe.' }
        $Player = (Resolve-Path -LiteralPath $Player).Path
        if ($Player -notlike "$local\Builds\P1-*\Midnight.exe") { throw 'Expected a local Phase 1 build.' }
        $log = "$qa\Player.log"
        Invoke-CheckedProcess $Player @('-midnightSmoke','-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',$log) $log 'MIDNIGHT SMOKE PASS' 120
        if (!(Select-String -LiteralPath $log -SimpleMatch 'MIDNIGHT frames=180' -Quiet)) { throw 'No frame timings' }
        Select-String -LiteralPath $log -SimpleMatch 'MIDNIGHT ' | ForEach-Object { $_.Line }
    }
    if ($Action -eq 'Preview') {
        # Only package fresh Unity output. Never include a previous player profile or a debug folder.
        $base = Split-Path -Parent $Player
        $id = 'MidnightLivingSkies-' + (Split-Path -Leaf $base).Substring(3)
        $zip = "$local\Builds\$id.zip"
        $target = "$local\Builds\$id"
        if ((Test-Path -LiteralPath $zip) -or (Test-Path -LiteralPath $target)) { throw 'Build ID is in use.' }
        Add-Type -AssemblyName System.IO.Compression,System.IO.Compression.FileSystem
        $archive = [IO.Compression.ZipFile]::Open($zip,[IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($file in Get-ChildItem -LiteralPath $base -Recurse -File) {
                $rel = $file.FullName.Substring($base.Length + 1).Replace('\','/')
                if ($rel -match 'DoNotShip|PlayerData/|\.pdb$|\.log$|\.pm$') { continue }
                if ($rel -notmatch '^(Midnight\.exe|UnityCrashHandler64\.exe|UnityPlayer\.dll|WinPixEventRuntime\.dll|Midnight_Data/.+|MonoBleedingEdge/.+|D3D12/.+)$') {
                    throw "Review unexpected player file $rel"
                }
                [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$file.FullName,"Project Midnight/$rel",[IO.Compression.CompressionLevel]::Fastest) | Out-Null
            }
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,"$PSScriptRoot\HowToPlay.txt",'Project Midnight/HowToPlay.txt') | Out-Null
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,"$root\Credits.md",'Project Midnight/Credits.md') | Out-Null
            # Retain the licence and acknowledgement documents from each pinned package.
            $pins=(Get-Content "$game\Packages\packages-lock.json" -Raw | ConvertFrom-Json).dependencies
            foreach($pkg in $pins.PSObject.Properties) {
                if($pkg.Name -like 'com.unity.modules.*') { continue }
                $found = $false
                foreach($folder in Get-ChildItem -LiteralPath "$game\Library\PackageCache" -Directory -Filter ($pkg.Name+'@*')) {
                    $manifest=Get-Content -LiteralPath "$($folder.FullName)\package.json" -Raw | ConvertFrom-Json
                    if($manifest.name -ne $pkg.Name -or $manifest.version -ne $pkg.Value.version) { continue }
                    $prefix="Project Midnight/Notices/$($pkg.Name)-$($manifest.version)/"
                    foreach($doc in 'LICENSE.md','Third Party Notices.md') {
                        $src=Join-Path $folder.FullName $doc
                        if(Test-Path -LiteralPath $src) {
                            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$src,$prefix+$doc) | Out-Null
                            if($doc -eq 'LICENSE.md') { $found=$true }
                        }
                    }
                    break
                }
                if(!$found) { throw "Missing package licence for $($pkg.Name)" }
            }
        } finally { $archive.Dispose() }
        [IO.Compression.ZipFile]::ExtractToDirectory($zip,$target)
        $extracted = "$target\Project Midnight\Midnight.exe"
        $log = "$qa\Preview.log"
        Invoke-CheckedProcess $extracted @('-midnightSmoke','-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',$log) $log 'MIDNIGHT SMOKE PASS' 120
        Get-FileHash -LiteralPath $zip -Algorithm SHA256 | Format-List | Out-File "$qa\PreviewHash.txt" -Width 300
        Write-Host "Play $extracted"
        Write-Host "Offline preview $zip"
    }
    $inconclusive = $false
    if ($Action -in 'Handling','PlayerChecks') {
        $runs = foreach ($cap in 30,60,120) {
            $log = "$qa\Trial-$cap.log"
            Invoke-CheckedProcess $Player @('-midnightTrial',"$cap",'-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',$log) $log "MIDNIGHT TRIAL cap=$cap " 150
            $record = Select-String -LiteralPath $log -Pattern "MIDNIGHT TRIAL cap=$cap seconds=([\d.]+) metres=([\d.]+) fps=([\d.]+)" | Select-Object -Last 1
            if (!$record) { throw "Missing trial results in $log" }
            $values = $record.Matches[0].Groups
            [pscustomobject]@{
                Cap = $cap
                Seconds = [double]$values[1].Value
                Metres = [double]$values[2].Value
                ObservedFPS = [double]$values[3].Value
            }
        }
        $runs | Export-Csv -NoTypeInformation -Path "$qa\Handling.csv"
        $runs | Format-Table | Out-Host
        foreach ($metric in 'Seconds','Metres') {
            $stats = $runs | Measure-Object -Property $metric -Minimum -Maximum
            if ($stats.Minimum -le 0 -or $stats.Maximum / $stats.Minimum -gt 1.05) {
                throw "Investigate $metric in $qa\Handling.csv"
            }
        }
        foreach ($run in $runs) {
            if ([Math]::Abs($run.ObservedFPS/$run.Cap-1) -gt .1) {
                $inconclusive = $true
                Write-Warning "Frame target not sustained. Review $qa\Handling.csv before accepting this trial."
            }
        }
    }
    if ($Action -in 'Look','Night') {
        $log = "$qa\Look.log"
        Invoke-CheckedProcess $Player @('-midnightLook','-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',$log) $log 'MIDNIGHT LOOK PASS' 300
        Select-String -LiteralPath $log -CaseSensitive -Pattern '^MIDNIGHT ' | ForEach-Object { $_.Line }
    }
    if ($Action -in 'Glance','Tour','Outlook','Weather','Speed','Traffic','Places','Rivals','Screens','PresetChecks','RoadChecks','CareerChecks') {
        if (!$Player) { throw 'Specify the development build with -Player.' }
        $Player = (Resolve-Path -LiteralPath $Player).Path
        if ($Player -notlike "$local\Builds\P1-*\Midnight.exe") { throw 'Use the local development player.' }
    }
    if ($Action -eq 'Glance') {
        # Fixed views on both presets with the frame cap off. Use it before and after a visual change.
        $log = "$qa\Glance.log"
        Invoke-CheckedProcess $Player @('-midnightGlance','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080','-logFile',$log) $log 'MIDNIGHT GLANCE PASS' 180
        Select-String -LiteralPath $log -Pattern '^MIDNIGHT GLANCE' | ForEach-Object { $_.Line }
    }
    if ($Action -eq 'Screens') {
        # Every interface screen at both supported picture sizes.
        foreach ($size in '1280x720','1920x1080') {
            $w,$h = $size.Split('x')
            $log = "$qa\$size\Screens.log"
            New-Item -ItemType Directory -Force -Path (Split-Path $log) | Out-Null
            Invoke-CheckedProcess $Player @('-midnightScreens','-screen-fullscreen','0','-screen-width',$w,'-screen-height',$h,'-logFile',$log) $log 'MIDNIGHT SCREENS PASS' 240
        }
    }
    if ($Action -eq 'Tour') {
        # The rebuilt districts from fixed driving and pavement views.
        $log = "$qa\Tour.log"
        Invoke-CheckedProcess $Player @('-midnightTour','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080','-logFile',$log) $log 'MIDNIGHT TOUR PASS' 240
        Select-String -LiteralPath $log -Pattern '^MIDNIGHT GLANCE' | ForEach-Object { $_.Line }
    }
    if ($Action -eq 'Outlook') {
        # Towers, the far skyline and street trees from fixed driving and pavement views.
        $log = "$qa\Outlook.log"
        $some = if ($Views) { @('-midnightViews',$Views) } else { @() }
        Invoke-CheckedProcess $Player (@('-midnightOutlook','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080','-logFile',$log) + $some) $log 'MIDNIGHT OUTLOOK PASS' 240
        Select-String -LiteralPath $log -Pattern '^MIDNIGHT GLANCE' | ForEach-Object { $_.Line }
    }
    if ($Action -eq 'Weather') {
        # -Views Daylight checks the solar cycle, shafts, weather and both graphics presets.
        # The same places in every kind of weather, then the car, the tunnel and a race in heavy rain.
        $log = "$qa\Weather.log"
        $some = if ($Views) { @('-midnightViews',$Views) } else { @() }
        Invoke-CheckedProcess $Player (@('-midnightWeather','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080','-logFile',$log) + $some) $log 'MIDNIGHT WEATHER PASS' 240
        Select-String -LiteralPath $log -Pattern '^MIDNIGHT GLANCE' | ForEach-Object { $_.Line }
    }
    if ($Action -eq 'Speed') {
        # Moments at speed, each with and without motion blur, and the middle of Garage Quay.
        $log = "$qa\Speed.log"
        Invoke-CheckedProcess $Player @('-midnightSpeed','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080','-logFile',$log) $log 'MIDNIGHT SPEED PASS' 240
        Select-String -LiteralPath $log -Pattern '^MIDNIGHT (GLANCE|SPEED)' | ForEach-Object { $_.Line }
    }
    if ($Action -eq 'Traffic') {
        # Everyday traffic: pictures, a long drive on both presets, a blocked lane, bumps and the way into races.
        # -Views takes some of Kinds, Streets, Drive, Block, Bump and Races.
        $log = "$qa\Traffic.log"
        $some = if ($Views) { @('-midnightViews',$Views) } else { @() }
        Invoke-CheckedProcess $Player (@('-midnightTraffic','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080','-logFile',$log) + $some) $log 'MIDNIGHT TRAFFIC PASS' 720
        Select-String -LiteralPath $log -Pattern '^MIDNIGHT (GLANCE|TRAFFIC)' | ForEach-Object { $_.Line }
    }
    if ($Action -eq 'Places') {
        # Race starts, meets, shops and route guidance on the streets, with the way back after a race.
        # -Views takes some of Return, Starts, Stops, Way and Pace.
        $log = "$qa\Places.log"
        $some = if ($Views) { @('-midnightViews',$Views) } else { @() }
        Invoke-CheckedProcess $Player (@('-midnightPlaces','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080','-logFile',$log) + $some) $log 'MIDNIGHT PLACES PASS' 900
        Select-String -LiteralPath $log -Pattern '^MIDNIGHT (GLANCE|PLACES)' | ForEach-Object { $_.Line }
    }
    if ($Action -eq 'Rivals') {
        # Rivals on the street, duels, speed cameras and the special race rules.
        # -Views takes some of Lists, Cameras, Duels, Rules and Cruise.
        $log = "$qa\Rivals.log"
        $some = if ($Views) { @('-midnightViews',$Views) } else { @() }
        Invoke-CheckedProcess $Player (@('-midnightRivals','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080','-logFile',$log) + $some) $log 'MIDNIGHT RIVALS PASS' 900
        Select-String -LiteralPath $log -Pattern '^MIDNIGHT (GLANCE|RIVALS)' | ForEach-Object { $_.Line }
    }
    if ($Action -in 'Night','PresetChecks') {
        # Every route in its own weather, or all of them in the heaviest rain with -HeavyRain.
        $storm = @(if ($HeavyRain) { '-midnightHeavy' })
        if ($Routes) { $storm += @('-midnightRoutes',$Routes) }
        # -Pauses writes down what the game waited for when a picture was slow: lines MIDNIGHT SLOW in the log.
        if ($Pauses) { $storm += '-midnightPauses' }
        foreach ($preset in 'Low','High') {
            if ($OnlyPreset -and $OnlyPreset -ne $preset) { continue }
            $log = "$qa\$preset.log"
            $w,$h = if ($preset -eq 'Low') { '1280','720' } else { '1920','1080' }
            Invoke-CheckedProcess $Player (@("-midnight$preset",'-screen-fullscreen','0','-screen-width',$w,'-screen-height',$h,'-logFile',$log) + $storm) $log "MIDNIGHT $preset PASS" 1400
            $specs = (Get-Content "$game\Assets\Midnight\Content\Resources\CityEvents.json" -Raw -Encoding UTF8 | ConvertFrom-Json).events | Where-Object { !$Routes -or $_.id -match $Routes }
            $specs = @($specs)
            $checks = @(Select-String -LiteralPath $log -Pattern '^MIDNIGHT ROUTE ')
            if ($checks.Count -ne $specs.Count) { throw "Incomplete $preset route set" }
            foreach ($spec in $specs) {
                if (!($checks.Line -match ("^MIDNIGHT ROUTE $preset " + [regex]::Escape($spec.id) + " .* recoveries=0$"))) {
                    throw "Missing $preset run for $($spec.id)"
                }
            }
            Select-String -LiteralPath $log -Pattern '^MIDNIGHT (RENDER|SETTING)' | ForEach-Object { $_.Line }
        }
    }
    if ($Action -eq 'Fleet') {
        $log = "$qa\Fleet.log"
        Invoke-CheckedProcess $Player @('-midnightFleet','-screen-fullscreen','0','-screen-width','960','-screen-height','540','-logFile',$log) $log 'MIDNIGHT FLEET PASS' 600
        Select-String -LiteralPath $log -SimpleMatch 'MIDNIGHT ' | ForEach-Object { $_.Line }
    }
    if ($Action -in 'Playtest','City','PlayerChecks','CareerChecks') {
        foreach ($stage in 'Journey','Reload') {
            $log = "$qa\$stage.log"
            Invoke-CheckedProcess $Player @("-midnight$stage",'-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',$log) $log "MIDNIGHT $($stage.ToUpperInvariant()) PASS" 1500
            Select-String -LiteralPath $log -SimpleMatch 'MIDNIGHT ' | ForEach-Object { $_.Line }
        }
    }
    if ($Action -in 'RaceSoak','City','PlayerChecks','RoadChecks') {
        $log = "$qa\QuayCheck.log"
        Invoke-CheckedProcess $Player @('-quayCheck','-screen-fullscreen','0','-screen-width','960','-screen-height','540','-logFile',$log) $log 'QUAY CHECK PASS' 4000
        $finished = @(Select-String -LiteralPath $log -Pattern 'QUAY FINISH run=\d+ seconds=[0-9.,]+ recoveries=0')
        $events = (Get-Content "$game\Assets\Midnight\Content\Resources\CityEvents.json" -Raw -Encoding UTF8 | ConvertFrom-Json).events
        if ($finished.Count -ne $events.Count) { throw "Expected $($events.Count) clean races. Review $log" }
        foreach ($spec in $events) {
            if (!($finished.Line -match (" id=" + [regex]::Escape($spec.id) + " .* rivals=" + $spec.rivals + " "))) {
                throw "Missing finish or incorrect rival count for $($spec.id)"
            }
        }
        if (!(Select-String -LiteralPath $log -SimpleMatch 'CITY SURVEY PASS' -Quiet)) { throw 'Road survey missing.' }
        $finished | ForEach-Object { $_.Line }
    }
    if ($inconclusive) { throw "Review actual frame rates in $qa\Handling.csv" }
    Write-Host "Completed $Action. Evidence in $qa"
}
finally {
    foreach ($key in $previous.Keys) { [Environment]::SetEnvironmentVariable($key,$previous[$key],'Process') }
}
