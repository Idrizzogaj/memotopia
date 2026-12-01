# Renders the original game scenes (menu, levels, Pairs, Boxes, Flash, result, side menu, account, payment) to MemotopiaUiBuild/docs/game-flow/review.
# Needs a GPU session: no -nographics.
# Renders the original game scenes to MemotopiaUiBuild/docs/game-flow/review.
$ErrorActionPreference = 'Stop'
& 'C:\Users\IdrZog_MEM\GitProjects\memotopia-ui\tools\ui-refresh\sync-to-ui-build.ps1'
$project = 'C:\Users\IdrZog_MEM\MemotopiaUiBuild\Project'
$log = 'C:\Users\IdrZog_MEM\MemotopiaUiBuild\scenes.log'
$p = Start-Process -FilePath 'C:\Users\IdrZog_MEM\UnityEditors\2022.3.62f2\Editor\Unity.exe' -ArgumentList @('-batchmode', '-quit', '-buildTarget', 'Android', '-projectPath', ('"' + $project + '"'), '-executeMethod', 'FlowValidation.ReviewOnly', '-logFile', ('"' + $log + '"')) -WindowStyle Hidden -PassThru -Wait
Write-Output "Unity exit code $($p.ExitCode)"
Select-String -Path $log -Pattern 'error CS|Flow visual reviews saved|Exception' | Select-Object -First 40 | ForEach-Object { $_.Line }
