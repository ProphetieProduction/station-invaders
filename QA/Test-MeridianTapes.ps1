#requires -Version 7.4
# pwsh -NoProfile -File QA/Test-MeridianTapes.ps1
# Offline input regression. No Unity, device, filesystem replay or simulated win.
$ErrorActionPreference = 'Stop'
$fixture = & "$PSScriptRoot/Test-MeridianControls.ps1" -FixtureOnly
$path = "$PSScriptRoot/../Unity/Assets/Scripts/GlueLab/MeridianRouteQA.cs"
$defines = "#define UNITY_ANDROID`n#define MERIDIAN_ROUTE_QA`n"
$tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($defines + (Get-Content -Raw -LiteralPath $path))
$driver = $tree.GetRoot().DescendantNodes() | Where-Object {
    $_.GetType().Name -eq 'ClassDeclarationSyntax' -and $_.Identifier.ValueText -eq 'GlueLab'
}
if (!$driver) { throw 'Missing Android trial driver' }
$test = Get-Content -Raw -LiteralPath "$PSScriptRoot/Test-MeridianTapes.cs"
# Live projection and shelter measurements belong to the running headset.
# Replace only the observer. The real route parser and controller path stay in use.
$inputs = $driver.Members | Where-Object {
    $_.Identifier.ValueText -notin 'NoorWalk','HitchhikerWalk','CloudPassage','CrewProfile','MeasurePhase'
}
$source = "#define MERIDIAN_ROUTE_QA`n" + $fixture + "`n" + $test.Replace('/*DRIVER*/',($inputs -join "`n"))
# Keep the regular control suite usable in the same PowerShell session.
Add-Type -TypeDefinition $source.Replace('StationInvaders.Lab','StationInvaders.TapeQA')
foreach ($solo in $false,$true) {
    foreach ($early in $false,$true) {
        $tape = & "$PSScriptRoot/Test-MeridianRoute.ps1" -PrepareOnly -Solo:$solo -ReleaseLift:$early
        [StationInvaders.TapeQA.ControlCheck]::new().Replay($tape,$solo,$early,$false)
    }
    $walk = & "$PSScriptRoot/Test-MeridianRoute.ps1" -PrepareOnly -Solo:$solo -FollowNoor -Capture:$solo
    [StationInvaders.TapeQA.ControlCheck]::new().Walk($walk,$solo)
    $visit = & "$PSScriptRoot/Test-MeridianRoute.ps1" -PrepareOnly -Solo:$solo -Hitchhiker -Capture:$solo
    [StationInvaders.TapeQA.ControlCheck]::new().Replay($visit,$solo,$false,$true)
}
foreach ($mode in 'Auto','Full','Hull') {
    $options=if ($mode -eq 'Hull') { @{CompareHull=$true} } else { @{ProfileCrew=$mode} }
    $tape=& "$PSScriptRoot/Test-MeridianRoute.ps1" -PrepareOnly -Solo -ReleaseLift @options
    $check=[StationInvaders.TapeQA.ControlCheck]::new()
    $check.Replay($tape,$true,$true,$false)
    if ($check.ProfileMarker -cne "profile-$($mode.ToLowerInvariant())") { throw "Wrong profile for $mode" }
}
