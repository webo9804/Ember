$ErrorActionPreference = 'Stop'
$ws = Split-Path -Parent $PSScriptRoot
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
  throw "Built-in C# compiler not found: $csc"
}

$icoPath = Join-Path $PSScriptRoot 'app.ico'
$pyIco = @'
import struct, math, sys
w = h = 32
pixels = bytearray(w * h * 4)
cx = cy = 15.5
for y in range(h):
    for x in range(w):
        dx = x - cx
        dy = y - cy
        r = math.hypot(dx, dy)
        ax, ay = abs(dx), abs(dy)
        in_box = (ax <= 14.5 and ay <= 14.5) and not (ax > 9.5 and ay > 9.5 and math.hypot(ax - 9.5, ay - 9.5) > 5.0)
        if not in_box:
            b = g = rr = a = 0
        else:
            rr, g, b, a = 18, 21, 28, 255
            edge = max(ax, ay)
            if edge > 13.0 or (ax > 9.5 and ay > 9.5 and math.hypot(ax - 9.5, ay - 9.5) > 3.8):
                rr, g, b = 249, 115, 22
            # Warm ember diamond spark
            star = (abs(dx) ** 0.72 + abs(dy) ** 0.72)
            if star < 6.4:
                t = max(0.0, 1.0 - star / 6.4)
                rr = int(239 + (255 - 239) * t)
                g  = int(92 + (236 - 92) * (t ** 1.15))
                b  = int(32 + (175 - 32) * (t ** 1.7))
            elif r < 11.5:
                glow = (max(0.0, 1.0 - r / 11.5) ** 2) * 0.55
                rr = int(rr + (249 - rr) * glow)
                g  = int(g  + (115 - g) * glow)
                b  = int(b  + (22 - b) * glow)
        row = (h - 1 - y) * w * 4 + x * 4
        pixels[row:row+4] = bytes([b, g, rr, a])

and_mask = bytes(w * h // 8)
bih = struct.pack('<IiiHHIIiiII', 40, w, h * 2, 1, 32, 0, len(pixels) + len(and_mask), 0, 0, 0, 0)
img_data = bih + bytes(pixels) + and_mask
header = struct.pack('<HHH', 0, 1, 1)
entry = struct.pack('<BBBBHHII', w, h, 0, 0, 1, 32, len(img_data), 6 + 16)
with open(sys.argv[1], 'wb') as f:
    f.write(header + entry + img_data)
'@
if (-not (Test-Path $icoPath)) {
  $pyIco | python - $icoPath
}

$outExe = Join-Path $ws 'Ember.exe'
$srcCs  = Join-Path $PSScriptRoot 'EmberInstaller.cs'
$resTpl = Join-Path $ws 'payload\themes\CustomBackground.template.css'
$resJs0 = Join-Path $ws 'payload\plugins\ember-theme.js'
$resJs1 = Join-Path $ws 'payload\plugins\ember-emoji.js'
$resJs2 = Join-Path $ws 'payload\plugins\ember-helper.js'
$resPre = Join-Path $ws 'payload\plugins\plugin-preset.json'

& $csc /nologo /target:winexe /platform:x64 /optimize+ /utf8output `
  "/out:$outExe" `
  "/win32icon:$icoPath" `
  /r:System.dll `
  /r:System.Core.dll `
  /r:System.Drawing.dll `
  /r:System.Windows.Forms.dll `
  /r:System.Web.Extensions.dll `
  "/resource:$resTpl,CustomBackground.template.css" `
  "/resource:$resJs0,ember-theme.js" `
  "/resource:$resJs1,ember-emoji.js" `
  "/resource:$resJs2,ember-helper.js" `
  "/resource:$resPre,plugin-preset.json" `
  "$srcCs"

if ($LASTEXITCODE -ne 0) {
  throw "C# compilation failed (exit=$LASTEXITCODE)"
}

$fi = Get-Item $outExe
Write-Host "Build OK: $($fi.FullName) ($($fi.Length) bytes)"
