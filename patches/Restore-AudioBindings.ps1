# Run with Windows PowerShell and Mono.Cecil. Build the checkpoint code against
# this output and deploy the matching audio module alongside Assembly-CSharp.
param(
    [Parameter(Mandatory)] [string] $CecilPath,
    [Parameter(Mandatory)] [string] $InputDll,
    [Parameter(Mandatory)] [string] $OutputDll
)
$ErrorActionPreference = 'Stop'
Add-Type -Path $CecilPath
if ((Get-FileHash -LiteralPath $InputDll).Hash -ne 'A202C05C9CA40D99B818285B946BB429D6F07A6655B934C52C22FDC5CE9EAF60') {
    throw 'Expected the original UnityEngine.AudioModule.dll from the tested game build.'
}
$audio = [Mono.Cecil.ModuleDefinition]::ReadModule((Resolve-Path -LiteralPath $InputDll).Path)
$src = $audio.GetType('UnityEngine.AudioSource')
$clip = $audio.GetType('UnityEngine.AudioClip')
function Add-AudioBinding($owner,$name,$type,$write){
 $prop=$owner.Properties|Where-Object Name -eq $name
 if(!$prop){$prop=[Mono.Cecil.PropertyDefinition]::new($name,0,$type);$owner.Properties.Add($prop)}
 $read=[Mono.Cecil.MethodDefinition]::new("get_$name",'Public,HideBySig,SpecialName',$type)
 $read.IsInternalCall=$true
 $owner.Methods.Add($read)
 $prop.GetMethod=$read
 if($write){
  $set=[Mono.Cecil.MethodDefinition]::new("set_$name",'Public,HideBySig,SpecialName',$audio.TypeSystem.Void)
  $set.IsInternalCall=$true
  $set.Parameters.Add([Mono.Cecil.ParameterDefinition]::new($type))
  $owner.Methods.Add($set)
  $prop.SetMethod=$set
 }
}
Add-AudioBinding $src clip $clip
Add-AudioBinding $src loop $audio.TypeSystem.Boolean
Add-AudioBinding $src timeSamples $audio.TypeSystem.Int32 $true
Add-AudioBinding $clip samples $audio.TypeSystem.Int32
Add-AudioBinding $clip frequency $audio.TypeSystem.Int32
$outputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDll)
$stream = [IO.File]::Open($outputPath, [IO.FileMode]::CreateNew)
try { $audio.Write($stream) } finally { $stream.Dispose(); $audio.Dispose() }
