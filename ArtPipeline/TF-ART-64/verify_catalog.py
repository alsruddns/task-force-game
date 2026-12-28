"""Read-only catalog integrity check; no writes, Unity import, copy or network.
Run from any directory. --local-evidence additionally checks the exact inspected report
and the local ART63 regression XML when those artifacts are available.
"""
import argparse
import hashlib
import json
import re
import subprocess
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT=Path(__file__).resolve().parents[2]
CAT=ROOT/'Docs/Art/VisualIntegrationCatalog.json'
GUID=re.compile(r'^[0-9a-f]{32}$')
REF=re.compile(r'^[0-9a-f]{32}(?::-?\d+)?$')
ID=re.compile(r'^visual\.[a-z0-9_.]+$')

def require(test,msg):
    if not test:raise AssertionError(msg)

def pairs_unique(pairs):
    d={}
    for k,v in pairs:
        require(k not in d,f'Duplicate JSON key {k}');d[k]=v
    return d

def load(path):return json.loads(path.read_text(encoding='utf-8-sig'),object_pairs_hook=pairs_unique)

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--local-evidence',action='store_true');args=parser.parse_args();c=load(CAT)
    tracked=set(subprocess.check_output(['git','ls-files','-z'],cwd=ROOT).decode('utf-8').split('\0'))
    def tracked_file(path):
        p=ROOT/path;require(p.is_file(),f'Missing file: {path}');require(path in tracked,f'Not tracked: {path}');return p
    require(c['schema_version']==1 and c['catalog_kind']=='read_only_visual_integration_candidates','Wrong schema or purpose')
    require(c['source_branch']=='feature/graphics','Wrong candidate branch')
    subprocess.run(['git','merge-base','--is-ancestor',c['source_revision'],'HEAD'],cwd=ROOT,check=True)
    require(c['verification']['regression_counts']=={'passed':64,'failed':0,'skipped':1},'Unexpected baseline regression summary')
    assets=c['asset_refs'];guid_paths={};used=set()
    for rid,a in assets.items():
        require(REF.fullmatch(rid),f'Invalid asset ref key {rid}')
        guid=a['guid'];local=a['local_id'];require(GUID.fullmatch(guid),f'Invalid GUID {guid}')
        require(rid==guid+(':'+local if local is not None else ''),f'GUID/local ID mismatch {rid}')
        path=a['path'];require(path.startswith('Game/Assets/TaskForce/Art/'),f'Outside art candidate path {path}')
        tracked_file(path);meta=tracked_file(path+'.meta').read_text(encoding='utf-8-sig')
        m=re.search(r'^guid: ([0-9a-f]{32})\s*$',meta,re.M);require(m and m[1]==guid,f'Meta GUID mismatch {path}')
        require(guid not in guid_paths or guid_paths[guid]==path,f'GUID reused for different paths {guid}')
        guid_paths[guid]=path
        require(a['verification'] in ('meta_only','unity_assetdatabase_and_meta'),f'Unknown verification {rid}')
        require((a['verification']=='meta_only')==(local is None),f'Unsupported local ID claim {rid}')
    def traverse(v):
        if isinstance(v,str) and REF.fullmatch(v):require(v in assets,f'Missing asset reference {v}');used.add(v)
        elif isinstance(v,list):
            for x in v:traverse(x)
        elif isinstance(v,dict):
            for x in v.values():traverse(x)
    traverse(c['legacy_visual_registry']['references']);require(len(c['legacy_visual_registry']['references'])==3,'Legacy reference set changed')
    profiles=c['license_profiles'];test_index=c['verification']['test_index'];test_names=set()
    for k,v in test_index.items():
        require(v and all(t['result']=='passed' for t in v),f'Nonpassing test evidence {k}')
        for t in v:require(t['name'] not in test_names,f'Duplicate test case {t["name"]}');test_names.add(t['name'])
    for name,p in profiles.items():
        require('release_review_pending' in p['status'] or p['status']=='unknown',f'Overclaimed license status {name}')
        for f in p['provenance']:tracked_file(f)
    ids=set();entry_ids=set();entries=c['entries'];known_kinds=set()
    for e in entries:
        k=e['id'];require(ID.fullmatch(k) and k not in ids,f'Duplicate/invalid entry ID {k}');ids.add(k);entry_ids.add(k);known_kinds.add(e['kind'])
        require(e['integration']=={'production_integrated':False,'approval':'pending','candidate_only':True},f'Unsupported production or approval state {k}')
        require(e['license_profile'] in profiles,f'Missing provenance profile {k}')
        require(e['test_refs'] and all(x in test_index for x in e['test_refs']),f'Missing verified stage tests {k}')
        require(e['evidence'],f'Missing evidence {k}')
        for f in e['evidence']:tracked_file(f)
        traverse(e['source']);require(e['source'].get('type'),f'Missing source type {k}')
        b=e.get('budget');s=e['source'];rows=s.get('visible_skin_bindings',s.get('mesh_material_bindings'))
        if rows is not None:
            require(len(rows)==b['renderers'],f'Renderer count mismatch {k}')
            require(sum(len(r['standard_material_slots']) for r in rows)==b['nearSubmeshes'],f'Standard material count mismatch {k}')
            require(sum(len(r['standard_material_slots'] if r['reduced_materials_same_as_standard'] else r['reduced_material_slots']) for r in rows)==b['farSubmeshes'],f'Reduced slot count mismatch {k}')
            for r in rows:
                require(r['renderer_selector'],f'Missing selector {k}')
                require(r['near_mesh'] in assets and r['far_mesh'] in assets,f'Missing LOD mesh {k}')
                require(r['reduced_materials_same_as_standard']==(r['reduced_material_slots'] is None),f'Ambiguous reduced slots {k}')
        if e['kind']=='human_appearance':require(b['bones']==53 and len(s['ordinary_clips'])==3,f'Human rig/clip mismatch {k}')
        for item in e.get('items',[]):
            q=item['id'];require(ID.fullmatch(q) and q not in ids and item['source_key'],f'Duplicate/invalid item ID {q}');ids.add(q)
            if 'uv_xywh' in item:
                x,y,w,h=item['uv_xywh'];require(0<=x<=1 and 0<=y<=1 and w>0 and h>0 and x+w<=1.000001 and y+h<=1.000001,f'Invalid UV {q}')
    for e in entries:
        for d in e['depends_on']:require(d in entry_ids and d!=e['id'],f'Unknown/self dependency {d}')
    require(used==set(assets),f'Unused asset refs: {len(set(assets)-used)}')
    require(sum(e['kind']=='human_appearance' for e in entries)==9,'Missing nine-character catalog')
    require(sum(e['kind']=='fantasy_creature_appearance' for e in entries)==6,'Missing creature candidate')
    for f in c['verification']['regression_proof']+c['verification']['generic_visual_reel']+[c['verification']['inspection_source']]:tracked_file(f)
    # Separate captured Unity binding reports do not alter the original ART64 inspector baseline.
    for sup in c['verification'].get('supplemental_bindings',[]):
        ent=next(e for e in entries if e['id']==sup['candidate_id']);b=ent['budget'];raw=load(tracked_file(sup['binding_report']))['rows'];geo=load(tracked_file(sup['geometry_report']));variant=sup.get('variant_source');registered=ent['source'][variant]['patch_bindings'] if variant else ent['source']['mesh_material_bindings']
        require(len(raw)==len(registered) and (variant or len(raw)==b['renderers']),'Supplemental binding count mismatch')
        for a,r in zip(raw,registered):
            require(a['rendererName']==r['renderer_selector'],'Supplemental renderer mismatch')
            def rid(x):return x['guid']+':'+x['localId']
            require(rid(a['near'])==r['near_mesh'] and rid(a['far'])==r['far_mesh'],'Supplemental mesh reference mismatch')
            require([rid(x) for x in a['standardMaterials']]==r['standard_material_slots'],'Supplemental near material mismatch')
            require([rid(x) for x in a['reducedMaterials']]==(r['standard_material_slots'] if r['reduced_materials_same_as_standard'] else r['reduced_material_slots']),'Supplemental far material mismatch')
        if variant:
            require(all(geo[k]==v for k,v in ent['regional_visual_budget'].items()),'Supplemental regional visual budget mismatch')
            require(all(geo[k] for k in ('sourceGeographyMeshSame','sourceGeographyTransformSame','allRegionCentersSame','otherRegionMeshesSame')),'Original geography/region proof failed')
        else:
            for lod,prefix in [('standard','near'),('reduced','far')]:
                require(geo[lod]['triangles']==b[prefix+'Triangles'] and geo[lod]['submeshes']==b[prefix+'Submeshes'] and geo[lod]['sharedMaterials']==b[prefix+'Materials'] and geo[lod]['renderers']==b['renderers'],'Supplemental geometry budget mismatch')
    supplements=c['verification'].get('supplemental_regression',[])
    for sup in supplements:
        require(sup['counts']['failed']==0 and sup['test_refs'] and all(k in test_index for k in sup['test_refs']),'Invalid supplemental regression')
        for f in sup['proof']:tracked_file(f)
    if args.local_evidence:
        p=ROOT/c['verification']['inspection_report_local'];require(p.is_file(),'Local Unity inspection missing')
        require(hashlib.sha256(p.read_bytes()).hexdigest()==c['verification']['inspection_sha256'],'Inspection report hash mismatch')
        seen=load(p);require(len(seen['actors'])==c['verification']['inspected_active_actors'] and len(seen['modules'])==c['verification']['inspected_mesh_scopes'],'Inspection counts mismatch')
        for a in seen['actors']:
            matches=[e for e in entries if e['source'].get('object_selector')==a['objectName'] and assets[e['source']['fixture']]['path'].endswith('/'+a['scene']+'_Preview.unity')]
            require(len(matches)==1,f'Missing exact inspected scene object: {a["objectName"]}');e=matches[0];require(e['budget']==a['budget'],f'Inspected actor budget differs {e["id"]}')
            for b,r in zip(a['bindings'],e['source']['visible_skin_bindings']):
                require(b['rendererName']==r['renderer_selector'],f'Inspected renderer differs {e["id"]}')
                for raw,key in [('near','near_mesh'),('far','far_mesh')]:require(b[raw]['guid']+':'+b[raw]['localId']==r[key],f'Inspected mesh differs {e["id"]}')
                require([x['guid']+':'+x['localId'] for x in b['standardMaterials']]==r['standard_material_slots'],f'Inspected material slots differ {e["id"]}')
        for m in seen['modules']:
            matches=[e for e in entries if e['source'].get('scope_selector')==m['selector']]
            require(len(matches)==1,f'Missing inspected module {m["selector"]}')
            for k,v in matches[0]['budget'].items():require(m[k]==v,f'Inspected module budget differs {m["selector"]}/{k}')
        run=ET.parse(ROOT/c['verification']['regression_report_local']).getroot()
        for k,v in c['verification']['regression_counts'].items():require(run.attrib[k]==str(v),f'Local regression count differs {k}')
        results={t.attrib['fullname']:t.attrib['result'] for t in run.iter('test-case')}
        for sup in supplements:
            run=ET.parse(ROOT/sup['report_local']).getroot()
            for k,v in sup['counts'].items():require(run.attrib[k]==str(v),f'Supplemental regression count differs {k}')
            current={t.attrib['fullname']:t.attrib['result'] for t in run.iter('test-case')}
            require(all(current.get(t['name'])=='Passed' for group in sup['test_refs'] for t in test_index[group]),'Supplemental regression test not passed')
            results.update(current)
        require(all(results.get(n)=='Passed' for n in test_names),'Referenced test not passed in local XML')
    import sys
    sys.dont_write_bytecode=True
    from license_audit import validate
    validate(c,tracked_file)
    print(f'ART64_CATALOG_VALIDATION_PASS entries={len(entries)} stable_ids={len(ids)} refs={len(assets)} unique_guid_paths={len(guid_paths)} evidence_test_cases={len(test_names)} local_evidence={args.local_evidence}')

if __name__=='__main__':main()
