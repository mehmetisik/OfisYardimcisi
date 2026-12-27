@echo off
rem Kullanim: DERLE.bat [ekran goruntusu klasoru]
setlocal
cd /d "%~dp0"
set SURUM=1.0
set NET=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set REFS=/r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Xml.Linq.dll /r:System.Xaml.dll /r:Microsoft.CSharp.dll /r:"%NET%\WPF\WindowsBase.dll" /r:"%NET%\WPF\PresentationCore.dll" /r:"%NET%\WPF\PresentationFramework.dll"
set RES=/resource:src\pencere.xaml,pencere.xaml /resource:src\simge.ico,simge.ico /resource:src\konular-excel.txt,konular-excel.txt /resource:src\konular-word.txt,konular-word.txt
if not exist Program mkdir Program
"%NET%\csc.exe" /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:src\simge.ico %REFS% %RES% /out:Program\OfisYardimcisi-%SURUM%.exe src\*.cs || exit /b 1
"%NET%\csc.exe" /nologo /codepage:65001 /main:Test %REFS% %RES% /out:test\Test.exe src\*.cs test\Test.cs || exit /b 1
test\Test.exe %1 || exit /b 1
echo Hazir: Program\OfisYardimcisi-%SURUM%.exe
