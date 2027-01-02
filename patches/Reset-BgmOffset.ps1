# Patch normal music changes only. DevCheckpointMedia.Restore seeks after this call.
param([Parameter(Mandatory)][string]$CecilPath,
      [Parameter(Mandatory)][string]$InputDll,
      [Parameter(Mandatory)][string]$OutputDll)
$ErrorActionPreference = 'Stop'
Add-Type -Path $CecilPath
if (Test-Path -LiteralPath $OutputDll) { throw 'Choose a new output file.' }
$m = [Mono.Cecil.ModuleDefinition]::ReadModule((Resolve-Path $InputDll).Path)
try {
    $t = $m.GetType('SoundPlayerCTRL')
    $play = $t.Methods | Where-Object { $_.Name -eq 'Audio_PlayBGM' -and $_.Parameters.Count -eq 3 }
    $sites = @($play.Body.Instructions | Where-Object { $_.Operand -is [Mono.Cecil.MethodReference] -and
        $_.Operand.FullName -eq 'System.Void UnityEngine.AudioSource::set_clip(UnityEngine.AudioClip)' })
    if ($sites.Count -ne 3 -or $t.Methods.Name -contains 'AssignFreshBgm') { throw 'Unexpected or already patched BGM loader' }
    $seek = $m.GetMemberReferences() | Where-Object FullName -eq 'System.Void UnityEngine.AudioSource::set_timeSamples(System.Int32)' | Select-Object -First 1
    $assign = $sites[0].Operand
    $flags = [Mono.Cecil.MethodAttributes]'Private,Static,HideBySig'
    $helper = [Mono.Cecil.MethodDefinition]::new('AssignFreshBgm',$flags,$m.TypeSystem.Void)
    $helper.Parameters.Add([Mono.Cecil.ParameterDefinition]::new($assign.DeclaringType))
    $helper.Parameters.Add([Mono.Cecil.ParameterDefinition]::new($assign.Parameters[0].ParameterType))
    $t.Methods.Add($helper)
    $il = $helper.Body.GetILProcessor()
    $op = [Mono.Cecil.Cil.OpCodes]
    $end = $il.Create($op::Ret)
    $il.Emit($op::Ldarg_0)
    $il.Emit($op::Ldarg_1)
    $il.Emit($op::Callvirt,$assign)
    $il.Emit($op::Ldarg_1)
    $il.Emit($op::Brfalse_S,$end)
    $il.Emit($op::Ldarg_0)
    $il.Emit($op::Ldc_I4_0)
    $il.Emit($op::Callvirt,$seek)
    $il.Append($end)
    foreach ($site in $sites) {
        $site.OpCode = $op::Call
        $site.Operand = $helper
    }
    $m.Write($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDll))
} finally { $m.Dispose() }
