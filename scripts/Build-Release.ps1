#requires -Version 7.3

[CmdletBinding()]
param(
    [string]$Tag,
    [Parameter(Mandatory)]
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$root = Split-Path -Parent $PSScriptRoot
$OutputDirectory = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)

# 手动试包可沿用项目版本 / Manual builds can use the project version.
if (!$Tag) {
    $project = [xml](Get-Content -LiteralPath "$root/VoidsWeb/VoidsWeb.csproj" -Raw)
    $Tag = $project.Project.PropertyGroup.InformationalVersion
}

# 先校验标签，再将其用于文件名和构建参数 / Validate the tag before using it in paths or build arguments.
if ($Tag -cnotmatch '\Av?(?<version>(?<number>[0-9]+\.[0-9]+\.[0-9]+)(?:[a-zA-Z]|-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?)\z') {
    throw "版本标签格式错误 / Invalid version tag. Expected 1.6.0a, v1.6.0 or 1.6.0-rc.1."
}

$version = $Matches.version
$number = $Matches.number
$properties = @(
    "-p:Version=$number"
    "-p:AssemblyVersion=$number.0"
    "-p:FileVersion=$number.0"
    "-p:InformationalVersion=$version"
    '-p:ContinuousIntegrationBuild=true'
)

if ((Test-Path -LiteralPath $OutputDirectory) -and (Get-ChildItem -LiteralPath $OutputDirectory -Force)) {
    throw "输出目录非空 / Output directory is not empty: $OutputDirectory"
}

dotnet build "$root/Voids.sln" -c Release @properties
dotnet run --project "$root/VoidsConsole" -c Release --no-build

foreach ($name in 'VoidsApplication', 'VoidsWeb') {
    $folder = Join-Path $OutputDirectory $name
    dotnet publish "$root/$name" -c Release -r win-x64 --no-self-contained -o $folder @properties
    Copy-Item -LiteralPath "$root/LICENSE" -Destination $folder

    $required = @("$name.deps.json", "$name.runtimeconfig.json", 'LICENSE')
    if ($name -eq 'VoidsWeb') {
        $required += 'wwwroot/index.html', 'wwwroot/20947.png'
        # 只更新发布目录里的版本行 / Update only the published README.
        $readme = Join-Path $folder 'README.md'
        $text = Get-Content -LiteralPath $readme -Raw
        $line = "**版本 / Version：$version**"
        $text = $text -replace '(?m)^\*\*版本 / Version：[^*\r\n]+\*\*', $line
        if (!$text.Contains($line)) {
            throw '未找到 Web 说明中的版本行 / Missing version line in the Web README.'
        }
        Set-Content -LiteralPath $readme -Value $text -Encoding utf8 -NoNewline
    }

    foreach ($file in $required) {
        if (!(Test-Path -LiteralPath (Join-Path $folder $file) -PathType Leaf)) {
            throw "缺少发布文件 / Missing release file: $file"
        }
    }

    foreach ($file in "$name.exe", "$name.dll", 'VoidsLibrary.dll') {
        $info = (Get-Item -LiteralPath (Join-Path $folder $file)).VersionInfo
        if ($info.ProductVersion -cne $version -or $info.FileVersion -cne "$number.0") {
            throw "版本不一致 / Version mismatch: $file"
        }
    }

    $zip = Join-Path $OutputDirectory "$($name)_$($version)_win-x64.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($folder, $zip)
    Get-FileHash -LiteralPath $zip -Algorithm SHA256 | Format-List Hash, Path
}

if ($env:GITHUB_OUTPUT) {
    "version=$version" >> $env:GITHUB_OUTPUT
}
