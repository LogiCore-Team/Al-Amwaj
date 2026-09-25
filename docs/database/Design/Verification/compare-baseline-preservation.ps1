param(
    [Parameter(Mandatory = $true)]
    [string] $BaselineManifest,

    [Parameter(Mandatory = $true)]
    [string] $V1Manifest
)

$ErrorActionPreference = 'Stop'

function Normalize-Line([string] $line) {
    if ($line -in @('', 'BEGIN', 'ROLLBACK')) {
        return $null
    }

    $normalized = $line -replace '\|position=\d+;', '|'
    $normalized = $normalized -replace '::character varying::text', '::character varying'
    $normalized = $normalized -replace '\]::text\[\]', ']'
    return $normalized
}

$allowedChangedObjects = @(
    'COLUMN|public.products.price|',
    'CONSTRAINT|public.products.fk_category|'
)

$baseline = Get-Content -LiteralPath $BaselineManifest |
    ForEach-Object { Normalize-Line $_ } |
    Where-Object { $null -ne $_ }

$candidate = @{}
Get-Content -LiteralPath $V1Manifest |
    ForEach-Object { Normalize-Line $_ } |
    Where-Object { $null -ne $_ } |
    ForEach-Object { $candidate[$_] = $true }

$missing = @(
    $baseline | Where-Object {
        $line = $_
        -not $candidate.ContainsKey($line) -and
        -not ($allowedChangedObjects | Where-Object { $line.StartsWith($_) })
    }
)

Write-Output "Baseline objects: $($baseline.Count)"
Write-Output "Unexpected missing baseline objects: $($missing.Count)"

if ($missing.Count -gt 0) {
    $missing | ForEach-Object { Write-Output "MISSING|$_" }
    exit 1
}

Write-Output 'BASELINE_PRESERVED'
