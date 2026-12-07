# Renders the global score list (gold/silver/bronze, crown) to C:\Users\IdrZog_MEM\MemotopiaUiBuild\UiRefreshReview\top100.png.
# Unity sometimes stays open after -quit; this waits for the "done" line in the log and then closes only the editor it started.
$ErrorActionPreference = 'Stop'
& 'C:\Users\IdrZog_MEM\GitProjects\memotopia-ui\tools\ui-refresh\sync-to-ui-build.ps1'
$project = 'C:\Users\IdrZog_MEM\MemotopiaUiBuild\Project'
$log = 'C:\Users\IdrZog_MEM\MemotopiaUiBuild\room-states.log'
if (Test-Path $log) { Remove-Item $log }
$p = Start-Process -FilePath 'C:\Users\IdrZog_MEM\UnityEditors\2022.3.62f2\Editor\Unity.exe' -ArgumentList @('-batchmode', '-quit', '-buildTarget', 'Android', '-projectPath', ('"' + $project + '"'), '-executeMethod', 'UiRefreshPreview.RunRoomStates', '-logFile', ('"' + $log + '"')) -WindowStyle Hidden -PassThru
for ($i = 0; $i -lt 120; $i++) {
    Start-Sleep -Seconds 5
    if ($p.HasExited) { break }
    if ((Test-Path $log) -and (Select-String -Path $log -Pattern 'UI_REFRESH_PREVIEW_DONE|error CS' -Quiet)) { Start-Sleep -Seconds 8; break }
}
if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force }
Select-String -Path $log -Pattern 'error CS|UI_REFRESH_SAVED|UI_REFRESH_PREVIEW_DONE|Exception' | Select-Object -First 20 | ForEach-Object { $_.Line }
