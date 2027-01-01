# Run only on the pinned portable Windows build with the game and all model services closed.
param(
    [Parameter(Mandatory=$true)][string]$Server,
    [Parameter(Mandatory=$true)][string]$Model,
    [Parameter(Mandatory=$true)][string]$Folder,
    [switch]$Score,
    [switch]$OrderStudy,
    [switch]$AllocationStudy
)
$ErrorActionPreference='Stop'
$Server = (Resolve-Path -LiteralPath $Server).Path
$Model = (Resolve-Path -LiteralPath $Model).Path
$Folder = (Resolve-Path -LiteralPath $Folder).Path
$lib = Split-Path $Server
$port = 19176
$oldPath = $env:PATH
$oldBackend = $env:GGML_BACKEND_PATH

function Confirm-Input([string]$File, [string]$Hash) {
    if ((Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash -ne $Hash) {
        throw "Incorrect study input: $(Split-Path -Leaf $File)"
    }
}
function Confirm-ModelFiles {
    Confirm-Input $Server '92A460DDA6CA7C0F19D1CA638C3A28872F55106096F4DD1840AFC4875883F1FD'
    Confirm-Input "$lib\libllama-server-impl.dll" 'F0C2EF4B19C6697E52EAB2CD063AF9279E8AF3130B9CCF5807FF5F8DB807A673'
    Confirm-Input "$lib\libllama-common.dll" '0802502FD24772D5493B21C7281C6FCFB19848BDCC2EF45DFF35BF4A238CA056'
    Confirm-Input "$lib\libllama.dll" '2CA4C8D52F6533E90AAD91F3BCBB47FB2160190CB658FB9C87B76CD64CB3F18A'
    Confirm-Input $Model '3D0B790534FE4B79525FC3692950408DCA41171676ED7E21DB57AF5C65EF6AB6'
}
Confirm-ModelFiles
$mode = @()
$budget = 320
$context = 2048
$study = 'study'
if ($AllocationStudy -and $OrderStudy) { throw 'Select one study' }
if ($OrderStudy -or $AllocationStudy) {
    $mode = @('--order')
    $budget = -1  # No reasoning cap by default. Each request sets its own limit.
    $context = 4096
    $study = 'qwen'
    Confirm-Input "$Folder\probe.tsv" '467b53665dcf59ba4f7dd4e91f790408c45eb3cda25e4bd681e1d51b3f397d61'
    $hash = '4441d957ebc6941973a89855aafd49929d6dc454fb232c980da376961596557d'
    if ($AllocationStudy) {
        $mode = @('--allocation')
        $hash = '9a75cd9662a517aeebbae4c6516708d04df89e4cba73f8f08cedb2b4b58564b6'
    }
    if ($Score) { Confirm-Input "$Folder\qwen.tsv" $hash }
} else {
    Confirm-Input "$Folder\probe.tsv" 'fa93ac16165bb5d0a167e78d74ca8648bb917c121120d70f310c7bca45d06fc1'
    if ($Score) { Confirm-Input "$Folder\study.tsv" '61d832e806e40c93eb9c143ef681e19e7d5fc9c208236f9b02e0067a2cfd5816' }
}
if ((Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue) -or
    (Get-Process -Name Cities2,ollama,llama-server -ErrorAction SilentlyContinue)) { throw 'Study port or machine busy' }
$label = if ($Score) { 'live' } else { 'pilot' }
foreach ($name in @("$label-probe.csv", "$label-replies.csv")) {
    if (Test-Path -LiteralPath "$Folder\$name") { throw 'Existing record' }
}
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$sourceDir = if ($PSScriptRoot) { $PSScriptRoot } else { (Get-Location).Path }
$exe = Join-Path $Folder "Effort-$label.exe"
if (Test-Path -LiteralPath $exe) { throw 'Existing build' }
& $compiler /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Runtime.Serialization.dll /target:exe "/out:$exe" "$sourceDir\EffortClient.cs"
if ($LASTEXITCODE -ne 0) { throw 'Compiler failed' }
(Get-FileHash -LiteralPath $exe).Hash
$p = $null
Push-Location -LiteralPath $Folder
try {
    $env:PATH="$lib;$lib\cuda_v13;$oldPath"
    $env:GGML_BACKEND_PATH="$lib\cuda_v13\ggml-cuda.dll"
    $arguments=@('--model',('"' + $Model + '"'),'--alias','qwen3-effort','--host','127.0.0.1',
        '--port',$port,'--parallel','1','--ctx-size',$context,'--offline','--no-webui','--no-slots',
        '--log-disable','--jinja','--no-cache-prompt','--cache-ram','0','--reasoning','on',
        '--reasoning-format','deepseek','--reasoning-budget',$budget,'--device','CUDA0','--n-gpu-layers','all')
    $watch=[Diagnostics.Stopwatch]::StartNew()
    $p=Start-Process -FilePath $Server -WorkingDirectory $lib -ArgumentList $arguments -PassThru -NoNewWindow
    $ready=$false
    for($i=0;$i -lt 60;$i++) {
        if ($p.HasExited) { throw 'Server exited' }
        try {
            $check=Invoke-RestMethod "http://127.0.0.1:$port/health" -TimeoutSec 2
            if ($check.status -eq 'ok') { $ready=$true; break }
        } catch {}
        Start-Sleep -Milliseconds 200
    }
    if (!$ready) { throw 'Server readiness timeout' }
    'Load to first health check (ms) ' + $watch.ElapsedMilliseconds
    $tcp=@(Get-NetTCPConnection -LocalPort $port -State Listen)
    if ($tcp.Count -ne 1 -or $tcp[0].LocalAddress -ne '127.0.0.1' -or $tcp[0].OwningProcess -ne $p.Id) {
        throw 'Unverified binding'
    }
    $props=Invoke-RestMethod "http://127.0.0.1:$port/props" -TimeoutSec 3
    $digest=[BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash(
        [Text.Encoding]::UTF8.GetBytes($props.chat_template))).Replace('-','')
    if ($digest -ne '87A2728CB8DC9FE424D624542F6060EC05A1D285EBBEC578BB078900E33396B5') { throw 'Template drift' }
    & nvidia-smi --query-gpu=name,memory.used,driver_version --format=csv
    & $exe probe "$label-probe.csv" @mode
    if ($LASTEXITCODE -ne 0) { throw "Preflight failed ($LASTEXITCODE)" }
    if ($Score) {
        & $exe $study "$label-replies.csv" @mode
        if ($LASTEXITCODE -ne 0) { throw 'Study incomplete' }
    }
    Confirm-ModelFiles
    Get-ChildItem -LiteralPath $Folder -Filter "$label-*.csv" | ForEach-Object {
        $_.Name+' '+(Get-FileHash -LiteralPath $_.FullName).Hash
    }
} finally {
    if ($p) {
        if (!$p.HasExited) { $p.Kill(); $p.WaitForExit(6000) | Out-Null }
        $p.Dispose()
    }
    Pop-Location
    $env:PATH=$oldPath
    $env:GGML_BACKEND_PATH=$oldBackend
    if (Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue) { throw 'Still listening' }
    'Local server stopped'
}
