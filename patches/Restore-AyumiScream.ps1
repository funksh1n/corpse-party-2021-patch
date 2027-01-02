# Apply to Assembly-CSharp.dll, using a separate output file.
param([Parameter(Mandatory)][string]$CecilPath,
      [Parameter(Mandatory)][string]$InputDll,
      [Parameter(Mandatory)][string]$OutputDll)
$ErrorActionPreference = 'Stop'
Add-Type -Path $CecilPath
if (Test-Path -LiteralPath $OutputDll) { throw 'Choose a new output file.' }
$m = [Mono.Cecil.ModuleDefinition]::ReadModule((Resolve-Path $InputDll).Path)
try {
    $method = $m.GetType('TalkWindowControl').Methods | Where-Object Name -eq SetCpEventMessageData
    $code = $method.Body.Instructions
    $op = [Mono.Cecil.Cil.OpCodes]
    $anchor = $code | Where-Object { $_.OpCode -eq $op::Stloc_0 } | Select-Object -First 1
    $resume = $anchor.Next
    # Accept both an unpatched loader and the earlier YOS_0139-only patch.
    $hasYoshiki = $resume.OpCode -eq $op::Ldloc_0 -and $resume.Next.Operand -eq 7679 -and
        $code.Operand -contains 'YOS_0139'
    if ($anchor.Previous.OpCode -ne $op::Add -or $code.Operand -contains 'NAO_0402' -or
        (!$hasYoshiki -and ($resume.OpCode -ne $op::Ldarg_0 -or
        $resume.Next.Next.Next.Operand.Name -ne 'VoiceNumber'))) {
        throw 'Unexpected or already patched message setup'
    }
    $global = $m.GetType('GlobalVariable')
    $chapter = $global.Fields | Where-Object Name -eq CapterNumber
    $player = $global.Fields | Where-Object Name -eq m_SoundPlayerCTRL
    $clip = $m.GetType('SoundPlayerCTRL').Fields | Where-Object Name -eq audioClip_VOICE
    $name = $m.GetMemberReferences() | Where-Object FullName -eq 'System.String UnityEngine.Object::get_name()' | Select-Object -First 1
    $equal = $m.GetMemberReferences() | Where-Object FullName -eq 'System.Boolean System.String::op_Equality(System.String,System.String)' | Select-Object -First 1
    # Both Voice3 takes include Ayumi. Skip the standalone scream in live
    # dialogue only, leaving the message tables available to backlog replay.
    function Add-CombinedVoiceGuard([int]$voiceId, [string]$take) {
        $il = $method.Body.GetILProcessor()
        $il.InsertBefore($resume,$il.Create($op::Ldloc_0))
        $il.InsertBefore($resume,$il.Create($op::Ldc_I4,$voiceId))
        $il.InsertBefore($resume,$il.Create($op::Bne_Un,$resume))
        $il.InsertBefore($resume,$il.Create($op::Ldsfld,$chapter))
        $il.InsertBefore($resume,$il.Create($op::Ldc_I4_1))
        $il.InsertBefore($resume,$il.Create($op::Bne_Un,$resume))
        $il.InsertBefore($resume,$il.Create($op::Ldsfld,$player))
        $il.InsertBefore($resume,$il.Create($op::Ldfld,$clip))
        $il.InsertBefore($resume,$il.Create($op::Brfalse,$resume))
        $il.InsertBefore($resume,$il.Create($op::Ldsfld,$player))
        $il.InsertBefore($resume,$il.Create($op::Ldfld,$clip))
        $il.InsertBefore($resume,$il.Create($op::Callvirt,$name))
        $il.InsertBefore($resume,$il.Create($op::Ldstr,$take))
        $il.InsertBefore($resume,$il.Create($op::Call,$equal))
        $il.InsertBefore($resume,$il.Create($op::Brfalse,$resume))
        $il.InsertBefore($resume,$il.Create($op::Ldc_I4_0))
        $il.InsertBefore($resume,$il.Create($op::Stloc_0))
    }
    if (!$hasYoshiki) { Add-CombinedVoiceGuard 7679 'YOS_0139' } # AYU_0148
    Add-CombinedVoiceGuard 7680 'NAO_0402' # AYU_0150
    $m.Write($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDll))
} finally { $m.Dispose() }
