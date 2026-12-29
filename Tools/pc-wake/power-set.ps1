# 電源につないでいるときは、ふつうのスリープをやめ、1時間何も無ければ休止状態にする（2026-12-29 ユーザー決定）
# 変える前の値は hibernate-before.txt に控える（「定期起床をやめる.bat」で元に戻る）
$ErrorActionPreference = "Stop"
$status = "C:\project\soccer_life\Builds\pc-wake-status.txt"
$saved = Join-Path $PSScriptRoot "hibernate-before.txt"
$hibernateMinutes = 60
function Write-Status($msg) {
    Add-Content -LiteralPath $status -Value ("{0}  {1}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $msg) -Encoding UTF8
}
# 電源接続中の「次の時間が経過後スリープ（休止状態）にする」の秒数を読む。読めなければ $null
function Get-IdleSetting($guidAlias) {
    $hex = @(powercfg /q SCHEME_CURRENT SUB_SLEEP $guidAlias | Select-String -Pattern '0x[0-9a-fA-F]{8}' -AllMatches |
        ForEach-Object { $_.Matches } | ForEach-Object { $_.Value })
    if ($hex.Count -lt 2) { return $null }
    return [Convert]::ToInt64($hex[$hex.Count - 2], 16)   # 最後の2つが AC・DC の今の値
}
try {
    $h0 = Get-IdleSetting HIBERNATEIDLE
    $s0 = Get-IdleSetting STANDBYIDLE
    if ($null -eq $h0 -or $null -eq $s0) { throw "今の値を読めなかったので、変えなかった" }
    if (-not (Test-Path -LiteralPath $saved)) { Set-Content -LiteralPath $saved -Value @($h0, $s0) -Encoding ASCII }
    # 休止状態を先に有効にしてから、スリープをやめる
    powercfg /change hibernate-timeout-ac $hibernateMinutes
    if ((Get-IdleSetting HIBERNATEIDLE) -ne $hibernateMinutes * 60) { throw "休止状態の設定が変わらなかったので、スリープはそのままにした" }
    powercfg /change standby-timeout-ac 0
    $s1 = Get-IdleSetting STANDBYIDLE
    if ($s1 -ne 0) { throw "スリープの設定が変わらなかった（今の値 $s1 秒）" }
    Write-Status "POWER_SET 電源接続中：スリープ $s0 秒 → なし、休止状態 $h0 秒 → $($hibernateMinutes * 60) 秒"
} catch {
    Write-Status "ERROR 休止の設定 $($_.Exception.Message)"
}
