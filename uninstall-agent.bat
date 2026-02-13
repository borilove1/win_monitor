@echo off
echo ========================================
echo  WinMonitor Agent Service 제거
echo ========================================
echo.

REM 관리자 권한 확인
net session >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    echo [오류] 관리자 권한으로 실행해주세요!
    pause
    exit /b 1
)

echo [1/2] 서비스 중지 중...
sc stop WinMonitorAgent >nul 2>&1
timeout /t 3 /nobreak >nul

echo [2/2] 서비스 제거 중...
sc delete WinMonitorAgent

echo.
echo ========================================
echo  제거 완료!
echo ========================================
echo.
pause
