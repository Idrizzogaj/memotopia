# Copies the files this branch changed (against the release commit fa01557) into the separate Unity 2022 project copy
# C:\Users\IdrZog_MEM\MemotopiaUiBuild\Project and optionally compiles it in batch mode.
# The copy was made from the Android staging project, so the Android-only overrides are already in it.
param([switch]$Compile)
$ErrorActionPreference = 'Stop'
$repo = 'C:\Users\IdrZog_MEM\GitProjects\memotopia-ui'
$target = 'C:\Users\IdrZog_MEM\MemotopiaUiBuild\Project'
Push-Location $repo
$changed = @(git diff --name-only fa01557 -- frontend/Assets) + @(git ls-files --others --exclude-standard -- frontend/Assets)
Pop-Location
$n = 0
foreach ($rel in ($changed | Sort-Object -Unique)) {
    $src = Join-Path $repo $rel
    if (!(Test-Path -LiteralPath $src)) { continue }
    $dst = Join-Path $target ($rel -replace '^frontend/', '' -replace '/', '\')
    New-Item -ItemType Directory -Force (Split-Path $dst) | Out-Null
    Copy-Item -LiteralPath $src -Destination $dst -Force
    $n++
}
Write-Output "Copied $n files"
if ($Compile) {
    $log = 'C:\Users\IdrZog_MEM\MemotopiaUiBuild\compile.log'
    $p = Start-Process -FilePath 'C:\Users\IdrZog_MEM\UnityEditors\2022.3.62f2\Editor\Unity.exe' -ArgumentList @('-batchmode', '-nographics', '-quit', '-buildTarget', 'Android', '-projectPath', ('"' + (Split-Path $target -Parent) + '\Project"'), '-logFile', ('"' + $log + '"')) -WindowStyle Hidden -PassThru -Wait
    Write-Output "Unity exit code $($p.ExitCode)"
    Select-String -Path $log -Pattern 'error CS' | Select-Object -First 30 | ForEach-Object { $_.Line }
}
