@echo off
REM Generates the scene/prefabs/animations and builds WebGL into Build\WebGL without opening the editor UI.
REM Usage:  Tools\build-webgl.bat "C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe"
REM Close the project in the Unity editor first (a project can only be open once).

if "%~1"=="" (
  echo Usage: %~nx0 "path\to\Unity.exe"
  exit /b 1
)
set "UNITY=%~1"
set "PROJECT=%~dp0.."

echo [1/2] Setting up scene, prefabs and animations...
"%UNITY%" -batchmode -nographics -projectPath "%PROJECT%" -executeMethod SlotGame.EditorTools.SlotGameSetup.SetupFromCommandLine -logFile "%PROJECT%\Logs\setup.log"
if errorlevel 1 (
  echo Setup failed - see Logs\setup.log
  exit /b 1
)

echo [2/2] Building WebGL (this takes a few minutes)...
"%UNITY%" -batchmode -nographics -projectPath "%PROJECT%" -buildTarget WebGL -executeMethod SlotGame.EditorTools.WebGLBuilder.BuildFromCommandLine -logFile "%PROJECT%\Logs\build.log"
if errorlevel 1 (
  echo Build failed - see Logs\build.log
  exit /b 1
)
echo Done. Output is in Build\WebGL
