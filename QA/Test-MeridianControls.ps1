#requires -Version 7.4
# Run with pwsh -NoProfile -File QA/Test-MeridianControls.ps1 [-Strict] [-Prelude] [-TriggerGuard]
# In-memory Roslyn compilation, no Unity project mutation, scene or device needed.
param([switch]$Strict,[switch]$FixtureOnly,[switch]$Prelude,[switch]$TriggerGuard,[string]$XRSource)
$ErrorActionPreference = 'Stop'
$lab = "$PSScriptRoot/../Unity/Assets/Scripts/GlueLab"
$notices = [Collections.Generic.List[string]]::new()
if ($TriggerGuard) { $Prelude = $true }

function Get-LiveMembers([string]$File, [string[]]$Names) {
    $path = if ($File -eq 'MeridianXR' -and $XRSource) { $XRSource } else { "$lab/$File.cs" }
    $code = Get-Content -Raw -LiteralPath $path
    $tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText("#define UNITY_ANDROID`n" + $code)
    $nodes = $tree.GetRoot().DescendantNodes()
    $class = $nodes | Where-Object { $_.GetType().Name -eq 'ClassDeclarationSyntax' -and $_.Identifier.ValueText -eq 'GlueLab' }
    foreach ($name in $Names) {
        $found = @(foreach ($member in $class.Members) {
            if ($member.GetType().Name -eq 'FieldDeclarationSyntax') {
                if ($member.Declaration.Variables.Identifier.ValueText -contains $name) { $member }
            } elseif ($member.Identifier.ValueText -eq $name) { $member }
        })
        if ($found.Count -ne 1) { throw "Expected exactly one $name in $File.cs, got $($found.Count)" }
        $found[0].ToString()
    }
    # Exercise the actual full string literals passed to Tell, including trailing key names.
    foreach ($node in $nodes) {
        if ($node.GetType().Name -ne 'InvocationExpressionSyntax' -or $node.Expression.ToString() -ne 'Tell') { continue }
        $arg = $node.ArgumentList.Arguments[0].Expression
        if ($arg.GetType().Name -eq 'LiteralExpressionSyntax') { $notices.Add($arg.Token.ValueText) }
    }
}

$members = @(
    Get-LiveMembers MeridianXR @('xrRoot','xrCentered','xrPaused','xrPreviousScale','xrSolo','xrStick','xrStart',
        'xrGrabLeft','xrTurn','xrMove','xrLeft','XRHand','OnEnable','OnDisable','LosePicoFocus','GainPicoFocus',
        'OnApplicationFocus','OnApplicationPause','xrResumeHint','CancelXRInput','SetXRClock','SuspendXR','RestoreXRClock','XRSinging','ReadXR')
    Get-LiveMembers MeridianXRGuide @('Leg','NextLeg')
    Get-LiveMembers MeridianArrival @('Berth')
    Get-LiveMembers MeridianPrelude @('inPrelude','preludeTime')
    Get-LiveMembers MeridianQuest @('SouthPort','Close','GardenSide','Waypoint','DistanceTo','RouteHint')
    Get-LiveMembers MeridianXRDisplay @('JumpLabel','UseLabel','XRGoal','XRCaption')
    Get-LiveMembers TerminusWatch @('Riding','Near','Goal','Tell')
    Get-LiveMembers TerminusPerch @('Fasten','PerchInput')
) -join "`n"
$fixture = Get-Content -Raw -LiteralPath "$PSScriptRoot/Test-MeridianControls.cs"
if ($Prelude) {
    $members += "`n" + (@(
        Get-LiveMembers MeridianPrelude @('preludeSquash','preludeCaught','preludeLeft','RingPress','PreludeIdle',
            'SelectPrelude','ResetPreludeInput','BeginPrelude','FinishPrelude','PlayPrelude')
        Get-LiveMembers MeridianArrival @('arrivalTime','Arrival','EnterStation')
    ) -join "`n")
    $fixture += "`n" + (Get-Content -Raw -LiteralPath "$PSScriptRoot/Test-MeridianPrelude.cs")
    if ($TriggerGuard) {
        $fixture += "`n" + (Get-Content -Raw -LiteralPath "$PSScriptRoot/Test-MeridianTriggerGuard.cs")
    }
}
$stick = Get-Content -Raw -LiteralPath "$lab/MeridianXRGuideStick.cs"
$stick += "`n" + (Get-Content -Raw -LiteralPath "$lab/StationCampaign.cs")
# Exercise the entry to the real Update method. The clock probe in the fixture
# replaces the rest of the scene, so dropping the early return fails this test.
$update = [Microsoft.CodeAnalysis.CSharp.SyntaxFactory]::ParseMemberDeclaration((Get-LiveMembers GlueLab @('Update')))
$headset = $update.Body.Statements | Where-Object {
    $_.GetType().Name -eq 'IfStatementSyntax' -and $_.Condition.ToString() -eq 'Headset'
} | Select-Object -First 1
if (!$headset) { throw 'Missing XR path in GlueLab.Update' }
$source = $fixture.Replace('/*LIVE*/', $members).Replace('/*UPDATE*/', $headset.Statement.ToString()) + "`n" + $stick
# Test-MeridianTapes compiles the same input path with the trial driver enabled.
if ($FixtureOnly) { return $source }
if ($Prelude) {
    Add-Type -TypeDefinition $source.Replace('StationInvaders.Lab','StationInvaders.PreludeQA')
    [StationInvaders.PreludeQA.ControlCheck]::Run($notices.ToArray(),$Strict.IsPresent)
    [StationInvaders.PreludeQA.ControlCheck]::CheckPrelude()
    if ($TriggerGuard) { [StationInvaders.PreludeQA.ControlCheck]::CheckTriggerGuard() }
    return
}
Add-Type -TypeDefinition $source
[StationInvaders.Lab.ControlCheck]::Run($notices.ToArray(),$Strict.IsPresent)
