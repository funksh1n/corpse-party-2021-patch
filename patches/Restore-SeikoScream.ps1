# Use the pre-Seiko DLL so the original dialogue and movement timing is intact.
param(
    [Parameter(Mandatory)] [string] $CecilPath,
    [Parameter(Mandatory)] [string] $InputDll,
    [Parameter(Mandatory)] [string] $OutputDll,
    [string] $ManagedDir = 'CorpseParty_Data/Managed',
    [string] $Compiler = 'C:/Program Files/dotnet/sdk/7.0.302/Roslyn/bincore/csc.dll'
)
$ErrorActionPreference = 'Stop'
Add-Type -Path $CecilPath
$path = (Resolve-Path -LiteralPath $InputDll).Path
if ((Get-FileHash -LiteralPath $path).Hash -ne 'C23BE0B714726E4BEC717834EB2D0D65D38BEA1F5B5D4EE2B41E8230C726BD45') {
    throw 'Use the eight-voice build from before the first Seiko patch.'
}
$module = [Mono.Cecil.ModuleDefinition]::ReadModule($path)
$helperFile = Join-Path ([IO.Path]::GetTempPath()) ("Seiko-" + [guid]::NewGuid() + ".dll")
$refs = 'mscorlib','UnityEngine.CoreModule','UnityEngine.AudioModule' | ForEach-Object { "/reference:$ManagedDir/$_.dll" }
$source = Join-Path $PSScriptRoot '../decompiled/Assembly-CSharp/SeikoScream.cs'
dotnet $Compiler /nologo /nostdlib /optimize+ /target:library "/out:$helperFile" $refs $source
if ($LASTEXITCODE) { throw 'Failed to compile the isolated voice helper' }
$helper = [Mono.Cecil.ModuleDefinition]::ReadModule([IO.MemoryStream]::new([IO.File]::ReadAllBytes($helperFile)))
Remove-Item -LiteralPath $helperFile
$type = $helper.GetType('SeikoScream')
$type.BaseType = $module.TypeSystem.Object
foreach ($field in $type.Fields) { $field.FieldType = $module.ImportReference($field.FieldType) }
foreach ($fn in $type.Methods) {
    $fn.ReturnType = $module.ImportReference($fn.ReturnType)
    foreach ($p in $fn.Parameters) { $p.ParameterType = $module.ImportReference($p.ParameterType) }
    foreach ($v in $fn.Body.Variables) { $v.VariableType = $module.ImportReference($v.VariableType) }
    foreach ($i in $fn.Body.Instructions) {
        if ($i.Operand -is [Mono.Cecil.MethodReference]) { $i.Operand = $module.ImportReference($i.Operand) }
    }
}
[void]$helper.Types.Remove($type)
$module.Types.Add($type)
$selectVoice = $type.Methods | Where-Object Name -eq Select
$stopVoice = $type.Methods | Where-Object Name -eq Stop
$chapter = $module.GetType('GlobalVariable').Fields | Where-Object Name -eq CapterNumber
$op = [Mono.Cecil.Cil.OpCodes]
$voice = $module.GetType('SoundPlayerCTRL').Methods | Where-Object { $_.Name -eq 'Audio_PlayVoice' -and $_.Parameters.Count -eq 1 }
$il = $voice.Body.GetILProcessor()
$loads = @($voice.Body.Instructions | Where-Object { $_.OpCode.Name -eq 'ldfld' -and $_.Operand.Name -eq 'audioPlayer_VOICE' })
if ($loads.Count -ne 3) { throw 'Unexpected voice loader' }
foreach ($load in $loads) {
    $anchor = $load.Next
    $il.InsertBefore($anchor, $il.Create($op::Ldarg_1))
    $il.InsertBefore($anchor, $il.Create($op::Ldsfld, $chapter))
    $il.InsertBefore($anchor, $il.Create($op::Call, $selectVoice))
}
# Widen jumps over the other resource lookups after inserting the selector.
foreach ($i in $voice.Body.Instructions) {
    if ($i.OpCode.Name -eq 'br.s') { $i.OpCode = $op::Br }
}
$reset = $module.GetType('GameCommon.DevCheckpointMedia').Methods | Where-Object Name -eq Reset
$exitMap = $module.GetType('MapControl').Methods | Where-Object Name -eq Termination
foreach ($fn in $reset, $exitMap) {
    $il = $fn.Body.GetILProcessor()
    $il.InsertBefore($fn.Body.Instructions[0], $il.Create($op::Call, $stopVoice))
}
$outputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDll)
$stream = [IO.File]::Open($outputPath, [IO.FileMode]::CreateNew)
try { $module.Write($stream) } finally { $stream.Dispose(); $module.Dispose() }
