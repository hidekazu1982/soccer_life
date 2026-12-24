# Unity で soccer_life を開く。もう開いていれば何もしない。結果を1行返す
$ErrorActionPreference = "Stop"
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent

# 裏で動く取り込み用の Unity（-batchMode）は数えない
function Get-UnityEditor {
    Get-CimInstance Win32_Process | Where-Object {
        $_.Name -eq "Unity.exe" -and $_.CommandLine -notlike "*-batchMode*" -and
        ("$($_.CommandLine)" -replace "/", "\") -like "*$root*"
    } | Select-Object -First 1
}

$now = Get-UnityEditor
if ($now) { return "もう開いている（{0:MM/dd HH:mm} から）" -f $now.CreationDate }

$line = Get-Content -LiteralPath (Join-Path $root "ProjectSettings\ProjectVersion.txt") |
    Where-Object { $_ -match "^m_EditorVersion:\s*(\S+)" } | Select-Object -First 1
if (-not $line) { throw "Unity のバージョンが読めない" }
$version = ($line -split ":\s*", 2)[1].Trim()
$exe = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
if (-not (Test-Path -LiteralPath $exe)) { throw "Unity $version が見つからない" }

Start-Process -FilePath $exe -ArgumentList "-projectPath `"$root`"" | Out-Null
Start-Sleep -Seconds 30
if (Get-UnityEditor) { return "起動した（$version）。使えるまで数分かかる" }
throw "起動したがすぐ閉じた（$version）"
