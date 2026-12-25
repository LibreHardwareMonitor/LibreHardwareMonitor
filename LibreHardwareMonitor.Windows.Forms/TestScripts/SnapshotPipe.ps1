# Run with Windows PowerShell 5.1 against a net472 build. The synthetic sensor tree does not open hardware or a driver.
param([Parameter(Mandatory)][string]$Bin)
$ErrorActionPreference = 'Stop'
$flags = [Reflection.BindingFlags]'Instance, NonPublic, Public'
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path (Resolve-Path $Bin) 'LibreHardwareMonitor.Windows.Forms.exe'))
$nodeType = $assembly.GetType('LibreHardwareMonitor.Windows.Forms.UI.Node', $true)
$serverType = $assembly.GetType('LibreHardwareMonitor.Windows.Forms.Utilities.HttpServer', $true)
$pipeType = $assembly.GetType('LibreHardwareMonitor.Windows.Forms.Utilities.LocalSensorPipe', $true)
$root = [Activator]::CreateInstance($nodeType, [object[]]@('Sensor smoke'))
$probe = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
$probe.Start()
$port = $probe.LocalEndpoint.Port
$probe.Stop()
$server = [Activator]::CreateInstance($serverType, [object[]]@($root, $null, '127.0.0.1', $port, $false, '', ''))
$readSnapshot = $serverType.GetMethod('ReadSnapshot', $flags).CreateDelegate([Func[byte[]]], $server)
function Start-LocalPipe {
    $pipeType.GetConstructors($flags)[0].Invoke([object[]]@($readSnapshot, $null))
}
function Open-Client {
    $client = [IO.Pipes.NamedPipeClientStream]::new('.', "LibreHardwareMonitor.Snapshot.$PID", [IO.Pipes.PipeAccessRights]::ReadWrite,
        [IO.Pipes.PipeOptions]::Asynchronous, [Security.Principal.TokenImpersonationLevel]::Identification, [IO.HandleInheritability]::None)
    try { $client.Connect(1500); return $client } catch { $client.Dispose(); throw }
}
function Read-Exactly($stream, $count) {
    $bytes = [byte[]]::new($count)
    $position = 0
    while ($position -lt $count) {
        $pending = $stream.ReadAsync($bytes, $position, $count-$position)
        if (-not $pending.Wait(2000)) { throw 'Timed out waiting for pipe reply' }
        if (!$pending.Result) { throw 'Unexpected EOF' }
        $position += $pending.Result
    }
    return ,$bytes
}
function Read-Reply($stream, [string]$command) {
    $payload = [Text.Encoding]::ASCII.GetBytes($command)
    $stream.Write([BitConverter]::GetBytes($payload.Length), 0, 4)
    # Deliberately fragment the request to exercise exact-frame reads.
    $stream.Write($payload, 0, 1)
    $stream.Write($payload, 1, $payload.Length - 1)
    $size = [BitConverter]::ToInt32((Read-Exactly $stream 4), 0)
    if ($size -lt 1 -or $size -gt 1048576) { throw "Invalid response length $size" }
    [Text.Encoding]::UTF8.GetString((Read-Exactly $stream $size))
}
$listener = $a = $b = $null
try {
    $listener = Start-LocalPipe
    $a = Open-Client
    $b = Open-Client
    $first = Read-Reply $a LATEST
    if (($first | ConvertFrom-Json).Children[0].Text -ne 'Sensor smoke') { throw 'Missing sensor tree' }
    if ((Read-Reply $b LATEST) -cne $first) { throw 'Clients disagree' }
    if (!$server.StartHttpListener()) { throw 'HTTP did not start' }
    $http = (Invoke-WebRequest -UseBasicParsing "http://127.0.0.1:$port/data.json" -TimeoutSec 3).Content
    if ($http -cne $first) { throw 'HTTP and pipe response bodies differ' }
    $serverType.GetMethod('PauseRequestsAsync', $flags).Invoke($server, @()).Wait()
    if (((Read-Reply $a LATEST) | ConvertFrom-Json).error -ne 'busy') { throw 'Pipe bypassed the sensor gate' }
    $serverType.GetMethod('ResumeRequests', $flags).Invoke($server, @())
    $null = $server.StopHttpListener()
    if (((Read-Reply $a CONFIGURE) | ConvertFrom-Json).error -ne 'unknown command') { throw 'Unexpected write command' }
    $a.Write([BitConverter]::GetBytes([int]257), 0, 4)
    $eof = $a.ReadAsync([byte[]]::new(1), 0, 1)
    if (!$eof.Wait(2000) -or $eof.Result) { throw 'Oversized frame was not disconnected' }
    $a.Dispose()
    $a = Open-Client
    if ((Read-Reply $a LATEST) -cne $first) { throw 'Failed to reconnect' }
    $listener.Dispose()
    $a.Dispose()
    $b.Dispose()
    $listener = Start-LocalPipe
    $a = Open-Client
    if ((Read-Reply $a LATEST) -cne $first) { throw 'Restarted listener failed' }
    "Passed pipe-only, two clients, byte-identical HTTP, pause/resume, frame limits, reconnect and listener restart."
} finally {
    if ($a) { $a.Dispose() }
    if ($b) { $b.Dispose() }
    if ($listener) { $listener.Dispose() }
    $null = $server.StopHttpListener()
}
