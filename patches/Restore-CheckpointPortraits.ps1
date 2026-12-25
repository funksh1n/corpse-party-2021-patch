# Stage the checkpoint patch from the Chapter 1 blackout build.
param(
    [Parameter(Mandatory)] [string] $CecilPath,
    [Parameter(Mandatory)] [string] $ManagedDir,
    [Parameter(Mandatory)] [string] $OutputDll,
    [string] $Compiler = 'C:/Program Files/dotnet/sdk/7.0.302/Roslyn/bincore/csc.dll'
)
$ErrorActionPreference='Stop'
Add-Type -Path $CecilPath
$path = Join-Path $ManagedDir 'Assembly-CSharp.dll'
if ((Get-FileHash -LiteralPath $path).Hash -ne 'E1B1BF4DB64845583A98274FD409301970E6333492FE7B0AEE0C592706D0CA61') {
    throw 'Unexpected build. Use the DLL with the Chapter 1 blackout patch.'
}
$mod=[Mono.Cecil.ModuleDefinition]::ReadModule((Resolve-Path -LiteralPath $path).Path)
$helperFile = Join-Path ([IO.Path]::GetTempPath()) ("Portraits-" + [guid]::NewGuid() + ".dll")
$refs = 'mscorlib','UnityEngine.CoreModule','UnityEngine.AnimationModule','System','Assembly-CSharp' | ForEach-Object { "/reference:$ManagedDir/$_.dll" }
$source = Join-Path $PSScriptRoot '../decompiled/Assembly-CSharp/GameCommon/DevCheckpointPortraits.cs'
dotnet $Compiler /nologo /nostdlib /optimize+ /target:library "/out:$helperFile" $refs $source
if ($LASTEXITCODE) { throw 'Failed to compile portrait helper' }
$h=[Mono.Cecil.ModuleDefinition]::ReadModule([IO.MemoryStream]::new([IO.File]::ReadAllBytes($helperFile)))
Remove-Item -LiteralPath $helperFile
# Import the helper into the game assembly and reuse its existing Unity references.
$portraits=$h.GetType('GameCommon.DevCheckpointPortraits')
$all=@{}
foreach($t in $mod.GetTypes()){$all[$t.FullName]=$t}
function Convert-PortraitsType($refType){
 if($refType.FullName -eq $portraits.FullName){return $portraits}
 if($all.ContainsKey($refType.FullName)){return $all[$refType.FullName]}
 return $mod.ImportReference($refType)
}
foreach($fn in $portraits.Methods){
 $fn.ReturnType=Convert-PortraitsType $fn.ReturnType
 foreach($p in $fn.Parameters){$p.ParameterType=Convert-PortraitsType $p.ParameterType}
 foreach($v in $fn.Body.Variables){$v.VariableType=Convert-PortraitsType $v.VariableType}
 foreach($op in $fn.Body.Instructions){
  $r=$op.Operand
  if($r -is [Mono.Cecil.MemberReference]){
   if($r -is [Mono.Cecil.TypeReference]){$op.Operand=Convert-PortraitsType $r;continue}
   if($r.DeclaringType.FullName -eq $portraits.FullName){continue}
   if($all.ContainsKey($r.DeclaringType.FullName)){
    $owner=$all[$r.DeclaringType.FullName]
    if($r -is [Mono.Cecil.FieldReference]){$hit=$owner.Fields|Where-Object FullName -eq $r.FullName}
    else{$hit=$owner.Methods|Where-Object FullName -eq $r.FullName}
    if(!$hit){throw "missing $r"}
    $op.Operand=$hit
    }else{
    $existing=$mod.GetMemberReferences() | Where-Object FullName -eq $r.FullName | Select-Object -First 1
    if(!$existing){throw "Missing reference $r"}
    $op.Operand=$existing
   }
  }
 }
}
foreach($field in $portraits.Fields){$field.FieldType=Convert-PortraitsType $field.FieldType}
$portraits.BaseType=$mod.TypeSystem.Object
[void]$h.Types.Remove($portraits)
$mod.Types.Add($portraits)
$runtime=$all['GameCommon.DevRuntimeCheckpoint']
$mf=[Mono.Cecil.FieldDefinition]::new('Portraits','Public',$portraits)
$ctor=[System.Runtime.Serialization.OptionalFieldAttribute].GetConstructor([type[]]@())
$mf.CustomAttributes.Add([Mono.Cecil.CustomAttribute]::new($mod.ImportReference($ctor)))
$runtime.Fields.Add($mf)
$map=$all['MapControl']
$opcodes=[Mono.Cecil.Cil.OpCodes]
function Add-PortraitsHook($name,$offset,$action){
 $fn=$map.Methods|Where-Object Name -eq $name
 $il=$fn.Body.GetILProcessor()
 $anchor=$fn.Body.Instructions|Where-Object Offset -eq $offset
 $call=$portraits.Methods|Where-Object Name -eq $action
 if(!$anchor -or !$call){throw $action}
 if($action -eq 'Capture'){$il.InsertBefore($anchor,$il.Create($opcodes::Ldloc_0))}
 $previous=$anchor.Previous

 $il.InsertBefore($anchor,$il.Create($opcodes::Ldarg_0))
 if($action -eq 'Restore'){
  $il.InsertBefore($anchor,$il.Create($opcodes::Ldarg_1))
  $il.InsertBefore($anchor,$il.Create($opcodes::Ldfld,$mf))
 }
 $il.InsertBefore($anchor,$il.Create($opcodes::Call,$call))
 if($action -eq 'Capture'){$il.InsertBefore($anchor,$il.Create($opcodes::Stfld,$mf))}
 foreach($instruction in $fn.Body.Instructions){
  if($instruction.Operand -eq $anchor){$instruction.Operand=$previous.Next}
 }
}

Add-PortraitsHook DevCaptureRuntimeCheckpoint 0x13 Capture
Add-PortraitsHook DevRestoreRuntimeCheckpoint 0x171 Restore

# Normalize both "Name(Clone)" and "Name (Clone)".
$capture=$map.Methods | Where-Object Name -eq DevCaptureRuntimeCheckpoint
$il=$capture.Body.GetILProcessor()
$clone=$capture.Body.Instructions | Where-Object Offset -eq 0x130
$clone.Operand='(Clone)'
$trim=$mod.GetMemberReferences() | Where-Object FullName -eq 'System.String System.String::Trim()' | Select-Object -First 1
$il.InsertAfter(($capture.Body.Instructions | Where-Object Offset -eq 0x13a),$il.Create($opcodes::Callvirt,$trim))

# Record facing only after Set has installed the new object.
$set=$all['CpBustUpPaintControl'].Methods | Where-Object Name -eq Set
$il=$set.Body.GetILProcessor()
$anchor=$set.Body.Instructions | Where-Object Offset -eq 0xa7
$il.InsertBefore($anchor,$il.Create($opcodes::Ldarg_1))
$il.InsertBefore($anchor,$il.Create($opcodes::Ldarg_3))
$il.InsertBefore($anchor,$il.Create($opcodes::Call,($portraits.Methods | Where-Object Name -eq RecordFlip)))
$outputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDll)
$stream = [IO.File]::Open($outputPath, [IO.FileMode]::CreateNew)
try { $mod.Write($stream) } finally { $stream.Dispose(); $mod.Dispose(); $h.Dispose() }
