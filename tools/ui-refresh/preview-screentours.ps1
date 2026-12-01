# Syncs the branch into the Unity project copy and renders the hub, the challenge picker and the four Focus games to PNG
# (C:\Users\IdrZog_MEM\MemotopiaUiBuild\UiRefreshReview). Needs a GPU session: no -nographics.
$ErrorActionPreference = 'Stop'
& 'C:\Users\IdrZog_MEM\GitProjects\memotopia-ui\tools\ui-refresh\sync-to-ui-build.ps1'
$project = 'C:\Users\IdrZog_MEM\MemotopiaUiBuild\Project'
$log = 'C:\Users\IdrZog_MEM\MemotopiaUiBuild\screentours.log'
$p = Start-Process -FilePath 'C:\Users\IdrZog_MEM\UnityEditors\2022.3.62f2\Editor\Unity.exe' -ArgumentList @('-batchmode', '-quit', '-buildTarget', 'Android', '-projectPath', ('"' + $project + '"'), '-executeMethod', 'UiRefreshPreview.RunScreenTours', '-logFile', ('"' + $log + '"')) -WindowStyle Hidden -PassThru -Wait
Write-Output "Unity exit code $($p.ExitCode)"
Select-String -Path $log -Pattern 'error CS|UI_REFRESH_SAVED|UI_REFRESH_PREVIEW_DONE|Exception' | Select-Object -First 40 | ForEach-Object { $_.Line }
