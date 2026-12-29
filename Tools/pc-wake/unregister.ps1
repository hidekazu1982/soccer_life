# 決まった時刻に起きるタスクを消し、休止状態の設定を元に戻す
try {
    Unregister-ScheduledTask -TaskName "soccer_life PC 起床確認" -Confirm:$false -ErrorAction Stop
    Write-Host "決まった時刻に起きるのをやめました。"
} catch {
    Write-Host "消せませんでした：$($_.Exception.Message)"
}
$saved = Join-Path $PSScriptRoot "hibernate-before.txt"
if (Test-Path -LiteralPath $saved) {
    $v = @(Get-Content -LiteralPath $saved)
    powercfg /change hibernate-timeout-ac ([int]([long]$v[0] / 60))
    powercfg /change standby-timeout-ac ([int]([long]$v[1] / 60))
    Remove-Item -LiteralPath $saved -Force
    Write-Host "スリープと休止状態の設定を元に戻しました。"
}
