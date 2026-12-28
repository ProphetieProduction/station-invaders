# Compile against the last local Unity reference set, never write into Bee.
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/../Unity"
try {
    $version=((Get-Content ProjectSettings/ProjectVersion.txt -First 1) -split ' ')[1]
    $data="C:/Program Files/Unity/Hub/Editor/$version/Editor/Data"
    foreach($target in 'Player','Editor'){
        $editor=$target -eq 'Editor'
        $file=if($editor){'Assembly-CSharp-Editor.rsp'}else{'Assembly-CSharp.rsp'}
        $rsp=Get-ChildItem Library/Bee/artifacts -Recurse -Filter $file |
            Where-Object {$editor -or $_.Directory.Name.EndsWith('P.dag')} |
            Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if(!$rsp){throw "No previous $target compilation in this workspace"}
        $argsFile="Logs/Station$target.rsp"
        $base=Get-Content $rsp.FullName | Where-Object {$_ -notmatch '^-(out|refout):|^"Assets/(Scripts/GlueLab|Editor)/'}
        $folder=if($editor){'Assets/Editor'}else{'Assets/Scripts/GlueLab'}
        $files=Get-ChildItem $folder -Recurse -Filter '*.cs' | ForEach-Object {'"'+$_.FullName+'"'}
        @($base)+@($files)+@("-out:Logs/Station$target.dll") | Set-Content $argsFile
        & "$data/NetCoreRuntime/dotnet.exe" "$data/DotNetSdkRoslyn/csc.dll" "@$argsFile"
        if($LASTEXITCODE){throw "$target compilation failed"}
        Write-Output "$target C# passed on cached references"
    }
} finally {Pop-Location}
