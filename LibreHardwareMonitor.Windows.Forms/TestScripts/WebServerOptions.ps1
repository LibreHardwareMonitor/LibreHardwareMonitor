# Run in Windows PowerShell 5.1 against a net472 WinForms build.
param([Parameter(Mandatory)][string]$Bin)
$ErrorActionPreference = 'Stop'
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path (Resolve-Path $Bin) 'LibreHardwareMonitor.Windows.Forms.exe'))
$type = $assembly.GetType('LibreHardwareMonitor.Windows.Forms.StartupOptions', $true)
$parse = $type.GetMethod('Parse', [Reflection.BindingFlags]'NonPublic, Static')
$webServer = $type.GetProperty('WebServer', [Reflection.BindingFlags]'NonPublic, Instance')

function Assert-WebServer([string[]]$Options, $Expected) {
    $parsed = $parse.Invoke($null, @(,$Options))
    if ($Expected -ne $webServer.GetValue($parsed)) { throw "Unexpected web server setting for [$Options]" }
}

Assert-WebServer @() $null
Assert-WebServer @('--start-hidden') $null
Assert-WebServer @('--web-server') $true
Assert-WebServer @('--web-server=ON', '--web-port=8085', '--web-no-auth', '--allow-web-config') $true
Assert-WebServer @('--web-server=off', '--update-interval=500') $false

foreach ($options in @(
    ,@('--web-server=')
    ,@('--web-server=maybe')
    ,@('--allow-web-config')
    ,@('--web-server=off', '--web-port=8085')
    ,@('--web-no-auth', '--web-server=off')
    ,@('--web-server=off', '--allow-web-config')
)) {
    try { $null = $parse.Invoke($null, @(,[string[]]$options)); throw "Accepted [$options]" }
    catch [System.Management.Automation.MethodInvocationException] {
        if ($_.Exception.GetBaseException() -isnot [ArgumentException]) { throw }
    }
}
'Web server override cases passed.'
