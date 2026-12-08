<#
.SYNOPSIS
Creates .env from .env.example with strong, randomly generated database secrets.

.DESCRIPTION
Uses the operating system's cryptographic random number generator. It never overwrites an existing .env.
#>
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$target = Join-Path $root '.env'

if (Test-Path $target) {
    throw ".env already exists. Move it away first. Note that an existing database volume keeps its old passwords."
}

function Get-RandomText([string]$Alphabet, [int]$Length) {
    $generator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $limit = 256 - (256 % $Alphabet.Length)
    $byte = New-Object byte[] 1
    $text = New-Object System.Text.StringBuilder

    while ($text.Length -lt $Length) {
        $generator.GetBytes($byte)
        if ($byte[0] -lt $limit) { [void]$text.Append($Alphabet[$byte[0] % $Alphabet.Length]) }
    }

    $generator.Dispose()
    return $text.ToString()
}

function New-Password {
    do {
        $password = Get-RandomText 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789-_' 40
    } until ($password -cmatch '[A-Z]' -and $password -cmatch '[a-z]' -and $password -match '[0-9]')

    return $password
}

$values = @{
    MSSQL_SA_PASSWORD  = New-Password
    MSSQL_APP_USER     = 'smt_' + (Get-RandomText 'abcdefghijkmnpqrstuvwxyz23456789' 16)
    MSSQL_APP_PASSWORD = New-Password
}

$lines = Get-Content (Join-Path $root '.env.example') | ForEach-Object {
    $name = ($_ -split '=', 2)[0]
    if ($values.ContainsKey($name)) { "$name=$($values[$name])" } else { $_ }
}

[System.IO.File]::WriteAllLines($target, $lines)
Write-Host "Created $target. Fill in the AUTH0_ values before starting."
