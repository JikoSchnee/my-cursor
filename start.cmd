@echo off
setlocal
cd /d "%~dp0"
set "compiler=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist build mkdir build
"%compiler%" /nologo /codepage:65001 /define:HELPER /target:winexe /out:build\Update.exe /r:System.Windows.Forms.dll Replace.cs
if errorlevel 1 exit /b 1
set "pet=Cry"
if /i "%~1"=="test" set "pet=Cry.next"
set "define=/define:HONEY"
"%compiler%" /nologo %define% /codepage:65001 /optimize+ /target:winexe /platform:x64 /out:build\%pet%.exe /win32icon:Honey.ico @falls.rsp /resource:preview.pack /resource:gallery.png /resource:icons.png /resource:icons-license.txt @voices.rsp /resource:build\Update.exe,Update.exe /resource:LICENSE /r:System.Web.Extensions.dll Updates.cs Replace.cs Voice.cs SoundPage.cs Panel.cs /resource:Cry.png,sprout.png /r:System.Drawing.dll,System.Windows.Forms.dll Pet.cs Motion.cs
if errorlevel 1 exit /b 1
if /i "%~1"=="build" exit /b 0
if /i "%~1"=="test" goto test
start "" "build\%pet%.exe"
exit /b 0
:test
"%compiler%" /nologo %define% /codepage:65001 /platform:x64 /out:build\Tests.exe /define:VERIFY /main:Tests @falls.rsp /resource:preview.pack /resource:gallery.png /resource:icons.png /resource:icons-license.txt @voices.rsp /resource:build\Update.exe,Update.exe /resource:LICENSE /r:System.Web.Extensions.dll Updates.cs Replace.cs Voice.cs SoundPage.cs Panel.cs /resource:Cry.png,sprout.png /r:System.Drawing.dll,System.Windows.Forms.dll Tests.cs Motion.cs Pet.cs
if errorlevel 1 exit /b 1
build\Tests.exe



