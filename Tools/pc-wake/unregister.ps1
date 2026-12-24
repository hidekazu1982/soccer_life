# 1時間ごとに起きるタスクを消す
try {
    Unregister-ScheduledTask -TaskName "soccer_life PC 起床確認" -Confirm:$false -ErrorAction Stop
    Write-Host "1時間ごとに起きるのをやめました。"
} catch {
    Write-Host "消せませんでした：$($_.Exception.Message)"
}
