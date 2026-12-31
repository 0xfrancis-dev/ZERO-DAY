@echo off
rem Copies the canonical engine (src\ZeroDay.Engine) into the Unity project. Run after ANY change in src\ZeroDay.Engine.
rem Never edit the Unity copy by hand. This does NOT delete the destination, so Unity .meta files (GUIDs) survive.
setlocal
cd /d "%~dp0.."
set DEST=unity\Assets\Scripts\Engine
if not exist "%DEST%" mkdir "%DEST%"
for %%D in (Core Commands Missions Narrative Campaign Server Persistence Presentation Training) do xcopy "src\ZeroDay.Engine\%%D" "%DEST%\%%D\" /E /I /Q /Y >nul
copy /Y "src\ZeroDay.Engine\ZeroDay.Engine.asmdef" "%DEST%\" >nul
echo Engine synced to %DEST%
powershell -NoProfile -ExecutionPolicy Bypass -File "tools\check-sync.ps1"
