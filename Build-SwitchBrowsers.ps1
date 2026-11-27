$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'The .NET Framework C# compiler was not found.'
}

$output = Join-Path $PSScriptRoot 'SwitchBrowsers.exe'
$sources = @(
    (Join-Path $PSScriptRoot 'SwitchBrowsers.cs')
    (Join-Path $PSScriptRoot 'BrowserConfiguration.cs')
)

& $compiler /nologo /target:winexe /optimize+ /reference:System.Windows.Forms.dll /reference:System.Runtime.Serialization.dll "/out:$output" @sources
if ($LASTEXITCODE -ne 0) {
    throw "Build failed ($LASTEXITCODE)."
}
Write-Output "Built $output"
