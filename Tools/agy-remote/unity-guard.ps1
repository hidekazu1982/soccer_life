# 固まった Unity を終わらせて開き直す（soccer_life の Unity だけ。ほかのプロジェクトや裏の取り込み用は触らない）
#   -Once      ：依頼 unity-restart 用。今固まっていれば開き直す。動いていれば何もしない。結果を1行返す
#   -ParentPid ：Antigravity が動いている間の見張り。10秒ごとに見て、2分続けて反応も記録も無ければ開き直す
# 自動の開き直しを止めたいときは、Builds\unity-guard.txt に off と書く（on か空で元に戻る）
param(
    [switch]$Once,
    [int]$ParentPid = 0,
    [int]$PollSeconds = 10,
    [int]$FrozenSeconds = 120,
    [int]$OnceSeconds = 40,
    [int]$MaxRestarts = 2
)
$ErrorActionPreference = "Stop"
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$status = Join-Path $root "Builds\agy-status.txt"
$switchFile = Join-Path $root "Builds\unity-guard.txt"
$editorLog = Join-Path $env:LOCALAPPDATA "Unity\Editor\Editor.log"

# Unity の窓が裏にあると、エディタの動きが間引かれて、命令を受け取るまで数分かかることがある（2026-12-25 の記録）。
# 何もしない合図（WM_NULL）を窓へ送り、動きを進めさせる。クリックやキー入力ではないので、画面や手前の窓は変わらない
Add-Type -Namespace SoccerLife -Name Win -MemberDefinition '[DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);'
# 1回の合図で動くのは1コマほどなので、1秒に20回送る
function Invoke-Nudge($unity, [int]$seconds) {
    $limit = (Get-Date).AddSeconds($seconds)
    $handle = [IntPtr]::Zero
    if ($unity) {
        $p = Get-Process -Id $unity.ProcessId -ErrorAction SilentlyContinue
        if ($p -and $p.MainWindowHandle) { $handle = $p.MainWindowHandle }
    }
    while ((Get-Date) -lt $limit) {
        if ($handle -eq [IntPtr]::Zero) { Start-Sleep -Seconds 1; continue }
        [void][SoccerLife.Win]::PostMessage($handle, 0, [IntPtr]::Zero, [IntPtr]::Zero)
        Start-Sleep -Milliseconds 50
    }
}

function Write-Status($msg) {
    Add-Content -LiteralPath $status -Value ("{0}  {1}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $msg) -Encoding UTF8
}

function Test-GuardOff {
    if (-not (Test-Path -LiteralPath $switchFile)) { return $false }
    return "$(Get-Content -LiteralPath $switchFile -TotalCount 1)".Trim() -eq "off"
}

function Get-UnityEditor {
    Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object {
        $_.CommandLine -notlike "*-batchMode*" -and
        ("$($_.CommandLine)" -replace "/", "\") -like "*$root*"
    } | Select-Object -First 1
}

function Get-LogStamp {
    $f = Get-Item -LiteralPath $editorLog -ErrorAction SilentlyContinue
    if ($f) { return "{0}-{1}" -f $f.Length, $f.LastWriteTimeUtc.Ticks }
    return ""
}

# 反応が無くても、APK やコードを作っている最中なら固まっていない
function Test-Building([int]$unityId) {
    $names = "java.exe", "bee_backend.exe", "il2cpp.exe", "gradle.exe", "clang++.exe"
    return [bool](Get-CimInstance Win32_Process -Filter "ParentProcessId=$unityId" | Where-Object { $names -contains $_.Name })
}

# 反応があれば $true。窓がまだ無い（起動中）ときも $true になる
function Test-Alive([int]$unityId) {
    $p = Get-Process -Id $unityId -ErrorAction SilentlyContinue
    if (-not $p) { return $true }
    return [bool]$p.Responding
}

# 反応も記録も無いまま seconds 秒たったら、その Unity を返す。途中で動いたら $null
function Wait-Frozen($unity, [int]$seconds) {
    $since = Get-Date
    $stamp = Get-LogStamp
    while ($true) {
        if (Test-Alive $unity.ProcessId) { return $null }
        if (-not (Get-Process -Id $unity.ProcessId -ErrorAction SilentlyContinue)) { return $null }
        $new = Get-LogStamp
        if ($new -ne $stamp) { return $null }
        if (Test-Building $unity.ProcessId) { return $null }
        if (((Get-Date) - $since).TotalSeconds -ge $seconds) { return $unity }
        Start-Sleep -Seconds $PollSeconds
    }
}

function Restart-Unity($unity) {
    # 番号が使い回されていないかを、終わらせる直前にもう一度たしかめる
    $now = Get-UnityEditor
    if (-not $now -or $now.ProcessId -ne $unity.ProcessId -or $now.CreationDate -ne $unity.CreationDate) { return "もう閉じていた" }
    Stop-Process -Id $unity.ProcessId -Force
    $limit = (Get-Date).AddSeconds(60)
    while (Get-Process -Id $unity.ProcessId -ErrorAction SilentlyContinue) {
        if ((Get-Date) -gt $limit) { throw "Unity が終わらない" }
        Start-Sleep -Seconds 1
    }
    Start-Sleep -Seconds 5

    # 途中のシーンが残っていると「復元しますか」で止まる。消さずに Builds\unity-recovery へ移す
    $backup = Join-Path $root "Temp\__Backupscenes"
    if (Test-Path -LiteralPath $backup) {
        $keep = Join-Path $root ("Builds\unity-recovery\{0}" -f (Get-Date -Format "yyyyMMdd_HHmmss"))
        New-Item -ItemType Directory -Path $keep -Force | Out-Null
        Move-Item -LiteralPath $backup -Destination $keep
    }
    return (& (Join-Path $PSScriptRoot "start-unity.ps1"))
}

if ($Once) {
    $u = Get-UnityEditor
    if (-not $u) { return "Unity は開いていない。" + (& (Join-Path $PSScriptRoot "start-unity.ps1")) }
    if (-not (Wait-Frozen $u $OnceSeconds)) { return "動いているので、そのままにした" }
    return "固まっていたので閉じた。" + (Restart-Unity $u)
}

$count = 0
$last = $null
while ($true) {
    $parentAlive = $ParentPid -gt 0 -and [bool](Get-Process -Id $ParentPid -ErrorAction SilentlyContinue)
    $u = $null
    try {
        $u = Get-UnityEditor
        if ($u -and -not (Test-GuardOff) -and -not (Test-Alive $u.ProcessId)) {
            $f = Wait-Frozen $u $FrozenSeconds
            if ($f -and -not (Test-GuardOff)) {
                if ($count -ge $MaxRestarts) {
                    Write-Status "UNITY FROZEN もう${MaxRestarts}回開き直したので、今回はそのままにした"
                    exit 0
                }
                $count++
                Write-Status "UNITY FROZEN 反応が無いので開き直す（${count}回目）"
                Write-Status ("UNITY RESTARTED " + (Restart-Unity $f))
                [void](& (Join-Path $PSScriptRoot "notify.ps1") -Title "Unity を開き直しました" -Message "固まっていたので閉じて開き直しました。作業は続いています。" -Tag "arrows_counterclockwise")
            }
        }
    } catch {
        # 同じ失敗を何行も書かない
        if ($_.Exception.Message -ne $last) { $last = $_.Exception.Message; Write-Status "UNITY GUARD FAILED $last" }
    }
    # Antigravity が終わったら、最後の1回を見て終わる
    if (-not $parentAlive) { exit 0 }
    try { Invoke-Nudge $u $PollSeconds } catch { Start-Sleep -Seconds $PollSeconds }
}
