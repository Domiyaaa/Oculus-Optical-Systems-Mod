param(
    [string]$GameDir = "D:\SteamLibrary\steamapps\common\Nuclear Option",
    [string]$UnityPath = "C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe",
    [string]$Configuration = "Release",
    [ValidateSet("D3D11", "Vulkan")]
    [string]$GraphicsApi = "D3D11",
    [switch]$SkipShader,
    [switch]$Install
)

$ErrorActionPreference = "Stop"

$workspace = Split-Path $PSScriptRoot -Parent
$shaderProject = Join-Path $workspace "SeeThroughAirframeShader"
$isVulkan = $GraphicsApi -eq "Vulkan"
if ($isVulkan) {
    $shaderFolder = "Build-Vulkan"
    $shaderMethod = "BuildSeeThroughAirframeBundle.BuildVulkan"
    $shaderLogName = "build-shader-vulkan.log"
    $packageVersion = "OculusOpticalSystem.01"
    $packageName = "OculusOpticalSystem.01-Vulkan"
} else {
    $shaderFolder = "Build"
    $shaderMethod = "BuildSeeThroughAirframeBundle.BuildD3D11"
    $shaderLogName = "build-shader.log"
    $packageVersion = "OculusOpticalSystem.01"
    $packageName = "OculusOpticalSystem.01"
}
$shaderBundle = Join-Path $shaderProject "$shaderFolder\seethroughairframe"
$shaderLog = Join-Path $shaderProject $shaderLogName
$project = Join-Path $PSScriptRoot "SeeThroughAirframe.csproj"
$brassMonoLicense = Join-Path $shaderProject "Assets\SeeThroughAirframe\Fonts\LICENSE.txt"
$barlowLicense = Join-Path $shaderProject "Assets\SeeThroughAirframe\Fonts\OFL-Barlow.txt"
$distRoot = Join-Path $workspace "dist"
$packageDir = Join-Path $distRoot $packageName
$pluginDir = Join-Path $packageDir "BepInEx\plugins\HMDFLIROverlay"
$zipPath = Join-Path $distRoot ($packageName + ".zip")

function Find-MSBuild {
    $vswhere = "C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $install = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -property installationPath
        if ($install) {
            $candidate = Join-Path $install "MSBuild\Current\Bin\MSBuild.exe"
            if (Test-Path $candidate) { return $candidate }
        }
    }

    $fallback = "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
    if (Test-Path $fallback) { return $fallback }

    throw "MSBuild.exe was not found. Install Visual Studio 2022 with the .NET desktop workload."
}

if (-not $SkipShader) {
    if (-not (Test-Path $UnityPath)) {
        throw "Unity was not found at $UnityPath. Pass -UnityPath or use -SkipShader with an existing bundle."
    }

    Write-Host "Building $GraphicsApi shader bundle..."
    $env:UNITY_SHADER_COMPILER_TASK_TIMEOUT_MINUTES = "45"
    $unityProcess = Start-Process -FilePath $UnityPath -Wait -PassThru -ArgumentList @(
        "-batchmode",
        "-quit",
        "-projectPath", "`"$shaderProject`"",
        "-executeMethod", $shaderMethod,
        "-logFile", "`"$shaderLog`""
    )

    if ($unityProcess.ExitCode -ne 0) {
        throw "Shader bundle build failed with exit code $($unityProcess.ExitCode). Check $shaderLog."
    }

    if (-not (Test-Path $shaderBundle)) {
        throw "Shader bundle build did not produce $shaderBundle. Check $shaderLog."
    }
}

if (-not (Test-Path $shaderBundle)) {
    throw "Shader bundle not found at $shaderBundle. Run without -SkipShader first."
}

$msbuild = Find-MSBuild
Write-Host "Building plugin with $msbuild ..."
$outputFolder = if ($isVulkan) {
    "bin\$Configuration-Vulkan"
} else {
    "bin\$Configuration-D3D11"
}
$msbuildArgs = @(
    $project,
    "/t:Rebuild",
    "/p:Configuration=$Configuration",
    "/p:GameDir=$GameDir",
    "/p:OutputPath=$outputFolder\",
    "/v:minimal",
    "/nologo"
)
if ($isVulkan) {
    $msbuildArgs += "/p:DefineConstants=STA_VULKAN"
}
& $msbuild @msbuildArgs
if ($LASTEXITCODE -ne 0) {
    throw "Plugin build failed with exit code $LASTEXITCODE."
}

$pluginDll = Join-Path $PSScriptRoot "$outputFolder\HMDFLIROverlay.dll"
if (-not (Test-Path $pluginDll)) {
    throw "Plugin DLL not found at $pluginDll."
}

if (Test-Path $packageDir) {
    Remove-Item $packageDir -Recurse -Force
}

