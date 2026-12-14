@echo off
setlocal EnableExtensions DisableDelayedExpansion
cd /d "%~dp0" || exit /b 1
if /i not "%~d0"=="D:" (
  echo This launcher requires the project on D:.
  pause
  exit /b 1
)
set "BASE=%~dp0LocalOnly"
set "TEMP=%BASE%\Temp"
set "TMP=%TEMP%"
set "UPM_CACHE_ROOT=%BASE%\Cache\UPM"
set "ASSETSTORE_CACHE_PATH=%BASE%\Cache\AssetStore"
set "BEE_CACHE_DIRECTORY=%BASE%\Cache\Bee"
set "HUB=%BASE%\Tools\Unity Hub"
set "EDITOR=%BASE%\Tools\Unity\6000.3.30f1"
for %%F in ("%TEMP%" "%UPM_CACHE_ROOT%" "%ASSETSTORE_CACHE_PATH%" "%BEE_CACHE_DIRECTORY%" "%BASE%\Tools\Unity") do if not exist "%%~F\" mkdir "%%~F" || goto failed

:menu
echo.
echo Project Midnight / Phase 1
echo   1. Install Unity Hub 3.22.6
echo   2. Install Unity Editor 6000.3.30f1
echo   3. Open the installed Hub to activate Unity Personal
echo   4. Exit
choice /c 1234 /n /m "Select 1, 2, 3 or 4: "
if errorlevel 4 exit /b 0
if errorlevel 3 goto openhub
if errorlevel 2 goto editor
set "SETUP=%BASE%\Downloads\UnityHubSetup-3.22.6.exe"
set "DEST=%HUB%"
set "EXPECTED=%HUB%\Unity Hub.exe"
goto install

:editor
set "SETUP=%BASE%\Downloads\UnitySetup64-6000.3.30f1.exe"
set "DEST=%EDITOR%"
set "EXPECTED=%EDITOR%\Editor\Unity.exe"

:install
if exist "%EXPECTED%" (
  echo Already present at "%EXPECTED%".
  goto menu
)
if not exist "%SETUP%" goto failed
echo Checking Unity signature and D: free space. This may take several minutes.
powershell.exe -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; if((Get-PSDrive D).Free -lt 30GB){throw 'Check free space on D:'}; $s=Get-AuthenticodeSignature -LiteralPath $env:SETUP; if($s.Status -ne 'Valid' -or $s.SignerCertificate.Subject -notlike 'CN=Unity Technologies*'){throw 'Unity signature check failed'}"
if errorlevel 1 goto failed
echo Confirm this destination in the installer. Cancel if D: is unavailable.
echo "%DEST%"
echo Skip optional tools, platform modules and automatic Editor downloads.
echo Close the installer to return to this menu.
pause
rem NSIS requires an unquoted /D= value as the very last argument, even with spaces.
start "" /wait "%SETUP%" /D=%DEST%
if not exist "%EXPECTED%" goto failed
echo Installation found at "%EXPECTED%".
goto menu

:openhub
if not exist "%HUB%\Unity Hub.exe" goto failed
echo Sign in, activate Personal and skip the suggested editor download.
echo Use Locate to add "%EDITOR%\Editor\Unity.exe" if needed.
start "" "%HUB%\Unity Hub.exe"
goto menu

:failed
echo Setup could not be verified. Check the message above and the D: paths.
pause
exit /b 1
