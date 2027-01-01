@echo off
title SPTM - Smart Project & Task Management System (Group A4)
cd /d "%~dp0Backend"
echo Starting SPTM Native C# Server on http://localhost:5080/ ...
start "" http://localhost:5080/
dotnet run
pause
