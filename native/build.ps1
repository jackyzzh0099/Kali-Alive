param([string]$Package)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
node bundle.cjs
if($LASTEXITCODE){throw 'Scene build failed'}
$ver='1.0.2903.40'
$hash='EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74'
$archive=Join-Path $PSScriptRoot 'bin\WebView2.zip'
if($Package){Copy-Item -LiteralPath $Package -Destination $archive}
elseif(!(Test-Path -LiteralPath $archive)){
 Invoke-WebRequest -Uri "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$ver/microsoft.web.webview2.$ver.nupkg" -OutFile $archive
}
if((Get-FileHash -LiteralPath $archive).Hash -ne $hash){throw 'Unexpected WebView2 package'}
Expand-Archive -LiteralPath $archive -DestinationPath bin\sdk -Force
foreach($file in 'lib\net462\Microsoft.Web.WebView2.Core.dll','runtimes\win-x64\native\WebView2Loader.dll'){
 $src=Join-Path 'bin\sdk' $file
 $sig=Get-AuthenticodeSignature -LiteralPath $src
 if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notlike 'CN=Microsoft Corporation,*'){throw "Invalid signature on $file"}
 Copy-Item -LiteralPath $src -Destination bin
}
Copy-Item -Path WebView2-*.txt -Destination bin
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /codepage:65001 /optimize+ /platform:x64 /target:winexe /r:System.Web.Extensions.dll /r:bin\Microsoft.Web.WebView2.Core.dll /out:bin\KaliAlive.exe /win32icon:Kali.ico Kali.cs ..\src\Adapters.cs ..\src\GpuCounters.cs ..\src\Sensors.cs /r:System.Management.dll Desktop.cs Startup.cs bin\Counters.g.cs
if($LASTEXITCODE){throw 'Compile failed'}
Write-Output 'Built native\bin\KaliAlive.exe'
