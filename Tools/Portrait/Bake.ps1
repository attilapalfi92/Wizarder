# Decode local reference plates for the offline UV baker. No JPEGs go into Resources.
$ErrorActionPreference = 'Stop'
$baker = $null
Push-Location (Resolve-Path "$PSScriptRoot/../..")
try {
    Add-Type -AssemblyName System.Drawing
    $plates = @(Get-ChildItem -LiteralPath Assets -File |
        Where-Object { $_.Name -match '^[0-9]{19}\.jpg$' } | Sort-Object Name)
    if ($plates.Count -ne 6) { throw 'Expected six local portrait references in Assets' }
    $start = [System.Diagnostics.ProcessStartInfo]::new(
        (Get-Command node.exe -CommandType Application | Select-Object -First 1).Source, 'Tools/Portrait/Fit.cjs')
    $start.WorkingDirectory = (Get-Location).Path
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardInput = $true
    $baker = [System.Diagnostics.Process]::Start($start)
    foreach ($plate in $plates) {
        $path = Resolve-Path -LiteralPath $plate.FullName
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
                $baker.StandardInput.BaseStream.Write($data,0,$data.Length)
            } finally { $bitmap.UnlockBits($pixels) }
        } finally { $bitmap.Dispose() }
    }
    $baker.StandardInput.Close()
    $baker.WaitForExit()
    if ($baker.ExitCode -ne 0) { throw 'Head bake failed' }
} finally {
    if ($baker) {
        $baker.StandardInput.Close()
        $baker.Dispose()
    }
    Pop-Location
}
