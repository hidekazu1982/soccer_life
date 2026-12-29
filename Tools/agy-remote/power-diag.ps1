# 直近の電源・スリープ・タスクの記録を読んで Builds\power-diag.txt に書き出す（何も変えない）
$ErrorActionPreference = "Continue"
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$outFile = Join-Path (Join-Path $root "Builds") "power-diag.txt"
$from = (Get-Date).AddHours(-12)
$out = @("now " + (Get-Date -Format "yyyy-MM-dd HH:mm:ss"))
$out += "boot " + (Get-CimInstance Win32_OperatingSystem).LastBootUpTime
$out += Get-CimInstance Win32_Battery | ForEach-Object { "battery status=$($_.BatteryStatus) charge=$($_.EstimatedChargeRemaining)" }
$out += "== power events"
try {
    $out += Get-WinEvent -FilterHashtable @{ LogName = "System"; StartTime = $from; ProviderName = "Microsoft-Windows-Kernel-Power", "Microsoft-Windows-Power-Troubleshooter", "Microsoft-Windows-Kernel-General" } -ErrorAction Stop |
        Sort-Object TimeCreated | ForEach-Object {
            "{0:HH:mm:ss} {1} {2} {3}" -f $_.TimeCreated, $_.ProviderName.Replace("Microsoft-Windows-", ""), $_.Id, ("$($_.Message)" -replace "\s+", " ")
        }
} catch { $out += "ERROR " + $_.Exception.Message }
$out += "== task"
try {
    $i = Get-ScheduledTaskInfo -TaskName "soccer_life PC 起床確認" -ErrorAction Stop
    $out += "last=$($i.LastRunTime) result=$($i.LastTaskResult) next=$($i.NextRunTime) missed=$($i.NumberOfMissedRuns)"
} catch { $out += "ERROR " + $_.Exception.Message }
$out += "== process start"
$out += Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -like "*wake-check*" -and $_.ProcessId -ne $PID } |
    ForEach-Object { "{0} {1:HH:mm:ss}" -f $_.Name, $_.CreationDate }
$out += Get-CimInstance Win32_Process | Where-Object { $_.Name -like "*antigravity*" -or $_.Name -eq "agy.exe" } |
    Group-Object Name | ForEach-Object { "$($_.Name) x$($_.Count)" }
$out += "== lastwake"
$out += powercfg /lastwake
Set-Content -LiteralPath $outFile -Value $out -Encoding UTF8
