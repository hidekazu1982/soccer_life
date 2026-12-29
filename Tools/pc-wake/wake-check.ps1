# 決まった時刻（9・12・15・18・21・23・24・3 時と 3:55）に PC が休止状態から起きたときに呼ばれる（soccer_life PC 起床確認）。
# Google ドライブの依頼ファイルを数分だけ探す。
# - 依頼が無ければ、すぐ休止状態に戻す（この時刻のタイマーで起きたときだけ。人が使っているときは何もしない）。
# - 依頼があれば起こしておき、最後の作業から決まった時間（ふつう 1 時間）何も無ければ休止状態に戻す（2026-12-29 ユーザー決定）。
# 依頼ファイルの中身は「何時間 作業が無ければ休止するか（1〜12）」だけ。0 なら起こしておくのをやめる。
# 作業とみなすもの：プロジェクトのファイルの変更、Antigravity が動いている、APK を作っている、人のキーやマウスの操作、新しい依頼。
# 23時の回は、自動バックアップが終わるように15分起こしておく。
# 3:55 の回は、4:00〜4:30 の自動ビルドのために起こしておく（終わって15分たつか、ビルドしないまま 4:32 になるまで。最長 5:30）。
param(
    [string]$RequestDir = "G:\マイドライブ\game\soccer_life\PC起動",
    [string]$StatusFile = "C:\project\soccer_life\Builds\pc-wake-status.txt",
    [string]$ProjectDir = "C:\project\soccer_life",
    [int]$SearchSeconds = 360,
    [int]$PollSeconds = 15,
    [int]$HourSeconds = 3600,
    [int]$DefaultHours = 1,
    [string]$NightlyFile = "C:\project\soccer_life\Builds\nightly-status.txt",
    [int]$UploadSeconds = 900,
    [string]$Now = "",
    [switch]$DryRun
)
$ErrorActionPreference = "Stop"

function Write-Status($msg) {
    $line = "{0}  {1}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $msg
    if ((Test-Path -LiteralPath $StatusFile) -and ((Get-Item -LiteralPath $StatusFile).Length -gt 100KB)) {
        $keep = Get-Content -LiteralPath $StatusFile -Tail 300 -Encoding UTF8
        Set-Content -LiteralPath $StatusFile -Value $keep -Encoding UTF8
    }
    Add-Content -LiteralPath $StatusFile -Value $line -Encoding UTF8
}

if (-not $DryRun) {
    Add-Type -Namespace SoccerLife -Name Power -MemberDefinition @'
[DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint esFlags);
[StructLayout(LayoutKind.Sequential)] public struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }
[DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);
[DllImport("kernel32.dll")] public static extern uint GetTickCount();
public static double IdleSeconds() {
    LASTINPUTINFO i = new LASTINPUTINFO();
    i.cbSize = (uint)Marshal.SizeOf(i);
    if (!GetLastInputInfo(ref i)) return 0;
    return unchecked(GetTickCount() - i.dwTime) / 1000.0;
}
'@
}
function Set-KeepAwake([bool]$on) {
    if ($DryRun) { return }
    # 0x80000001 = 寝ないようにする（画面は消えてよい）、0x80000000 = 元に戻す
    $flag = if ($on) { [uint32]2147483649 } else { [uint32]2147483648 }
    [void][SoccerLife.Power]::SetThreadExecutionState($flag)
}

# 人が最後にキーやマウスを触ってからの秒数。分からないときは 0（触っているとみなし、休止しない）
function Get-IdleSeconds {
    if ($DryRun) { return [double]::MaxValue }
    try { return [SoccerLife.Power]::IdleSeconds() } catch { return 0 }
}

# 依頼があれば時間を返して消す。無ければ $null
function Get-Request {
    try {
        $f = Get-ChildItem -LiteralPath $RequestDir -File -ErrorAction Stop |
            Where-Object { $_.Name -like "wake-request*" } | Sort-Object LastWriteTime | Select-Object -Last 1
        if (-not $f) { return $null }
        $text = "$(Get-Content -LiteralPath $f.FullName -TotalCount 1)".Trim()
        Get-ChildItem -LiteralPath $RequestDir -File | Where-Object { $_.Name -like "wake-request*" } |
            Remove-Item -Force
        $h = 0
        if (-not [int]::TryParse($text, [ref]$h) -or $h -lt 0 -or $h -gt 12) { $h = $DefaultHours }
        return $h
    } catch {
        $script:lastError = $_.Exception.Message
        return $null
    }
}

