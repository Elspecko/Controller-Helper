$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    dotnet build -c Debug
    if ($LASTEXITCODE) { throw 'Debug-Build fehlgeschlagen' }
    foreach ($option in '--test','--camera-test') {
        $test = Start-Process -FilePath (Resolve-Path 'bin/Debug/net8.0-windows/win-x64/ControllerHelper.exe') -ArgumentList $option -Wait -WindowStyle Hidden -PassThru
        if ($test.ExitCode) { throw "Fehler bei $option. Testbericht.txt oder Kameratest.txt prüfen." }
    }
    Get-Content Testbericht.txt,Kameratest.txt
    dotnet publish -c Release --no-restore -o publish -p:DebugType=None
    if ($LASTEXITCODE) { throw 'Release-Build fehlgeschlagen' }
    Copy-Item README.md,licenses,docs publish -Recurse -Force
} finally {
    Pop-Location
}
