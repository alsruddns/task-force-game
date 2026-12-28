"""ART66 read-only provenance supplement for the existing catalog.
The dated source observations are historical audit facts, not legal approval.
Only explicit material slots are enumerated; scene/script and final player dependencies must still be reviewed.
"""
import hashlib,json,re,subprocess
from collections import Counter
from pathlib import Path

ROOT=Path(__file__).resolve().parents[2]
DATE='2026-12-29 (KST)'
ART='Game/Assets/TaskForce/Art/'
DOC='Docs/Art/'

SOURCES={
 'mpfb_core':{'provider':'MakeHuman Community','version':'MPFB 2.0.18','revision':'d0a32e57a7f915cb2f2b95410e2117648c7bbb7e','terms':'GPL-3.0-or-later applies to extension program code; bundled core graphical resources CC0-1.0. The publisher distinguishes graphical outputs from code and accepts closed-source game use. Independently licensed third-party additions are not covered.','source_urls':['https://github.com/makehumancommunity/mpfb2/blob/master/LICENSE.md','https://github.com/makehumancommunity/mpfb2/blob/d0a32e57a7f915cb2f2b95410e2117648c7bbb7e/LICENSE.md','https://static.makehumancommunity.org/mpfb/faq/use_in_closed_source.html'],'evidence':[DOC+'TFART17/mpfb_provenance.json',DOC+'TFART20/body_morph_provenance.json','ArtPipeline/TF-ART-17/build_mpfb_comparison.py','ArtPipeline/TF-ART-17/MPFB_Ethan_Comparison.blend','ArtPipeline/TF-ART-19/MPFB_Claire_Fitted.blend','ArtPipeline/TF-ART-20/MPFB_Ethan_Fitted.blend'],'observed':'Local generator checkout HEAD matches pinned revision; tracked status clean, blender_manifest.toml version 2.0.18 and SPDX GPL-3.0-or-later. Authoring recipe calls bundled base, core targets and built-in game_engine rig; prior locally authored wardrobe fitted; native mesh baked and FBX exported. Dedicated generator data directory yielded no separately installed asset files. No third-party asset pack indicated in recipe or provenance. Generator code not a shipped visual asset.','status':'needs_review'},
 'cmu_ordinary_motion':{'provider':'CMU Graphics Lab; CodePawl converted skeleton via Hugging Face','version':'CMU 08_01 walk / 09_01 run; 60 Hz','terms':'Commercially sold products may contain the data; direct sale of the capture data is prohibited, including converted forms. Preserve credit to CMU and NSF EIA-0196217. Not CC0 or a blanket open-source motion license.','source_urls':['https://mocap.cs.cmu.edu/','https://mocap.cs.cmu.edu/faqs.php','https://huggingface.co/datasets/codepawl/cmu-mocap-glb'],'source_access':'Official home and FAQ indexed search excerpts were available; direct page open failed. Commercial terms and credit confirmed in indexed home and provider card. Exact original AMC/ASF binary comparison not performed.','evidence':[DOC+'TFART15B/mocap_provenance.json','ArtPipeline/TF-ART-15B/retarget_mocap.py','ArtPipeline/TF-ART-17/build_mpfb_comparison.py',ART+'TFART15B/Clips/RetargetedLocomotion.fbx',DOC+'TFART32/README.md'],'observed':'Local two cached GLBs matched recorded SHA256 and size; GLB metadata each contains one animation and zero meshes. Provider card describes skeleton tier retaining source joint rotations, with ASF/AMC to BVH to GLB conversion and downsampling; Quaternius character tiers not used. Local project retarget scripts reuse only these two skeleton clips. Idle is authored locally, not a third CMU clip. Provider download revision not pinned; exact local hashes retained.','verified_inputs':[{'trial':'08_01','filename':'08_01-walk_skeleton.glb','bytes':84384,'sha256':'1b6c45a03c568fbc53a581fe3399df60db31c918d532bfae9d5276229ff77566','meshes':0,'animations':1},{'trial':'09_01','filename':'09_01-run_skeleton.glb','bytes':51000,'sha256':'86e14f09bce3daea5bcca9a6a1bace69c0e50d1a2938cbfd6f48407d93604146','meshes':0,'animations':1}], 'status':'needs_review'},
 'gnm_v4':{'provider':'Google LLC','version':'GNM Body v4 preview','revision':'69a73d4e70c0daacdb2af9e71cc8e52260868781','terms':'Apache-2.0 code and published model weights. Keep license, applicable copyright/NOTICE and modification attribution for redistributed derivatives; do not imply endorsement.','source_urls':['https://github.com/google/GNM','https://huggingface.co/google/gnm-v4','https://www.apache.org/licenses/LICENSE-2.0'],'evidence':[DOC+'TFART01/GNM-LICENSE.txt',DOC+'TFART01/README.md','ArtPipeline/TF-ART-01/extract_gnm.py','ArtPipeline/TF-ART-16/build_creatures.py',DOC+'TFART17/mpfb_provenance.json'],'observed':'Local source checkout revision matches ledger; source license SHA256 exactly matches retained GNM-LICENSE.txt. Local cached gnm_body.npz SHA256 measured; not independently compared with remote weight hash/revision. GNM-derived Hollow Runner and inherited original wardrobe/idle from GNM-era human art retain upstream attribution. Body weight and generator not shipped. Colossus recipe is separately sculpted original geometry.','local_weight':{'filename':'gnm_body.npz','bytes':78725750,'sha256':'262c7a3ff1a3b28926b3b251324a58c465eace7a8d1950c9da28f41db3556353'},'license_sha256':'40c4eb506541489bfa77cc4004acfb53cbc4973b9c55e42302ddff7f58e01f39','status':'needs_review'},
 'polyhaven_maps':{'provider':'Poly Haven and named contributing artists in cc0_provenance.json','version':'28 local 1k source maps, 9 source asset IDs','terms':'Official site states its downloadable art assets are CC0; website content/branding is not automatically under the same terms. Reuse original maps and locally derived masks; source credit retained as provenance.','source_urls':['https://polyhaven.com/license'],'evidence':[DOC+'TFART06/cc0_provenance.json',DOC+'TFART06/README.md',ART+'TFART06/MaterialRecipes.json',DOC+'TFART12/weathering_provenance.json','ArtPipeline/TF-ART-06/build_realism.py',DOC+'TFART59/README.md'],'observed':'All 28 existing source texture bytes and MD5 matched records; no upstream tree model geometry used. LeafCard and MetalSmooth are local derivations; ART12 inputs and outputs present. Later ART59 originals and reused trim derive from documented prior environment. Exact per-material texture links below are limited to serialized direct slots; some candidate source references are script/scene scope only.','status':'needs_review'},
 'local_art':{'provider':'Task Force local authoring pipeline','terms':'Local source recipes and prior art ledgers document procedurally authored geometry, textures, poses, raster atlases and effects. Derivatives retain their upstream terms; authorship evidence is not an independent rights opinion.','source_urls':[],'evidence':['Docs/ASSET_LICENSES.md',DOC+'TFART16/README.md',DOC+'TFART27/README.md',DOC+'TFART39/README.md',DOC+'TFART40/README.md',DOC+'TFART43/README.md',DOC+'TFART45/README.md',DOC+'TFART65/README.md',DOC+'TFART67/README.md',ART+'TFART67/Art67Wind.hlsl',DOC+'TFART68/README.md',DOC+'TFART68/asset_bindings.json',DOC+'TFART69/README.md',DOC+'TFART69/asset_bindings.json',DOC+'TFART70/README.md',ART+'TFART17/VisualIdleVariationPreview.cs'],'observed':'Candidate-specific proof is already referenced by every catalog entry. No new external acquisition, asset store package, or content creation in ART66.','status':'needs_review'},
 'windows_raster_font':{'provider':'Microsoft Windows fonts; Segoe UI/Segoe UI Bold, Malgun Gothic','terms':'Microsoft distinguishes finished word/phrase bitmap artwork and video captions from redistributing font files or converting fonts into per-glyph bitmap fonts. The latter require separate rights; application/product usage conditions still apply.','source_urls':['https://learn.microsoft.com/typography/fonts/font-faq','https://learn.microsoft.com/en-us/typography/font-list/segoe-ui'],'evidence':['ArtPipeline/TF-ART-63/sign.py',ART+'TFART63/Textures/Generic_Warehouse_Sign.png',ART+'TFART63/Materials/Art63_Sign.mat','ArtPipeline/TF-ART-65/compose.py','ArtPipeline/TF-ART-49/build_comparison.py','ArtPipeline/TF-ART-60/compare.py'],'observed':'ART63 warehouse sign is an actual 512x256 baked graphic using Segoe UI and Bold, bound through Art63_Sign.mat. Other discovered OS font uses in Python are raster proof labels, not game font files; Malgun Gothic present in prior comparison scripts. No font binaries tracked under art asset tree. Do not extract or distribute font files or glyph atlases.','status':'needs_review'},
 'unity_builtin_preview':{'provider':'Unity engine/runtime; built-in LegacyRuntime.ttf','version':'Unity 6000.3.31f1 / URP 17.3.0','terms':'Unity companion works are limited to authorized Unity-dependent uses, including valid engine license and applicable notices. Built-in font is referenced by preview code; standalone font rights not established. Runtime package/embedded font terms require review at build stage.','source_urls':['https://unity.com/legal/licenses/unity-companion-license','https://unity.com/legal/editor-terms-of-service/software'],'evidence':['Docs/ASSET_LICENSES.md','Game/Packages/manifest.json','Game/Packages/packages-lock.json',ART+'TFART43/Art43HudPreview.cs',ART+'TFART44/Art44PortraitPreview.cs',ART+'TFART50/Art50Slice.cs',ART+'TFART67/Art67Foliage.shader'],'observed':'Actual ART67 wrapper uses installed URP Lit/shadow/depth include interfaces under existing engine package terms; no package source redistribution or new library. Actual legacy built-in font resource calls in ART43, ART44, ART50 previews; no copied .ttf/.otf in art tree. No font extraction, permission request or software/license modification.','status':'needs_review'}
}
GATES={
 'release_inventory':{'status':'needs_review','action':'Export only selected approved visual assets, inventory final player dependency closure and third-party notices; exclude previews, raw generator/intermediate files, and unrelated source assets. No production build was inspected.'},
 'mpfb_addon_scope':{'status':'needs_review','action':'Keep exact core source provenance; check any new external skin, hair, clothes, target or other addon separately. Do not ship the GPL generator code as if it were CC0 output.'},
 'cmu_distribution':{'status':'needs_review','action':'Retain exact CMU credit, converter origin and clip hashes; before public release verify distribution of project-specific retargeted clips as integrated product, not separately sold animation packs. No official raw AMC/ASF comparison, and conversion fetch revision unpinned.'},
 'cmu_standalone_resale':{'status':'BLOCKED','action':'Do not sell captured motion directly, including reformatted/retargeted motion data as a standalone product.'},
 'gnm_notices':{'status':'needs_review','action':'Carry Apache-2.0 license and relevant attribution/change notices with affected derivatives; verify final selected outputs and upstream NOTICE applicability; retain local weight provenance.'},
 'polyhaven_derivatives':{'status':'needs_review','action':'Keep verified CC0 source ID/author/recipe evidence and audit any new texture or material dependency; do not infer license for arbitrary website content.'},
 'font_packaging':{'status':'BLOCKED','action':'Do not ship extracted Windows or Unity built-in font files or per-glyph conversions without established rights. Fixed raster words and preview labels are a separate use; verify final runtime font approach and valid terms.'},
 'warehouse_raster_sign':{'status':'needs_review','action':'Existing sign is pre-rasterized text, not an individually encoded glyph atlas. Keep source recipe and conditions; verify final graphic/authoring product terms or replace with approved original lettering.'},
 'scene_dependency_scope':{'status':'needs_review','action':'Catalog sources include isolated whole-scene fixtures or procedural scripts, not exact final asset-only dependency closure. Recheck actual selected exports and references before integration.'}
}

