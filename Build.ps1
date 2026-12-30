$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
try{
$framework="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$csc="$framework\csc.exe"
& $csc /nologo /codepage:65001 /out:DiscoveryTests.exe DiscoveryTests.cs VmLibrary.cs
if($LASTEXITCODE){throw "discovery tests build"}
& .\DiscoveryTests.exe
if($LASTEXITCODE){throw "discovery tests"}
foreach($suite in "Tests","PlusTests","Test2","LanguageTests","NetTests","MigrationTests"){
 $src=switch($suite){"Tests"{"Tests.cs"} "PlusTests"{"PlusTests.cs"} "Test2"{"Test2.cs"} "NetTests"{"NetTests.cs"} "MigrationTests"{"MigrationTests.cs"} "LanguageTests"{"LanguageTests.cs"}}
 & $csc /nologo /codepage:65001 /r:System.Security.dll /out:"$suite.exe" $src Machine.cs Kit.cs Data.cs NetCore.cs Lang.cs /resource:Labels.tsv,Labels.tsv
 if($LASTEXITCODE){throw $suite}
 & ".\$suite.exe"
 if($LASTEXITCODE){throw $suite}
}
& $csc /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /out:Vmrun332.exe /resource:Main.xaml,Main.xaml /resource:Controls.xaml,Controls.xaml /r:"$framework\WPF\PresentationCore.dll" /r:"$framework\WPF\PresentationFramework.dll" /r:"$framework\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Security.dll /r:System.Windows.Forms.dll Machine.cs VmConsole.cs Kit.cs App.cs Keys.cs Plus.cs Equipment.cs Workspace.cs Files.cs Forms.cs Data.cs Audit.cs Lang.cs Appearance.cs Ports.cs NetCore.cs Network.cs Proxy.cs Probe.cs Maintenance.cs DiskLab.cs VmLibrary.cs /resource:Labels.tsv,Labels.tsv
if($LASTEXITCODE){throw "build"}
& $csc /nologo /codepage:65001 /r:System.Security.dll /out:DiskTests.exe DiskTests.cs DiskLab.cs Machine.cs Kit.cs Lang.cs /resource:Labels.tsv,Labels.tsv
if($LASTEXITCODE){throw "disk tests build"}
if($env:VMRUN_DISK_TESTS -eq "1"){& .\DiskTests.exe; if($LASTEXITCODE){throw "disk tests"}}
foreach($a in "--check","--audit","--switch-test"){
 $proc=Start-Process .\Vmrun332.exe -ArgumentList $a -WindowStyle Hidden -PassThru -Wait -RedirectStandardError "$env:TEMP\vm3errors.txt"
 if($proc.ExitCode){Get-Content "$env:TEMP\vm3errors.txt" -TotalCount 8;throw $a}
 "$a OK"
}
}finally{Pop-Location}




