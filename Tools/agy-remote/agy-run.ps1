# 依頼ファイル（Builds\request-agy.run）を見つけたら agy-tasks-check.bat を1回動かす。
# agy-watch.vbs から呼ばれる。中身が test なら記録だけして終わる。diag なら電源の記録を読んで書き出すだけ。
# unity なら Unity でこのプロジェクトを開く。register ならタスクの設定を登録し直す。それ以外は中身に関係なく、決まった bat だけを動かす。
$ErrorActionPreference = "Stop"
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$request = Join-Path (Join-Path $root "Builds") "request-agy.run"
$status = Join-Path (Join-Path $root "Builds") "agy-status.txt"

function Write-Status($msg) {
    $line = "{0}  {1}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $msg
    Add-Content -LiteralPath $status -Value $line -Encoding UTF8
}

if (-not (Test-Path -LiteralPath $request)) { exit 0 }
$age = (Get-Date) - (Get-Item -LiteralPath $request).LastWriteTime
$text = "$(Get-Content -LiteralPath $request -TotalCount 1)".Trim()

# 先に消す。消せないときはここで止まるので、同じ依頼で何度も動くことはない
Remove-Item -LiteralPath $request -Force

if ($age.TotalMinutes -gt 60) {
    Write-Status "SKIPPED 依頼が古い（60分より前）"
    exit 0
}

if ($text -eq "test") {
    Write-Status "TEST 見張りは動いている（Antigravity は起動していない）"
    exit 0
}

if ($text -eq "diag") {
    & (Join-Path $PSScriptRoot "power-diag.ps1")
    Write-Status "DIAG 電源の記録を書き出した"
    exit 0
}

if ($text -eq "unity") {
    try { Write-Status ("UNITY " + (& (Join-Path $PSScriptRoot "start-unity.ps1"))) }
    catch { Write-Status "UNITY FAILED $($_.Exception.Message)" }
    exit 0
}

if ($text -eq "register") {
    & (Join-Path $PSScriptRoot "register.ps1")
    & (Join-Path (Split-Path $PSScriptRoot -Parent) "pc-wake\register.ps1")
    exit 0
}

Write-Status "START"
try {
    Set-Location -LiteralPath $root
    & cmd.exe /d /c ".\agy-tasks-check.bat auto"
    $rc = $LASTEXITCODE
    if ($rc -eq 0) { Write-Status "SUCCESS" }
    elseif ($rc -eq 9) { Write-Status "BUSY もう動いているので起動しなかった" }
    else { Write-Status "FAILED 番号 $rc" }
} catch {
    Write-Status "FAILED $($_.Exception.Message)"
}
