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
    # AbsoluteUri percent-encodes spaces, so the URL stays one argument.
    $html = ([Uri](Join-Path $PSScriptRoot "$name.html")).AbsoluteUri
    $png = Join-Path $out "$name.png"
    # Start-Process joins -ArgumentList with spaces, so quote every value that holds a path.
    $arguments = @('--headless=new', '--disable-gpu', '--hide-scrollbars', '--no-first-run',
        "--user-data-dir=`"$userData`"", '--force-device-scale-factor=1.5',
        '--default-background-color=00000000', "--window-size=$($pages[$name])",
        "--screenshot=`"$png`"", "`"$html`"")

    # Remove the old image first, so a stale file cannot pass for a new one.
    Remove-Item -LiteralPath $png -ErrorAction SilentlyContinue
    $process = Start-Process -FilePath $edge -ArgumentList $arguments -Wait -WindowStyle Hidden -PassThru
    if ($process.ExitCode -ne 0) {
        throw "Edge exited with code $($process.ExitCode) while rendering $name.html."
    }
    if (!(Test-Path -LiteralPath $png -PathType Leaf) -or (Get-Item -LiteralPath $png).Length -eq 0) {
        throw "Edge did not create $png."
    }
    Write-Output "Rendered $png"
}