function Test-AgyRunning {
    if ($DryRun) { return $false }
    try {
        return [bool](Get-CimInstance Win32_Process | Where-Object {
            $_.Name -eq 'agy.exe' -and $_.CommandLine -like '*Read ai/TASKS.md*' })
    } catch { return $false }
}

# Unity が起きて動いているかを、使った CPU 時間の増え方で見る（記録に残すだけ）
function Get-UnityCpu {
    try {
        $p = @(Get-Process -Name "Unity" -ErrorAction Stop)
        return ($p | Measure-Object -Property CPU -Sum).Sum
    } catch { return $null }
}

# 自動ビルドの記録の最後の行を読む。$from より前なら NONE
function Get-NightlyState([datetime]$from) {
    try {
        $line = "$(Get-Content -LiteralPath $NightlyFile -Tail 5 -Encoding UTF8 | Where-Object { "$_".Trim() } | Select-Object -Last 1)"
        if ($line -notmatch '^(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d)\s+(\w+)') { return "NONE" }
        $word = $Matches[2]
        $at = [datetime]::ParseExact($Matches[1], "yyyy-MM-dd HH:mm:ss", [Globalization.CultureInfo]::InvariantCulture)
        if ($at -lt $from) { return "NONE" }
        return $word
    } catch { return "NONE" }
}

# プロジェクトのファイルが最後に変わった時刻（自分の記録は除く）
function Get-LastFileChange {
    $latest = [datetime]::MinValue
    $skip = Split-Path $StatusFile -Leaf
    foreach ($d in @(@("", $false), @("Builds", $false), @("ai", $true), @("Tools", $true), @("Docs", $true),
            @("Assets\Scripts", $true), @("Assets\SoccerLife", $true), @("Assets\Resources", $true),
            @("Assets\Editor", $true), @("ClaudeWork", $false), @("SimulationResults", $false))) {
        $path = if ($d[0]) { Join-Path $ProjectDir $d[0] } else { $ProjectDir }
        if (-not (Test-Path -LiteralPath $path)) { continue }
        try {
            $m = Get-ChildItem -LiteralPath $path -File -Recurse:$d[1] -ErrorAction SilentlyContinue |
                Where-Object { $_.Name -ne $skip } | Measure-Object -Property LastWriteTime -Maximum
            if ($m.Maximum -and $m.Maximum -gt $latest) { $latest = $m.Maximum }
        } catch { }
    }
    # 時計より先の時刻は使わない（いつまでも休止しなくなるため）
    if ($latest -gt (Get-Date)) { $latest = Get-Date }
    return $latest
}

# この回のタイマーで休止状態から起きたか（起きた記録が、始まる前後の数分にあるか）
function Test-WokeByTimer([datetime]$at) {
    if ($DryRun) { return $true }
    for ($i = 0; $i -lt 4; $i++) {
        try {
            $e = @(Get-WinEvent -FilterHashtable @{ LogName = "System"; ProviderName = "Microsoft-Windows-Power-Troubleshooter"; Id = 1; StartTime = $at.AddMinutes(-5) } -ErrorAction Stop)
            if ($e | Where-Object { "$($_.Message)" -like "*PC 起床確認*" }) { return $true }
        } catch { }
        Start-Sleep -Seconds 5
    }
    return $false
}

# 休止状態にする。このスクリプトが先に終わるよう、数秒あとに別の処理から行う
# （終わらないうちに休止すると、次の時刻の起床確認が「まだ動いている」とみなされて始まらない）
function Start-Hibernate($why) {
    if ($DryRun) { Write-Status "HIBERNATE $why"; return }
    $onBattery = @(Get-CimInstance Win32_Battery -ErrorAction SilentlyContinue | Where-Object { $_.BatteryStatus -eq 1 }).Count -gt 0
    Write-Status ("HIBERNATE {0}{1}" -f $why, $(if ($onBattery) { "（電源につながっていないので、次は自分で起きられない見込み）" }))
    Start-Process -FilePath "$env:SystemRoot\System32\cmd.exe" -ArgumentList '/d /c ping -n 9 127.0.0.1 >nul & shutdown /h' -WindowStyle Hidden
}

