@echo off
setlocal
set "PROJECT=%~dp0Unity"
set "EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe"
if defined UNITY_EDITOR set "EDITOR=%UNITY_EDITOR%"
if not exist "%EDITOR%" (
    echo Add the following project folder in Unity Hub with Unity 6.3 LTS.
    echo "%PROJECT%"
    echo For a custom editor location set UNITY_EDITOR to the full path of Unity.exe.
    pause
    exit /b 1
)
start "" "%EDITOR%" -openfile "%PROJECT%\Assets\River.unity"
