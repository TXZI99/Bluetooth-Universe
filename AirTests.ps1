Push-Location $PSScriptRoot
try {
$e='C:/Program Files/Unity/Hub/Editor/6000.6.11f1/Editor';& "$e/Data/DotNetSdk/dotnet.exe" "$e/Data/DotNetSdk/sdk/8.0.318/Roslyn/bincore/csc.dll" /nologo /langversion:9 /nostdlib /r:C:/Windows/Microsoft.NET/Framework64/v4.0.30319/mscorlib.dll /r:C:/Windows/Microsoft.NET/Framework64/v4.0.30319/System.dll /r:C:/Windows/Microsoft.NET/Framework64/v4.0.30319/System.Core.dll /out:work/AirTests.exe work/Orbit/Assets/AirPacket.cs work/AirTests.cs;if($LASTEXITCODE -eq 0){& ./work/AirTests.exe}
} finally {Pop-Location}
