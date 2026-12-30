$ErrorActionPreference='Stop'
$dst=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\Kali Alive'
$exe=Join-Path $dst 'KaliAlive.exe'
$link=Join-Path ([Environment]::GetFolderPath('Programs')) 'Kali Alive.lnk'
if(Get-Process -Name KaliAlive -ErrorAction SilentlyContinue){throw 'Exit Kali Alive before installation.'}
if((Test-Path $dst) -and !(Test-Path "$dst\KaliAlive.install")){throw 'Unrecognized installation directory.'}
$ws=New-Object -ComObject WScript.Shell
if((Test-Path $link) -and $ws.CreateShortcut($link).TargetPath -ne $exe){throw 'Shortcut already in use.'}
New-Item -ItemType Directory -Path "$dst\Scene" -Force | Out-Null
foreach($f in 'KaliAlive.exe','Microsoft.Web.WebView2.Core.dll','WebView2Loader.dll','Scene\index.html','Scene\art.png','WebView2-LICENSE.txt','WebView2-NOTICE.txt'){
 $src=Join-Path "$PSScriptRoot\bin" $f
 Copy-Item -LiteralPath $src -Destination "$dst\$f"
 if((Get-FileHash -LiteralPath $src).Hash -ne (Get-FileHash -LiteralPath "$dst\$f").Hash){throw "Copy error $f"}
}
Set-Content -LiteralPath "$dst\KaliAlive.install" -Value 'Kali Alive 1.1.0'
Copy-Item -LiteralPath "$PSScriptRoot\uninstall.ps1" -Destination $dst
$sc=$ws.CreateShortcut($link)
$sc.TargetPath=$exe
$sc.WorkingDirectory=$dst
$sc.Description='Kali Alive'
$sc.IconLocation="$exe,0"
$sc.Save()
$enable=Start-Process -FilePath $exe -ArgumentList '--enable' -WindowStyle Hidden -PassThru -Wait
if($enable.ExitCode -ne 0){throw 'Startup registration failed. See desktop.log.'}
$exe
$link
Get-Content "$env:LOCALAPPDATA\Kali Alive\desktop.log" -Tail 1
