<#
.SYNOPSIS
Puts the API's settings into the published web.config as environment variables for the IIS process.

.DESCRIPTION
Reads DB_CONNECTION_STRING, CLIENT_URL, AUTH0_DOMAIN and AUTH0_AUDIENCE from the environment and fails if one is missing.
Also replaces any appsettings.Production.json left on the server by earlier deployments with an empty one.
#>
param([Parameter(Mandatory)][string]$PublishPath)

$ErrorActionPreference = 'Stop'

$settings = [ordered]@{
    ASPNETCORE_ENVIRONMENT      = 'Production'
    Database__ConnectionString  = $env:DB_CONNECTION_STRING
    Cors__AllowedOrigins__0     = $env:CLIENT_URL
    Auth0__Domain               = $env:AUTH0_DOMAIN
    Auth0__Audience             = $env:AUTH0_AUDIENCE
}

$missing = @($settings.Keys | Where-Object { [string]::IsNullOrWhiteSpace($settings[$_]) })
if ($missing) { throw "No value for: $($missing -join ', ')" }

$path = (Resolve-Path (Join-Path $PublishPath 'web.config')).Path
[xml]$config = Get-Content -Raw -Path $path
$aspNetCore = $config.SelectSingleNode('//aspNetCore')
if (-not $aspNetCore) { throw 'web.config has no aspNetCore element.' }

$variables = $aspNetCore.SelectSingleNode('environmentVariables')
if (-not $variables) { $variables = $aspNetCore.AppendChild($config.CreateElement('environmentVariables')) }

foreach ($name in $settings.Keys) {
    $variable = $config.CreateElement('environmentVariable')
    $variable.SetAttribute('name', $name)
    $variable.SetAttribute('value', $settings[$name])
    [void]$variables.AppendChild($variable)
}

$config.Save($path)
Set-Content -Path (Join-Path $PublishPath 'appsettings.Production.json') -Value '{}' -Encoding utf8
Write-Host "Added $($settings.Count) environment variables to web.config."
