$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Windows.Forms
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class CapA {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, UIntPtr e);
}
"@

function Shot([IntPtr]$h, [string]$path) {
    $r = New-Object CapA+RECT
    [CapA]::GetWindowRect($h, [ref]$r) | Out-Null
    $bmp = New-Object System.Drawing.Bitmap ($r.Right - $r.Left), ($r.Bottom - $r.Top)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $dc = $g.GetHdc()
    [CapA]::PrintWindow($h, $dc, 2) | Out-Null
    $g.ReleaseHdc($dc); $g.Dispose()
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}

function ClickElem($elem) {
    $b = $elem.Current.BoundingRectangle
    [CapA]::SetCursorPos([int]($b.X + $b.Width / 2), [int]($b.Y + $b.Height / 2)) | Out-Null
    Start-Sleep -Milliseconds 200
    [CapA]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
    [CapA]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 300
}

Get-Process Ion.Shell -ErrorAction SilentlyContinue | ForEach-Object { $_.Kill() }
Start-Sleep -Seconds 1

$db = Join-Path $env:TEMP 'ion-param.db'
Remove-Item $db -Force -ErrorAction SilentlyContinue
$env:ION_DB_PATH = $db

$p = Start-Process 'E:\WS\Ion\Ion.Shell\bin\Debug\net10.0-windows\Ion.Shell.exe' -PassThru
Start-Sleep -Seconds 10
$p.Refresh()
if ($p.HasExited) { throw "app exited $($p.ExitCode)" }

$h = $p.MainWindowHandle
[CapA]::SetForegroundWindow($h) | Out-Null
Start-Sleep -Milliseconds 500

$root = [System.Windows.Automation.AutomationElement]::FromHandle($h)
$all = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
$edits = @(); $loginBtn = $null
foreach ($e in $all) {
    if ($e.Current.ControlType.ProgrammaticName -eq 'ControlType.Edit') { $edits += $e }
    if ($e.Current.ControlType.ProgrammaticName -eq 'ControlType.Button' -and $e.Current.Name -match '登') { $loginBtn = $e }
}

ClickElem $edits[0]
[System.Windows.Forms.SendKeys]::SendWait('admin')
ClickElem $edits[1]
[System.Windows.Forms.SendKeys]::SendWait('admin123')
Start-Sleep -Milliseconds 400

ClickElem $loginBtn
Start-Sleep -Seconds 6
$p.Refresh()

"logged-in title=$($p.MainWindowTitle) exited=$($p.HasExited)"
if (-not $p.HasExited) { Shot $p.MainWindowHandle 'E:\WS\Ion\shots\login-ok.png'; $p.Kill() }
Remove-Item $db -Force -ErrorAction SilentlyContinue
'done'
