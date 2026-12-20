# Run in Windows PowerShell 5.1 against a net472 WinForms build without starting the application.
param([Parameter(Mandatory)][string]$Bin)
$ErrorActionPreference = 'Stop'
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path (Resolve-Path $Bin) 'LibreHardwareMonitor.Windows.Forms.exe'))
$type = $assembly.GetType('LibreHardwareMonitor.Windows.Forms.NamedPipeOptions', $true)
$parse = $type.GetMethod('Parse', [Reflection.BindingFlags]'NonPublic, Static')
$flags = [Reflection.BindingFlags]'Instance, NonPublic'

function Check-Options([string[]]$Arguments, $enabled, $reader) {
    $options = $parse.Invoke($null, @(,$Arguments))
    $actualReader = $type.GetProperty('Reader', $flags).GetValue($options)
    if ($type.GetProperty('Enabled', $flags).GetValue($options) -ne $enabled -or $actualReader.Value -ne $reader) {
        throw "Unexpected options for [$Arguments]"
    }
}

Check-Options @() $null $null
Check-Options @('--named-pipe') $true $null
Check-Options @('--named-pipe=off') $false $null
Check-Options @('--named-pipe-reader=S-1-5-18', '--named-pipe=on') $true 'S-1-5-18'
foreach ($invalid in @(
    ,@('--named-pipe=')
    ,@('--named-pipe-reader=S-1-5-18')
    ,@('--named-pipe=off', '--named-pipe-reader=S-1-5-18')
    ,@('--named-pipe', '--named-pipe-reader=S-1-nope')
)) {
    try { $null = $parse.Invoke($null, @(,[string[]]$invalid)); throw "Accepted [$invalid]" }
    catch [System.Management.Automation.MethodInvocationException] {
        if ($_.Exception.GetBaseException() -isnot [ArgumentException]) { throw }
    }
}
'Passed named-pipe overrides, SID selection and invalid options.'
