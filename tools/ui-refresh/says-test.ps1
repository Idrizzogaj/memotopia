# Plays a Says challenge round through the real SprintRuntime in the Unity editor (with one deliberate wrong tap).
$ErrorActionPreference = 'Stop'
& 'C:\Users\IdrZog_MEM\GitProjects\memotopia-ui\tools\ui-refresh\sync-to-ui-build.ps1'
$log = 'C:\Users\IdrZog_MEM\MemotopiaUiBuild\says-test.log'
$p = Start-Process -FilePath 'C:\Users\IdrZog_MEM\UnityEditors\2022.3.62f2\Editor\Unity.exe' -ArgumentList @('-batchmode', '-buildTarget', 'Android', '-projectPath', '"C:\Users\IdrZog_MEM\MemotopiaUiBuild\Project"', '-executeMethod', 'SprintPlayReview.RunSays', '-logFile', ('"' + $log + '"')) -WindowStyle Hidden -PassThru -Wait
Write-Output "Unity exit code $($p.ExitCode)"
Select-String -Path $log -Pattern 'error CS|SAYS_SPRINT|SPRINT_PLAY|Wait diagnostic|PLAY_EXCEPTION|Exception' | Select-Object -First 20 | ForEach-Object { $_.Line }
