param([Parameter(Mandatory=$true)][string]$Root)
$ErrorActionPreference = 'Stop'
$Root = (Resolve-Path -LiteralPath $Root).Path
[string]$area = Join-Path $PSScriptRoot ('isolated-' + [guid]::NewGuid().ToString('N'))
$dir = Join-Path $area 'R94'
$null = [IO.Directory]::CreateDirectory($dir)
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $Root 'EstudioCases-R94.exe'))
$type = $assembly.GetType('EstudioCases.Kit', $true)
$token = [Threading.CancellationToken]::None
function Member([string]$name,[string]$as) {
    if (!$as) { $as = $name }
    [IO.File]::Copy((Join-Path $Root "R94/$name"),(Join-Path $dir $as),$true)
}
function Reject([bool]$test,[string]$expected,[string]$label) {
    $kit = $type.GetConstructor([type[]]@([string],[bool])).Invoke([object[]]@($area,$test))
    [string]$target = Join-Path $area 'test.pkg'
    $reason = ''
    try {
        $type.GetMethod('Generate').Invoke($kit,[object[]]@($null,$target,$null,$token))
    } catch {
        $cause = $_.Exception.GetBaseException()
        if ($cause.GetType().Name -ne 'KitError') { throw }
        $reason = $cause.GetType().GetField('Key',[Reflection.BindingFlags]'Instance,NonPublic').GetValue($cause)
    }
    if ($expected -ne $reason -or (Test-Path -LiteralPath $target)) { throw "$label failed: $reason" }
    Write-Output "OK $label"
}
try {
    Member 'R94.recursos'
    Member 'Generar-ACGC-R94.exe'
    Reject $true 'badHen' 'no cross-profile fallback'
    $cfw = $type.GetConstructor([type[]]@([string],[bool])).Invoke([object[]]@($area,$false))
    if ($type.GetMethod('Artwork').Invoke($cfw,@()).Length -ne 2) { throw 'CFW requires HEN files' }
    Write-Output 'OK CFW standalone resources'
    Member 'Generar-R94-HEN.exe'
    Reject $true 'badHen' 'missing profile data'
    Member 'R94-HEN.recursos'
    $file = [IO.File]::Open((Join-Path $dir 'R94-HEN.recursos'),'Open','ReadWrite','None')
    try {
        $first = $file.ReadByte()
        $file.Position = 0
        $file.WriteByte($first -bxor 1)
    } finally { $file.Dispose() }
    Reject $true 'badHen' 'damaged copy with original file size'
    Member 'R94-HEN.recursos'
    Member 'Generar-R94-HEN.exe' 'Generar-ACGC-R94.exe'
    Reject $false 'badKit' 'wrong CFW engine'
    Member 'Generar-ACGC-R94.exe' 'Generar-R94-HEN.exe'
    Reject $true 'badHen' 'wrong HEN engine'
} finally {
    $resolved = (Resolve-Path -LiteralPath $area).Path
    if ([IO.Path]::GetDirectoryName($resolved) -eq $PSScriptRoot -and
        [IO.Path]::GetFileName($resolved) -match '^isolated-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
