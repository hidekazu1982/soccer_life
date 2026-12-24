# 7:00〜翌1:00 の毎時0分に PC をスリープから起こし、依頼を確かめるタスクを登録する（1回だけ実行すればよい）
$ErrorActionPreference = "Stop"
$name = "soccer_life PC 起床確認"
$status = "C:\project\soccer_life\Builds\pc-wake-status.txt"
function Write-Status($msg) {
    Add-Content -LiteralPath $status -Value ("{0}  {1}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $msg) -Encoding UTF8
}
try {
    $vbs = Join-Path $PSScriptRoot "wake-check.vbs"
    $action = New-ScheduledTaskAction -Execute "$env:SystemRoot\System32\wscript.exe" -Argument "//B //Nologo `"$vbs`""
    $triggers = @(7..23) + @(0, 1) | ForEach-Object {
        New-ScheduledTaskTrigger -Daily -At (Get-Date -Hour $_ -Minute 0 -Second 0)
    }
    $settings = New-ScheduledTaskSettingsSet -WakeToRun -DontStopOnIdleEnd `
        -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
        -Priority 4 -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Hours 24)
    Register-ScheduledTask -TaskName $name -Action $action -Trigger $triggers -Settings $settings -Force | Out-Null
    $t = Get-ScheduledTask -TaskName $name
    Write-Status ("REGISTERED 起こす={0} 回数={1}" -f $t.Settings.WakeToRun, @($t.Triggers).Count)
    Write-Host "登録しました。7時から翌1時まで、1時間ごとに PC が起きて依頼を確かめます。"
} catch {
    Write-Status "ERROR 登録 $($_.Exception.Message)"
    Write-Host "登録できませんでした：$($_.Exception.Message)"
}

# PC が起きられる設定かを読むだけ（何も変えない）
$diag = "C:\project\soccer_life\Builds\pc-wake-diag.txt"
$ErrorActionPreference = "Continue"
$out = @("== sleep states") + (powercfg /a) +
    @("== wake timers") + (powercfg /q SCHEME_CURRENT SUB_SLEEP RTCWAKE) +
    @("== sleep after") + (powercfg /q SCHEME_CURRENT SUB_SLEEP STANDBYIDLE) +
    @("== battery") + @(Get-CimInstance Win32_Battery | ForEach-Object { "battery $($_.BatteryStatus)" }) +
    @("== pc") + @(Get-CimInstance Win32_ComputerSystem | ForEach-Object { "$($_.Manufacturer) $($_.Model)" })
Set-Content -LiteralPath $diag -Value $out -Encoding UTF8
