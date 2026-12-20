# Run the actual standalone player. Each check uses a new process and
# any character saves it creates are isolated under Logs/JourneyTests.
[CmdletBinding()]
param(
    [ValidateSet('journeyCheck','controlCheck','roadCheck','ascendCheck','bellCheck','artsCheck','yardCheck','meditationCheck',
        'reactionCheck','endCheck','wizardCheck','motionCheck','motionStudyCheck','portraitCheck','headCheck','lotusCheck','stockHead',
        'patrolCheck','realmCheck','combatCheck','beastCheck','flightCheck','nightCheck',
        'abbeyDuel','crownDuel','dawnDuel','fenCheck','barrowWalk','rookWalk','cisternWalk','kilnCheck','barrowCheck','cisternCheck','timberCheck','lampCheck','underfootCheck','alpineCheck','faultCheck','kiteCheck','refugeCheck','convoyCheck','rookCheck','liftCheck','ridgeSurvey','caravanCheck','kilnDuel','barrowDuel','cisternDuel','rookDuel','waterCheck','weatheringCheck','bearingCheck','terraceCheck','valleyCheck','linkCheck','jadeCheck',
        'westCheck','eastCheck','southCheck','earthCheck','coverCheck','crownCheck','atlasCheck','detourCheck','planCheck','abbeyCheck','postCheck','hearthCheck','dawnCheck','legacyCheck','treasureCheck',
        'physicsCheck','ruinCheck','stoneCheck','runeCheck','floorGuideCheck','routeCheck','foundationCheck','supportCheck','guideCheck','aimCheck','breakAudit','resetCheck','grimoireCheck','spellCheck','artCheck','veilTest',
        'tourCheck','ridgeCheck','signalCheck','packBench','veilBench','regionBench','interfaceCheck','windowRoad','windowDuel','windowPlans','windowFloors','windowRoutes','windowAtlas','windowDetours','windowMotion','windowYard','windowMeditation')]
    [string[]]$Checks = @('journeyCheck','controlCheck','roadCheck'),
    [switch]$Build,
    [switch]$All,
    [switch]$LowImpact,
    [switch]$Mastery,
    [switch]$Timings,
    [switch]$ShowInterface
)
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$player = Join-Path $project 'Builds/Windows/Wizarder.exe'
if ($Build) {
    & (Join-Path $PSScriptRoot 'Build-Windows.ps1')
}
if (!(Test-Path -LiteralPath $player -PathType Leaf)) {
    throw "Missing $player. Use -Build to create the standalone player."
}

