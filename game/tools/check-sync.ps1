# Verifies the Unity engine copy matches the canonical engine. Exit code 1 on drift.
$root = Split-Path -Parent $PSScriptRoot
$src  = Join-Path $root 'src\ZeroDay.Engine'
$dest = Join-Path $root 'unity\Assets\Scripts\Engine'
function Rel($base) { Get-ChildItem $base -Recurse -File | Where-Object { $_.Extension -in '.cs','.asmdef' -and $_.FullName -notmatch '\\(obj|bin)\\' } | ForEach-Object { $_.FullName.Substring($base.Length).TrimStart('\') } }
$a = @(Rel $src); $b = @(Rel $dest); $bad = 0
foreach ($f in $a) {
  if ($b -notcontains $f) { Write-Host "MISSING in Unity copy: $f"; $bad++ }
  elseif ((Get-FileHash (Join-Path $src $f)).Hash -ne (Get-FileHash (Join-Path $dest $f)).Hash) { Write-Host "DIFFERS: $f"; $bad++ }
}
foreach ($f in $b) { if ($a -notcontains $f) { Write-Host "EXTRA in Unity copy: $f"; $bad++ } }
if ($bad -eq 0) { Write-Host 'OK: Unity engine copy matches src\ZeroDay.Engine' } else { Write-Host 'DRIFT: run tools\sync-unity.bat (never edit the Unity copy directly)'; exit 1 }
