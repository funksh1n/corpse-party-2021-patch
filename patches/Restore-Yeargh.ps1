# Build a separate patched DLL from the installed floor-crack build.
param(
    [Parameter(Mandatory)] [string] $CecilPath,
    [Parameter(Mandatory)] [string] $InputDll,
    [Parameter(Mandatory)] [string] $OutputDll
)
$ErrorActionPreference = 'Stop'
Add-Type -Path $CecilPath
$path = (Resolve-Path -LiteralPath $InputDll).Path
if ((Get-FileHash -LiteralPath $path).Hash -ne 'F7900B6B0156F3B8E60273BC514D87036A300DD07C5F157B3D4B195D19B3F0FA') {
    throw 'Unexpected input DLL. Use the TalkWindowControl.cs source change for other builds.'
}
$module = [Mono.Cecil.ModuleDefinition]::ReadModule($path)
$method = $module.GetType('TalkWindowControl').Methods | Where-Object Name -eq PlayMessageVoice
$code = $method.Body.Instructions
$il = $method.Body.GetILProcessor()
$op = [Mono.Cecil.Cil.OpCodes]
$original = $code | Where-Object Offset -eq 0x18
$chapter = $module.GetType('GlobalVariable').Fields | Where-Object Name -eq CapterNumber
# Reuse the greeting's string comparison and one-shot voice overload.
$equals = ($code | Where-Object Offset -eq 0x26).Operand
$player = ($code | Where-Object Offset -eq 0x33).Operand
$play = ($code | Where-Object Offset -eq 0x3d).Operand
$il.InsertBefore($original, $il.Create($op::Ldarg_1))
$il.InsertBefore($original, $il.Create($op::Ldc_I4, [int]3803))
$il.InsertBefore($original, $il.Create($op::Bne_Un, $original))
$il.InsertBefore($original, $il.Create($op::Ldsfld, $chapter))
$il.InsertBefore($original, $il.Create($op::Brtrue, $original))
$il.InsertBefore($original, $il.Create($op::Ldloc_0))
$il.InsertBefore($original, $il.Create($op::Ldstr, 'SAT_0041'))
$il.InsertBefore($original, $il.Create($op::Call, $equals))
$il.InsertBefore($original, $il.Create($op::Brfalse, $original))
foreach ($name in 'SAT_0041','MOR_0008','NAO_0027','AYU_0070','MAY_0023','SEI_0018','YOS_0016','YUI_0024','YUK_0015') {
    $il.InsertBefore($original, $il.Create($op::Ldsfld, $player))
    $il.InsertBefore($original, $il.Create($op::Ldstr, $name))
    $il.InsertBefore($original, $il.Create($op::Callvirt, $play))
}
$il.InsertBefore($original, $il.Create($op::Ret))
$outputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDll)
$stream = [IO.File]::Open($outputPath, [IO.FileMode]::CreateNew)
try { $module.Write($stream) } finally { $stream.Dispose(); $module.Dispose() }