$destination = Join-Path $project ('Logs/Checks/' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $destination -Force | Out-Null
if ($All) {
    $Checks = @('journeyCheck','controlCheck','yardCheck','meditationCheck','ascendCheck','patrolCheck','wizardCheck','motionCheck','motionStudyCheck',
        'portraitCheck','headCheck','lotusCheck','stockHead','artCheck','realmCheck','nightCheck','combatCheck','flightCheck',
        'beastCheck','physicsCheck','ruinCheck','stoneCheck','runeCheck','floorGuideCheck','routeCheck','foundationCheck','resetCheck','spellCheck','grimoireCheck','artsCheck','reactionCheck',
        'westCheck','eastCheck','southCheck','earthCheck','coverCheck','crownCheck','atlasCheck','detourCheck','planCheck','abbeyCheck',
        'postCheck','hearthCheck','dawnCheck','legacyCheck','treasureCheck','supportCheck','guideCheck','aimCheck','breakAudit',
        'abbeyDuel','crownDuel','dawnDuel','fenCheck','barrowWalk','rookWalk','cisternWalk','kilnCheck','barrowCheck','cisternCheck','timberCheck','lampCheck','underfootCheck','alpineCheck','faultCheck','kiteCheck','refugeCheck','convoyCheck','rookCheck','liftCheck','ridgeSurvey','caravanCheck','kilnDuel','barrowDuel','cisternDuel','rookDuel','waterCheck','weatheringCheck','bearingCheck','terraceCheck','valleyCheck','linkCheck','jadeCheck','bellCheck','signalCheck','veilTest','roadCheck','endCheck','ridgeCheck','tourCheck')
}
if ($Mastery -and $Checks -notcontains 'tourCheck') { $Checks += 'tourCheck' }
if ($Timings) { $Checks += @('realmCheck','packBench','veilBench','regionBench') }
if ($ShowInterface) { $Checks += @('interfaceCheck','windowPlans','windowFloors','windowRoutes','windowAtlas','windowDetours','windowMotion','windowYard','windowMeditation','windowRoad','windowDuel') }

$results = foreach ($name in ($Checks | Select-Object -Unique)) {
    $log = Join-Path $destination "$name.log"
    $mode = '-batchmode'
    $style = 'Hidden'
    $options = "-$name"
    $minutes = 6
    if ($LowImpact -or $name -eq 'stockHead') { $options += ' -lowImpact' }
    if ($name -eq 'realmCheck' -and $Timings) { $options += ' -realmTiming' }
    if ($name -eq 'stockHead') { $options += ' -portraitCheck' }
    if ($name -eq 'tourCheck') {
        $minutes = 30
        if ($Mastery) { $options += ' -mastery'; $minutes = 90 }
    }
    if ($name -in 'interfaceCheck','windowPlans','windowFloors','windowRoutes','windowAtlas','windowDetours','windowMotion','windowYard','windowMeditation') {
        $mode = '-screen-fullscreen 0 -screen-width 1440 -screen-height 900'
        if ($name -eq 'windowYard') { $options = '-yardCheck -screenTest' }
        if ($name -eq 'windowMeditation') { $options = '-meditationCheck -screenTest' }
        if ($name -eq 'windowMotion') { $options = '-motionStudyCheck -screenTest' }
        if ($name -eq 'windowFloors') { $options = '-floorGuideCheck -screenTest' }
        if ($name -eq 'windowRoutes') { $options = '-routeCheck -screenTest' }
        if ($name -eq 'windowPlans') { $options = '-planCheck -screenTest' }
        if ($name -eq 'windowAtlas') { $options = '-atlasCheck -screenTest' }
        if ($name -eq 'windowDetours') { $options = '-detourCheck -screenTest' }
        $style = 'Normal'
        $minutes = 2
    }
    if ($name -in 'windowRoad','windowDuel') {
        $mode = '-screen-fullscreen 1 -window-mode borderless -screen-width 1920 -screen-height 1200'
        $options = if ($name -eq 'windowRoad') { '-roadCheck' } else { '-endCheck' }
        $style = 'Normal'
        $minutes = 3
    }
    Write-Host "Running $name"
    $clock = [System.Diagnostics.Stopwatch]::StartNew()
    $arguments = '{0} -force-d3d11 {1} -logFile "{2}"' -f $mode,$options,$log
    $process = Start-Process -FilePath $player -ArgumentList $arguments -WindowStyle $style -PassThru
    $completed = $process.WaitForExit($minutes * 60000)
    if (!$completed) {
        # Only the child created for this check can time out here.
        if (!$process.HasExited) { $process.Kill(); $process.WaitForExit() }
        Write-Warning "$name did not exit within $minutes minutes."
    }
    $clock.Stop()
    $written = Test-Path -LiteralPath $log -PathType Leaf
    $unexpected = !$written
    if ($written) {
        # JourneyCheck deliberately damages a temporary JSON record to test
        # recovery. A parse warning about that fixture is expected.
        $unexpected = Select-String -LiteralPath $log -Quiet -Pattern '^\w+(?:\.\w+)*Exception:|^Shader error|^Assertion failed|check passed=False'
    }
    $ok = $completed -and $process.ExitCode -eq 0 -and !$unexpected
    if (!$ok) { Write-Warning "Check $name failed. See $log" }
    $process.Dispose()
    [PSCustomObject]@{
        Check = $name
        Passed = $ok
        Seconds = [Math]::Round($clock.Elapsed.TotalSeconds,2)
        Log = $log
    }
}
$results | Export-Csv -LiteralPath (Join-Path $destination 'summary.csv')
$results | Format-Table -AutoSize
if ($results | Where-Object { !$_.Passed }) { throw "One or more checks failed. See $destination" }
