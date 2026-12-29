# 休止状態から、毎時0分の起床で自分で起きられるかを1回だけ試す（2026-12-29 ユーザー了承）。
# agy-run.ps1 から、依頼の中身が hibernate-test のときに呼ばれる。設定は何も変えない。
# 次の毎時0分の10分前まで待ち、PC を休止状態にする。戻ったら時刻と起きた理由を記録する。
# やめるとき：待っている間に Builds\hibernate-cancel.txt を置く。
$ErrorActionPreference = "Stop"
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$builds = Join-Path $root "Builds"
$status = Join-Path $builds "hibernate-test.txt"
$cancel = Join-Path $builds "hibernate-cancel.txt"
function Write-Line($msg) {
    Add-Content -LiteralPath $status -Value ("{0}  {1}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $msg) -Encoding UTF8
}
try {
    if (Test-Path -LiteralPath $cancel) { Remove-Item -LiteralPath $cancel -Force }
    $now = Get-Date
    $next = $now.Date.AddHours($now.Hour + 1)
    if ($next.Hour -ge 2 -and $next.Hour -le 6) { Write-Line "ABORT 毎時の起床が無い時間帯"; exit 0 }
    $go = $next.AddMinutes(-10)
    if ($now -gt $next.AddMinutes(-5)) { Write-Line "ABORT 次の起床まで5分も無い"; exit 0 }
    # 待っている間に、ふつうのスリープに入らないようにする
    Add-Type -Namespace SoccerLife -Name TestPower -MemberDefinition '[DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint esFlags);'
    [void][SoccerLife.TestPower]::SetThreadExecutionState([uint32]2147483649)
    Write-Line ("WAIT {0:HH:mm} に休止状態にし、{1:HH:mm} に起きるかを見る" -f $go, $next)
    while ((Get-Date) -lt $go) {
        if (Test-Path -LiteralPath $cancel) { Write-Line "CANCEL 取りやめ"; exit 0 }
        Start-Sleep -Seconds 5
    }
    $battery = @(Get-CimInstance Win32_Battery | ForEach-Object { $_.BatteryStatus })
    if ($battery -contains 1) { Write-Line "ABORT 電源につながっていない"; exit 0 }
    $nightly = "$(Get-Content -LiteralPath (Join-Path $builds "nightly-status.txt") -Tail 1 -Encoding UTF8)"
    if ($nightly -match '^\S+ \S+\s+START') { Write-Line "ABORT APK を作っている途中"; exit 0 }
    Write-Line "HIBERNATE 休止状態にする"
    $before = Get-Date
    & "$env:SystemRoot\System32\shutdown.exe" /h
    if ($LASTEXITCODE -ne 0) { Write-Line "FAILED 休止状態にできなかった 番号 $LASTEXITCODE"; exit 0 }
    # ここから先は、PC が戻ってから進む（時計が大きく飛んだら戻ったとみなす）
    $last = $before
    $limit = $before.AddMinutes(45)
    $woke = $null
    do {
        Start-Sleep -Seconds 2
        $t = Get-Date
        if (($t - $last).TotalSeconds -gt 60) { $woke = $t; break }
        $last = $t
    } while ($t -lt $limit)
    if ($woke) { Write-Line ("WOKE {0:HH:mm:ss} に戻った" -f $woke) }
    else { Write-Line "FAILED 時計が飛んでいない（休止状態になっていない見込み）" }
    Start-Sleep -Seconds 20
    & (Join-Path $PSScriptRoot "power-diag.ps1")
    Write-Line "DONE 電源の記録を書き出した"
} catch { Write-Line "ERROR $($_.Exception.Message)" }
