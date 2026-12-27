@echo off
py -3 "%~dp0PS3_Generator.py"
if errorlevel 1 pause
