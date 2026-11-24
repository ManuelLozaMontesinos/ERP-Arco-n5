Add-Type -AssemblyName System.Drawing
$srcPath = "C:/Users/TIA1/.gemini/antigravity/brain/51a2ceb3-2d0c-4ea0-8c24-8a09f167cc39/.user_uploaded/media_1794932514258_1d46ff91.jpg"
$img = [System.Drawing.Image]::FromFile($srcPath)
$rect = [System.Drawing.Rectangle]::new(200, 150, 450, 250)
$bmp = New-Object System.Drawing.Bitmap(450, 250)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.DrawImage($img, [System.Drawing.Rectangle]::new(0, 0, 450, 250), $rect, [System.Drawing.GraphicsUnit]::Pixel)
$g.Dispose()
$bmp.Save("scratch_crop_form.png", [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
$img.Dispose()
Write-Host "Cropped saved"
