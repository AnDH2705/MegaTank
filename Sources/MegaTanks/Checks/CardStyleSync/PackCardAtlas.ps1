$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$atlasPath = Join-Path $projectRoot 'Assets/MegaTanks/Art/Cards/CardAtlas.png'
$scavengePath = Join-Path $projectRoot 'Assets/MegaTanks/Resources/Art/Cards/ScavengeBattlefieldFramed.png'
$families = @(
    @{ Name = 'cannon'; Count = 4; Start = 0 },
    @{ Name = 'mg'; Count = 4; Start = 4 },
    @{ Name = 'hull'; Count = 4; Start = 8 },
    @{ Name = 'resupply'; Count = 3; Start = 12 },
    @{ Name = 'repair'; Count = 3; Start = 15 }
)

# Packaging only: generated artwork is cropped into cells and resampled, never repainted.
$atlas = New-Object System.Drawing.Bitmap 1536, 1024
$graphics = [Drawing.Graphics]::FromImage($atlas)
$graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$graphics.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$graphics.CompositingMode = [Drawing.Drawing2D.CompositingMode]::SourceCopy
try {
    foreach ($family in $families) {
        $source = [Drawing.Image]::FromFile((Join-Path $PSScriptRoot "Source/$($family.Name).png"))
        try {
            for ($cell = 0; $cell -lt $family.Count; $cell++) {
                $index = $family.Start + $cell
                $column = $index % 6
                $row = [Math]::Floor($index / 6)
                $top = [int][Math]::Round($row * 1024 / 3)
                $bottom = [int][Math]::Round(($row + 1) * 1024 / 3)
                $left = [int][Math]::Round($cell * $source.Width / $family.Count)
                $right = [int][Math]::Round(($cell + 1) * $source.Width / $family.Count)
                $destination = New-Object Drawing.Rectangle ($column * 256), $top, 256, ($bottom - $top)
                $graphics.DrawImage($source, $destination, $left, 0, ($right - $left), $source.Height, [Drawing.GraphicsUnit]::Pixel)
            }
        } finally { $source.Dispose() }
    }
    $atlas.Save($atlasPath, [Drawing.Imaging.ImageFormat]::Png)
} finally { $graphics.Dispose(); $atlas.Dispose() }

$source = [Drawing.Image]::FromFile((Join-Path $PSScriptRoot 'Source/scavenge.png'))
$card = New-Object Drawing.Bitmap 384, 512
$graphics = [Drawing.Graphics]::FromImage($card)
try {
    $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.DrawImage($source, (New-Object Drawing.Rectangle 0, 0, 384, 512))
    $card.Save($scavengePath, [Drawing.Imaging.ImageFormat]::Png)
} finally { $graphics.Dispose(); $card.Dispose(); $source.Dispose() }

# Existing .meta files hold stable GUIDs, sprite rectangles and local file IDs.
$hashes = Get-Content (Join-Path $PSScriptRoot 'ReferenceHashes.json') -Raw | ConvertFrom-Json
foreach ($reference in $hashes) {
    if ((Get-FileHash -LiteralPath (Join-Path $projectRoot $reference.Path)).Hash -ne $reference.Hash) {
        throw "Card reference changed during packaging: $($reference.Path)"
    }
}
Write-Output 'CARD_STYLE_PACK_OK: 18 atlas cells plus rare scavenging card; original dimensions and references retained.'
