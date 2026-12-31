$ErrorActionPreference='Stop'
$beta=& "$PSScriptRoot\Publish.ps1"
$v=$beta.Version
$exe='Vmrun'+$v.Replace('.','')
if($beta.Tag -ne "v$v-beta.1" -or !$beta.Prerelease -or $beta.Latest -or $beta.Title -notmatch 'Beta 1' -or $beta.File -ne "$exe-beta.1.exe"){throw 'unsafe default'}
$next=& "$PSScriptRoot\Publish.ps1" -BetaNumber 2
if($next.Tag -ne "v$v-beta.2" -or !$next.Prerelease){throw 'beta number'}
$stable=& "$PSScriptRoot\Publish.ps1" -Stable
if($stable.Tag -ne "v$v" -or $stable.Prerelease -or !$stable.Latest -or $stable.File -ne "$exe.exe"){throw 'stable'}
if(($beta.Flags -join ' ') -ne '--prerelease --latest=false' -or ($stable.Flags -join ' ') -ne '--latest'){throw 'invalid GitHub flags'}
foreach($params in @(@{BetaNumber=0},@{BetaNumber=-1},@{Stable=$true;BetaNumber=1})){
 $rejected=$false
 try{& "$PSScriptRoot\Publish.ps1" @params|Out-Null}catch{$rejected=$true}
 if(!$rejected){throw 'invalid release channel'}
}
'Release plan: Beta default, numbering, stable opt-in, invalid input OK'