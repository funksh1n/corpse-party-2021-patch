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
    if ($anchor.Previous.OpCode -ne $op::Add -or $resume.OpCode -ne $op::Ldarg_0 -or
        $resume.Next.Next.Next.Operand.Name -ne 'VoiceNumber' -or $code.Operand -contains 'YOS_0139') {
        throw 'Unexpected or already patched message setup'
    }
    $global = $m.GetType('GlobalVariable')
    $chapter = $global.Fields | Where-Object Name -eq CapterNumber
    $player = $global.Fields | Where-Object Name -eq m_SoundPlayerCTRL
    $clip = $m.GetType('SoundPlayerCTRL').Fields | Where-Object Name -eq audioClip_VOICE
    $name = $m.GetMemberReferences() | Where-Object FullName -eq 'System.String UnityEngine.Object::get_name()' | Select-Object -First 1
    $equal = $m.GetMemberReferences() | Where-Object FullName -eq 'System.Boolean System.String::op_Equality(System.String,System.String)' | Select-Object -First 1
    # Script block 3287 starts Voice3/YOS_0139, which includes AYU_0148.
    # Mirror the English no-voice message only for live playback. Leave
    # the source message and backlog ID intact, including on delayed text.
    $il = $method.Body.GetILProcessor()
    $il.InsertBefore($resume,$il.Create($op::Ldloc_0))
    $il.InsertBefore($resume,$il.Create($op::Ldc_I4,[int]7679))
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
    $il.InsertBefore($resume,$il.Create($op::Ldstr,'YOS_0139'))
    $il.InsertBefore($resume,$il.Create($op::Call,$equal))
    $il.InsertBefore($resume,$il.Create($op::Brfalse,$resume))
    $il.InsertBefore($resume,$il.Create($op::Ldc_I4_0))
    $il.InsertBefore($resume,$il.Create($op::Stloc_0))
    $m.Write($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDll))
} finally { $m.Dispose() }
