param(
    [Parameter(Mandatory = $true)]
    [string] $AuthoritativeManifest,

    [Parameter(Mandatory = $true)]
    [string] $CandidateManifest
)

$ErrorActionPreference = 'Stop'

function Get-NormalizedManifestLine {
    param([string] $Line)

    if ($Line -in @('', 'BEGIN', 'ROLLBACK')) {
        return $null
    }

    # Physical column order is not part of PostgreSQL relational semantics.
    $normalized = $Line -replace '\|position=\d+;', '|'

    # PostgreSQL 18 can render equivalent varchar-array CHECK expressions in
    # either of these two forms depending on the stored parse tree provenance.
    $normalized = $normalized -replace '::character varying::text', '::character varying'
    $normalized = $normalized -replace '\]::text\[\]', ']'

    return $normalized
}

$authoritative = @(
    Get-Content -LiteralPath $AuthoritativeManifest |
        ForEach-Object { Get-NormalizedManifestLine $_ } |
        Where-Object { $null -ne $_ } |
        Sort-Object
)

$candidate = @(
    Get-Content -LiteralPath $CandidateManifest |
        ForEach-Object { Get-NormalizedManifestLine $_ } |
        Where-Object { $null -ne $_ } |
        Sort-Object
)

$differences = @(Compare-Object -ReferenceObject $authoritative -DifferenceObject $candidate)

Write-Output "Authoritative objects: $($authoritative.Count)"
Write-Output "Candidate objects: $($candidate.Count)"
Write-Output "Normalized differences: $($differences.Count)"

if ($differences.Count -ne 0) {
    $differences | ForEach-Object {
        Write-Output "$($_.SideIndicator) $($_.InputObject)"
    }
    exit 1
}

Write-Output 'SCHEMA_MATCH'
