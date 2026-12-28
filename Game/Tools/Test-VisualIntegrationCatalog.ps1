#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$CatalogPath,
    [string[]]$ExpectedVisualId = @()
)

$ErrorActionPreference = 'Stop'
$catalog = Get-Content -LiteralPath $CatalogPath -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable -Depth 64
if ($catalog -isnot [System.Collections.IDictionary] -or $catalog.schema_version -ne 1 -or
    $catalog.schema_version -is [string] -or $catalog.schema_version -is [bool] -or
    $catalog.catalog_kind -cne 'read_only_visual_integration_candidates' -or
    $catalog.entries -isnot [array] -or $catalog.entries.Count -eq 0 -or
    $catalog.asset_refs -isnot [System.Collections.IDictionary] -or
    $catalog.license_profiles -isnot [System.Collections.IDictionary]) {
    throw 'Unsupported visual catalog schema or missing required collections.'
}

$idPattern = '^visual(?:\.[a-z0-9_]+){2,}\z'
$referencePattern = '^(?<guid>[a-f0-9]{32})(?::(?<local>-?[0-9]+))?\z'
$scope = @{
    human_appearance = 'visual.human.'
    human_ordinary_motion = 'visual.motion.human.'
    human_procedural_visual_pose = 'visual.motion.human.'
    environment_combined = 'visual.environment.'
    environment_module = 'visual.environment.'
    environment_component = 'visual.environment.'
    environment_material_set = 'visual.environment.'
    environment_visual_motion = 'visual.environment.'
    visual_layout_study = 'visual.environment.'
    ui_atlas = 'visual.ui.'
    vfx_visual_set = 'visual.vfx.'
}
$ids = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
$inScope = [Collections.Generic.List[string]]::new()
$excluded = [Collections.Generic.List[string]]::new()
$issues = [Collections.Generic.List[object]]::new()
$pending = [Collections.Generic.List[string]]::new()

function Add-Issue([string]$code, [string]$id, [string]$detail) {
    $issues.Add([pscustomobject]@{ code = $code; id = $id; detail = $detail })
}

function Register-Id($id) {
    if ($id -isnot [string] -or $id -cnotmatch $idPattern) {
        Add-Issue 'invalid_visual_id' ([string]$id) 'Expected a catalog visual.* ID.'
        return
    }
    if (!$ids.Add($id)) { Add-Issue 'duplicate_visual_id' $id 'ID is repeated across entries or items.' }
}

function Get-SourceRef($value) {
    if ($value -is [System.Collections.IDictionary]) {
        foreach ($child in $value.Values) { Get-SourceRef $child }
    }
    elseif ($value -is [array]) {
        foreach ($child in $value) { Get-SourceRef $child }
    }
    elseif ($value -is [string] -and $value -cmatch $referencePattern) { $value }
}

foreach ($key in $catalog.asset_refs.Keys) {
    $ref = $catalog.asset_refs[$key]
    if ($ref -isnot [System.Collections.IDictionary]) {
        Add-Issue 'invalid_reference' $key 'Expected a reference metadata object.'
        continue
    }
    if ($key -cnotmatch $referencePattern -or $ref.guid -cne $Matches.guid -or
        [string]$ref.local_id -cne [string]$Matches.local) {
        Add-Issue 'invalid_reference' $key 'The reference key, GUID and local ID must agree.'
    }
    $path = $ref.path
    # Inspect the spelling only. Never resolve, read or copy a referenced path.
    if ($path -isnot [string] -or !$path.StartsWith('Game/Assets/TaskForce/Art/', [StringComparison]::Ordinal) -or
        $path -match '[\\:%*?"<>|\x00-\x1f]' -or
        @($path.Split('/') | Where-Object { $_ -eq '' -or $_ -match '[. ]$' }).Count -ne 0) {
        Add-Issue 'unsafe_reference_path' $key 'Expected a relative art path without traversal or ambiguous segments.'
    }
}

