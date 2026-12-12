$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe"
$project = "c:\Development\Games\ColorFusion"
$logFile = "c:\Development\Games\ColorFusion\build_apk.log"

if (Test-Path $logFile) { Remove-Item $logFile }

Write-Host "--- Building Color Fusion Android APK ---"
$proc = Start-Process -FilePath $unity -ArgumentList "-batchmode", "-quit", "-projectPath", $project, "-executeMethod", "ColorFusion.Editor.AndroidBuildHelper.BuildAndroidAPK", "-logFile", $logFile -PassThru
$proc.WaitForExit()

Write-Host "Unity build exited with code: $($proc.ExitCode)"
if ($proc.ExitCode -ne 0) {
    Write-Error "Build failed!"
    Get-Content $logFile | Select-String "error CS", "Build failed", "Exception", "license" | ForEach-Object { Write-Host $_ }
} else {
    $apk = "c:\Development\Games\ColorFusion\Builds\Android\ColorFusion.apk"
    if (Test-Path $apk) {
        $size = (Get-Item $apk).Length / 1MB
        Write-Host "APK Build SUCCEEDED: $apk ($([math]::Round($size, 2)) MB)"
    }
}
