[CmdletBinding(DefaultParameterSetName = 'Register', SupportsShouldProcess = $true)]
param(
    [Parameter(Mandatory = $true, ParameterSetName = 'Unregister')]
    [switch]$Unregister
)

$ErrorActionPreference = 'Stop'
$appName = 'SwitchBrowsers'
$progId = "$appName.Url"
$appKey = "Software\Clients\StartMenuInternet\$appName"
$progIdKey = "Software\Classes\$progId"
$capabilities = "$appKey\Capabilities"
$exe = Join-Path $PSScriptRoot 'SwitchBrowsers.exe'
$registry = [Microsoft.Win32.Registry]::CurrentUser

# An owned root can be removed as a tree. Groups without one share their keys
# with other apps, so unregister removes only the listed values.
$registration = @(
    @{
        OwnedRoot = $progIdKey
        Entries = [ordered]@{
            $progIdKey = @{ '' = 'Switch Browsers URL'; 'URL Protocol' = '' }
            "$progIdKey\shell\open\command" = @{ '' = ('"{0}" "%1"' -f $exe) }
        }
    }
    @{
        OwnedRoot = $appKey
        Entries = [ordered]@{
            $appKey = @{ '' = 'Switch Browsers' }
            "$appKey\shell\open\command" = @{ '' = ('"{0}"' -f $exe) }
            $capabilities = @{
                ApplicationName = 'Switch Browsers'
                ApplicationDescription = 'Open web links in a browser or profile selected by URL rules.'
            }
            "$capabilities\URLAssociations" = @{ http = $progId; https = $progId }
        }
    }
    @{
        Entries = @{
            'Software\RegisteredApplications' = @{ $appName = $capabilities }
        }
    }
)

function Set-RegistryString {
    param([string]$Subkey, [string]$Name, [string]$Value)

    $key = $registry.CreateSubKey($Subkey)
    try {
        $key.SetValue($Name, $Value, [Microsoft.Win32.RegistryValueKind]::String)
    } finally {
        $key.Dispose()
    }
}

if ($Unregister) {
    foreach ($scheme in 'http', 'https') {
        $choiceKey = "HKCU:\Software\Microsoft\Windows\Shell\Associations\UrlAssociations\$scheme\UserChoice"
        if (Test-Path -LiteralPath $choiceKey) {
            $choice = (Get-ItemProperty -LiteralPath $choiceKey).ProgId
            if ($choice -eq $progId) {
                throw "Change the $scheme default app before removing the $appName registration."
            }
        }
    }

    if (!$PSCmdlet.ShouldProcess('Switch Browsers registration in HKCU', 'Unregister')) {
        return
    }

    # Remove references before removing the keys they point to.
    for ($index = $registration.Count - 1; $index -ge 0; $index--) {
        $group = $registration[$index]
        if ($group.OwnedRoot) {
            $registry.DeleteSubKeyTree($group.OwnedRoot, $false)
            continue
        }

        foreach ($entry in $group.Entries.GetEnumerator()) {
            $key = $registry.OpenSubKey($entry.Key, $true)
            if ($key) {
                try {
                    foreach ($value in $entry.Value.GetEnumerator()) {
                        $key.DeleteValue($value.Key, $false)
                    }
                } finally {
                    $key.Dispose()
                }
            }
        }
    }
    Write-Output "$appName registration removed."
    return
}

if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) {
    throw "SwitchBrowsers.exe was not found: $exe"
}
if (!$PSCmdlet.ShouldProcess('Switch Browsers registration in HKCU', 'Register')) {
    return
}

foreach ($group in $registration) {
    foreach ($entry in $group.Entries.GetEnumerator()) {
        foreach ($value in $entry.Value.GetEnumerator()) {
            Set-RegistryString $entry.Key $value.Key $value.Value
        }
    }
}

Write-Output 'Registered Switch Browsers. In Settings > Apps > Default apps, assign HTTP and HTTPS to Switch Browsers.'


