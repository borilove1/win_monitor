@echo off
echo ========================================
echo  WinMonitor Agent - Production Build
echo  (Service + Tray)
echo ========================================
echo.

echo [1/5] 에이전트 서비스 빌드 중... (Release)
dotnet publish WinMonitor.AgentService\WinMonitor.AgentService.csproj ^
    -c Release ^
    -p:DebugType=none ^
    -p:DebugSymbols=false ^
    -o dist\agent

if %ERRORLEVEL% NEQ 0 (
    echo [오류] 에이전트 서비스 빌드 실패!
    pause
    exit /b 1
)

echo.
echo [2/5] 트레이 앱 빌드 중... (Release)
dotnet publish WinMonitor.AgentTray\WinMonitor.AgentTray.csproj ^
    -c Release ^
    -p:DebugType=none ^
    -p:DebugSymbols=false ^
    -o dist\agent

if %ERRORLEVEL% NEQ 0 (
    echo [오류] 트레이 앱 빌드 실패!
    pause
    exit /b 1
)

echo.
echo [3/5] 불필요 파일 정리...
del /q dist\agent\*.pdb 2>nul
del /q dist\agent\*.xml 2>nul

echo.
echo [4/5] SHA256 체크섬 생성...
certutil -hashfile dist\agent\WinMonitor.AgentService.exe SHA256 > dist\agent\checksum.txt 2>nul
echo 체크섬 파일: dist\agent\checksum.txt

echo.
echo [5/5] 설치 스크립트 복사...
copy /y install-agent.bat dist\agent\install.bat >nul 2>nul
copy /y uninstall-agent.bat dist\agent\uninstall.bat >nul 2>nul

echo.
echo ========================================
echo  빌드 완료!
echo  배포 경로: dist\agent\
echo ========================================
echo.
echo  포함 파일:
dir /b dist\agent\
echo.
echo  배포 순서:
echo    1. dist\agent\ 폴더를 대상 PC에 복사
echo    2. WinMonitor.AgentTray.exe --setup 으로 설정
echo    3. install.bat 실행 (관리자 권한)
echo    4. net start WinMonitorAgent
echo.
pause
