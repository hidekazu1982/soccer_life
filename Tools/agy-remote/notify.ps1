# スマホの ntfy アプリへ通知を送る。宛先の名前は Builds\ntfy-topic.txt の1行目（空かファイルが無ければ送らない）
# 宛先の名前を知っている人は読めるので、タスク番号と結果のほかは送らない。送れなくても作業は止めない
param([string]$Title, [string]$Message, [string]$Tag = "", [int]$Priority = 3)
try {
    $root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
    $file = Join-Path $root "Builds\ntfy-topic.txt"
    if (-not (Test-Path -LiteralPath $file)) { return "宛先が無いので送らない" }
    $topic = "$(Get-Content -LiteralPath $file -TotalCount 1)".Trim()
    if (-not $topic) { return "宛先が無いので送らない" }
    $body = @{ topic = $topic; title = $Title; message = $Message; priority = $Priority }
    if ($Tag) { $body.tags = @($Tag) }
    $bytes = [Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Compress))
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    Invoke-RestMethod -Uri "https://ntfy.sh/" -Method Post -Body $bytes -ContentType "application/json; charset=utf-8" -TimeoutSec 15 | Out-Null
    return "送った"
} catch { return "送れなかった $($_.Exception.Message)" }
