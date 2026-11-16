param(
    [string]$GameDir = "D:\SteamLibrary\steamapps\common\Nuclear Option",
    [string]$UnityPath = "C:\Program Files\Unity\Hub\Editor\2022.3.62f2\Editor\Unity.exe",
    [string]$Configuration = "Release",
    [ValidateSet("D3D11", "Vulkan")]
    [string]$GraphicsApi = "D3D11",
    [switch]$SkipShader,
    [switch]$Install
)

$ErrorActionPreference = "Stop"

$sourceRoot = Split-Path $PSScriptRoot -Parent
$repoRoot = Split-Path $sourceRoot -Parent
$shaderProject = Join-Path $sourceRoot "SeeThroughAirframeShader"
$isVulkan = $GraphicsApi -eq "Vulkan"
$packageVersion = "4.9.11"

if ($isVulkan) {
    $shaderFolder = "Build-Vulkan"
    $shaderMethod = "BuildSeeThroughAirframeBundle.BuildVulkan"
    $shaderLogName = "build-shader-vulkan.log"
    $packageName = "SeeThroughAirframe-Vulkan-$packageVersion"
} else {
    $shaderFolder = "Build"
    $shaderMethod = "BuildSeeThroughAirframeBundle.BuildD3D11"
    $shaderLogName = "build-shader.log"
    $packageName = "SeeThroughAirframe-$packageVersion"
}

$shaderBundle = Join-Path $shaderProject "$shaderFolder\seethroughairframe"
$shaderLog = Join-Path $shaderProject $shaderLogName
$project = Join-Path $PSScriptRoot "SeeThroughAirframe.csproj"
$distRoot = Join-Path $repoRoot "dist"
$packageDir = Join-Path $distRoot $packageName
$pluginDir = Join-Path $packageDir "BepInEx\plugins\SeeThroughAirframe"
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
$defineConstants = @()
if ($isVulkan) {
    $defineConstants += "STA_VULKAN"
}
if ($defineConstants.Count -gt 0) {
    $msbuildArgs += "/p:DefineConstants=$($defineConstants -join ';')"
}
& $msbuild @msbuildArgs
if ($LASTEXITCODE -ne 0) {
    throw "Plugin build failed with exit code $LASTEXITCODE."
}

$pluginDll = Join-Path $PSScriptRoot "$outputFolder\SeeThroughAirframe.dll"
if (-not (Test-Path $pluginDll)) {
    throw "Plugin DLL not found at $pluginDll."
}

if (Test-Path $packageDir) {
    Remove-Item $packageDir -Recurse -Force
}

New-Item -ItemType Directory -Force -Path $pluginDir | Out-Null
Copy-Item $pluginDll (Join-Path $pluginDir "SeeThroughAirframe.dll") -Force
Copy-Item $shaderBundle (Join-Path $pluginDir "seethroughairframe.bundle") -Force
Copy-Item (Join-Path $PSScriptRoot "gimbal-font-atlas.png") (Join-Path $pluginDir "gimbal-font-atlas.png") -Force
Copy-Item (Join-Path $PSScriptRoot "pod-font-atlas.png") (Join-Path $pluginDir "pod-font-atlas.png") -Force
Copy-Item (Join-Path $PSScriptRoot "FONT-LICENSE.txt") (Join-Path $pluginDir "FONT-LICENSE.txt") -Force

$readme = Get-Content (Join-Path $PSScriptRoot "README.md") -Raw -Encoding UTF8
if ($isVulkan) {
    $readme = $readme -replace '\*\*Version:\*\* [^\r\n]*', "**Version:** $packageVersion Vulkan"
    $readme = $readme -replace '# See-Through Airframe\r?\n', "# See-Through Airframe - Vulkan $packageVersion`r`n`r`n> Feature-parity Vulkan build of $packageVersion with AR Canopy and a performance-first profile and adaptive 30/15 Hz feed throttle. The DX11 line is also $packageVersion.`r`n`r`n"
} else {
    $readme = $readme -replace '\*\*Version:\*\* [^\r\n]*', "**Version:** $packageVersion"
}
Set-Content (Join-Path $packageDir "README.md") $readme -NoNewline -Encoding UTF8

if ($Install) {
    $installDir = Join-Path $GameDir "BepInEx\plugins\SeeThroughAirframe"
    New-Item -ItemType Directory -Force -Path $installDir | Out-Null
    $obsoleteCanopyGrids = Join-Path $installDir "CanopyGrids"
    if (Test-Path $obsoleteCanopyGrids) {
        Remove-Item $obsoleteCanopyGrids -Recurse -Force
        Write-Host "Removed obsolete CanopyGrids folder."
    }
    Copy-Item (Join-Path $pluginDir "SeeThroughAirframe.dll") $installDir -Force
    Copy-Item (Join-Path $pluginDir "seethroughairframe.bundle") $installDir -Force
    Copy-Item (Join-Path $pluginDir "gimbal-font-atlas.png") $installDir -Force
    Copy-Item (Join-Path $pluginDir "pod-font-atlas.png") $installDir -Force
    Copy-Item (Join-Path $pluginDir "FONT-LICENSE.txt") $installDir -Force
    Write-Host "Installed $packageName to $installDir"
}

if (Test-Path $zipPath) {
    Remove-Item $zipPath -Force
}

Compress-Archive -Path (Join-Path $packageDir "*") -DestinationPath $zipPath -Force

Write-Host ""
Write-Host "Package: $zipPath"
Write-Host "Folder:  $packageDir"
