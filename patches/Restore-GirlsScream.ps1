# Build a separate patched DLL from the installed Seiko scream overlap build.
param(
    [Parameter(Mandatory)] [string] $CecilPath,
    [Parameter(Mandatory)] [string] $InputDll,
    [Parameter(Mandatory)] [string] $OutputDll
)
$ErrorActionPreference = 'Stop'
Add-Type -Path $CecilPath
$path = (Resolve-Path -LiteralPath $InputDll).Path
if ((Get-FileHash -LiteralPath $path).Hash -ne '75A71C6F80E710679AAF7A210BBE60140C65F0E58AB9854618BCCFB856BE0CFE') {
    throw 'Unexpected input DLL. Use the TalkWindowControl.cs source change for other builds.'
}
$module = [Mono.Cecil.ModuleDefinition]::ReadModule($path)
$method = $module.GetType('TalkWindowControl').Methods | Where-Object Name -eq PlayMessageVoice
$code = $method.Body.Instructions
$il = $method.Body.GetILProcessor()
$op = [Mono.Cecil.Cil.OpCodes]
$original = $code | Where-Object Offset -eq 0x18
$chapter = $module.GetType('GlobalVariable').Fields | Where-Object Name -eq CapterNumber
# Use the same string check and one-shot playback as the other group cues.
$equals = ($code | Where-Object Offset -eq 0x33).Operand
$player = ($code | Where-Object Offset -eq 0x3d).Operand
$play = ($code | Where-Object Offset -eq 0x47).Operand
$il.InsertBefore($original, $il.Create($op::Ldarg_1))
$il.InsertBefore($original, $il.Create($op::Ldc_I4, [int]2596))
$il.InsertBefore($original, $il.Create($op::Bne_Un, $original))
$il.InsertBefore($original, $il.Create($op::Ldsfld, $chapter))
$il.InsertBefore($original, $il.Create($op::Brtrue, $original))
$il.InsertBefore($original, $il.Create($op::Ldloc_0))
$il.InsertBefore($original, $il.Create($op::Ldstr, 'NAO_0000'))
$il.InsertBefore($original, $il.Create($op::Call, $equals))
$il.InsertBefore($original, $il.Create($op::Brfalse, $original))
foreach ($name in 'NAO_0000','AYU_0018','MAY_0000','SEI_0000') {
    $il.InsertBefore($original, $il.Create($op::Ldsfld, $player))
    $il.InsertBefore($original, $il.Create($op::Ldstr, $name))
    $il.InsertBefore($original, $il.Create($op::Callvirt, $play))
}
$il.InsertBefore($original, $il.Create($op::Ret))
$outputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDll)
$stream = [IO.File]::Open($outputPath, [IO.FileMode]::CreateNew)
try { $module.Write($stream) } finally { $stream.Dispose(); $module.Dispose() }
