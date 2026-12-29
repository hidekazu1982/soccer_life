# 9・12・15・18・21・23・24・3 時と 3:55（4時の自動ビルドの前）に PC を休止状態から起こすタスクを登録する（1回だけ実行すればよい）
# あわせて、電源につないでいるときは、ふつうのスリープをやめ、1時間何も無ければ休止状態にする（このPCは、ふつうのスリープからは時刻で起きられないため。2026-12-29）
$ErrorActionPreference = "Stop"
$name = "soccer_life PC 起床確認"
$status = "C:\project\soccer_life\Builds\pc-wake-status.txt"
function Write-Status($msg) {
    Add-Content -LiteralPath $status -Value ("{0}  {1}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $msg) -Encoding UTF8
}
try {
    $vbs = Join-Path $PSScriptRoot "wake-check.vbs"
    $action = New-ScheduledTaskAction -Execute "$env:SystemRoot\System32\wscript.exe" -Argument "//B //Nologo `"$vbs`""
    $triggers = @(0, 3, 9, 12, 15, 18, 21, 23) | ForEach-Object {
        New-ScheduledTaskTrigger -Daily -At (Get-Date -Hour $_ -Minute 0 -Second 0)
    }
    $triggers = @($triggers) + @(New-ScheduledTaskTrigger -Daily -At (Get-Date -Hour 3 -Minute 55 -Second 0))
    $settings = New-ScheduledTaskSettingsSet -WakeToRun -DontStopOnIdleEnd `
        -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
        -Priority 4 -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Hours 24)
    Register-ScheduledTask -TaskName $name -Action $action -Trigger $triggers -Settings $settings -Force | Out-Null
    $t = Get-ScheduledTask -TaskName $name
    Write-Status ("REGISTERED 起こす={0} 回数={1}" -f $t.Settings.WakeToRun, @($t.Triggers).Count)
    Write-Host "登録しました。9・12・15・18・21・23・24・3時と 3:55 に、PC が起きて依頼を確かめます。"
} catch {
    Write-Status "ERROR 登録 $($_.Exception.Message)"
    Write-Host "登録できませんでした：$($_.Exception.Message)"
}
& (Join-Path $PSScriptRoot "power-set.ps1")

# PC が起きられる設定かを読むだけ（何も変えない）
$diag = "C:\project\soccer_life\Builds\pc-wake-diag.txt"
$ErrorActionPreference = "Continue"
$out = @("== sleep states") + (powercfg /a) +
    @("== wake timers") + (powercfg /q SCHEME_CURRENT SUB_SLEEP RTCWAKE) +
    @("== sleep after") + (powercfg /q SCHEME_CURRENT SUB_SLEEP STANDBYIDLE) +
    @("== hibernate after") + (powercfg /q SCHEME_CURRENT SUB_SLEEP HIBERNATEIDLE) +
    @("== battery") + @(Get-CimInstance Win32_Battery | ForEach-Object { "battery $($_.BatteryStatus)" }) +
    @("== pc") + @(Get-CimInstance Win32_ComputerSystem | ForEach-Object { "$($_.Manufacturer) $($_.Model) RAM $([Math]::Round($_.TotalPhysicalMemory / 1GB))GB" })
Set-Content -LiteralPath $diag -Value $out -Encoding UTF8
