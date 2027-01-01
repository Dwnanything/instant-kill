$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$identityPath = Join-Path $PSScriptRoot "StoreIdentity.json"
$manifestTemplatePath = Join-Path $PSScriptRoot "AppxManifest.xml"
$outputRoot = Join-Path $repoRoot "artifacts/InstantKill-MSIX-x64-not-store-validated"
$stage = Join-Path $env:RUNNER_TEMP "InstantKill-MSIX-stage"
$unpacked = Join-Path $env:RUNNER_TEMP "InstantKill-MSIX-unpacked"

$identity = Get-Content -LiteralPath $identityPath -Raw | ConvertFrom-Json
if ($identity.identityName -notmatch '^[A-Za-z0-9][A-Za-z0-9.-]{0,49}$') {
    throw "StoreIdentity.json contains an invalid package identity name."
}
if ($identity.publisher -notmatch '^CN=.+$' -or [string]::IsNullOrWhiteSpace($identity.publisherDisplayName)) {
    throw "StoreIdentity.json must contain a publisher and publisher display name."
}
if ($identity.version -notmatch '^\d+\.\d+\.\d+\.\d+$') {
    throw "StoreIdentity.json version must contain four numeric parts (for example, 1.0.0.0)."
}
if ($identity.partnerCenterIdentityVerified -and
    ($identity.identityName -match 'TEMPORARY|PLACEHOLDER' -or
     $identity.publisher -match 'TEMPORARY|PLACEHOLDER' -or
     $identity.publisherDisplayName -match 'TEMPORARY|PLACEHOLDER')) {
    throw "Do not mark placeholder identity values as verified."
}

if (Test-Path -LiteralPath $stage) {
    Remove-Item -LiteralPath $stage -Recurse -Force
}
if (Test-Path -LiteralPath $unpacked) {
    Remove-Item -LiteralPath $unpacked -Recurse -Force
}
New-Item -ItemType Directory -Path $stage -Force | Out-Null
New-Item -ItemType Directory -Path $outputRoot -Force | Out-Null

$project = Join-Path $repoRoot "InstantKill.csproj"
& dotnet publish $project -c Release -r win-x64 --self-contained true `
    "-p:Platform=x64" "-p:Version=$($identity.version)" `
    "-p:AssemblyVersion=$($identity.version)" "-p:FileVersion=$($identity.version)" `
    "-p:DebugType=None" "-p:DebugSymbols=false" "-o" $stage
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

$manifest = [xml](Get-Content -LiteralPath $manifestTemplatePath -Raw)
$namespaces = [System.Xml.XmlNamespaceManager]::new($manifest.NameTable)
$namespaces.AddNamespace("appx", "http://schemas.microsoft.com/appx/manifest/foundation/windows10")
$identityNode = $manifest.SelectSingleNode("/appx:Package/appx:Identity", $namespaces)
$identityNode.SetAttribute("Name", [string]$identity.identityName)
$identityNode.SetAttribute("Publisher", [string]$identity.publisher)
$identityNode.SetAttribute("Version", [string]$identity.version)

$publisherNode = $manifest.SelectSingleNode("/appx:Package/appx:Properties/appx:PublisherDisplayName", $namespaces)
$publisherNode.InnerText = [string]$identity.publisherDisplayName
$manifest.Save((Join-Path $stage "AppxManifest.xml"))

$assetsSource = Join-Path $repoRoot "Assets"
$assetsTarget = Join-Path $stage "Assets"
New-Item -ItemType Directory -Path $assetsTarget -Force | Out-Null
Get-ChildItem -LiteralPath $assetsSource -Filter "*.png" | Copy-Item -Destination $assetsTarget

$makeAppxCandidates = Get-ChildItem -Path "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\MakeAppx.exe" -ErrorAction SilentlyContinue
$makeAppx = $makeAppxCandidates |
    Sort-Object { [version]$_.Directory.Parent.Name } -Descending |
    Select-Object -First 1
if (-not $makeAppx) {
    throw "MakeAppx.exe was not found in the installed Windows SDK."
}

$packagePath = Join-Path $outputRoot "InstantKill.msix"
& $makeAppx.FullName pack /d $stage /p $packagePath /o
if ($LASTEXITCODE -ne 0) {
    throw "MakeAppx failed to create the MSIX package with exit code $LASTEXITCODE."
}

& $makeAppx.FullName validate /p $packagePath
if ($LASTEXITCODE -ne 0) {
    throw "MakeAppx package validation failed with exit code $LASTEXITCODE."
}

& $makeAppx.FullName unpack /p $packagePath /d $unpacked /o
if ($LASTEXITCODE -ne 0) {
    throw "MakeAppx could not unpack the generated package for inspection."
}

$requiredFiles = @(
    "InstantKill.exe",
    "AppxManifest.xml",
    "Assets\StoreLogo.png",
    "Assets\Square44x44Logo.png",
    "Assets\Square71x71Logo.png",
    "Assets\Square150x150Logo.png",
    "Assets\Square310x310Logo.png",
    "Assets\Wide310x150Logo.png",
    "Assets\SplashScreen.png"
)
foreach ($relativePath in $requiredFiles) {
    if (-not (Test-Path -LiteralPath (Join-Path $unpacked $relativePath))) {
        throw "The MSIX package is missing required file: $relativePath"
    }
}

[xml]$packedManifest = Get-Content -LiteralPath (Join-Path $unpacked "AppxManifest.xml") -Raw
$packedNamespaces = [System.Xml.XmlNamespaceManager]::new($packedManifest.NameTable)
$packedNamespaces.AddNamespace("appx", "http://schemas.microsoft.com/appx/manifest/foundation/windows10")
$packedIdentity = $packedManifest.SelectSingleNode("/appx:Package/appx:Identity", $packedNamespaces)
if ($packedIdentity.GetAttribute("ProcessorArchitecture") -ne "x64" -or
    $packedIdentity.GetAttribute("Name") -ne $identity.identityName -or
    $packedIdentity.GetAttribute("Publisher") -ne $identity.publisher -or
    $packedIdentity.GetAttribute("Version") -ne $identity.version) {
    throw "The packaged manifest identity does not match the configured x64 package identity."
}

$containsPlaceholder = $identity.identityName -match 'TEMPORARY|PLACEHOLDER' -or
    $identity.publisher -match 'TEMPORARY|PLACEHOLDER' -or
    $identity.publisherDisplayName -match 'TEMPORARY|PLACEHOLDER'
$status = if ($containsPlaceholder) {
    "NOT STORE READY: placeholder Partner Center identity values are in use. Replace them in packaging/StoreIdentity.json and verify them against Partner Center before submission."
} elseif (-not $identity.partnerCenterIdentityVerified) {
    "NOT STORE READY: the package identity has not been marked as verified against Partner Center. Verify the values in packaging/StoreIdentity.json before submission."
} else {
    "NOT STORE VALIDATED: MakeAppx package validation passed. Complete Microsoft Partner Center submission and certification before describing this package as Store-ready."
}
Set-Content -LiteralPath (Join-Path $outputRoot "STORE-SUBMISSION-STATUS.txt") -Value $status -Encoding utf8

Write-Host "MSIX package created and structurally validated: $packagePath"
Write-Host "Package identity verified against Partner Center: $($identity.partnerCenterIdentityVerified)"
Write-Host "This artifact is not Microsoft Store-ready until its real identity is verified and it passes Partner Center certification."
