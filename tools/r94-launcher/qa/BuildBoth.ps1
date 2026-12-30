param(
    [Parameter(Mandatory=$true)][string]$Root,
    [Parameter(Mandatory=$true)][string]$USA,
    [Parameter(Mandatory=$true)][string]$PAL
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework
Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName WindowsBase
$Root = (Resolve-Path -LiteralPath $Root).Path
$exe = Join-Path $Root 'EstudioCases-R94.exe'
$flags = [Reflection.BindingFlags]'Public, NonPublic, Instance'
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$type = $assembly.GetType('EstudioCases.App', $true)
$application = [Windows.Application]::new()
$application.ShutdownMode = 'OnExplicitShutdown'
$dispatcher = $application.Dispatcher
[Threading.SynchronizationContext]::SetSynchronizationContext(
    [Windows.Threading.DispatcherSynchronizationContext]::new($dispatcher))
$ui = [Activator]::CreateInstance($type,$flags,$null,[object[]]@($Root,'es-ES'),$null)
$window = $type.GetField('Window',$flags).GetValue($ui)
function Item([string]$id) { $window.FindName($id) }
function Ensure([bool]$yes,[string]$description) {
    if (!$yes) { throw "$description : $((Item Status).Text) $((Item Error).Text)" }
    Write-Output "OK $description"
}
function CallGui([string]$method,[string[]]$paths = $null) {
    $methodArgs = @()
    if ($paths) { $methodArgs = ,$paths }
    $task = $type.GetMethod($method,$flags).Invoke($ui,$methodArgs)
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $previous = ''
    while (!$task.IsCompleted) {
        $frame = [Windows.Threading.DispatcherFrame]::new()
        $null = $dispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Background,
            [Action]{ $frame.Continue = $false })
        [Windows.Threading.Dispatcher]::PushFrame($frame)
        $status = (Item Status).Text
        if ($previous -ne $status) { Write-Output $status; $previous = $status }
        if ($clock.Elapsed.TotalMinutes -gt 20) {
            $type.GetField('cancellation',$flags).GetValue($ui).Cancel()
            throw "Timed out: $method"
        }
        Start-Sleep -Milliseconds 40
    }
    $null = $task.GetAwaiter().GetResult()
    if ((Item Error).Text) { throw "$method : $((Item Status).Text), $((Item Error).Text)" }
    Write-Output "$method $($clock.Elapsed.TotalSeconds) s"
}
function CheckResult([string]$file,[string]$hash) {
    Ensure ((Item FilePath).Text -eq (Join-Path $Root $file)) $file
    Ensure ((Item Digest).Text.EndsWith($hash) -and (Item Digest).Visibility -eq 'Visible') "GUI hash $hash"
    Ensure ((Get-FileHash -LiteralPath (Join-Path $Root $file)).Hash -eq $hash) 'independent file hash'
    Ensure (@(Get-ChildItem -LiteralPath $Root -Force -Filter '.ec-*').Count -eq 0) 'no temporary output'
}
try {
    Ensure (@(Get-ChildItem -LiteralPath $Root -Filter '*.pkg').Count -eq 0) 'clean kit'
    CallGui 'Initialize' @($PAL,$USA)
    Ensure ((Item Cfw).IsChecked -and (Item Action).IsEnabled) 'CFW default, both discs ready'
    Ensure ((Item USFile).Text -eq [IO.Path]::GetFileName($USA)) 'auto-detect NTSC'
    Ensure ((Item PALFile).Text -eq [IO.Path]::GetFileName($PAL)) 'auto-detect PAL'
    (Item Hen).IsChecked = $true
    Ensure ((Item Action).IsEnabled -and (Item HenName).Text -eq 'HEN R94') 'HEN R94 selector'
    Ensure ((Item VersionNote).Text.Contains('RSX')) 'HEN profile details'
    CallGui 'Build'
    $hen = 'ACGCPS3-R94-HEN.pkg'
    $cfw = 'ACGCPS3-R94.pkg'
    CheckResult $hen 'e8e673ddd2c9f831b71987d50b63b5c4677ce886bbb52521c662215d405e76d1'
    (Item Cfw).IsChecked = $true
    Ensure ((Item Action).IsEnabled -and (Item FilePath).Text -eq (Join-Path $Root $cfw)) 'CFW after HEN'
    CallGui 'Build'
    CheckResult $cfw 'e296ab6578d13c3965bd693bb089a817582070d778bffc96674b1425c1b5089a'
    (Item Hen).IsChecked = $true
    Ensure ((Item FilePath).Text -eq (Join-Path $Root 'ACGCPS3-R94-HEN (2).pkg')) 'protect HEN output'
    (Item Cfw).IsChecked = $true
    Ensure ((Item FilePath).Text -eq (Join-Path $Root 'ACGCPS3-R94 (2).pkg')) 'protect CFW output'
    Write-Output 'All integration checks passed.'
} finally {
    $window.Close()
    $application.Shutdown()
}
