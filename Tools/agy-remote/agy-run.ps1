# 依頼ファイル（Builds\request-agy.run）を見つけたら agy-tasks-check.bat を1回動かす。
# agy-watch.vbs から呼ばれる。中身が test なら記録だけして終わる。diag なら電源の記録を読んで書き出すだけ。
# unity なら Unity でこのプロジェクトを開く。unity-restart なら、固まっているときだけ Unity を閉じて開き直す。
# notify なら、スマホへ試しの通知を送るだけ。始まりと終わりにも notify.ps1 で通知を送る。
# Antigravity を動かす間は unity-guard.ps1 が見張り、固まったら開き直す（Builds\unity-guard.txt に off と書くと見張らない）。
# review なら、確認役（Claude Code）だけを動かす。review-check なら、Claude Code が使えるかを確かめるだけ（review-run.ps1）。
# Antigravity が終わったあとは、「確認待ち」のタスクを Claude Code が続けて確認する（Builds\auto-review.txt に off と書くとしない）。
# register ならタスクの設定を登録し直す。それ以外は中身に関係なく、決まった bat だけを動かす。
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

if ($text -eq "hibernate-test") {
    & (Join-Path $PSScriptRoot "hibernate-test.ps1")
    Write-Status "HIBERNATE 試しが終わった（hibernate-test.txt を見る）"
    exit 0
}

if ($text -eq "power-set") {
    & (Join-Path (Split-Path $PSScriptRoot -Parent) "pc-wake\power-set.ps1")
    Write-Status "POWER 電源の設定を変えた（pc-wake-status.txt を見る）"
    exit 0
}

# stay なら、今から起こしておく（作業が1時間無ければ休止状態に戻る）。起きているあいだに Claude が作業を始めるとき用
if ($text -eq "stay") {
    try {
        Set-Content -LiteralPath "G:\マイドライブ\game\soccer_life\PC起動\wake-request.txt" -Value "1" -Encoding ASCII
        Start-ScheduledTask -TaskName "soccer_life PC 起床確認"
        Write-Status "STAY 起こしておくのを始めた"
    } catch { Write-Status "STAY FAILED $($_.Exception.Message)" }
    exit 0
}

if ($text -eq "unity") {
    try { Write-Status ("UNITY " + (& (Join-Path $PSScriptRoot "start-unity.ps1"))) }
    catch { Write-Status "UNITY FAILED $($_.Exception.Message)" }
    exit 0
}

function Send-Notice($title, $message, $tag, $priority = 3) {
    try {
        $r = & (Join-Path $PSScriptRoot "notify.ps1") -Title $title -Message $message -Tag $tag -Priority $priority
        if ("$r" -like "送れなかった*") { Write-Status "NOTIFY $r" }
    } catch { Write-Status "NOTIFY 送れなかった $($_.Exception.Message)" }
}

# TASKS.md の一覧から、番号と状態を読む
function Get-TaskStates {
    $states = [ordered]@{}
    try {
        foreach ($line in (Get-Content -LiteralPath (Join-Path $root "ai\TASKS.md") -Encoding UTF8)) {
            if ($line -match '^\|\s*(T-\d+)\s*\|.*\|\s*([^|]+?)\s*\|\s*$') { $states[$Matches[1]] = $Matches[2] }
        }
    } catch { }
    return $states
}

if ($text -eq "notify") {
    Write-Status ("NOTIFY " + (& (Join-Path $PSScriptRoot "notify.ps1") -Title "soccer_life 通知のテスト" -Message "届きました。作業の始まりと終わりをここにお知らせします。" -Tag "soccer"))
    exit 0
}

if ($text -eq "unity-restart") {
    try { Write-Status ("UNITY " + (& (Join-Path $PSScriptRoot "unity-guard.ps1") -Once)) }
    catch { Write-Status "UNITY FAILED $($_.Exception.Message)" }
    exit 0
}

if ($text -eq "register") {
    & (Join-Path $PSScriptRoot "register.ps1")
    & (Join-Path (Split-Path $PSScriptRoot -Parent) "pc-wake\register.ps1")
    exit 0
}

# 確認役（Claude Code）を動かし、結果を記録と通知に出す。確認するものが無いときは黙って終わる
function Invoke-Review {
    try { $r = "$(& (Join-Path $PSScriptRoot "review-run.ps1"))" }
    catch { $r = "FAILED $($_.Exception.Message)" }
    if ($r -eq "OFF") { return }
    Write-Status "REVIEW $r"
    if ($r -like "NONE*") { return }
    if ($r -like "DONE*") { Send-Notice "確認が終わりました" ($r -replace '^DONE\s*', '') "mag" 4 }
    else { Send-Notice "確認が終わりませんでした" "Claude に状況を聞いてください。" "warning" 4 }
}

