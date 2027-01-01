param([Parameter(Mandatory=$true)][string]$VcpkgRoot)
$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
$vcpkg = Join-Path (Resolve-Path -LiteralPath $VcpkgRoot).Path 'vcpkg.exe'
if (!(Test-Path -LiteralPath $vcpkg)) { throw 'Bootstrap vcpkg first; vcpkg.exe was not found.' }
& $vcpkg install "--x-manifest-root=$repository" "--x-install-root=$repository/vcpkg_installed" --triplet x64-windows
if ($LASTEXITCODE) { throw 'OpenVDB dependency installation failed.' }
