#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$validator = Join-Path $PSScriptRoot 'Test-VisualIntegrationCatalog.ps1'
$fixture = [IO.Path]::GetTempFileName()
$refId = '00000000000000000000000000000001:2'
$portrait = 'visual.ui.portrait.sample'
$base = @{
    schema_version = 1
    catalog_kind = 'read_only_visual_integration_candidates'
    entries = @(
        @{
            id = 'visual.ui.portrait_atlas'
            kind = 'ui_atlas'
            license_profile = 'authored_ui'
            source = @{ type = 'texture_atlas'; texture = $refId }
            integration = @{ approval = 'pending'; candidate_only = $true; production_integrated = $false }
            depends_on = @()
            items = @(@{ id = $portrait })
        }
        @{ id = 'visual.creature.sample'; kind = 'fantasy_creature_appearance' }
    )
    asset_refs = @{
        $refId = @{ guid = '00000000000000000000000000000001'; local_id = '2'; path = 'Game/Assets/TaskForce/Art/fake.png' }
    }
    license_profiles = @{ authored_ui = @{ status = 'documented_local_origin_release_review_pending' } }
}

function Read-Fixture($data, [string[]]$expected = @()) {
    $json = ConvertTo-Json -InputObject $data -Depth 16
    [IO.File]::WriteAllText($fixture, $json)
    $report = & $validator -CatalogPath $fixture -ExpectedVisualId $expected
    if ([IO.File]::ReadAllText($fixture) -cne $json) { throw 'Catalog modified.' }
    $report
}

try {
    $r = Read-Fixture $base @($portrait)
    if ($r.issues.Count -ne 0 -or $r.uniqueVisualIds -ne 3 -or $r.indexedReferences -ne 1 -or
        $r.inScope.Count -ne 1 -or $r.excluded.Count -ne 1 -or $r.pendingProductionReview.Count -ne 1) {
        throw 'Valid catalog or scope counts differ.'
    }

    $entry = $base.entries[0]
    $entry.items += @{ id = $portrait }
    $entry.source.texture = '00000000000000000000000000000002:2'
    $entry.depends_on = @('visual.environment.missing', 'visual.creature.sample')
    $entry.integration.approval = 'unknown'
    $entry.license_profile = 'unlisted'
    $base.asset_refs[$refId].path = 'Game/Assets/TaskForce/Art/../never-open'
    $base.entries += @{ id = 'visual.unknown.object'; kind = 'unrecognized' }
    $r = Read-Fixture $base @('visual.ui.portrait.missing')
    foreach ($code in @('duplicate_visual_id', 'missing_asset_reference', 'unknown_dependency',
        'unrecognized_approval', 'unknown_license', 'unsafe_reference_path', 'unknown_kind_or_namespace',
        'missing_expected_visual_id')) {
        if ($code -cnotin $r.issues.code) { throw "Missing validation result $code." }
    }
    if ($r.pendingProductionReview -cnotcontains 'visual.ui.portrait_atlas' -or
        @($r.issues | Where-Object code -CEQ 'unknown_dependency').Count -ne 2) {
        throw 'Unrecognized approval was accepted or out-of-scope dependency was resolved.'
    }

    $base.schema_version = 2
    try {
        $null = Read-Fixture $base
        throw 'Unexpected acceptance of future schema.'
    }
    catch {
        if ($_.Exception.Message -notlike 'Unsupported visual catalog schema*') { throw }
    }
    'Visual catalog fixtures passed (3 cases).'
}
finally {
    Remove-Item -LiteralPath $fixture
}