$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$lib  = Join-Path $root 'Nector\lib'
$wv   = Join-Path $lib 'webview2'

function Get-Pkg($url, $name) {
    $dir = Join-Path $env:TEMP ('nector_' + $name)
    if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }
    New-Item -ItemType Directory $dir | Out-Null
    $zip = Join-Path $dir 'pkg.zip'
    Write-Host "Downloading $name ..."
    Invoke-WebRequest $url -OutFile $zip -UseBasicParsing
    $out = Join-Path $dir 'x'
    [IO.Compression.ZipFile]::ExtractToDirectory($zip, $out)
    return $out
}

# 1. MySQL connector 6.9.12 (net45)
$my = Get-Pkg 'https://www.nuget.org/api/v2/package/MySql.Data/6.9.12' 'mysql'
Copy-Item (Join-Path $my 'lib\net45\MySql.Data.dll') $lib -Force

# 2. WebView2 (latest)
$w = Get-Pkg 'https://www.nuget.org/api/v2/package/Microsoft.Web.WebView2' 'webview2'
$managed = Join-Path $w 'lib\net462'
if (-not (Test-Path $managed)) {
    $managed = (Get-ChildItem (Join-Path $w 'lib') -Directory | Where-Object { $_.Name -like 'net4*' } | Sort-Object Name -Descending | Select-Object -First 1).FullName
}
New-Item -ItemType Directory -Force (Join-Path $wv 'x64'), (Join-Path $wv 'x86') | Out-Null
Copy-Item (Join-Path $managed 'Microsoft.Web.WebView2.Core.dll')     $wv -Force
Copy-Item (Join-Path $managed 'Microsoft.Web.WebView2.WinForms.dll') $wv -Force
Copy-Item (Join-Path $w 'runtimes\win-x64\native\WebView2Loader.dll') (Join-Path $wv 'x64') -Force
Copy-Item (Join-Path $w 'runtimes\win-x86\native\WebView2Loader.dll') (Join-Path $wv 'x86') -Force

Write-Host ''
Write-Host 'Done. MySql.Data.dll and the WebView2 files are in place.'
Write-Host 'Now open Nector.sln in Visual Studio, Build > Rebuild Solution, then press F5.'