$script:lastError = ""
$start = if ($Now) { [datetime]$Now } else { Get-Date }
$began = Get-Date
$nightly = ($start.Hour -eq 3 -and $start.Minute -ge 50) -or ($start.Hour -eq 4 -and $start.Minute -lt 30)
if ($start.Hour -eq 23 -and $SearchSeconds -lt 900) { $SearchSeconds = 900 }
$cpu0 = Get-UnityCpu
$t0 = Get-Date
Set-KeepAwake $true
try {
    $byTimer = Test-WokeByTimer $began
    Write-Status ("CHECK {0}" -f $(if ($byTimer) { "この時刻に自分で起きた" } else { "もともと起きていた" }))
    $limit = (Get-Date).AddSeconds($SearchSeconds)
    $hours = Get-Request
    $state = "NONE"
    $doneAt = $null
    if ($nightly) {
        $limit = $start.Date.AddHours(4).AddMinutes(32)
        $last = $start.Date.AddHours(5).AddMinutes(30)
        Write-Status "NIGHTLY 自動ビルドのために起こしている"
    }
    while ($null -eq $hours -and (Get-Date) -lt $limit) {
        Start-Sleep -Seconds $PollSeconds
        $hours = Get-Request
        if (-not $nightly) { continue }
        $state = Get-NightlyState $start.Date.AddHours(4)
        if ($state -eq "START") { $limit = $last }
        elseif ($state -eq "SKIP") { break }
        elseif ($state -ne "NONE" -and -not $doneAt) {
            # ビルドが終わった。ドライブへ上がるまで少し待つ
            $doneAt = Get-Date
            $limit = $doneAt.AddSeconds($UploadSeconds)
        }
    }
    $cpu1 = Get-UnityCpu
    $unity = if ($null -eq $cpu1) { "Unity は閉じている" }
        elseif ($null -eq $cpu0) { "Unity は途中で開いた" }
        else { "Unity の CPU +{0:N0}秒（{1:N0}秒の間）" -f ($cpu1 - $cpu0), ((Get-Date) - $t0).TotalSeconds }
    if ($nightly) { Write-Status "NIGHTLY 終わり 自動ビルド=$state $unity" }
    if ($null -eq $hours) {
        if (-not (Test-Path -LiteralPath $RequestDir)) { Write-Status "ERROR ドライブのフォルダが見えない" }
        elseif ($script:lastError) { Write-Status "ERROR $($script:lastError)" }
        else { Write-Status "NONE 依頼なし $unity" }
        # 自分で起きた回で、起きてから誰も触っていないときだけ戻す
        $since = ((Get-Date) - $began).TotalSeconds
        $building = (Get-NightlyState (Get-Date).AddHours(-1)) -eq "START"
        if ($byTimer -and (Get-IdleSeconds) -ge $since -and -not (Test-AgyRunning) -and -not $building) {
            Start-Hibernate "依頼が無いので休止状態に戻す"
        }
        exit 0
    }
    if ($hours -eq 0) { Write-Status "STOP 起こしておくのをやめる"; exit 0 }

    $lastWork = Get-Date
    Write-Status ("AWAKE 作業が {0} 時間無ければ休止状態に戻す" -f $hours)
    $nextScan = Get-Date
    while ($true) {
        Start-Sleep -Seconds $PollSeconds
        $more = Get-Request
        if ($null -ne $more) {
            if ($more -eq 0) { Write-Status "STOP 起こしておくのをやめる"; exit 0 }
            $hours = $more
            $lastWork = Get-Date
            Write-Status ("AWAKE 延長 作業が {0} 時間無ければ休止状態に戻す" -f $hours)
        }
        $t = Get-Date
        if ($t -ge $nextScan) {
            $nextScan = $t.AddSeconds([Math]::Max(60, $PollSeconds))
            if ($DryRun) { $nextScan = $t }
            $changed = Get-LastFileChange
            if ($changed -gt $lastWork) { $lastWork = $changed }
            if ((Test-AgyRunning) -or (Get-NightlyState $t.AddHours(-1)) -eq "START") { $lastWork = $t }
            $idle = Get-IdleSeconds
            if ($idle -lt 86400) {
                $touched = $t.AddSeconds(-$idle)
                if ($touched -gt $lastWork) { $lastWork = $touched }
            }
        }
        if (($t - $lastWork).TotalSeconds -ge $hours * $HourSeconds) { break }
    }
    Start-Hibernate ("最後の作業（{0:HH:mm}）から {1} 時間たった" -f $lastWork, $hours)
} catch {
    Write-Status "ERROR $($_.Exception.Message)"
} finally {
    Set-KeepAwake $false
}
