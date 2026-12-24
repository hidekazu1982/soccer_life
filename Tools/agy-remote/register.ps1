# agy-watch.vbs を1分ごとに動かすタスクを登録する（1回だけ実行すればよい）
$ErrorActionPreference = "Stop"
$name = "soccer_life Antigravity 遠隔起動"
try {
    $vbs = Join-Path $PSScriptRoot "agy-watch.vbs"
    $action = New-ScheduledTaskAction -Execute "$env:SystemRoot\System32\wscript.exe" -Argument "//B //Nologo `"$vbs`""
    $trigger = New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(1) `
        -RepetitionInterval (New-TimeSpan -Minutes 1)
    $settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -DontStopOnIdleEnd `
        -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
        -Priority 4 -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Hours 1)
    Register-ScheduledTask -TaskName $name -Action $action -Trigger $trigger -Settings $settings -Force | Out-Null
    $line = "{0}  REGISTERED" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss")
    Add-Content -LiteralPath (Join-Path $PSScriptRoot "..\..\Builds\agy-status.txt") -Value $line -Encoding UTF8
    Write-Host "登録しました。チャットから Antigravity を動かせます。"
} catch {
    Write-Host "登録できませんでした：$($_.Exception.Message)"
}
