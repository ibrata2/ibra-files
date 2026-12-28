# يجرب الزر والاختصار بمستكشف ويندوز الحقيقي
$ErrorActionPreference = 'Stop'; [Console]::OutputEncoding = [Text.Encoding]::UTF8
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing
$app = "$env:LOCALAPPDATA\Programs\IBRA FILES"; $exe = "$app\IBRA FILES.exe"; New-Item -ItemType Directory -Force smoke | Out-Null; $A = [Windows.Automation.AutomationElement]; $all = [Windows.Automation.Condition]::TrueCondition
function Ok($m) { Write-Host "PASS $m" }
function Need($c, $m) { if (-not $c) { Shot 'fail'; throw "FAIL $m" } else { Ok $m } }
function Shot($n) { $b = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $g = New-Object Drawing.Bitmap $b.Width, $b.Height; [Drawing.Graphics]::FromImage($g).CopyFromScreen(0, 0, 0, 0, $g.Size); $g.Save("$PWD\smoke\$n.png") }
function Wait-For([scriptblock]$f, $s = 25) { $t = Get-Date; while (((Get-Date) - $t).TotalSeconds -lt $s) { if (& $f) { return $true }; Start-Sleep -Milliseconds 300 }; return $false }
function Clip([string[]]$p, [bool]$cut) { $c = New-Object Collections.Specialized.StringCollection; $c.AddRange($p); $d = New-Object Windows.Forms.DataObject; $d.SetFileDropList($c); $d.SetData('Preferred DropEffect', (New-Object IO.MemoryStream (, [byte[]]($(if ($cut) { 2 } else { 5 }), 0, 0, 0)))); [Windows.Forms.Clipboard]::SetDataObject($d, $true) }
function Open-Dir($d) { Get-Process explorer -EA 0 | Out-Null; $sh = New-Object -ComObject Shell.Application; foreach ($w in @($sh.Windows())) { try { $w.Quit() } catch {} }; Start-Sleep 1; Start-Process explorer.exe "`"$d`""; Start-Sleep 6; foreach ($w in $A::RootElement.FindAll('Children', $all)) { if ($w.Current.ClassName -eq 'CabinetWClass') { try { $w.SetFocus() } catch {} ; $script:win = $w } }; Start-Sleep 1 }
function Menu { $i = New-Object Windows.Automation.PropertyCondition($A::ControlTypeProperty, [Windows.Automation.ControlType]::MenuItem); $script:items = @($A::RootElement.FindAll('Descendants', $i)); $n = $script:items | % { $_.Current.Name }; $n | % { Write-Host "  MENU $_" }; $n }
function Background-Menu { # كلك يمين بمكان فارغ
  $r = $script:win.Current.BoundingRectangle; $x = [int]($r.X + $r.Width * .6); $y = [int]($r.Y + $r.Height * .8); [M]::Click($x, $y, $false); Start-Sleep -Milliseconds 500; [M]::Click($x, $y, $true); Start-Sleep 4 }
Add-Type 'using System;using System.Runtime.InteropServices;public static class M{[DllImport("user32.dll")]static extern bool SetCursorPos(int x,int y);[DllImport("user32.dll")]static extern void mouse_event(uint f,uint x,uint y,uint d,UIntPtr e);public static void Click(int x,int y,bool right){SetCursorPos(x,y);System.Threading.Thread.Sleep(150);mouse_event(right?8u:2u,0,0,0,UIntPtr.Zero);mouse_event(right?16u:4u,0,0,0,UIntPtr.Zero);}}'

$W = Join-Path $env:TEMP 'ibf-e'; Remove-Item $W -Recurse -Force -EA 0; $src = New-Item -ItemType Directory "$W\المصدر"; $d1 = New-Item -ItemType Directory "$W\وجهة 1"; $d2 = New-Item -ItemType Directory "$W\وجهة 2"; $d3 = New-Item -ItemType Directory "$W\وجهة 3"
$f1 = "$src\تقرير.txt"; $f2 = "$src\صورة.jpg"; Set-Content $f1 'one'; Set-Content $f2 'two'
Need (Test-Path $exe) 'installed'; Need (Wait-For { Get-CimInstance Win32_Process | ? { $_.Name -eq 'IBRA FILES.exe' -and $_.CommandLine -match '--agent' } }) 'shortcut helper is running'
Need (Get-AppxPackage IBRAPROGRAM.IbraFiles.Shell | ? Version -eq '1.0.2.0') 'installer registered the main menu button by itself'; Need (Get-AppxPackage IBRAPROGRAM.IbraFiles.Delete) 'installer registered the delete button too'
if (-not (Get-Process explorer -EA 0)) { Start-Process explorer; Start-Sleep 8 }

Clip @($f1, $f2) $false
$sh = New-Object -ComObject Shell.Application; Need (-not (Test-Path 'HKCU:\Software\Classes\Directory\Background\shell\IbraFiles')) 'no duplicate classic entry when the main menu is on'; Need (Test-Path 'HKCU:\Software\Classes\Drive\shell\IbraFiles') 'drive icon entry kept'

Open-Dir $d1; Background-Menu; $m = Menu; Shot 'explorer-menu'; Need ($m -contains 'لصق بواسطة IBRA FILES') 'button in the main menu'; Need ($m -contains 'Show more options') 'it is the Windows 11 main menu'
($items | ? { $_.Current.Name -eq 'لصق بواسطة IBRA FILES' })[0].GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
Start-Sleep -Milliseconds 900; Shot 'after-paste'; Need (Wait-For { (Test-Path "$d1\تقرير.txt") -and (Test-Path "$d1\صورة.jpg") }) 'pasted from the menu'; Need (Test-Path $f1) 'copy keeps the source'

[Windows.Forms.Clipboard]::SetText('hello'); Start-Sleep 3; Background-Menu; $m = Menu; Need ($m -contains 'لصق بواسطة IBRA FILES') 'button stays visible with nothing copied'; [Windows.Forms.SendKeys]::SendWait('{ESC}')

Clip @($f1) $true; Open-Dir $d2; $r = $win.Current.BoundingRectangle; [M]::Click([int]($r.X + $r.Width * .6), [int]($r.Y + $r.Height * .8), $false); Start-Sleep 1; [Windows.Forms.SendKeys]::SendWait('^+v')
Need (Wait-For { Test-Path "$d2\تقرير.txt" }) 'Ctrl+Shift+V pastes in the open folder'; Need (Wait-For { -not (Test-Path $f1) }) 'cut moves the file'; Need (Wait-For { -not [Windows.Forms.Clipboard]::ContainsFileDropList() }) 'clipboard is cleared after a move'

# سطح المكتب
Clip @($f2) $false; Get-Process explorer -EA 0 | Out-Null; $sh2 = New-Object -ComObject Shell.Application; foreach ($w in @($sh2.Windows())) { try { $w.Quit() } catch {} }; Start-Sleep 2; [M]::Click(900, 300, $false); Start-Sleep -Milliseconds 500; [M]::Click(900, 300, $true); Start-Sleep 4; $m = Menu; Shot 'desktop-menu'; if ($m -contains 'لصق بواسطة IBRA FILES') { Ok 'button on the desktop' } else { Write-Host 'NOTE desktop: not in main menu' }; [Windows.Forms.SendKeys]::SendWait('{ESC}')
# نافذة الملف الموجود: تسمية
Set-Content "$d3\صورة.jpg" 'old'; Clip @($f2) $false; Start-Sleep 3; Start-Process $exe "--paste `"$d3`""
function Btn($n) { $c = New-Object Windows.Automation.PropertyCondition($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button); foreach ($w in $A::RootElement.FindAll('Children', $all)) { if ($w.Current.Name -match 'IBRA FILES') { foreach ($b in $w.FindAll('Descendants', $c)) { $t = @($b.FindAll('Descendants', $all) | % { $_.Current.Name }) + $b.Current.Name; if ($t -contains $n) { return $b } } } } }
$I = [Windows.Automation.InvokePattern]::Pattern; Need (Wait-For { $script:b = Btn 'تسمية'; $script:b }) 'conflict window'; Shot 'conflict'; $b.GetCurrentPattern($I).Invoke(); Start-Sleep 1; [Windows.Forms.SendKeys]::SendWait('sunset'); Start-Sleep 1; Shot 'rename'; [Windows.Forms.SendKeys]::SendWait('{ENTER}')
Need (Wait-For { Test-Path "$d3\sunset.jpg" }) 'renamed copy saved'; Need ((Get-Content "$d3\صورة.jpg") -eq 'old') 'existing file untouched'

# حذف الملفات المستعصية من الكلك اليمين
function Item-Menu($name) { # كلك يمين على ملف أو فولدر بالاسم
  $c = New-Object Windows.Automation.PropertyCondition($A::ControlTypeProperty, [Windows.Automation.ControlType]::ListItem); $it = @($script:win.FindAll('Descendants', $c) | ? { $_.Current.Name -like "$name*" })[0]; if (-not $it) { Shot 'no-item'; throw "FAIL item $name not found" }
  $r = $it.Current.BoundingRectangle; $x = [int]($r.X + 30); $y = [int]($r.Y + $r.Height / 2); [M]::Click($x, $y, $false); Start-Sleep -Milliseconds 500; [M]::Click($x, $y, $true); Start-Sleep 4 }
$d4 = New-Item -ItemType Directory "$W\للحذف"; $gone = "$d4\ملف عنيد.txt"; Set-Content $gone 'x'; Set-ItemProperty $gone -Name IsReadOnly -Value $true; $sub = New-Item -ItemType Directory "$d4\فولدر عنيد"; Set-Content "$sub\a.txt" 'a'; Set-ItemProperty "$sub\a.txt" -Name IsReadOnly -Value $true
Open-Dir $d4; Item-Menu 'ملف عنيد'; $m = Menu; Shot 'delete-menu'; Need ($m -contains 'حذف الملف بواسطة IBRA FILES') 'delete button on a file in the main menu'
($items | ? { $_.Current.Name -eq 'حذف الملف بواسطة IBRA FILES' })[0].GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
Need (Wait-For { $script:b = Btn 'حذف نهائي'; $script:b }) 'delete asks first'; Shot 'delete-confirm'; Need (Test-Path $gone) 'nothing deleted before the yes'; $b.GetCurrentPattern($I).Invoke()
Need (Wait-For { -not (Test-Path $gone) }) 'read-only file deleted from the menu'; Start-Sleep 3
Open-Dir $d4; Item-Menu 'فولدر عنيد'; $m = Menu; Shot 'folder-menu'; if ($m -contains 'IBRA FILES') { Write-Host 'NOTE grouped, opening the submenu'; $g = ($items | ? { $_.Current.Name -eq 'IBRA FILES' })[0]; try { $g.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern).Expand() } catch { $g.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() }; Start-Sleep 2; $m = Menu; Shot 'folder-submenu' }; Need ($m -contains 'حذف الفولدر بواسطة IBRA FILES') 'delete button on a folder'; Need ($m -contains 'لصق داخل هذا الفولدر') 'paste into folder stays in the main menu'
($items | ? { $_.Current.Name -eq 'حذف الفولدر بواسطة IBRA FILES' })[0].GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
Need (Wait-For { $script:b = Btn 'حذف نهائي'; $script:b }) 'folder delete asks first'; $b.GetCurrentPattern($I).Invoke(); Need (Wait-For { -not (Test-Path $sub) }) 'folder deleted from the menu'
# إلغاء: ما ينحذف شي
$keep = "$d4\يبقى.txt"; Set-Content $keep 'k'; Start-Sleep 3; Start-Process $exe "--delete `"$keep`""; Need (Wait-For { $script:b = Btn 'إلغاء'; $script:b }) 'confirm window by command'; $b.GetCurrentPattern($I).Invoke(); Start-Sleep 2; Need (Test-Path $keep) 'cancel keeps the file'

# نافذة البرنامج تفتح
$p = Start-Process $exe -PassThru; Start-Sleep 9; Shot 'app'; Need (-not $p.HasExited) 'the app window opens'; $p.CloseMainWindow() | Out-Null
# تنصيب فوق النسخة الشغّالة (مثل التحديث)
$setup = (Get-ChildItem dist\IBRA-FILES-Setup-*.exe)[0].FullName; $old = (Get-Item $exe).CreationTimeUtc; $u = [Diagnostics.Process]::Start($setup, '/S'); Need ($u.WaitForExit(90000) -and $u.ExitCode -eq 0) 'installs over a running copy'; Need (Wait-For { Get-CimInstance Win32_Process | ? { $_.Name -eq 'IBRA FILES.exe' -and $_.CommandLine -match '--agent' } }) 'helper is back after the update'; Need (Get-AppxPackage IBRAPROGRAM.IbraFiles*) 'main menu button survives the update'
Start-Process "$app\Uninstall IBRA FILES.exe" '/S' -Wait; Need (Wait-For { -not (Test-Path $exe) } 40) 'uninstalled'; Need (-not (Get-AppxPackage IBRAPROGRAM.IbraFiles*)) 'package removed'; Need (-not (Test-Path 'HKCU:\Software\Classes\Directory\Background\shell\IbraFiles')) 'registry cleaned'
