# 確認役（Claude Code）を画面なしで1回動かし、「確認待ち」でまだ確認していないタスクを見てもらう。
# agy-run.ps1 から、Antigravity が終わったあと（または依頼ファイルの中身が review のとき）に呼ばれる。結果を1行返す。
# -Check なら、使えるかどうか（場所・版・サインイン）を確かめるだけ。
# 書きかえてよいのは ai\REVIEW.md と ai\TASKS.md だけ。ほかの変更やコマンドは、聞かずに断る設定（dontAsk）で動かす。
# やめたいときは Builds\auto-review.txt に off と書く。
param([switch]$Check)
$ErrorActionPreference = "Stop"
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$builds = Join-Path $root "Builds"
$log = Join-Path $builds "review-check.log"
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Write-Log($text) { [IO.File]::AppendAllText($log, "$text`r`n", $utf8) }

# IDE の拡張機能の置き場所（.antigravity-ide\extensions など）
function Get-ExtensionRoots {
    Get-ChildItem -LiteralPath $env:USERPROFILE -Directory -Force -Filter ".*" -ErrorAction SilentlyContinue |
        ForEach-Object { Join-Path $_.FullName "extensions" } |
        Where-Object { Test-Path -LiteralPath $_ }
}

# claude.exe を探す（入れてあるもの → IDE の拡張機能に入っているもの。新しい順）
function Find-Claude {
    $cmd = Get-Command "claude.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($cmd) { return $cmd.Source }
    $own = Join-Path $env:USERPROFILE ".local\bin\claude.exe"
    if (Test-Path -LiteralPath $own) { return $own }
    foreach ($ext in (Get-ExtensionRoots)) {
        $hit = Get-ChildItem -LiteralPath $ext -Directory -Filter "*claude*" -ErrorAction SilentlyContinue |
            Sort-Object LastWriteTime -Descending |
            ForEach-Object { Get-ChildItem -LiteralPath $_.FullName -Recurse -File -Filter "claude.exe" -ErrorAction SilentlyContinue } |
            Select-Object -First 1
        if ($hit) { return $hit.FullName }
    }
    return $null
}

