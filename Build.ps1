$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
try{
$framework="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$csc="$framework\csc.exe"
& $csc /nologo /r:System.Web.Extensions.dll /out:UpdateTests.exe UpdateTests.cs ReleaseInfo.cs
if($LASTEXITCODE){throw "update tests build"}
& .\UpdateTests.exe
if($LASTEXITCODE){throw "update tests"}
& $csc /nologo /out:WaitTests.exe WaitTests.cs WaitGuard.cs
if($LASTEXITCODE){throw "wait tests build"}
& .\WaitTests.exe
if($LASTEXITCODE){throw "wait tests"}
& $csc /nologo /out:TransferTests.exe TransferTests.cs Transfer.cs
if($LASTEXITCODE){throw "transfer tests build"}
& .\TransferTests.exe
if($LASTEXITCODE){throw "transfer tests"}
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
& $csc /nologo /codepage:65001 /target:winexe /r:System.Web.Extensions.dll /platform:x64 /optimize+ /out:Vmrun337.exe ReleaseInfo.cs UpdateUI.cs /resource:Main.xaml,Main.xaml /resource:Controls.xaml,Controls.xaml /r:"$framework\WPF\PresentationCore.dll" /r:"$framework\WPF\PresentationFramework.dll" /r:"$framework\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Security.dll /r:System.Windows.Forms.dll WaitGuard.cs WaitUI.cs Transfer.cs TransferUI.cs VncPanel.cs GuestService.cs /r:System.ServiceProcess.dll /r:Microsoft.CSharp.dll Machine.cs VmConsole.cs Kit.cs App.cs Keys.cs Plus.cs Equipment.cs Workspace.cs Files.cs Forms.cs Data.cs Audit.cs Lang.cs Appearance.cs Ports.cs NetCore.cs Network.cs Proxy.cs Probe.cs Maintenance.cs DiskLab.cs VmLibrary.cs /resource:Labels.tsv,Labels.tsv
if($LASTEXITCODE){throw "build"}
& $csc /nologo /codepage:65001 /r:System.Security.dll /out:DiskTests.exe DiskTests.cs DiskLab.cs Machine.cs Kit.cs Lang.cs /resource:Labels.tsv,Labels.tsv
if($LASTEXITCODE){throw "disk tests build"}
if($env:VMRUN_DISK_TESTS -eq "1"){& .\DiskTests.exe; if($LASTEXITCODE){throw "disk tests"}}
foreach($a in "--check","--wait-test","--audit","--switch-test"){
 $proc=Start-Process .\Vmrun337.exe -ArgumentList $a -WindowStyle Hidden -PassThru -Wait -RedirectStandardError "$env:TEMP\vm3errors.txt"
 if($proc.ExitCode){Get-Content "$env:TEMP\vm3errors.txt" -TotalCount 8;throw $a}
 "$a OK"
}
}finally{Pop-Location}




