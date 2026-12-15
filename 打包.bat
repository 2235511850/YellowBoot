@echo off
chcp 65001 >nul
setlocal
pushd "%~dp0" || exit /b 1
set "choice=%~1"
if defined choice goto run
:menu
echo.
echo ===== 小黄靴  ^|  发布与测试 =====
echo [1] 普通发布    dist\app
echo [2] 独立单文件  dist\single\Pet.exe
echo [3] 普通发布并压缩 ZIP
echo [4] 重新编译并运行自动化测试
echo [0] 退出
choice /c 12340 /n /m "请选择  "
if errorlevel 5 goto done
set "choice=%errorlevel%"
:run
if "%choice%"=="2" goto single
if "%choice%"=="4" goto test
if "%choice%"=="1" goto normal
if "%choice%"=="3" goto normal
goto fail
:normal
dotnet publish src\Pet.csproj -c Release --self-contained false -o dist\app -p:NuGetAudit=false || goto fail
copy /y "使用说明.txt" "dist\app\" >nul || goto fail
if "%choice%"=="1" goto success
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; Add-Type -AssemblyName System.IO.Compression.FileSystem; $tmp=[IO.Path]::GetRandomFileName(); [IO.Compression.ZipFile]::CreateFromDirectory('dist\app',$tmp); Move-Item -LiteralPath $tmp -Destination 'dist\YellowBoot-win-x64.zip' -Force" || goto fail
goto success
:single
dotnet publish src\Pet.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:NuGetAudit=false -o dist\single || goto fail
goto success
:test
dotnet publish src\Pet.csproj -c Release --self-contained false -o src\bin\verify -p:NuGetAudit=false || goto fail
dotnet src\bin\verify\Pet.dll --test || goto fail
echo 自动化测试通过
:success
echo 完成  %cd%
if "%~1"=="" goto menu
:done
popd
exit /b 0
:fail
echo 操作失败，请检查上方报错。发布前请退出对应版本的桌宠。
if "%~1"=="" goto menu
popd
exit /b 1


