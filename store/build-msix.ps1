<#
  Builds Cadence as an MSIX package for the Microsoft Store.

  Get the three identity values from Partner Center:
    your app -> Product management -> Product identity
      Package/Identity/Name             -> -IdentityName
      Package/Identity/Publisher        -> -Publisher
      Package/Properties/PublisherDisplayName -> -PublisherDisplayName

  Example:
    .\store\build-msix.ps1 -IdentityName "12345Deepanshu.Cadence" -Publisher "CN=1A2B3C4D-..." -PublisherDisplayName "Deepanshu"

  The Store signs the package itself, so the .msix this makes is uploaded unsigned.
#>
param(
    [string]$IdentityName = "Neatify.CadenceTyping",
    [string]$Publisher = "CN=0C1018BB-E249-46EA-9701-106558A4FC5B",
    [string]$PublisherDisplayName = "Neatify",
    [string]$DisplayName = "Cadence Typing",
    [string]$Version = "1.1.0.0",
    [string]$Out = "dist\store"
)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot
Set-Location $root
if (-not [IO.Path]::IsPathRooted($Out)) { $Out = Join-Path $root $Out }

$makeappx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\makeappx.exe" | Sort-Object FullName -Descending | Select-Object -First 1
if (-not $makeappx) { throw "makeappx.exe not found. Install the Windows SDK (winget install Microsoft.WindowsSDK.10.0.26100)." }

$layout = Join-Path $Out "layout"
if (Test-Path $layout) { Remove-Item $layout -Recurse -Force }
New-Item -ItemType Directory -Force $layout | Out-Null

Write-Host "Publishing Cadence (self-contained, x64)..."
dotnet publish Cadence.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -p:DebugType=none -o $layout -nologo -v q
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

Copy-Item "store\Assets" (Join-Path $layout "Assets") -Recurse -Force

$manifest = Get-Content "store\AppxManifest.template.xml" -Raw
$manifest = $manifest.Replace('$IDENTITY_NAME$', $IdentityName).Replace('$PUBLISHER$', $Publisher).Replace('$PUBLISHER_DISPLAY_NAME$', $PublisherDisplayName).Replace('$DISPLAY_NAME$', $DisplayName).Replace('$VERSION$', $Version)
[IO.File]::WriteAllText((Join-Path $layout "AppxManifest.xml"), $manifest, (New-Object Text.UTF8Encoding $false))

# resource index, so Windows picks the right logo size (scale-100/200, targetsize-16 to 256)
$makepri = Join-Path (Split-Path $makeappx.FullName) "makepri.exe"
$priConfig = Join-Path $Out "priconfig.xml"
& $makepri createconfig /cf $priConfig /dq en-US /o | Out-Null
# index only the logos (the .NET language folders in the layout would confuse makepri)
$priRoot = Join-Path $Out "pri"
if (Test-Path $priRoot) { Remove-Item $priRoot -Recurse -Force }
New-Item -ItemType Directory -Force $priRoot | Out-Null
Copy-Item "store\Assets" (Join-Path $priRoot "Assets") -Recurse
Copy-Item (Join-Path $layout "AppxManifest.xml") $priRoot
& $makepri new /pr $priRoot /cf $priConfig /mn (Join-Path $priRoot "AppxManifest.xml") /of (Join-Path $layout "resources.pri") /o
if ($LASTEXITCODE -ne 0) { throw "makepri failed" }

$msix = Join-Path $Out "Cadence_$($Version)_x64.msix"
& $makeappx.FullName pack /d $layout /p $msix /o
if ($LASTEXITCODE -ne 0) { throw "makeappx failed" }
Write-Host "`nBuilt $msix"
