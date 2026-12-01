# Chụp màn chiến đấu dựng lại từ code (không cần Unity).
# Cách dùng:  powershell -File capture.ps1 1 12 50 150 300      (danh sách ải; bỏ trống = 1 12 50 150 300)
#             powershell -File capture.ps1 -Seed 3 75           (đổi seed để ra khung hình khác)
# Cần: Node.js và Google Chrome. Ảnh ra battle-stage-<ải>.png trong thư mục này.
param([Parameter(Position = 0, ValueFromRemainingArguments = $true)][int[]]$Stages, [int]$Seed = 7)
if (-not $Stages) { $Stages = 1, 12, 50, 150, 300 }
$here = $PSScriptRoot
$chrome = "C:\Program Files\Google\Chrome\Application\chrome.exe"
if (-not (Test-Path $chrome)) { throw "Không thấy Chrome ở $chrome" }
$utf8 = New-Object Text.UTF8Encoding $false
$layout = [IO.File]::ReadAllText("$here\..\..\Assets\CatTanks\Resources\Scenery\Layouts.json", $utf8)
$profileDir = Join-Path $env:TEMP "cattanks-simbattle-chrome"
$url = "file:///" + $here.Replace('\', '/') + "/render.html"
foreach ($stage in $Stages) {
    # 1. Chạy trận bằng bản port Battle.cs, lấy khung hình đẹp nhất dưới dạng JSON.
    $json = cmd /c "node `"$here\dump.js`" $stage $Seed 2>nul"
    if (-not $json -or $json -eq "null") { Write-Warning "Ải ${stage}: không có khung hình"; continue }
    # 2. render.html đọc state.js.
    [IO.File]::WriteAllText("$here\state.js", "window.STATE=$json;`nwindow.LAYOUT=$layout;", $utf8)
    # 3. Chụp bằng Chrome không giao diện, 1600x900.
    $out = "$here\battle-stage-$stage.png"
    cmd /c "`"$chrome`" --headless=new --disable-gpu --hide-scrollbars --allow-file-access-from-files --window-size=1600,900 --virtual-time-budget=8000 --user-data-dir=`"$profileDir`" --screenshot=`"$out`" `"$url`" >nul 2>nul"
    Write-Output "Ải $stage -> $out"
}
Remove-Item "$here\state.js" -ErrorAction SilentlyContinue
