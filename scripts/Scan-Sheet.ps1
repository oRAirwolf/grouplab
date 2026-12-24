<#
.SYNOPSIS
    One scan from the flatbed on this computer, with nobody at the computer (NOTES-FROM-PLANNING.md entry 531): Alan only puts the sheet on
    the glass.

.DESCRIPTION
    Uses Windows' own scanner service (WIA). It scans the flatbed's glass, never the feeder, in color, at the resolution asked for or the
    highest the scanner offers that way (300 dpi on the Brother MFC-J430W; its own program goes to 600), and writes a PNG that carries that
    resolution. An existing file is never overwritten.

    scripts\Scan-Sheet.ps1 -Look                         what the scanner offers; the lamp stays off
    scripts\Scan-Sheet.ps1 -Out C:\...\sheet.png         one scan of the glass
#>
[CmdletBinding()]
param([switch] $Look, [string] $Out, [int] $Dpi = 300)

$ErrorActionPreference = 'Stop'
$info = @((New-Object -ComObject WIA.DeviceManager).DeviceInfos | Where-Object { $_.Type -eq 1 })
if ($info.Count -eq 0) { Write-Output 'STOP: no scanner answers on this computer'; exit 1 }
$device = $info[0].Connect()
$item = $device.Items(1)
function Get-Value($from, [int] $id) { foreach ($p in $from.Properties) { if ($p.PropertyID -eq $id) { return $p.Value } } }
function Set-Value($on, [int] $id, $value) { foreach ($p in $on.Properties) { if ($p.PropertyID -eq $id) { $p.Value = $value; return } } }

$most = Get-Value $device 3090
if ($Look) { Write-Output "A scanner answers, up to $most dpi this way, now at $(Get-Value $item 6147) dpi."; exit 0 }
if (-not $Out) { Write-Output 'STOP: say where the scan goes, with -Out'; exit 1 }
if (Test-Path $Out) { Write-Output "STOP: $Out is there already"; exit 1 }
if ($most -and $Dpi -gt $most) { Write-Output "The scanner offers $most dpi this way, so $most is used."; $Dpi = $most }

Set-Value $device 3088 2                # the flatbed, not the feeder
Set-Value $item 6146 1                  # color
Set-Value $item 6147 $Dpi
Set-Value $item 6148 $Dpi
Set-Value $item 6149 0
Set-Value $item 6150 0
Set-Value $item 6151 ([int](8.5 * $Dpi))
Set-Value $item 6152 ([int](11 * $Dpi))
$picture = $item.Transfer('{B96B3CAF-0728-11D3-9D7B-0000F81EF32E}')
New-Item -ItemType Directory -Force (Split-Path $Out) | Out-Null
$picture.SaveFile($Out)
Write-Output "OK: $($picture.Width) by $($picture.Height) at $([int]$picture.HorizontalResolution) dpi, $Out"
