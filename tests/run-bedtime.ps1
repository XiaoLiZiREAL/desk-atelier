param([Parameter(Mandatory=$true)][string]$Output)
$ErrorActionPreference='Stop'
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path -LiteralPath $framework)) { $framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
[IO.Directory]::CreateDirectory($Output)|Out-Null
$csc=Join-Path $framework 'csc.exe'
$exe=Join-Path $Output 'DeskAtelier-BedtimeTest.exe'
& (Join-Path $PSScriptRoot '..\src\build.ps1') -Output $exe -Preview
$core=Join-Path $Output 'BedtimeTimelineChecks.exe'
& $csc '/nologo' '/target:exe' "/out:$core" (Join-Path $PSScriptRoot 'BedtimeTimelineChecks.cs') (Join-Path $PSScriptRoot '..\src\BedtimeTimeline.cs')
if($LASTEXITCODE){throw 'Bedtime timing checks could not compile'}
& $core
if($LASTEXITCODE){throw 'Bedtime timing checks failed'}
$runner=Join-Path $Output 'RunOffDesktop.exe'
& $csc '/nologo' '/target:exe' "/out:$runner" (Join-Path $PSScriptRoot 'RunOffDesktop.cs')
if($LASTEXITCODE){throw 'Off-desktop harness could not compile'}
$native=Join-Path $Output 'BedtimeNativeChecks.exe'
$ref=@("/reference:$exe","/reference:$framework\WPF\WindowsBase.dll","/reference:$framework\WPF\PresentationCore.dll","/reference:$framework\WPF\PresentationFramework.dll","/reference:System.Xaml.dll")
& $csc '/nologo' '/target:exe' '/codepage:65001' "/out:$native" @ref (Join-Path $PSScriptRoot 'BedtimeNativeChecks.cs')
if($LASTEXITCODE){throw 'Native bedtime checks could not compile'}
& $runner $native
if($LASTEXITCODE){throw 'Native bedtime checks failed'}