# 決まった時間で終わらなければ止める。終わりの番号と、出てきた文字を返す
function Invoke-Claude($exe, $arguments, $prompt, $minutes) {
    $in = Join-Path $env:TEMP "soccer-review-in.txt"
    $out = Join-Path $env:TEMP "soccer-review-out.txt"
    $err = Join-Path $env:TEMP "soccer-review-err.txt"
    [IO.File]::WriteAllText($in, $prompt, $utf8)
    $p = Start-Process -FilePath $exe -ArgumentList $arguments -WorkingDirectory $root -WindowStyle Hidden -PassThru `
        -RedirectStandardInput $in -RedirectStandardOutput $out -RedirectStandardError $err
    $null = $p.Handle   # これが無いと、終わりの番号が取れないことがある
    $late = -not $p.WaitForExit($minutes * 60 * 1000)
    if ($late) {
        & "$env:SystemRoot\System32\taskkill.exe" /PID $p.Id /T /F | Out-Null
        Start-Sleep -Seconds 2
        $code = -1
    } else {
        $p.WaitForExit()
        $code = $p.ExitCode
    }
    $text = ""
    foreach ($f in $out, $err) {
        if (Test-Path -LiteralPath $f) { $text += [IO.File]::ReadAllText($f, $utf8) }
    }
    Remove-Item -LiteralPath $in, $out, $err -Force -ErrorAction SilentlyContinue
    return [pscustomobject]@{ Code = $code; Late = $late; Text = $text.Trim() }
}

# 「確認待ち」のうち、REVIEW.md のいちばん新しい判定が OK でないもの
function Get-Unreviewed {
    $tasks = @()
    foreach ($line in (Get-Content -LiteralPath (Join-Path $root "ai\TASKS.md") -Encoding UTF8)) {
        if ($line -match '^\|\s*(T-\d+)\s*\|.*\|\s*確認待ち[^|]*\|\s*$') { $tasks += $Matches[1] }
    }
    $left = @()
    foreach ($id in ($tasks | Sort-Object)) { if ((Get-Verdict $id) -ne "OK") { $left += $id } }
    return $left
}

function Get-Verdict($id) {
    $on = $false
    foreach ($line in (Get-Content -LiteralPath (Join-Path $root "ai\REVIEW.md") -Encoding UTF8)) {
        if ($line -match '^## ') { if ($on) { return "" }; $on = $line -match "\b$id\b"; continue }
        if ($on -and $line -match '^\s*-\s*判定：\s*(OK|差し戻し)') { return $Matches[1] }
    }
    return ""
}

$switchFile = Join-Path $builds "auto-review.txt"
if (-not $Check -and (Test-Path -LiteralPath $switchFile) -and "$(Get-Content -LiteralPath $switchFile -TotalCount 1)".Trim() -eq "off") { return "OFF" }

$exe = Find-Claude
if (-not $exe) {
    # どこを見たかを残す（拡張機能のフォルダの名前だけ）
    $seen = @(foreach ($ext in (Get-ExtensionRoots)) {
        "$ext：" + ((Get-ChildItem -LiteralPath $ext -Directory -ErrorAction SilentlyContinue | ForEach-Object { $_.Name }) -join "、")
        Get-ChildItem -LiteralPath $ext -Directory -Filter "*claude*" -ErrorAction SilentlyContinue | ForEach-Object {
            "  中身：" + ((Get-ChildItem -LiteralPath $_.FullName -Recurse -Depth 3 -ErrorAction SilentlyContinue |
                Where-Object { $_.Name -like "*claude*" -or $_.Name -like "cli*" -or $_.Name -like "*native*" } | ForEach-Object { $_.FullName }) -join "、")
        }
    })
    Write-Log ("=== {0:yyyy-MM-dd HH:mm:ss} claude.exe が見つからない`r`n{1}" -f (Get-Date), ($seen -join "`r`n"))
    return "FAILED claude.exe が見つからない"
}

if ($Check) {
    $v = Invoke-Claude $exe "--version" "" 1
    $r = Invoke-Claude $exe "-p --permission-mode dontAsk --strict-mcp-config" "「はい」とだけ返事してください。" 3
    Write-Log ("=== {0:yyyy-MM-dd HH:mm:ss} 使えるかの確認`r`n{1}`r`n版：{2}`r`n返事（番号 {3}）：{4}" -f (Get-Date), $exe, $v.Text, $r.Code, $r.Text)
    if ($r.Code -eq 0) { return "CHECK OK 版 $($v.Text)" }
    return "CHECK FAILED 番号 $($r.Code)。Builds\review-check.log を見る"
}

$ids = @(Get-Unreviewed)
if ($ids.Count -eq 0) { return "NONE 確認するタスクはない" }

$prompt = @"
あなたは soccer_life の確認役です。CLAUDE.md と ai/RULES.md の「確認役の手順」のとおりに、次のタスクを番号の小さい順に確認してください：$($ids -join '、')

- タスクの指示は ai/TASKS.md、作業の記録は ai/STATUS.md、コミットの差分は git show で読む。絵がある場合は開いて見る。
- 1 つ終わるたびに、ai/REVIEW.md の記録のいちばん上に、今までの記録と同じ書き方で結果を足す。判定の行は「- 判定：OK」か「- 判定：差し戻し」。
- 差し戻しのときだけ、ai/TASKS.md の一覧のそのタスクの状態を「差し戻し」にする。OK のときは状態を変えない。
- 変えてよいファイルは ai/REVIEW.md と ai/TASKS.md だけ。コードは直さない。コミットもしない。
- 今は人が見ていないので、質問はしない。使えないコマンドは別の読み方で代わりにし、確かめられなかったことは、そう記録に書く。確かめられないまま OK にしない。
- 時間は全部で 18 分まで。終わらない分は手を付けずに残してよい。
- 最後の返事は、タスクごとの判定を 1 行ずつ、日本語で短く。
"@

$allow = @(
    "Read", "Grep", "Glob", "Edit(ai/REVIEW.md)", "Edit(ai/TASKS.md)",
    "Bash(git show *)", "Bash(git log *)", "Bash(git diff *)", "Bash(git status *)", "Bash(sha256sum *)",
    "PowerShell(git show *)", "PowerShell(git log *)", "PowerShell(git diff *)", "PowerShell(git status *)", "PowerShell(Get-FileHash *)"
) -join ","
$deny = @("Bash(git * --output*)", "PowerShell(git * --output*)", "WebFetch", "WebSearch") -join ","
$arguments = "-p --permission-mode dontAsk --strict-mcp-config --allowedTools `"$allow`" --disallowedTools `"$deny`""

Write-Log ("=== {0:yyyy-MM-dd HH:mm:ss} 確認を始めた：{1}" -f (Get-Date), ($ids -join "、"))
$r = Invoke-Claude $exe $arguments $prompt 20
Write-Log $r.Text
Write-Log ("--- {0:yyyy-MM-dd HH:mm:ss} 終わり（番号 {1}）" -f (Get-Date), $r.Code)

$result = @(foreach ($id in $ids) { $v = Get-Verdict $id; if ($v) { "$id $v" } else { "$id まだ" } }) -join "、"
if ($r.Late) { return "TIMEOUT 20分で止めた（$result）" }
if ($r.Code -ne 0) { return "FAILED 番号 $($r.Code)（$result）" }
return "DONE $result"
