param(
    [string]$Output = (Join-Path $PSScriptRoot 'build'),
    [switch]$Tests
)
$ErrorActionPreference = 'Stop'
$sdk = @(& dotnet --list-sdks | Where-Object { $_ -match '^\d+\.\d+\.\d+ \[.+\]$' } |
    Sort-Object { [version]($_.Split(' ')[0]) })[-1]
if (-not ($sdk -match '^(\S+) \[(.+)\]$')) { throw 'A .NET SDK is required to build the launcher.' }
$compiler = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
$ref = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
if (-not (Test-Path -LiteralPath "$ref\PresentationFramework.dll")) {
    throw 'Install the .NET Framework 4.8 targeting pack.'
}
$Output = [IO.Path]::GetFullPath($Output)
[void][IO.Directory]::CreateDirectory($Output)
$common = @('/nologo','/nostdlib+','/noconfig','/deterministic+','/optimize+','/debug-',
    '/platform:x64','/langversion:7.3','/codepage:65001','/warnaserror+',
    '/resource:Window.xaml,Window.xaml','/resource:Strings.xml,Strings.xml','/resource:Lucide.xaml,Lucide.xaml',
    '/resource:Lucide.LICENSE,Lucide.LICENSE')
foreach ($lib in 'mscorlib','System','System.Core','System.Xml','System.Xml.Linq','System.Xaml',
                 'System.IO.Compression','WindowsBase','PresentationCore','PresentationFramework') {
    $common += "/reference:$ref\$lib.dll"
}
Push-Location $PSScriptRoot
try {
    $exe = Join-Path $Output 'EstudioCases-R93.exe'
    $icon = Join-Path $Output 'app.ico'
    & powershell.exe -STA -NoProfile -ExecutionPolicy Bypass -File .\MakeIcon.ps1 -OutputPath $icon
    if ($LASTEXITCODE) { throw 'Icon compilation failed.' }
    & dotnet $compiler @common /target:winexe "/out:$exe" /win32manifest:app.manifest "/win32icon:$icon" App.cs Kit.cs
    if ($LASTEXITCODE) { throw 'Launcher compilation failed.' }
    if ($Tests) {
        & dotnet $compiler @common /target:exe "/out:$Output\LauncherTests.exe" '/main:EstudioCases.Tests' App.cs Kit.cs Tests.cs
        if ($LASTEXITCODE) { throw 'Test compilation failed.' }
        & "$Output\LauncherTests.exe"
        if ($LASTEXITCODE) { throw 'Launcher tests failed.' }
    }
    Get-FileHash -LiteralPath $exe -Algorithm SHA256
} finally {
    Pop-Location
}
