@echo off
setlocal EnableExtensions DisableDelayedExpansion
rem Optional first argument: full path to Unity.exe. Never use an existing project.
set "EDITOR=%~1"
if not defined EDITOR set "EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
if not exist "%EDITOR%" (
    echo Unity 6000.7.1f1 was not found. Drag your Unity 6 Unity.exe onto this script.
    pause
    exit /b 2
)
if not defined TEMP exit /b 2
set "PROJ=%TEMP%\MobileOptimizerCheck-%RANDOM%-%RANDOM%"
set "SRC=%~dp0.."
set "PKG=%PROJ%\Packages\dev.mobiletools.unity-mobile-optimizer"
mkdir "%PROJ%" || goto failed
echo Test folder: "%PROJ%"
echo Creating a new empty Unity project...
start "" /wait "%EDITOR%" -batchmode -nographics -quit -createProject "%PROJ%" -logFile "%PROJ%-create.log"
if errorlevel 1 goto failed
if not exist "%PROJ%\Assets" goto failed
mkdir "%PKG%\Runtime" || goto failed
mkdir "%PKG%\Editor" || goto failed
copy /y "%SRC%\package.json" "%PKG%\" >nul || goto failed
for %%F in (Runtime Editor) do (
    copy /y "%SRC%\%%F.meta" "%PKG%\" >nul || goto failed
    copy /y "%SRC%\%%F\*.*" "%PKG%\%%F\" >nul || goto failed
)
copy /y "%~dp0UnitySmoke.cs.txt" "%PKG%\Editor\UnitySmoke.cs" >nul || goto failed
echo Compiling the package and testing a synthetic texture...
start "" /wait "%EDITOR%" -batchmode -nographics -quit -projectPath "%PROJ%" -executeMethod MobileOptimizer.Editor.UnitySmoke.Run -logFile "%PROJ%-test.log"
if errorlevel 1 goto failed
findstr /c:"MOBILE_OPTIMIZER_CHECK_PASSED" "%PROJ%-test.log" >nul || goto failed
echo PASS - Unity compiled the test package and passed the importer checks.
echo Log: "%PROJ%-test.log"
pause
exit /b 0
:failed
echo FAIL - see the available log next to the temporary project.
echo "%PROJ%-create.log"
echo "%PROJ%-test.log"
pause
exit /b 1
