# 遠隔起動のタスクを消す
try {
    Unregister-ScheduledTask -TaskName "soccer_life Antigravity 遠隔起動" -Confirm:$false -ErrorAction Stop
    Write-Host "遠隔起動をやめました。"
} catch {
    Write-Host "消せませんでした：$($_.Exception.Message)"
}
