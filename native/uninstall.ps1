$ErrorActionPreference='Stop'
$dst=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\Kali Alive'
$exe=Join-Path $dst 'KaliAlive.exe'
if(!(Test-Path "$dst\KaliAlive.install")){throw 'Installation not found.'}
if(Get-Process -Name KaliAlive -ErrorAction SilentlyContinue){throw 'Exit Kali Alive from the tray first.'}
$off=Start-Process -FilePath $exe -ArgumentList '--disable' -WindowStyle Hidden -PassThru -Wait
if($off.ExitCode -ne 0){throw 'Failed to disable startup.'}
$link=Join-Path ([Environment]::GetFolderPath('Programs')) 'Kali Alive.lnk'
if((Test-Path $link) -and (New-Object -ComObject WScript.Shell).CreateShortcut($link).TargetPath -eq $exe){Remove-Item -LiteralPath $link}
foreach($f in 'KaliAlive.exe','Microsoft.Web.WebView2.Core.dll','WebView2Loader.dll','Scene\index.html','Scene\art.png','WebView2-LICENSE.txt','WebView2-NOTICE.txt','KaliAlive.install','uninstall.ps1'){
 if(Test-Path -LiteralPath "$dst\$f"){Remove-Item -LiteralPath "$dst\$f"}
}
if(!(Get-ChildItem -Force -LiteralPath "$dst\Scene")){Remove-Item -LiteralPath "$dst\Scene"}
if(!(Get-ChildItem -Force -LiteralPath $dst)){Remove-Item -LiteralPath $dst}
'Uninstalled. Preferences and WebView2 profile remain in %LOCALAPPDATA%\Kali Alive.'
