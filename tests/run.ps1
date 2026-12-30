$ErrorActionPreference='Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
 $csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
 New-Item -ItemType Directory -Path native\bin -Force | Out-Null
 & $csc /nologo /codepage:65001 /platform:x64 /r:System.Management.dll /main:Compatibility /out:native\bin\Compatibility.exe tests\Compatibility.cs src\Adapters.cs src\GpuCounters.cs src\Sensors.cs src\MonitorPreview.cs
 if($LASTEXITCODE){throw 'Compile failed'}
 & .\native\bin\Compatibility.exe
 if($LASTEXITCODE){throw 'Compatibility tests failed'}
}finally{Pop-Location}
