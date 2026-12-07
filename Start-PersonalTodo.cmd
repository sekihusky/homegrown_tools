@echo off
if not exist "%~dp0release\PersonalTodo.exe" (
    echo PersonalTodo.exe was not found in the release folder.
    pause
    exit /b 1
)
"%~dp0release\PersonalTodo.exe" %*
if errorlevel 1 pause