foreach ($entry in $catalog.entries) {
    if ($entry -isnot [System.Collections.IDictionary]) {
        Add-Issue 'invalid_entry' '' 'Expected a visual candidate metadata object.'
        continue
    }
    Register-Id $entry.id
    if ($entry.Contains('items') -and $entry.items -isnot [array]) {
        Add-Issue 'invalid_items' $entry.id 'Items must be an array when present.'
    }
    foreach ($item in $entry.items) {
        if ($item -isnot [System.Collections.IDictionary]) {
            Add-Issue 'invalid_item' $entry.id 'Expected a child visual metadata object.'
            continue
        }
        Register-Id $item.id
        if ($entry.id -is [string] -and $item.id -is [string] -and
            !$item.id.StartsWith($entry.id.Substring(0, $entry.id.LastIndexOf('.') + 1), [StringComparison]::Ordinal)) {
            Add-Issue 'unexpected_item_namespace' $item.id 'Item must use the visual namespace of its parent.'
        }
    }

    if ($entry.kind -in @('fantasy_creature_appearance', 'optional_ultra_visual') -and
        ([string]$entry.id).StartsWith('visual.creature.', [StringComparison]::Ordinal)) {
        $excluded.Add([string]$entry.id)
        continue
    }
    $prefix = if ($entry.kind -is [string]) { $scope[$entry.kind] }
    if (!$prefix -or !([string]$entry.id).StartsWith($prefix, [StringComparison]::Ordinal)) {
        Add-Issue 'unknown_kind_or_namespace' $entry.id 'This kind and namespace are outside the visual review contract.'
        continue
    }

    $inScope.Add([string]$entry.id)
    if ($entry.integration.approval -cne 'pending' -or $entry.integration.candidate_only -isnot [bool] -or
        !$entry.integration.candidate_only -or $entry.integration.production_integrated -isnot [bool] -or
        $entry.integration.production_integrated) {
        Add-Issue 'unrecognized_approval' $entry.id 'Approval remains pending. Confirm the producer metadata separately.'
    }
    $pending.Add([string]$entry.id)

    $profile = if ($entry.license_profile -is [string]) { $catalog.license_profiles[$entry.license_profile] }
    if (!$profile -or $profile.status -cnotmatch '^documented_[a-z_]+_release_review_pending$') {
        Add-Issue 'unknown_license' $entry.id 'Release license review remains pending.'
    }
    if ($entry.source -isnot [System.Collections.IDictionary] -or !$entry.source.type) {
        Add-Issue 'missing_source_metadata' $entry.id 'Expected the visual source metadata object and type.'
    }
    foreach ($refId in (Get-SourceRef $entry.source | Sort-Object -Unique)) {
        if (!$catalog.asset_refs.Contains($refId)) {
            Add-Issue 'missing_asset_reference' $entry.id $refId
        }
    }
}

foreach ($entry in $catalog.entries | Where-Object { $_ -is [System.Collections.IDictionary] -and $inScope.Contains([string]$_.id) }) {
    if ($entry.depends_on -isnot [array]) {
        Add-Issue 'invalid_dependencies' $entry.id 'Expected an array of visual dependencies.'
        continue
    }
    foreach ($dependency in $entry.depends_on) {
        if ($dependency -isnot [string] -or !$inScope.Contains($dependency)) {
            Add-Issue 'unknown_dependency' $entry.id ([string]$dependency)
        }
    }
}
foreach ($expected in $ExpectedVisualId) {
    if (!$ids.Contains($expected)) { Add-Issue 'missing_expected_visual_id' $expected 'Requested visual ID is absent.' }
}

[pscustomobject]@{
    schemaVersion = $catalog.schema_version
    sourceRevision = $catalog.source_revision
    entries = $catalog.entries.Count
    uniqueVisualIds = $ids.Count
    indexedReferences = $catalog.asset_refs.Count
    inScope = $inScope.ToArray()
    excluded = $excluded.ToArray()
    pendingProductionReview = $pending.ToArray()
    issues = $issues.ToArray()
}