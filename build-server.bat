@echo off
echo ========================================
echo  WinMonitor Server - Production Build
echo ========================================
echo.

REM Self-Contained + Single File + ReadyToRun (네이티브 AOT 유사)
echo [1/3] 서버 빌드 중... (Self-Contained, Single-File, ReadyToRun)
dotnet publish WinMonitor.Server\WinMonitor.Server.csproj ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    -p:PublishSingleFile=true ^
    -p:PublishReadyToRun=true ^
    -p:PublishTrimmed=false ^
    -p:IncludeNativeLibrariesForSelfExtract=true ^
    -p:DebugType=none ^
    -p:DebugSymbols=false ^
    -o dist\server

if %ERRORLEVEL% NEQ 0 (
    echo [오류] 서버 빌드 실패!
    pause
    exit /b 1
)

echo.
echo [2/3] 불필요 파일 정리...
REM pdb 파일 삭제 (디버그 심볼)
del /q dist\server\*.pdb 2>nul
REM xml 문서 파일 삭제
del /q dist\server\*.xml 2>nul

echo.
echo [3/3] SHA256 체크섬 생성...
certutil -hashfile dist\server\WinMonitor.Server.exe SHA256 > dist\server\checksum.txt 2>nul
echo 체크섬 파일: dist\server\checksum.txt

echo.
echo ========================================
echo  빌드 완료!
echo  배포 경로: dist\server\
echo ========================================
echo.
echo  포함 파일:
dir /b dist\server\
echo.
pause
