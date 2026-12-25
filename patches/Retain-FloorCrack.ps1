# Stage a patched copy. The input DLL is never overwritten.
param(
    [Parameter(Mandatory)] [string] $CecilPath,
    [Parameter(Mandatory)] [string] $InputDll,
    [Parameter(Mandatory)] [string] $OutputDll
)
$ErrorActionPreference = 'Stop'
Add-Type -Path $CecilPath
$inputPath = (Resolve-Path -LiteralPath $InputDll).Path
if ((Get-FileHash -LiteralPath $inputPath).Hash -ne 'EE3714E0C88E50ED0932447E119B414EBE9B1104567773A6EEB4C24CEBF22731') {
    throw 'Unexpected game build. Apply the source diff instead.'
}
$module = [Mono.Cecil.ModuleDefinition]::ReadModule($inputPath)
$method = $module.GetType('SoundPlayerCTRL').Methods | Where-Object Name -eq Audio_PlaySE
$body = $method.Body
$start = $body.Instructions | Where-Object Offset -eq 0x2b5
$end = $body.Instructions[-1]
if ($start.OpCode.Name -ne 'ldarg.0' -or $start.Next.Operand.Name -ne 'audioClip_SE' -or
    $end.OpCode.Name -ne 'ret' -or $end.Previous.OpCode.Name -ne 'stelem.ref') {
    throw 'Unexpected sound cache cleanup sequence.'
}

# All playback paths branch to this instruction. Keep the branch target in place.
$il = $body.GetILProcessor()
$op = [Mono.Cecil.Cil.OpCodes]
$start.OpCode = $op::Ldarg_1
$cleanup = $start.Next
$il.InsertBefore($cleanup, $il.Create($op::Ldc_I4, [int]306))
$il.InsertBefore($cleanup, $il.Create($op::Beq_S, $end))
$il.InsertBefore($cleanup, $il.Create($op::Ldarg_1))
$il.InsertBefore($cleanup, $il.Create($op::Ldc_I4, [int]429))
$il.InsertBefore($cleanup, $il.Create($op::Beq_S, $end))
$il.InsertBefore($cleanup, $il.Create($op::Ldarg_0))

$outputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDll)
$stream = [IO.File]::Open($outputPath, [IO.FileMode]::CreateNew)
try { $module.Write($stream) } finally { $stream.Dispose(); $module.Dispose() }
