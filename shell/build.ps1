# يبني زر اللصق: DLL + حزمة MSIX خفيفة. يحتاج Visual C++ و Windows SDK
param([string]$Out = "dist\app\shell-3")
$ErrorActionPreference = 'Stop'; $src = $PSScriptRoot; New-Item -ItemType Directory -Force $Out | Out-Null; $Out = (Resolve-Path $Out).Path; $tmp = Join-Path $env:TEMP "ibf-shell"; Remove-Item $tmp -Recurse -Force -EA 0; New-Item -ItemType Directory "$tmp\pkg" | Out-Null
$pf = ${env:ProgramFiles(x86)}; $vs = & "$pf\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
@"
@call "$vs\VC\Auxiliary\Build\vcvars64.bat" >nul
@cl /nologo /utf-8 /std:c++17 /EHsc /O1 /MT /W3 /DUNICODE /LD "$src\IbraFilesShell.cpp" /Fo"$tmp\\" /Fe"$Out\IbraFilesShell.dll" /link /DEF:"$src\IbraFilesShell.def" /IMPLIB:"$tmp\x.lib" || exit /b 1
@cl /nologo /utf-8 /O1 /MT "$src\Host.cpp" /Fo"$tmp\\" /Fe"$Out\IbraFilesShellHost.exe" /link /SUBSYSTEM:WINDOWS || exit /b 1
"@ | Out-File "$tmp\b.cmd" -Encoding ascii
cmd /c "$tmp\b.cmd"; if ($LASTEXITCODE) { throw "cl failed" }
$mk = Get-ChildItem "$pf\Windows Kits\10\bin\*\x64\makeappx.exe" | Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1
'AppxManifest.xml', 'logo.png', 'logo44.png' | ForEach-Object { Copy-Item "$src\$_" "$tmp\pkg" }
& $mk.FullName pack /o /nv /d "$tmp\pkg" /p "$Out\IbraFilesShell.msix"; if ($LASTEXITCODE) { throw "makeappx failed" }
# زر الحذف: حزمة ثانية بفولدر جنبه (حتى ما يجمعه الويندوز ويا زر اللصق بقائمة فرعية)
$Del = Join-Path (Split-Path $Out) ((Split-Path $Out -Leaf) + "d"); New-Item -ItemType Directory -Force $Del | Out-Null; New-Item -ItemType Directory -Force "$tmp\pkg2" | Out-Null
Copy-Item "$Out\IbraFilesShell.dll", "$Out\IbraFilesShellHost.exe" $Del; Copy-Item "$src\DeleteManifest.xml" "$tmp\pkg2\AppxManifest.xml"; 'logo.png', 'logo44.png' | ForEach-Object { Copy-Item "$src\$_" "$tmp\pkg2" }
& $mk.FullName pack /o /nv /d "$tmp\pkg2" /p "$Del\IbraFilesDelete.msix"; if ($LASTEXITCODE) { throw "makeappx failed (delete)" }
Get-ChildItem $Out, $Del
