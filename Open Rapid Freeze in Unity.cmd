@echo off
setlocal
set "PROJECT=%~dp0Unity"
set "HUB_EDITORS=%ProgramFiles%\Unity\Hub\Editor"
set "EDITOR=%HUB_EDITORS%\6000.7.0f1\Editor\Unity.exe"
if defined UNITY_EDITOR set "EDITOR=%UNITY_EDITOR%"
if not exist "%EDITOR%" (
    echo Add the following folder in Unity Hub with Unity 6.7 LTS.
    echo "%PROJECT%"
    echo For a custom editor location set UNITY_EDITOR to the full path of Unity.exe.
    pause
    exit /b 1
)
start "" "%EDITOR%" -openfile "%PROJECT%\Assets\River.unity"
