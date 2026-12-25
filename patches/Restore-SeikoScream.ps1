# Stage a separate Assembly-CSharp.dll from the eight-voice Chapter 1 build.
param(
    [Parameter(Mandatory)] [string] $CecilPath,
    [Parameter(Mandatory)] [string] $InputDll,
    [Parameter(Mandatory)] [string] $OutputDll
)
$ErrorActionPreference = 'Stop'
Add-Type -Path $CecilPath
$path = (Resolve-Path -LiteralPath $InputDll).Path
if ((Get-FileHash -LiteralPath $path).Hash -ne 'C23BE0B714726E4BEC717834EB2D0D65D38BEA1F5B5D4EE2B41E8230C726BD45') {
    throw 'Unexpected input DLL. Use the TalkWindowControl.cs source change for other builds.'
}
$module = [Mono.Cecil.ModuleDefinition]::ReadModule($path)
$method = $module.GetType('TalkWindowControl').Methods | Where-Object Name -eq IncrementMessage
$code = $method.Body.Instructions
$il = $method.Body.GetILProcessor()
$op = [Mono.Cecil.Cil.OpCodes]
$normal = $code | Where-Object Offset -eq 0x8b
$checkPlaying = $code | Where-Object Offset -eq 0xab
$control = ($code | Where-Object Offset -eq 0x8d).Operand
$voice = ($code | Where-Object Offset -eq 0x92).Operand
$globals = $module.GetType('GlobalVariable').Fields
$chapter = $globals | Where-Object Name -eq CapterNumber
$skip = $globals | Where-Object Name -eq SkipMode
$clip = $module.GetType('SoundPlayerCTRL').Fields | Where-Object Name -eq audioClip_VOICE
$refs = $module.GetMemberReferences()
$nullTest = $refs | Where-Object FullName -eq 'System.Boolean UnityEngine.Object::op_Equality(UnityEngine.Object,UnityEngine.Object)'
$getName = $refs | Where-Object FullName -eq 'System.String UnityEngine.Object::get_name()'
$equal = $refs | Where-Object FullName -eq 'System.Boolean System.String::op_Equality(System.String,System.String)'
# The countdown has reached zero. Route this scripted cue through the
# existing isPlaying test. All other messages retain the original ID check.
$il.InsertBefore($normal, $il.Create($op::Ldarg_0))
$il.InsertBefore($normal, $il.Create($op::Ldfld, $control))
$il.InsertBefore($normal, $il.Create($op::Ldfld, $voice))
$il.InsertBefore($normal, $il.Create($op::Brtrue_S, $normal))
foreach ($field in $chapter, $skip) {
    $il.InsertBefore($normal, $il.Create($op::Ldsfld, $field))
    $il.InsertBefore($normal, $il.Create($op::Brtrue_S, $normal))
}
$il.InsertBefore($normal, $il.Create($op::Ldsfld, $checkPlaying.Operand))
$il.InsertBefore($normal, $il.Create($op::Ldfld, $clip))
$il.InsertBefore($normal, $il.Create($op::Ldnull))
$il.InsertBefore($normal, $il.Create($op::Call, $nullTest))
$il.InsertBefore($normal, $il.Create($op::Brtrue_S, $normal))
$il.InsertBefore($normal, $il.Create($op::Ldsfld, $checkPlaying.Operand))
$il.InsertBefore($normal, $il.Create($op::Ldfld, $clip))
$il.InsertBefore($normal, $il.Create($op::Callvirt, $getName))
$il.InsertBefore($normal, $il.Create($op::Ldstr, 'SEI_0077'))
$il.InsertBefore($normal, $il.Create($op::Call, $equal))
$il.InsertBefore($normal, $il.Create($op::Brtrue_S, $checkPlaying))
$outputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDll)
$stream = [IO.File]::Open($outputPath, [IO.FileMode]::CreateNew)
try { $module.Write($stream) } finally { $stream.Dispose(); $module.Dispose() }
