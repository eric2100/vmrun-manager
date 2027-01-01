[CmdletBinding(DefaultParameterSetName='Beta')]
param(
 [Parameter(ParameterSetName='Beta')][ValidateRange(1,9999)][int]$BetaNumber=1,
 [Parameter(ParameterSetName='Stable',Mandatory=$true)][switch]$Stable
)
$ErrorActionPreference="Stop"
$channel=if($Stable){@{Stable=$true}}else{@{BetaNumber=$BetaNumber}}
$plan=& "$PSScriptRoot\ReleasePlan.ps1" @channel
& "$PSScriptRoot\PublishTests.ps1"
$stage=Join-Path $env:TEMP ("vmrun-build-"+[guid]::NewGuid().ToString('N'))
New-Item -Type Directory -Path $stage|Out-Null
$binary=Join-Path $stage $plan.Assembly
$meta=Join-Path $stage 'Stamp.cs'
@"
[assembly:System.Reflection.AssemblyVersion("$($plan.Version).0")]
[assembly:System.Reflection.AssemblyInformationalVersion("$($plan.Product)")]
"@ | Set-Content -LiteralPath $meta -Encoding ASCII
Push-Location $PSScriptRoot
try{
$framework="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$csc="$framework\csc.exe"
& $csc /nologo /codepage:65001 /r:System.Web.Extensions.dll /out:UpdateTests.exe UpdateTests.cs ReleaseInfo.cs UpdateTrace.cs UpdateNetwork.cs
if($LASTEXITCODE){throw "update tests build"}
& .\UpdateTests.exe
if($LASTEXITCODE){throw "update tests"}
foreach($suite in "TraceTests","NetworkUpdateTests"){
 & $csc /nologo /codepage:65001 /out:"$suite.exe" "$suite.cs" UpdateTrace.cs UpdateNetwork.cs
 if($LASTEXITCODE){throw "$suite build"}
 & ".\$suite.exe"
 if($LASTEXITCODE){throw $suite}
}
& $csc /nologo /codepage:65001 /r:System.Web.Extensions.dll /r:System.Security.dll /out:WatchTests.exe WatchTests.cs WatchStore.cs WatchBot.cs
if($LASTEXITCODE){throw "watch build"}
& .\WatchTests.exe
if($LASTEXITCODE){throw "watch tests"}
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
 & $csc /nologo /codepage:65001 /r:System.Security.dll /out:"$suite.exe" $src Machine.cs VmState.cs Kit.cs Data.cs NetCore.cs Lang.cs /resource:Labels.tsv,Labels.tsv
 if($LASTEXITCODE){throw $suite}
 & ".\$suite.exe"
 if($LASTEXITCODE){throw $suite}
}
& $csc /nologo /codepage:65001 /target:winexe /r:System.Web.Extensions.dll /platform:x64 /optimize+ /out:"$binary" "$meta" ReleaseInfo.cs UpdateTrace.cs UpdateNetwork.cs UpdateUI.cs /resource:Main.xaml,Main.xaml /resource:Controls.xaml,Controls.xaml /r:"$framework\WPF\PresentationCore.dll" /r:"$framework\WPF\PresentationFramework.dll" /r:"$framework\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Security.dll /r:System.Windows.Forms.dll WaitGuard.cs WaitUI.cs WatchStore.cs WatchUI.cs WatchBot.cs WatchAgent.cs Transfer.cs TransferUI.cs VncPanel.cs GuestService.cs /r:System.ServiceProcess.dll /r:System.Management.dll /r:Microsoft.CSharp.dll Machine.cs VmState.cs VmConsole.cs Kit.cs App.cs Keys.cs Plus.cs Equipment.cs Workspace.cs Files.cs Forms.cs Data.cs Audit.cs Lang.cs Appearance.cs Ports.cs NetCore.cs Network.cs Proxy.cs Probe.cs Maintenance.cs DiskLab.cs VmLibrary.cs /resource:Labels.tsv,Labels.tsv
if($LASTEXITCODE){throw "build"}
& $csc /nologo /codepage:65001 /r:System.Security.dll /out:DiskTests.exe DiskTests.cs DiskLab.cs Machine.cs VmState.cs Kit.cs Lang.cs Data.cs WaitGuard.cs /resource:Labels.tsv,Labels.tsv
if($LASTEXITCODE){throw "disk tests build"}
& .\DiskTests.exe --guards
if($LASTEXITCODE){throw "disk guards"}
if($env:VMRUN_DISK_TESTS -eq "1"){& .\DiskTests.exe --integration; if($LASTEXITCODE){throw "disk tests"}}
foreach($a in "--check","--wait-test","--audit","--switch-test"){
 $proc=Start-Process -FilePath $binary -ArgumentList $a -WindowStyle Hidden -PassThru -Wait -RedirectStandardError "$stage\vm3errors.txt"
 if($proc.ExitCode){Get-Content "$stage\vm3errors.txt" -TotalCount 8;throw $a}
 "$a OK"
}
Copy-Item -LiteralPath $binary -Destination (Join-Path $PSScriptRoot $plan.File) -Force
$plan.File
}finally{
 Pop-Location
 foreach($tmp in $binary,$meta,"$stage\vm3errors.txt"){if(Test-Path -LiteralPath $tmp){Remove-Item -LiteralPath $tmp}}
 if(!(Get-ChildItem -LiteralPath $stage -Force)){[IO.Directory]::Delete($stage)}
}




