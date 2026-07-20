# Multi-size RepoRar.ico (16..256) for ApplicationIcon / Explorer.
param(
    [Parameter(Mandatory = $false)]
    [string] $OutPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutPath)) {
    $OutPath = Join-Path $PSScriptRoot '..\RepoRar\Assets\RepoRar.ico'
}

$dir = Split-Path -Parent $OutPath
if (-not (Test-Path -LiteralPath $dir)) {
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
}

function New-Dib32IconImage([int] $w, [int] $h) {
    $headerSize = 40
    $rowXor = $w * 4
    $xorSize = $rowXor * $h
    $andStride = [int]([Math]::Ceiling($w / 32.0) * 4)
    $andSize = $andStride * $h
    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter($ms)

    $bw.Write([int32]40)
    $bw.Write([int32]$w)
    $bw.Write([int32]($h * 2))
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]0)
    $bw.Write([uint32]$xorSize)
    $bw.Write([int32]0)
    $bw.Write([int32]0)
    $bw.Write([uint32]0)
    $bw.Write([uint32]0)

    $fillB = 0x00; $fillG = 0x4D; $fillR = 0x00; $fillA = 0xFF
    $edgeB = 0x00; $edgeG = 0xC8; $edgeR = 0x00; $edgeA = 0xFF
    $foldB = 0x00; $foldG = 0x78; $foldR = 0x00; $foldA = 0xFF
    $foldLineB = 0x00; $foldLineG = 0xDC; $foldLineR = 0x4A; $foldLineA = 0xFF

    $m = [Math]::Max(1, [int]($w / 14))
    $fold = [Math]::Max(3, [int]($w / 4))
    $edgeW = [Math]::Max(1, [int]([Math]::Ceiling($w / 28.0)))

    function InBody([int] $x, [int] $y) {
        $x0 = $m; $y0 = $m; $x1 = $w - $m - 1; $y1 = $h - $m - 1
        return ($x -ge $x0 -and $x -le $x1 -and $y -ge $y0 -and $y -le $y1)
    }

    function IsEdge([int] $x, [int] $y) {
        $x0 = $m; $y0 = $m; $x1 = $w - $m - 1; $y1 = $h - $m - 1
        return ($x -lt $x0 + $edgeW) -or ($x -gt $x1 - $edgeW) -or ($y -lt $y0 + $edgeW) -or ($y -gt $y1 - $edgeW)
    }

    function InFold([int] $x, [int] $y) {
        $x0 = $w - $m - $fold
        $y0 = $m
        $x1 = $w - $m - 1
        $y1 = $m + $fold
        if ($x -lt $x0 -or $x -gt $x1 -or $y -lt $y0 -or $y -gt $y1) { return $false }
        return (($x - $x0) + ($y1 - $y)) -le ($fold + 1)
    }

    function OnFoldLine([int] $x, [int] $y) {
        if (-not (InFold $x $y)) { return $false }
        $x0 = $w - $m - $fold
        $y1 = $m + $fold
        $d = ($x - $x0) - ($y1 - $y)
        return [Math]::Abs($d) -le [Math]::Max(1, $edgeW)
    }

    for ($row = $h - 1; $row -ge 0; $row--) {
        for ($col = 0; $col -lt $w; $col++) {
            if (-not (InBody $col $row)) {
                $bw.Write([byte]0); $bw.Write([byte]0); $bw.Write([byte]0); $bw.Write([byte]0)
                continue
            }
            if (OnFoldLine $col $row) {
                $bw.Write([byte]$foldLineB); $bw.Write([byte]$foldLineG); $bw.Write([byte]$foldLineR); $bw.Write([byte]$foldLineA)
            }
            elseif (InFold $col $row) {
                $bw.Write([byte]$foldB); $bw.Write([byte]$foldG); $bw.Write([byte]$foldR); $bw.Write([byte]$foldA)
            }
            elseif (IsEdge $col $row) {
                $bw.Write([byte]$edgeB); $bw.Write([byte]$edgeG); $bw.Write([byte]$edgeR); $bw.Write([byte]$edgeA)
            }
            else {
                $bw.Write([byte]$fillB); $bw.Write([byte]$fillG); $bw.Write([byte]$fillR); $bw.Write([byte]$fillA)
            }
        }
    }

    for ($i = 0; $i -lt $andSize; $i++) {
        $bw.Write([byte]0)
    }

    return $ms.ToArray()
}

$sizes = @(256, 128, 64, 48, 32, 24, 16)
$images = [System.Collections.ArrayList]::new()
foreach ($s in $sizes) {
    [void]$images.Add((New-Dib32IconImage $s $s))
}

$outMs = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($outMs)
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$sizes.Count)

$offset = 6 + (16 * $sizes.Count)
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]
    $bytes = [byte[]]$images[$i]
    $wByte = if ($s -ge 256) { [byte]0 } else { [byte]$s }
    $hByte = if ($s -ge 256) { [byte]0 } else { [byte]$s }
    $bw.Write($wByte)
    $bw.Write($hByte)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]$bytes.Length)
    $bw.Write([uint32]$offset)
    $offset += $bytes.Length
}

for ($i = 0; $i -lt $images.Count; $i++) {
    $bw.Write([byte[]]$images[$i])
}

$bw.Flush()
[IO.File]::WriteAllBytes($OutPath, $outMs.ToArray())
Write-Host "OK:" $OutPath "(" $outMs.Length "bytes)"
