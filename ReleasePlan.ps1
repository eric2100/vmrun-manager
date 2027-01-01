[CmdletBinding(DefaultParameterSetName='Beta')]
param(
 [Parameter(ParameterSetName='Beta')][ValidateRange(1,9999)][int]$BetaNumber=1,
 [Parameter(ParameterSetName='Stable',Mandatory=$true)][switch]$Stable
)
$version='3.3.10'
$base='Vmrun'+$version.Replace('.','')
$suffix=if($Stable){''}else{"-beta.$BetaNumber"}
$label=if($Stable){$version}else{"$version Beta $BetaNumber"}
[pscustomobject]@{
 Version=$version
 Product=$version+$suffix
 Label=$label
 Title="vmrun Manager $label"
 Tag="v$version$suffix"
 File="$base$suffix.exe"
 Assembly="$base.exe"
 Prerelease=!$Stable
 Latest=[bool]$Stable
 Flags=if($Stable){@('--latest')}else{@('--prerelease','--latest=false')}
}