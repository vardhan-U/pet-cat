@echo off
setlocal
cd /d "%TEMP%"
powershell.exe -NoProfile -Command "& { $ErrorActionPreference='Stop'; $dir=Join-Path $env:LOCALAPPDATA 'Programs\Pippin'; if(!(Test-Path (Join-Path $dir '.pippin-install'))){throw 'No Pippin setup installation found.'}; if(Get-Process Pippin -ErrorAction SilentlyContinue){throw 'Exit Pippin from its tray menu first.'}; $pkg=Get-AppxPackage -Name Vardhan.Pippin; if($pkg -and $pkg.InstallLocation -eq $dir){Remove-AppxPackage -Package $pkg.PackageFullName}; foreach($place in 'Startup','Programs'){ $lnk=Join-Path ([Environment]::GetFolderPath($place)) 'Pippin.lnk'; if(Test-Path $lnk){Remove-Item -LiteralPath $lnk} }; Remove-Item -LiteralPath $dir -Recurse -Force }"
if errorlevel 1 pause
