Add-Type -AssemblyName System.Drawing
$files=Get-ChildItem -LiteralPath 'Assets/MegaTanks/Art/UI/CrewSkills' -Filter '*.png' | Sort-Object Name
$sheet=New-Object System.Drawing.Bitmap(1080,700)
$graphics=[System.Drawing.Graphics]::FromImage($sheet)
$graphics.Clear([System.Drawing.Color]::FromArgb(30,34,43))
$font=New-Object System.Drawing.Font('Arial',10)
for($i=0;$i -lt $files.Count;$i++) {
    $x=($i % 9)*120
    $y=[Math]::Floor($i / 9)*140
    $icon=[System.Drawing.Image]::FromFile($files[$i].FullName)
    $graphics.DrawImage($icon,[int]($x+2),[int]($y+2),116,116)
    $graphics.DrawString($files[$i].BaseName,$font,[System.Drawing.Brushes]::White,[single]($x+4),[single]($y+120))
    $icon.Dispose()
}
$sheet.Save((Join-Path (Get-Location) 'Checks/CrewSkills/ContactSheet.png'),[System.Drawing.Imaging.ImageFormat]::Png)
$font.Dispose();$graphics.Dispose();$sheet.Dispose()
