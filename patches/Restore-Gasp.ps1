# Build a separate patched DLL from the installed checkpoint portrait build.
param(
    [Parameter(Mandatory)] [string] $CecilPath,
    [Parameter(Mandatory)] [string] $InputDll,
    [Parameter(Mandatory)] [string] $OutputDll
)
$ErrorActionPreference = 'Stop'
Add-Type -Path $CecilPath
$path = (Resolve-Path -LiteralPath $InputDll).Path
if ((Get-FileHash -LiteralPath $path).Hash -ne '3F0D6BBC053A42EA54D4D5BF894F446C6168D71E33E5C37F82FAEFB20FD83D47') {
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
$il.InsertBefore($original, $il.Create($op::Ldc_I4, [int]2030))
$il.InsertBefore($original, $il.Create($op::Bne_Un, $original))
$il.InsertBefore($original, $il.Create($op::Ldsfld, $chapter))
$il.InsertBefore($original, $il.Create($op::Brtrue, $original))
$il.InsertBefore($original, $il.Create($op::Ldloc_0))
$il.InsertBefore($original, $il.Create($op::Ldstr, 'MAY_0003'))
$il.InsertBefore($original, $il.Create($op::Call, $equals))
$il.InsertBefore($original, $il.Create($op::Brfalse, $original))
# MAY_0003 resolves to Sound/Voice3 (9165) before Sound/Voice (3065).
foreach ($name in 'MAY_0003','SEI_0002','NAO_0004') {
    $il.InsertBefore($original, $il.Create($op::Ldsfld, $player))
    $il.InsertBefore($original, $il.Create($op::Ldstr, $name))
    $il.InsertBefore($original, $il.Create($op::Callvirt, $play))
}
$il.InsertBefore($original, $il.Create($op::Ret))
$outputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDll)
$stream = [IO.File]::Open($outputPath, [IO.FileMode]::CreateNew)
try { $module.Write($stream) } finally { $stream.Dispose(); $module.Dispose() }
