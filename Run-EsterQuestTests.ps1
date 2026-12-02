param(
    [string]$UnityPath,
    [string]$TestFilter
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$projectRoot = [System.IO.Path]::GetFullPath($PSScriptRoot)
$projectVersion = Join-Path $projectRoot 'ProjectSettings\ProjectVersion.txt'
if (-not (Test-Path -LiteralPath $projectVersion)) {
    throw "Unity project settings were not found at $projectRoot"
}

$versionText = Get-Content -LiteralPath $projectVersion -Raw
$versionMatch = [regex]::Match($versionText, '(?m)^m_EditorVersion:\s*(\S+)')
if (-not $versionMatch.Success) {
    throw "Could not read the Unity editor version from $projectVersion"
}
if ([string]::IsNullOrWhiteSpace($UnityPath)) {
    $UnityPath = Join-Path 'C:\Program Files\Unity\Hub\Editor' (
        $versionMatch.Groups[1].Value + '\Editor\Unity.exe')
}
if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
    throw "Unity editor not found at $UnityPath. Pass -UnityPath with your Unity.exe path."
}

# Keep the project's open Unity editor untouched. Only the three source
# directories below are mirrored into this disposable, warmed test project.
$stagingRoot = [System.IO.Path]::GetFullPath((Join-Path $projectRoot 'docs\superpowers\_qa-staging-20261030'))
$workspacePrefix = $projectRoot.TrimEnd('\') + '\'
if (-not $stagingRoot.StartsWith($workspacePrefix, [System.StringComparison]::OrdinalIgnoreCase) -or
    $stagingRoot -eq $projectRoot) {
    throw "Unsafe test project path: $stagingRoot"
}
New-Item -ItemType Directory -Path $stagingRoot -Force | Out-Null
if (((Get-Item -LiteralPath $stagingRoot).Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
    throw "The test project directory cannot be a link: $stagingRoot"
}

Write-Host 'Save your Unity changes before this run. Syncing the saved project into an isolated test copy...'
foreach ($directory in @('Assets', 'Packages', 'ProjectSettings')) {
    $source = Join-Path $projectRoot $directory
    $destination = [System.IO.Path]::GetFullPath((Join-Path $stagingRoot $directory))
    $stagingPrefix = $stagingRoot.TrimEnd('\') + '\'
    if (-not $destination.StartsWith($stagingPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Unsafe mirror destination: $destination"
    }
    if (Test-Path -LiteralPath $destination) {
        if (((Get-Item -LiteralPath $destination).Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
            throw "Mirror destination cannot be a link: $destination"
        }
    }
    & robocopy.exe $source $destination /MIR /XJ /R:1 /W:1 /NFL /NDL /NP /NJH /NJS | Out-Null
    if ($LASTEXITCODE -ge 8) {
        throw "Copying $directory into the isolated test project failed (robocopy exit $LASTEXITCODE)."
    }
}

$runName = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
$outputDirectory = Join-Path $projectRoot ("Temp\EsterQuestAutomaticTests\" + $runName)
New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
$xmlPath = Join-Path $outputDirectory 'results.xml'
$logPath = Join-Path $outputDirectory 'unity.log'
$summaryPath = Join-Path $outputDirectory 'summary.txt'

if ([string]::IsNullOrWhiteSpace($TestFilter)) {
    Write-Host 'Running all Unity EditMode tests, including the room progression UnityTests...'
} else {
    Write-Host "Running Unity EditMode tests matching $TestFilter..."
}
$unityArguments = '-batchmode -nographics -projectPath "{0}" -runTests -testPlatform EditMode -testResults "{1}" -logFile "{2}"' -f $stagingRoot, $xmlPath, $logPath
if (-not [string]::IsNullOrWhiteSpace($TestFilter)) {
    $unityArguments += ' -testFilter "' + $TestFilter + '"'
}
$unity = Start-Process -FilePath $UnityPath -ArgumentList $unityArguments -PassThru -WindowStyle Hidden
# Unity may launch a long-lived Licensing Client. Wait for the editor process
# itself; Start-Process -Wait can remain blocked on that descendant.
$unity.WaitForExit()

if (-not (Test-Path -LiteralPath $xmlPath -PathType Leaf)) {
    $message = "Unity exited with code $($unity.ExitCode) without writing results.xml. Check $logPath"
    Set-Content -LiteralPath $summaryPath -Value $message -Encoding UTF8
    Write-Error $message
    exit 2
}

[xml]$results = Get-Content -LiteralPath $xmlPath -Raw
$run = $results.'test-run'
$total = [int]$run.total
$passed = [int]$run.passed
$failed = [int]$run.failed
$skipped = [int]$run.skipped
$summary = [System.Collections.Generic.List[string]]::new()
$summary.Add("EsterQuest automatic test result: $passed/$total passed; $failed failed; $skipped skipped.")
$summary.Add("Unity exit code: $($unity.ExitCode)")
$summary.Add("Results: $xmlPath")
$summary.Add("Log: $logPath")

foreach ($test in $results.SelectNodes('//test-case[@result="Failed"]')) {
    $summary.Add('')
    $summary.Add('FAILED: ' + $test.GetAttribute('fullname'))
    $message = $test.SelectSingleNode('failure/message')
    if ($null -ne $message) {
        $summary.Add($message.InnerText.Trim())
    }
}
$summary | Set-Content -LiteralPath $summaryPath -Encoding UTF8
$summary | ForEach-Object { Write-Host $_ }
Write-Host "Share this file with me: $summaryPath"

if ($total -eq 0 -or $failed -gt 0 -or $unity.ExitCode -ne 0) {
    exit 1
}
