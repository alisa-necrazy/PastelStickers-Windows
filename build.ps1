param([switch]$TestBuild)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$compiler = Join-Path (Split-Path (Get-Command dotnet).Source) ("sdk\"+(dotnet --version)+"\Roslyn\bincore\csc.dll")
$refs = "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
$lib = 'mscorlib','System','System.Core','System.Xml','System.Xaml','WindowsBase','PresentationCore','PresentationFramework','System.Drawing','System.Windows.Forms','System.Web.Extensions','System.Configuration','System.Data','System.Runtime.Serialization'
$argsList = @('/nologo','/deterministic+','/langversion:latest','/nostdlib+','/platform:anycpu','/target:winexe','/optimize+','/utf8output','/codepage:65001','/win32icon:app.ico','/win32manifest:app.manifest','/resource:SlimScroll.xaml,SlimScroll.xaml','/resource:Lucide-LICENSE.txt,LucideLicense')
foreach($name in $lib){$argsList+="/reference:$refs\$name.dll"}
if($TestBuild){
 New-Item -ItemType Directory -Force ..\test | Out-Null
 $argsList+=@('/define:TEST','/out:..\test\Test.exe')
}else{$argsList+='/out:Стикеры.exe'}
$files = Get-ChildItem -Filter '*.cs' | Select-Object -ExpandProperty FullName
& dotnet $compiler @argsList @files
exit $LASTEXITCODE


