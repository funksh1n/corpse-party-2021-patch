# Upgrade a DLL that already has the Chapter 1 Seiko scream helper.
param([Parameter(Mandatory)][string]$CecilPath,
      [Parameter(Mandatory)][string]$InputDll,
      [Parameter(Mandatory)][string]$OutputDll)
$ErrorActionPreference = 'Stop'
Add-Type -Path $CecilPath
if (Test-Path -LiteralPath $OutputDll) { throw 'Choose a new output file.' }
$module = [Mono.Cecil.ModuleDefinition]::ReadModule((Resolve-Path -LiteralPath $InputDll).Path)
try {
    $method = $module.GetType('SeikoScream').Methods | Where-Object Name -eq Select
    $code = $method.Body.Instructions
    if ($code.Operand -contains 'SEI_0005') { throw 'Groan fix already present.' }
    if ($code[1].OpCode.Name -ne 'brtrue.s' -or $code[2].OpCode.Name -ne 'ldarg.1' -or
        $code[3].Operand -ne 'SEI_0077' -or $code[4].Operand.Name -ne 'op_Inequality' -or
        $code[5].OpCode.Name -ne 'brfalse.s') { throw 'Unexpected Seiko selector.' }
    # Keep the chapter guard. Either clip can use the isolated voice source.
    $il = $method.Body.GetILProcessor()
    $op = [Mono.Cecil.Cil.OpCodes]
    $anchor = $code[2]
    $compare = $code[4].Operand
    $isolated = $code[5].Operand
    $il.InsertBefore($anchor, $il.Create($op::Ldarg_1))
    $il.InsertBefore($anchor, $il.Create($op::Ldstr, 'SEI_0005'))
    $il.InsertBefore($anchor, $il.Create($op::Call, $compare))
    $il.InsertBefore($anchor, $il.Create($op::Brfalse_S, $isolated))
    $module.Write($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDll))
} finally {
    $module.Dispose()
}
