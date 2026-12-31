@echo off
cd /d "%~dp0.."
tools\.venv\Scripts\python tools\make.py %*
