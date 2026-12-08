# Serves the Addressables remote content (ServerData) to phones on the same Wi-Fi, for development only.
# Usage, from the project folder:  powershell -File Tools/serve_content.ps1
# The game's Dev-LocalServer profile points at http://<this PC's IP>:8080/Android. If the PC's IP changes,
# update Remote.LoadPath in Window > Asset Management > Addressables > Profiles and rebuild.
param([int]$Port = 8080)
$root = Join-Path $PSScriptRoot "..\ServerData"
if (-not (Test-Path $root)) { Write-Error "No ServerData folder yet: build the Addressables content first."; exit 1 }
python -m http.server $Port --bind 0.0.0.0 --directory $root
