param(
    [string] $Editor = "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe",
    [string] $WindowsSdk = "10.0.26100.0"
)
$ErrorActionPreference = "Stop"
Push-Location $PSScriptRoot
try {
    if (!(Test-Path -LiteralPath $Editor)) {throw "Unity Editor bulunamadı. -Editor yolunu belirtin."}
    $meta = "C:\Program Files (x86)\Windows Kits\10\UnionMetadata\$WindowsSdk\Windows.winmd"
    if (!(Test-Path -LiteralPath $meta)) {throw "Windows SDK bulunamadı. -WindowsSdk sürümünü belirtin."}
    New-Item -ItemType Directory -Path "outputs\UniverseV3" -Force | Out-Null
    $c = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
    $runtime = Get-ChildItem C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Runtime -Filter System.Runtime.dll -Recurse | Select-Object -First 1
    & "$c\csc.exe" /nologo /target:exe /platform:x64 /out:outputs\UniverseV3\OrbitHost.exe "/r:$meta" "/r:$c\System.Runtime.WindowsRuntime.dll" "/r:$c\System.Runtime.InteropServices.WindowsRuntime.dll" "/r:$($runtime.FullName)" "$pwd\work\HostV3.cs"
    if ($LASTEXITCODE -ne 0) {throw "OrbitHost derlenemedi."}
    $p = Join-Path $pwd "work\Orbit"
    $log = Join-Path $pwd "work\editor.log"
    $argsUnity = '-batchmode -nographics -quit -projectPath "{0}" -logFile "{1}" -executeMethod Forge.Build' -f $p,$log
    $proc = Start-Process -FilePath $Editor -ArgumentList $argsUnity -WindowStyle Hidden -Wait -PassThru
    if ($proc.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -Pattern "BUILD RESULT Succeeded" -Quiet)) {throw "Unity derlenemedi. $log"}
    Write-Output "Hazır — outputs\UniverseV3\Bluetooth Universe V3.exe"
}
finally {Pop-Location}

