param([switch]$Installer)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
 $cc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
 New-Item -ItemType Directory -Force -Path build | Out-Null
 $src=(Get-Content View.cs -Raw).Replace('public static string DevRuntimePath','static byte[] stored; public static string DevRuntimePath').Replace('DevTryReadRuntimeFile(string path){return null;}','DevTryReadRuntimeFile(string path){return stored;}').Replace('byte[] data){}','byte[] data){stored=data;}')
 Set-Content build/ViewMock.cs -Value $src
 & $cc /nologo /out:build\ViewTests.exe build\ViewMock.cs ViewTests.cs
 if($LASTEXITCODE){throw 'View test compilation failed'}
 & .\build\ViewTests.exe
 if($LASTEXITCODE){throw 'View test failed'}
 if($Installer){
  if(Test-Path -LiteralPath 'build/Test Game'){throw 'Use an empty test directory'}
  & $cc /nologo /define:TEST /out:build\Test.exe Patch.cs build\Manifest.cs
  if($LASTEXITCODE){throw 'Installer test compilation failed'}
  & .\build\Test.exe
  if($LASTEXITCODE){throw 'Installer test failed'}
 }
} finally { Pop-Location }
