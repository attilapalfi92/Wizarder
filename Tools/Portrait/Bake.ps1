# Decode local reference plates for the offline UV baker. No JPEGs go into Resources.
$ErrorActionPreference = 'Stop'
Push-Location (Resolve-Path "$PSScriptRoot/../..")
try {
    Add-Type -AssemblyName System.Drawing
    $cache = New-Item -Force -ItemType Directory -Path 'Logs/PortraitCache'
    $plates = @(Get-ChildItem -LiteralPath Assets -File |
        Where-Object { $_.Name -match '^[0-9]{19}\.jpg$' } | Sort-Object Name)
    if ($plates.Count -ne 6) { throw 'Expected six local portrait references in Assets' }
    foreach ($index in 2..7) {
        $path = Resolve-Path -LiteralPath $plates[$index-2].FullName
        $bitmap = [System.Drawing.Bitmap]::new($path.Path)
        try {
            if ($bitmap.Width -ne 1920 -or $bitmap.Height -ne 2560) {
                throw "Unexpected reference dimensions at $path"
            }
            $rect = [System.Drawing.Rectangle]::new(0,0,$bitmap.Width,$bitmap.Height)
            $pixels = $bitmap.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly,
                [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
            try {
                $data = [byte[]]::new($pixels.Stride * $pixels.Height)
                [System.Runtime.InteropServices.Marshal]::Copy($pixels.Scan0,$data,0,$data.Length)
                [System.IO.File]::WriteAllBytes("$($cache.FullName)/$index.bgr",$data)
            } finally { $bitmap.UnlockBits($pixels) }
        } finally { $bitmap.Dispose() }
    }
    node Tools/Portrait/Fit.cjs
    if ($LASTEXITCODE -ne 0) { throw 'Head bake failed' }
} finally { Pop-Location }
