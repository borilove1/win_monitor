@echo off
echo ========================================
echo  WinMonitor Agent - Production Build
echo ========================================
echo.

echo [1/3] 에이전트 빌드 중... (Release)
dotnet publish WinMonitor.Agent\WinMonitor.Agent.csproj ^
    -c Release ^
    -p:DebugType=none ^
    -p:DebugSymbols=false ^
    -o dist\agent

if %ERRORLEVEL% NEQ 0 (
    echo [오류] 에이전트 빌드 실패!
    pause
    exit /b 1
)

echo.
echo [2/3] 불필요 파일 정리...
del /q dist\agent\*.pdb 2>nul
del /q dist\agent\*.xml 2>nul

echo.
echo [3/3] SHA256 체크섬 생성...
certutil -hashfile dist\agent\WinMonitor.Agent.exe SHA256 > dist\agent\checksum.txt 2>nul
echo 체크섬 파일: dist\agent\checksum.txt

echo.
echo ========================================
echo  빌드 완료!
echo  배포 경로: dist\agent\
echo ========================================
echo.
echo  포함 파일:
dir /b dist\agent\
echo.
pause
