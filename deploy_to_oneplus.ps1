$adb = "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
$apk = "c:\Development\Games\ColorFusion\Builds\Android\ColorFusion.apk"
$package = "com.agastyasolutions.colorfusion"

if (-not (Test-Path $apk)) {
    Write-Error "APK not found at $apk. Run build_apk.ps1 first."
    exit 1
}

$devices = & $adb devices | Select-String "\tdevice$" | ForEach-Object { ($_ -split "\t")[0] }
if (-not $devices) {
    Write-Error "No ADB devices attached! Connect OnePlus via USB or wireless ADB."
    exit 1
}

$device = if ($devices -is [array]) { $devices[0] } else { $devices }
Write-Host "Deploying Color Fusion to OnePlus device: $device"

& $adb -s $device install -r -d $apk
if ($LASTEXITCODE -ne 0) {
    Write-Error "APK install failed!"
    exit 1
}

Write-Host "Launching Color Fusion..."
& $adb -s $device shell monkey -p $package -c android.intent.category.LAUNCHER 1 | Out-Null

Start-Sleep -Seconds 3
$pidVal = & $adb -s $device shell pidof $package
Write-Host "Running PID: $pidVal"

$remoteCap = "/sdcard/colorfusion_oneplus_verified.png"
$localCap = "c:\Development\Games\ColorFusion\Builds\Android\oneplus_screenshot.png"
& $adb -s $device shell screencap -p $remoteCap
& $adb -s $device pull $remoteCap $localCap
& $adb -s $device shell rm $remoteCap

Write-Host "Color Fusion deployed and verified on $device! Screenshot: $localCap"