def source_refs(v,assets):
    if isinstance(v,str) and v in assets:yield assets[v]['path']
    elif isinstance(v,dict):
        for x in v.values():yield from source_refs(x,assets)
    elif isinstance(v,list):
        for x in v:yield from source_refs(x,assets)

def audit_data(c):
    # Hash retained source maps and files without writing to them. No downloaded assets.
    records=json.loads((ROOT/DOC/'TFART06/cc0_provenance.json').read_text(encoding='utf-8-sig'))
    # Paths from the original provenance file are authoritative; bytes are checked here, not inferred.
    matches=[]
    for row in records:
        p=ART+'TFART06/Textures/'+row['filename'];b=(ROOT/p).read_bytes()
        assert len(b)==row['bytes'] and hashlib.md5(b).hexdigest()==row['md5'],p
        matches.append(p)
    derived=json.loads((ROOT/DOC/'TFART12/weathering_provenance.json').read_text(encoding='utf-8-sig'))
    assert all((ROOT/x[k]).is_file() for x in derived.values() for k in ('local_source','output'))
    assert hashlib.sha256((ROOT/DOC/'TFART01/GNM-LICENSE.txt').read_bytes()).hexdigest()==SOURCES['gnm_v4']['license_sha256']
    files=subprocess.check_output(['git','ls-files','-z'],cwd=ROOT).decode().split('\0')
    restricted_ext={'.ttf','.otf','.woff','.woff2','.glb','.amc','.asf','.bvh','.npz'}
    prohibited_raw=[p for p in files if p.startswith(ART) and Path(p).suffix.lower() in restricted_ext]
    assert not prohibited_raw,'Unexpected raw asset/font; investigate before release audit'
    # Resolve only actual art material texture slots; no guessed scene-wide dependencies.
    by_guid={}
    for p in files:
        if not (p.startswith(ART) and p.endswith('.meta')):continue
        m=re.search(r'^guid: ([a-f0-9]{32})\s*$',(ROOT/p).read_text(encoding='utf-8-sig'),re.M)
        if m:by_guid[m[1]]=p[:-5]
    result={};unresolved=set()
    for e in c['entries']:
        p=e['license_profile'];k=e['id'];groups={'local_art','unity_builtin_preview'};gates={'release_inventory','scene_dependency_scope'}
        if p=='human_mpfb_cmu':groups.update(('mpfb_core','gnm_v4'));gates.update(('mpfb_addon_scope','gnm_notices'))
        # Idle and portrait texture are original idle-derived, not captured motion by themselves.
        if p=='human_mpfb_cmu' and k not in ('visual.motion.human.idle','visual.ui.portrait_atlas'):
            groups.add('cmu_ordinary_motion');gates.update(('cmu_distribution','cmu_standalone_resale'))
        if p=='hollow_gnm':groups.add('gnm_v4');gates.add('gnm_notices')
        if p=='environment_cc0':groups.add('polyhaven_maps');gates.add('polyhaven_derivatives')
        if k in ('visual.environment.civilian_warehouse','visual.environment.district_overview'):groups.add('windows_raster_font');gates.update(('warehouse_raster_sign','font_packaging'))
        if k.startswith('visual.ui.'):gates.add('font_packaging')
        mats=sorted({x for x in source_refs(e['source'],c['asset_refs']) if x.endswith('.mat')});tex=set();missing=set()
        for m in mats:
            s=(ROOT/m).read_text(encoding='utf-8-sig')
            for guid in re.findall(r'm_Texture: \{[^}\n]*guid: ([a-f0-9]{32})',s):
                if guid in by_guid:tex.add(by_guid[guid])
                else:missing.add(guid)
        unresolved.update(missing)
        result[k]={'status':'needs_review','source_groups':sorted(groups),'review_gates':sorted(gates),'proof_refs':[x for x in e['evidence'] if x.endswith('README.md')],'direct_texture_slots':{'material_paths_count':len(mats),'unique_resolved_asset_count':len(tex),'resolved_stage_counts':dict(sorted(Counter(x.split('/')[4] for x in tex).items())),'retained_polyhaven_source_paths':sorted(tex.intersection(matches)),'local_polyhaven_stage_derivative_paths':sorted(x for x in tex if x.startswith(ART+'TFART06/') and x not in matches),'unresolved_texture_guids':sorted(missing),'scope':'serialized direct material bindings only; zero does not imply candidate has no textures or dependencies'}}
    return {'audit_revision':'ART66 with ART67/ART68/ART69/ART70 source supplements','checked_on':DATE,'scope':'Existing graphics catalog and local sources only; no asset source download, mutation, production import, contact or legal clearance. All candidates remain approval pending. No known noncommercial-only source established in this scoped inventory, but unknown dependencies or rights are not cleared.','source_groups':SOURCES,'release_gates':GATES,'local_repo_check':{'polyhaven_records':len(records),'verified_md5_and_size':len(matches),'distinct_provider_asset_ids':len({x['asset'] for x in records}),'weathered_recipe_pairs':len(derived),'tracked_raw_font_or_capture_or_weight_ext_count':len(prohibited_raw),'unresolved_direct_texture_guids':sorted(unresolved),'candidate_count':len(result)},'candidate_evidence':result}

def attach(c):c['license_audit']=audit_data(c)

def validate(c,tracked_file):
    a=c['license_audit'];assert a==audit_data(c),'ART66 audit/source data mismatch'
    assert len(a['candidate_evidence'])==len(c['entries'])==38
    assert a['local_repo_check']['verified_md5_and_size']==28
    for row in a['source_groups'].values():
        assert row['status']=='needs_review'
        for p in row['evidence']:tracked_file(p)
    for e in c['entries']:
        row=a['candidate_evidence'][e['id']];assert row['status']=='needs_review'
        assert all(x in a['source_groups'] for x in row['source_groups']) and all(x in a['release_gates'] for x in row['review_gates'])
        for p in row['proof_refs']:tracked_file(p)
    print('ART66_PROVENANCE_AUDIT_PASS candidates=38 source_groups=7 checked_source_maps=28 release_approval=0')
