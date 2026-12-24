# 1時間ごとに PC がスリープから起きたときに呼ばれる（soccer_life PC 起床確認）。
# Google ドライブの依頼ファイルを数分だけ探し、あれば決まった時間だけ PC を起こしておく。
# 依頼ファイルの中身は「起こしておく時間（1〜12）」だけ。0 なら起こしておくのをやめる。
# PC を自分からスリープさせることはしない（使っている途中で寝かせないため）。
param(
    [string]$RequestDir = "G:\マイドライブ\game\soccer_life\PC起動",
    [string]$StatusFile = "C:\project\soccer_life\Builds\pc-wake-status.txt",
    [int]$SearchSeconds = 360,
    [int]$PollSeconds = 15,
    [int]$HourSeconds = 3600,
    [int]$DefaultHours = 3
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

Add-Type -Namespace SoccerLife -Name Power -MemberDefinition '[DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint esFlags);'
function Set-KeepAwake([bool]$on) {
    # 0x80000001 = 寝ないようにする（画面は消えてよい）、0x80000000 = 元に戻す
    $flag = if ($on) { [uint32]2147483649 } else { [uint32]2147483648 }
    [void][SoccerLife.Power]::SetThreadExecutionState($flag)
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
    try {
        return [bool](Get-CimInstance Win32_Process | Where-Object {
            $_.Name -eq 'agy.exe' -and $_.CommandLine -like '*Read ai/TASKS.md*' })
    } catch { return $false }
}

$script:lastError = ""
Set-KeepAwake $true
try {
    $limit = (Get-Date).AddSeconds($SearchSeconds)
    $hours = Get-Request
    while ($null -eq $hours -and (Get-Date) -lt $limit) {
        Start-Sleep -Seconds $PollSeconds
        $hours = Get-Request
    }
    if ($null -eq $hours) {
        if (-not (Test-Path -LiteralPath $RequestDir)) { Write-Status "ERROR ドライブのフォルダが見えない" }
        elseif ($script:lastError) { Write-Status "ERROR $($script:lastError)" }
        else { Write-Status "NONE 依頼なし" }
        exit 0
    }
    if ($hours -eq 0) { Write-Status "STOP 起こしておくのをやめる"; exit 0 }

    $until = (Get-Date).AddSeconds($hours * $HourSeconds)
    Write-Status ("AWAKE {0}時間（{1:HH:mm} まで）" -f $hours, $until)
    while ((Get-Date) -lt $until -or (Test-AgyRunning)) {
        Start-Sleep -Seconds $PollSeconds
        $more = Get-Request
        if ($null -eq $more) { continue }
        if ($more -eq 0) { Write-Status "STOP 起こしておくのをやめる"; exit 0 }
        $until = (Get-Date).AddSeconds($more * $HourSeconds)
        Write-Status ("AWAKE 延長 {0}時間（{1:HH:mm} まで）" -f $more, $until)
    }
    Write-Status "END 時間になった"
} catch {
    Write-Status "ERROR $($_.Exception.Message)"
} finally {
    Set-KeepAwake $false
}