if ($text -eq "review-check") {
    try { Write-Status ("REVIEW " + (& (Join-Path $PSScriptRoot "review-run.ps1") -Check)) }
    catch { Write-Status "REVIEW FAILED $($_.Exception.Message)" }
    exit 0
}

if ($text -eq "review") {
    Write-Status "REVIEW START"
    Invoke-Review
    exit 0
}

# 始める前に、固まった Unity が残っていれば開き直す。使えるようになるまで待つ
$switchFile = Join-Path (Join-Path $root "Builds") "unity-guard.txt"
$guardOff = (Test-Path -LiteralPath $switchFile) -and "$(Get-Content -LiteralPath $switchFile -TotalCount 1)".Trim() -eq "off"
if (-not $guardOff) {
    try {
        $r = "$(& (Join-Path $PSScriptRoot "unity-guard.ps1") -Once)"
        if ($r -notlike "動いているので*") {
            Write-Status "UNITY $r"
            Start-Sleep -Seconds 180
        }
    } catch { Write-Status "UNITY FAILED $($_.Exception.Message)" }
}

$guard = $null
Write-Status "START"
$before = Get-TaskStates
$waiting = @($before.Keys | Where-Object { $before[$_] -notlike "完了*" -and $before[$_] -notlike "確認待ち*" } | Sort-Object)
Send-Notice "作業を始めました" ("残りのタスク：" + $(if ($waiting) { $waiting -join "、" } else { "なし" }) + "（最長30分）") "arrow_forward"
$rc = -1
try {
    if (-not $guardOff) {
        $guardArgs = "-NoProfile -ExecutionPolicy Bypass -File `"$(Join-Path $PSScriptRoot "unity-guard.ps1")`" -ParentPid $PID"
        $guard = Start-Process -FilePath "powershell.exe" -ArgumentList $guardArgs -WindowStyle Hidden -PassThru
        Start-Sleep -Seconds 20  # 見張りが Unity を起こし始めてからつなぐ（つながるのが遅いと、Unity の道具が使えないまま始まる）
    }
    Set-Location -LiteralPath $root
    & cmd.exe /d /c ".\agy-tasks-check.bat auto"
    $rc = $LASTEXITCODE
    if ($rc -eq 0) { Write-Status "SUCCESS" }
    elseif ($rc -eq 9) { Write-Status "BUSY もう動いているので起動しなかった" }
    else { Write-Status "FAILED 番号 $rc" }
} catch {
    Write-Status "FAILED $($_.Exception.Message)"
}

# 状態が変わったタスクと、途中のタスクを知らせる
$after = Get-TaskStates
$done = @($after.Keys | Where-Object { $after[$_] -like "確認待ち*" -and $before[$_] -ne $after[$_] } | Sort-Object)
$left = @($after.Keys | Where-Object { $after[$_] -like "*続きから*" -or $after[$_] -like "作業中*" } | Sort-Object)
$lines = @()
if ($done) { $lines += ($done -join "、") + " が確認待ちになりました。このあと Claude Code が確認します。" }
if ($left) { $lines += ($left -join "、") + " は途中です。続きがあります。" }
if ($rc -eq 9) { Send-Notice "起動しませんでした" "Antigravity はもう動いています。" "information_source" }
elseif ($rc -ne 0) { Send-Notice "作業が途中で止まりました" (($lines + "番号 $rc（3 は30分の時間切れの見込み）。") -join "`n") "warning" 4 }
elseif ($done) { Send-Notice "作業が終わりました" ($lines -join "`n") "white_check_mark" 4 }
elseif ($left) { Send-Notice "途中まで終わりました" ($lines -join "`n") "pause_button" 4 }
else { Send-Notice "作業が終わりました" "進んだタスクはありませんでした。Claude に状況を聞いてください。" "grey_question" 4 }

# 続けて確認役を動かす（Antigravity がもう動いていて起動しなかったときは、しない）。Unity は使わないので見張りは止める
if ($guard -and -not $guard.HasExited) { Stop-Process -Id $guard.Id -Force -ErrorAction SilentlyContinue }
if ($rc -ne 9) { Invoke-Review }
