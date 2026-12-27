param([string]$CecilPath='C:\Program Files\dotnet\sdk\7.0.302\Sdks\Microsoft.NET.ILLink.Tasks\tools\net472\Mono.Cecil.dll')
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
 $cc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
 $ns="$env:windir\Microsoft.NET\Framework64\v4.0.30319\netstandard.dll"
 if((Get-FileHash build/baseline.dll).Hash -ne '92B1844E3F61C83FE1221B46F6FE1AF80E23ED7B88A8041A74F66B51B46B31BA'){throw 'Unexpected pre-controls developer build'}
 Copy-Item -LiteralPath $CecilPath -Destination build/Mono.Cecil.dll
 & $cc /nologo /target:library /optimize+ /nowarn:0649 /r:..\CorpseParty_Data\Managed\UnityEngine.CoreModule.dll /out:build\View.dll View.cs
 if($LASTEXITCODE){throw 'View compiler failed'}
 & $cc /nologo /out:build\Controls.exe "/r:$ns" /r:build\Mono.Cecil.dll Controls.cs
 if($LASTEXITCODE){throw 'Controls compiler failed'}
 & .\build\Controls.exe
 if($LASTEXITCODE){throw 'DLL patch failed'}
 py -B Build.py
 if($LASTEXITCODE){throw 'Delta build failed'}
 foreach($mode in 'Install','Uninstall'){
  & $cc /nologo /target:winexe /optimize+ "/define:$($mode.ToUpper())" "/out:package\$mode.exe" Patch.cs Setup.cs build\Manifest.cs
  if($LASTEXITCODE){throw 'Installer compiler failed'}
 }
 $files='README.txt','CHANGELOG.txt','Install.exe','Uninstall.exe','Chapter1.dat' | ForEach-Object {Join-Path 'package' $_}
 $zip='CorpseParty2021-Patch-v1.0.0.zip'
 Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
 ((Get-FileHash $zip).Hash.ToLowerInvariant()+'  '+$zip) | Set-Content "$zip.sha256" -Encoding ASCII
} finally { Pop-Location }