New-Item -ItemType Directory -Force -Path $pluginDir | Out-Null
Copy-Item $pluginDll (Join-Path $pluginDir "HMDFLIROverlay.dll") -Force
Copy-Item $shaderBundle (Join-Path $pluginDir "hmdfliroverlay.bundle") -Force
Copy-Item (Join-Path $PSScriptRoot "FONT-LICENSE.txt") (Join-Path $pluginDir "FONT-LICENSE.txt") -Force
if (-not (Test-Path $brassMonoLicense)) {
    throw "Brass Mono license not found at $brassMonoLicense."
}
Copy-Item $brassMonoLicense (Join-Path $pluginDir "BRASS-MONO-LICENSE.txt") -Force
if (-not (Test-Path $barlowLicense)) {
    throw "Barlow license not found at $barlowLicense."
}
Copy-Item $barlowLicense (Join-Path $pluginDir "BARLOW-LICENSE.txt") -Force

$readme = Get-Content (Join-Path $PSScriptRoot "README.md") -Raw -Encoding UTF8
$readme = $readme -replace '\*\*Version:\*\* [^\r\n]*', '**Version:** OculusOpticalSystem.01  '
if ($isVulkan) {
    $readme = $readme -replace '\*\*Version:\*\* [^\r\n]*', '**Version:** OculusOpticalSystem.01 Vulkan  '
    $readme = $readme -replace '# OculusOpticalSystem\.01[^\r\n]*\r?\n', "# OculusOpticalSystem.01 Vulkan - HMD FLIR Overlay`r`n`r`n> Feature-parity Vulkan build of OculusOpticalSystem.01 with a performance-first profile and adaptive 30/15 Hz feed throttle. The DX11 line is also OculusOpticalSystem.01.`r`n`r`n"
}
Set-Content (Join-Path $packageDir "README.md") $readme -NoNewline -Encoding UTF8

if ($Install) {
    $installDir = Join-Path $GameDir "BepInEx\plugins\HMDFLIROverlay"
    New-Item -ItemType Directory -Force -Path $installDir | Out-Null
    Copy-Item (Join-Path $pluginDir "HMDFLIROverlay.dll") $installDir -Force
    Copy-Item (Join-Path $pluginDir "hmdfliroverlay.bundle") $installDir -Force
    Copy-Item (Join-Path $pluginDir "FONT-LICENSE.txt") $installDir -Force
    Copy-Item (Join-Path $pluginDir "BRASS-MONO-LICENSE.txt") $installDir -Force
    Copy-Item (Join-Path $pluginDir "BARLOW-LICENSE.txt") $installDir -Force
    Write-Host "Installed $packageName to $installDir"
}

function New-NormalizedZip {
    param(
        [string]$SourceDirectory,
        [string]$DestinationPath
    )

    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem

    if (Test-Path $DestinationPath) {
        Remove-Item $DestinationPath -Force
    }

    $basePath = (Resolve-Path -LiteralPath $SourceDirectory).Path
    $basePath = $basePath.TrimEnd([char[]]@('\', '/'))

    $archive = [System.IO.Compression.ZipFile]::Open(
        $DestinationPath,
        [System.IO.Compression.ZipArchiveMode]::Create)

    try {
        $files = Get-ChildItem -LiteralPath $basePath -Recurse -File |
            Sort-Object FullName

        foreach ($file in $files) {
            $relative = $file.FullName.Substring($basePath.Length)
            $relative = $relative.TrimStart([char[]]@('\', '/'))
            $entryName = $relative.Replace('\', '/')

            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $archive,
                $file.FullName,
                $entryName,
                [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    }
    finally {
        $archive.Dispose()
    }
}

New-NormalizedZip -SourceDirectory $packageDir -DestinationPath $zipPath

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
try {
    $bad = @($zip.Entries | Where-Object {
        $_.FullName.Contains('\') -or
        $_.FullName.EndsWith('/') -or
        ($_.Length -eq 0 -and $_.Name -eq '')
    })

    if ($bad.Count -gt 0) {
        throw "Zip contains non-portable entries: " +
            (($bad | ForEach-Object { $_.FullName }) -join ', ')
    }

    Write-Host "Zip entries:"
    $zip.Entries | ForEach-Object {
        Write-Host ("  " + $_.FullName)
    }
}
finally {
    $zip.Dispose()
}

Write-Host ""
Write-Host "Package: $zipPath"
Write-Host "Folder:  $packageDir"

$sumNames = @(
    "$packageVersion.zip",
    "$packageVersion-Vulkan.zip"
)
$sumLines = @()
foreach ($sumName in $sumNames) {
    $sumPath = Join-Path $distRoot $sumName
    if (Test-Path $sumPath) {
        $sumHash = (Get-FileHash $sumPath -Algorithm SHA256).Hash
        $sumLines += "$sumHash  $sumName"
    }
}
if ($sumLines.Count -gt 0) {
    $sumFile = Join-Path $distRoot "SHA256SUMS-$packageVersion.txt"
    Set-Content $sumFile $sumLines -Encoding ASCII
    Write-Host "Checksums: $sumFile"
}
