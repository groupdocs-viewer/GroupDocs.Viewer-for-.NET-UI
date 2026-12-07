# Taken from psake https://github.com/psake/psake

<#
.SYNOPSIS
  This is a helper function that runs a scriptblock and checks the PS variable $lastexitcode
  to see if an error occured. If an error is detected then an exception is thrown.
  This function allows you to run command-line programs without having to
  explicitly check the $lastexitcode variable.
.EXAMPLE
  exec { svn info $repository_trunk } "Error executing SVN. Please verify SVN command-line client is installed"
#>
function Exec {
    [CmdletBinding()]
    param(
        [Parameter(Position = 0, Mandatory = 1)][scriptblock]$cmd,
        [Parameter(Position = 1, Mandatory = 0)][string]$errorMessage = ($msgs.error_bad_command -f $cmd)
    )
    & $cmd
    if ($lastexitcode -ne 0) {
        throw ("Exec: " + $errorMessage)
    }
}

if (Test-Path .\artifacts) { Remove-Item .\artifacts -Force -Recurse }

exec { & dotnet restore }

$suffix = $NULL
switch -Exact ($env:BUILD_TYPE)
{
    "PROD"
    {
        $suffix = "prod"; Break
    }
    Default {
        $suffix = "local"; Break
    }
}

$commitHash = $(git rev-parse --short HEAD)
$buildSuffix = @{ $true = "$($suffix)-$($commitHash)"; $false = "$($commitHash)" }[$suffix -ne ""]

echo "build: Build version suffix is $buildSuffix"

exec { & dotnet build GroupDocs.Viewer.UI.sln -c Release --version-suffix=$buildSuffix -v q /nologo }
exec { & dotnet pack .\src\GroupDocs.Viewer.UI\GroupDocs.Viewer.UI.csproj -c Release -o .\build_out --include-symbols -p:SymbolPackageFormat=snupkg --no-build }
exec { & dotnet pack .\src\GroupDocs.Viewer.UI.Api\GroupDocs.Viewer.UI.Api.csproj -c Release -o .\build_out --include-symbols -p:SymbolPackageFormat=snupkg --no-build }
exec { & dotnet pack .\src\GroupDocs.Viewer.UI.Core\GroupDocs.Viewer.UI.Core.csproj -c Release -o .\build_out --include-symbols -p:SymbolPackageFormat=snupkg --no-build }
exec { & dotnet pack .\src\GroupDocs.Viewer.UI.SelfHost.Api\GroupDocs.Viewer.UI.SelfHost.Api.csproj -c Release -o .\build_out --include-symbols -p:SymbolPackageFormat=snupkg --no-build }
exec { & dotnet pack .\src\GroupDocs.Viewer.UI.Cloud.Api\GroupDocs.Viewer.UI.Cloud.Api.csproj -c Release -o .\build_out --include-symbols -p:SymbolPackageFormat=snupkg --no-build }
exec { & dotnet pack .\src\GroupDocs.Viewer.UI.Api.Local.Cache\GroupDocs.Viewer.UI.Api.Local.Cache.csproj -c Release -o .\build_out --include-symbols -p:SymbolPackageFormat=snupkg --no-build }
exec { & dotnet pack .\src\GroupDocs.Viewer.UI.Api.InMemory.Cache\GroupDocs.Viewer.UI.Api.InMemory.Cache.csproj -c Release -o .\build_out --include-symbols -p:SymbolPackageFormat=snupkg --no-build }
exec { & dotnet pack .\src\GroupDocs.Viewer.UI.Api.Cloud.Storage\GroupDocs.Viewer.UI.Api.Cloud.Storage.csproj -c Release -o .\build_out --include-symbols -p:SymbolPackageFormat=snupkg --no-build }
exec { & dotnet pack .\src\GroupDocs.Viewer.UI.Api.Local.Storage\GroupDocs.Viewer.UI.Api.Local.Storage.csproj -c Release -o .\build_out --include-symbols -p:SymbolPackageFormat=snupkg --no-build }
exec { & dotnet pack .\src\GroupDocs.Viewer.UI.Api.AzureBlob.Storage\GroupDocs.Viewer.UI.Api.AzureBlob.Storage.csproj -c Release -o .\build_out --include-symbols -p:SymbolPackageFormat=snupkg --no-build }
exec { & dotnet pack .\src\GroupDocs.Viewer.UI.Api.AwsS3.Storage\GroupDocs.Viewer.UI.Api.AwsS3.Storage.csproj -c Release -o .\build_out --include-symbols -p:SymbolPackageFormat=snupkg --no-build }
exec { & dotnet pack .\src\GroupDocs.Viewer.UI.Api.Distributed.Cache\GroupDocs.Viewer.UI.Api.Distributed.Cache.csproj -c Release -o .\build_out --include-symbols -p:SymbolPackageFormat=snupkg --no-build }

# The packages that also run on ASP.NET (System.Web) must contain their .NET Framework build, which needs
# EnableNetFramework, true by default on Windows. The UI package also adds its handler to web.config.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$netFrameworkPackages = [ordered]@{
    'GroupDocs.Viewer.UI'                   = @('lib/net462/GroupDocs.Viewer.UI.dll', 'content/web.config.install.xdt', 'content/web.config.uninstall.xdt')
    'GroupDocs.Viewer.UI.Api'               = @('lib/net462/GroupDocs.Viewer.UI.Api.dll')
    'GroupDocs.Viewer.UI.Core'              = @('lib/net462/GroupDocs.Viewer.UI.Core.dll')
    'GroupDocs.Viewer.UI.SelfHost.Api'      = @('lib/net462/GroupDocs.Viewer.UI.SelfHost.Api.dll')
    'GroupDocs.Viewer.UI.Api.Local.Storage' = @('lib/net462/GroupDocs.Viewer.UI.Api.Local.Storage.dll')
    'GroupDocs.Viewer.UI.Api.Local.Cache'   = @('lib/net462/GroupDocs.Viewer.UI.Api.Local.Cache.dll')
}
foreach ($id in $netFrameworkPackages.Keys) {
    # The package of this build: build_out can also hold packages of earlier versions
    $package = Get-ChildItem .\build_out -Filter "$id.*.nupkg" |
        Where-Object { $_.Name -match "^$([regex]::Escape($id))\.\d+\.\d+\.\d+.*\.nupkg$" } |
        Sort-Object LastWriteTime -Descending |
        Select-Object -First 1
    if (-not $package) { throw "build: build_out has no $id package" }

    $zip = [System.IO.Compression.ZipFile]::OpenRead($package.FullName)
    try { $entries = @($zip.Entries | ForEach-Object { $_.FullName }) } finally { $zip.Dispose() }
    foreach ($expected in $netFrameworkPackages[$id]) {
        if ($entries -notcontains $expected) {
            $hint = @{ $true = " The .NET Framework target is built when EnableNetFramework is true, the default on Windows."; $false = "" }[$expected -like 'lib/net462/*']
            throw "build: $($package.Name) has no $expected.$hint"
        }
    }
}

echo "build: the packages for ASP.NET (System.Web) contain their .NET Framework build"
