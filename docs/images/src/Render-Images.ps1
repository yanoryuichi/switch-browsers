# Renders the README images from the HTML mockups in this folder with headless Edge.
# The images are illustrations: they contain no real user, PC or browser settings.
$ErrorActionPreference = 'Stop'
$edge = 'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
$out = Split-Path $PSScriptRoot -Parent
$userData = Join-Path ([IO.Path]::GetTempPath()) 'switch-browsers-render'
$pages = @{
    'powershell'        = '1000,420'
    'default-apps-http' = '1000,640'
    'default-apps-done' = '1000,330'
    'routing'           = '1240,700'
}
foreach ($name in $pages.Keys) {
    $html = 'file:///' + ((Join-Path $PSScriptRoot "$name.html") -replace '\\', '/')
    $png = Join-Path $out "$name.png"
    $arguments = @('--headless=new', '--disable-gpu', '--hide-scrollbars', '--no-first-run',
        "--user-data-dir=`"$userData`"", '--force-device-scale-factor=1.5',
        '--default-background-color=00000000', "--window-size=$($pages[$name])",
        "--screenshot=`"$png`"", $html)
    Start-Process -FilePath $edge -ArgumentList $arguments -Wait -WindowStyle Hidden
    Write-Output "Rendered $png"
}
