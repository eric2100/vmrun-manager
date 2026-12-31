[CmdletBinding(DefaultParameterSetName='Beta')]
param(
 [Parameter(ParameterSetName='Beta')][ValidateRange(1,9999)][int]$BetaNumber=1,
 [Parameter(ParameterSetName='Stable',Mandatory=$true)][switch]$Stable,
 [switch]$Publish
)
$ErrorActionPreference='Stop'
$channel=if($Stable){@{Stable=$true}}else{@{BetaNumber=$BetaNumber}}
$plan=& "$PSScriptRoot\ReleasePlan.ps1" @channel
if(!$Publish){return $plan}
Push-Location $PSScriptRoot
try{
 $repo='eric2100/vmrun-manager'
 $dirty=git status --porcelain --untracked-files=no
 if($LASTEXITCODE -or $dirty){throw 'Commit tracked changes before publishing.'}
 $commit=git rev-parse HEAD
 if($LASTEXITCODE){throw 'Missing commit'}
 $remote=gh api "repos/$repo/commits/main" --jq .sha
 if($LASTEXITCODE -or $remote -ne $commit){throw 'Push the intended commit to main first.'}
 $tag=git ls-remote --exit-code --tags "https://github.com/$repo.git" "refs/tags/$($plan.Tag)"
 if($LASTEXITCODE -ne 2){throw 'Tag already exists or could not be checked. Use a new version or Beta number.'}
 & "$PSScriptRoot\Build.ps1" @channel
 $file=$plan.File
 $info=[Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $PSScriptRoot $file))
 if($info.ProductVersion -cne $plan.Product){throw 'Version/channel mismatch'}
 $sha=(Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
 $sum="$file.sha256"
 [IO.File]::WriteAllText((Join-Path $PSScriptRoot $sum),"$sha  $file"+[char]10,[Text.Encoding]::ASCII)
 $flags=@($plan.Flags)
 $notes=$plan.Title+" | Windows x64 | Unsigned"+[Environment]::NewLine+"SHA-256 "+$sha
 & gh release create $plan.Tag $file $sum --repo $repo --target $commit --title $plan.Title --notes $notes @flags
 if($LASTEXITCODE){throw 'GitHub release failed'}
 $actual=gh release view $plan.Tag --repo $repo --json isPrerelease,tagName
 if($LASTEXITCODE){throw 'Cannot verify release'}
 $entry=$actual|ConvertFrom-Json
 if($entry.isPrerelease -ne $plan.Prerelease -or $entry.tagName -ne $plan.Tag){throw 'Unexpected release channel'}
}finally{Pop-Location}