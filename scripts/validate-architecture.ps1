$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$core = Join-Path $root 'src/Zidimi.Core'
$windows = Join-Path $root 'src/Zidimi.Windows'
$ui = Join-Path $root 'src/Zidimi.UI.Wpf'
$winforms = Join-Path $root 'src/Zidimi.UI.WinForms'
$gallery = Join-Path $root 'samples/Zidimi.Gallery'

function Assert-PathExists([string]$path, [string]$message) {
    if (-not (Test-Path $path)) { throw $message }
}

function Assert-NoPattern([System.IO.FileInfo[]]$files, [string[]]$patterns, [string]$message) {
    foreach ($file in $files) {
        $text = Get-Content $file.FullName -Raw
        foreach ($pattern in $patterns) {
            if ($text -match $pattern) {
                throw "${message}: $($file.FullName) matched '$pattern'."
            }
        }
    }
}

Assert-PathExists (Join-Path $ui 'Themes/Generic.xaml') 'Zidimi.UI.Wpf Themes/Generic.xaml is missing.'
Assert-PathExists (Join-Path $windows 'Interop') 'Zidimi.Windows Interop folder is missing.'
Assert-PathExists $gallery 'Gallery project is missing.'

$coreCs = Get-ChildItem $core -Recurse -Filter *.cs -File | Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }
$uiCs = Get-ChildItem $ui -Recurse -Filter *.cs -File | Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }
$winformsCs = Get-ChildItem $winforms -Recurse -Filter *.cs -File | Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }
$windowsCs = Get-ChildItem $windows -Recurse -Filter *.cs -File | Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }

# Core must stay platform-neutral. System.Windows.Input.ICommand is part of the shared command abstraction,
# but direct WPF/Win32/Registry/Management APIs are not allowed.
Assert-NoPattern $coreCs @(
    'using\s+System\.Windows\.(?!Input)',
    'System\.Management',
    'Microsoft\.Win32\.Registry',
    '\[DllImport\s*\(',
    '\[LibraryImport\s*\(',
    'user32\.dll|kernel32\.dll|shell32\.dll|advapi32\.dll|gdi32\.dll'
) 'Core layer contains platform-specific infrastructure'

# UI may use public Zidimi.Windows services, but it must never own native declarations or raw native DLL calls.
Assert-NoPattern $uiCs @(
    '\[DllImport\s*\(',
    '\[LibraryImport\s*\(',
    'user32\.dll|kernel32\.dll|shell32\.dll|advapi32\.dll|gdi32\.dll|dwmapi\.dll|iphlpapi\.dll',
    'using\s+System\.Management',
    'Microsoft\.Win32\.Registry',
    'Zidimi\.Windows\.Interop\.'
) 'UI layer references Windows-native implementation details directly'

# Interop is an implementation boundary: raw declarations belong under Zidimi.Windows/Interop only.
foreach ($file in $windowsCs) {
    $relative = $file.FullName.Substring($windows.Length) -replace '^[\\/]+', ''
    $text = Get-Content $file.FullName -Raw
    $hasNativeDeclaration = $text -match '\[DllImport\s*\(' -or $text -match '\[LibraryImport\s*\('
    if ($hasNativeDeclaration -and -not $relative.StartsWith('Interop\') -and -not $relative.StartsWith('Interop/')) {
        throw "Windows native declaration must live under Zidimi.Windows/Interop: $($file.FullName)"
    }
}

# Keep project dependency direction explicit.
$coreProject = Get-Content (Join-Path $core 'Zidimi.Core.csproj') -Raw
$windowsProject = Get-Content (Join-Path $windows 'Zidimi.Windows.csproj') -Raw
$uiProject = Get-Content (Join-Path $ui 'Zidimi.UI.Wpf.csproj') -Raw
$galleryProject = Get-Content (Join-Path $gallery 'Zidimi.Gallery.csproj') -Raw
$winformsProject = Get-Content (Join-Path $winforms 'Zidimi.UI.WinForms.csproj') -Raw

# WinForms UI follows the same boundary: public Zidimi.Windows services only, no raw native declarations.
Assert-NoPattern $winformsCs @(
    '\[DllImport\s*\(',
    '\[LibraryImport\s*\(',
    'user32\.dll|kernel32\.dll|shell32\.dll|advapi32\.dll|gdi32\.dll|dwmapi\.dll|iphlpapi\.dll',
    'using\s+System\.Management',
    'Zidimi\.Windows\.Interop\.'
) 'WinForms UI layer references Windows-native implementation details directly'

if ($winformsProject -notmatch 'ProjectReference.*Zidimi\.Core') { throw 'Zidimi.UI.WinForms must reference Zidimi.Core.' }
if ($winformsProject -notmatch 'TargetFrameworks>.*net8\.0-windows.*net9\.0-windows.*net10\.0-windows.*net48') { throw 'Zidimi.UI.WinForms must target net8.0, net9.0, net10.0 and net48.' }

if ($coreProject -match 'ProjectReference.*Zidimi\.(Windows|UI\.Wpf)') { throw 'Zidimi.Core must not reference Windows or WPF projects.' }
if ($windowsProject -match 'ProjectReference.*Zidimi\.(Core|UI\.Wpf)') { throw 'Zidimi.Windows must not reference Core or WPF projects.' }
if ($uiProject -notmatch 'ProjectReference.*Zidimi\.Core') { throw 'Zidimi.UI.Wpf must reference Zidimi.Core.' }
if ($uiProject -notmatch 'ProjectReference.*Zidimi\.Windows') { throw 'Zidimi.UI.Wpf must reference Zidimi.Windows.' }
if ($galleryProject -notmatch 'ProjectReference.*Zidimi\.UI\.Wpf') { throw 'Gallery must reference Zidimi.UI.Wpf.' }

Write-Host 'Architecture validation passed.' -ForegroundColor Green
