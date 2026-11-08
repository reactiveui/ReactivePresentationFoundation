# Regenerates the stream-valued application resource fixture from repository data.
$output = Join-Path $PSScriptRoot 'ApplicationBitmap.g.resources'
$profile = Join-Path $PSScriptRoot '../IccMatrixProfile/Genuine/sRGB-v2-nano.icc'
$image = [Convert]::FromBase64String('Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=')
$writer = [System.Resources.ResourceWriter]::new($output)
try {
    $writer.AddResource('rpf-generated-image.bmp', [IO.MemoryStream]::new($image), $true)
    $writer.AddResource('rpf-generated-profile.icc', [IO.MemoryStream]::new([IO.File]::ReadAllBytes($profile)), $true)
    $writer.Generate()
}
finally {
    $writer.Dispose()
}
