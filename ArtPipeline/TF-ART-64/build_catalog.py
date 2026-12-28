"""Build the read-only candidate inventory from verified local art evidence.
Writes only Docs/Art/VisualIntegrationCatalog.json; no Unity asset mutation/import.
Run the separate editor inspection first, using the graphics worktree only.
"""
import hashlib
import json
import re
import subprocess
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT=Path(__file__).resolve().parents[2]
INSPECTION=ROOT/'TestResults/TFART64Inspection.json'
REGRESSION=ROOT/'TestResults/TFART63.xml'
OUTPUT=ROOT/'Docs/Art/VisualIntegrationCatalog.json'
ART='Game/Assets/TaskForce/Art/'
DOC='Docs/Art/'
BASE='1e481db6086544cca1a264e1a4a5367b24a85457'
raw=json.loads(INSPECTION.read_text(encoding='utf-8-sig'))
assert len(raw['actors'])==15 and len(raw['modules'])==3
asset_refs={}

def path_exists(path):
    assert (ROOT/path).is_file(), path
    return path

def meta_guid(path):
    p=ROOT/(path+'.meta')
    assert p.is_file(), p
    m=re.search(r'^guid: ([a-f0-9]{32})\s*$',p.read_text(encoding='utf-8-sig'),re.M)
    assert m,p
    return m[1]

def ref(value):
    if not value or (isinstance(value,dict) and not value.get('path')):
        return None
    if isinstance(value,str):
        path=path_exists(value);guid=meta_guid(path);local=None;name=None;verified='meta_only'
    else:
        path=path_exists(value['path']);guid=meta_guid(path);assert guid==value['guid'],path
        local=value['localId'];name=value['name'];verified='unity_assetdatabase_and_meta'
    assert path.startswith(ART),path
    rid=guid+(':'+local if local is not None else '')
    row={'path':path,'guid':guid,'local_id':local,'object_name':name,'verification':verified}
    if rid in asset_refs: assert asset_refs[rid]==row,(rid,asset_refs[rid],row)
    else: asset_refs[rid]=row
    return rid

def art(n,relative):return ART+f'TFART{n:02d}/'+relative

def scene(n,relative=None):return ref(art(n,relative or f'TFART{n:02d}_Preview.unity'))

def docs(n,*names):return [path_exists(DOC+f'TFART{n:02d}/'+name) for name in names]

license_profiles={
 'human_mpfb_cmu':{'status':'documented_upstream_conditions_release_review_pending','provenance':['Docs/ASSET_LICENSES.md',*docs(17,'mpfb_provenance.json'),'Docs/Art/TFART15B/mocap_provenance.json'], 'notes':'Native MPFB2 core CC0, original in-project visual garments, prior CMU ordinary-motion retarget. CMU product use and original database/funding attribution, no standalone motion resale; retain documented upstream notices. No final release authorization inferred.'},
 'original_creature':{'status':'documented_local_origin_release_review_pending','provenance':['Docs/ASSET_LICENSES.md',*docs(27,'README.md')],'notes':'Original local sculpt/rig/visual texture recipe documented; later candidate READMEs specify derivation. No final commercial release clearance inferred.'},
 'hollow_gnm':{'status':'documented_upstream_conditions_release_review_pending','provenance':['Docs/ASSET_LICENSES.md','Docs/Art/TFART01/GNM-LICENSE.txt',*docs(16,'README.md')],'notes':'Original derivative of Google GNM Apache-2.0 source; retain license/attribution. Existing original ambient animation and surfaces.'},
 'environment_cc0':{'status':'documented_origin_and_upstream_release_review_pending','provenance':['Docs/ASSET_LICENSES.md',*docs(6,'cc0_provenance.json'),*docs(12,'weathering_provenance.json')],'notes':'Original local geometry/material derivatives plus earlier documented Poly Haven CC0 maps. No blanket clearance for unpublished final asset selection; preserve provenance.'},
 'original_ui':{'status':'documented_local_origin_release_review_pending','provenance':['Docs/ASSET_LICENSES.md',*docs(43,'README.md')],'notes':'Original local authored visual art; underlying Unity presentation/runtime terms and any derivative inputs remain documented separately. No final release authorization inferred.'},
 'original_visual_effect':{'status':'documented_local_origin_release_review_pending','provenance':['Docs/ASSET_LICENSES.md',*docs(45,'README.md')],'notes':'Original local decorative surface/presentation motif; no simulation or external source. Final release review pending.'}
}
for lp in license_profiles.values():
    for p in lp['provenance']:path_exists(p)

xml=ET.parse(REGRESSION).getroot()
assert xml.attrib['passed']=='64' and xml.attrib['failed']=='0' and xml.attrib['skipped']=='1'
# Include only the relevant already-passed stage tests, not unrelated preview functionality.
all_tests={}
for tc in xml.iter('test-case'):
    m=re.search(r'\.(Art\d+[A-Za-z]*PlayMode)\.',tc.attrib['fullname'])
    if m and tc.attrib['result']=='Passed':
        all_tests.setdefault(m[1],[]).append({'name':tc.attrib['fullname'],'result':'passed'})

def tests(*stages):
    ids=[]
    for n in stages:
        found=[k for k in all_tests if re.match(rf'Art{n}(?:[A-Za-z]+)?PlayMode$',k)]
        assert found,n;ids.extend(found)
    return list(dict.fromkeys(ids))

entries=[]
def add(id,label,kind,source,license_id,budget,evidence,test_ids,notes,depends=(),**extra):
    assert license_id in license_profiles
    entries.append({'id':id,'label_ko':label,'kind':kind,'source':source,'license_profile':license_id,'budget':budget,'evidence':evidence,'test_refs':test_ids,'depends_on':list(depends),'integration':{'production_integrated':False,'approval':'pending','candidate_only':True},'handoff_note':notes,**extra})

def bindings(rows):
    out=[]
    for row in rows:
        standard=[ref(x) for x in row['standardMaterials']];reduced=[ref(x) for x in row['reducedMaterials']]
        assert all(standard) and all(reduced)
        n,f=ref(row['near']),ref(row['far'])
        out.append({'renderer_selector':row['rendererName'],'near_mesh':n,'far_mesh':f,'standard_material_slots':standard,'reduced_material_slots':reduced if reduced!=standard else None,'reduced_materials_same_as_standard':reduced==standard})
    return out

humans={'Ethan51':('ethan','Ethan',51,('Cloth_Comparison.jpg',)), 'Claire26':('claire','Claire',60,('Claire_Comparison.jpg',)), 'Noah33':('noah','Noah',33,('Squad_Quarter.png',)), 'Alex33':('alex','Alex',33,('Squad_Quarter.png',)), 'Marcus34':('marcus','Marcus',34,('Six_RTS.png',)), 'Owen34':('owen','Owen',34,('Six_RTS.png',)), 'Victor35':('victor','Victor',35,('Nine_RTS.png',)), 'Logan35':('logan','Logan',35,('Nine_RTS.png',)), 'Raven35':('raven','Raven',60,('Raven_Comparison.jpg',))}
creatures={'Hollow_Runner':('hollow_runner','Hollow Runner',16,'Hollow_Runner_Detail_Quarter.png','hollow_gnm',art(16,'Models/Hollow_Runner.prefab')), 'Bulwark_Colossus':('bulwark_colossus','Bulwark Colossus',16,'Bulwark_Colossus_Detail_Quarter.png','original_creature',art(16,'Models/Bulwark_Colossus.prefab')), 'Mutant_Hound':('mutant_hound','Mutant Hound',29,'Hound_Contact_Walk_AB.mp4','original_creature',art(27,'Models/Mutant_Hound.prefab')), 'Hive_Mother_Sculpt':('hive_mother','Hive Mother',29,'Hive_Contact_Walk_AB.mp4','original_creature',art(28,'Models/Hive_Mother_Sculpt.prefab')), 'Carrier39':('carrier','Carrier',39,'Carrier_Comparison.jpg','original_creature',art(39,'Models/Carrier39.prefab')), 'Wraith40':('wraith','Wraith',40,'Wraith_Comparison.jpg','original_creature',art(40,'Models/Wraith40.prefab'))}
for a in raw['actors']:
    n=a['objectName'];stage=int(a['scene'][5:]);assert a['active']
    s={'type':'scene_object','fixture':scene(stage),'object_selector':n,'connected_prefab':ref(a['prefab']),'ordinary_controller':ref(a['controller']),'ordinary_clips':[ref(c) for c in a['ordinaryClips']],'visible_skin_bindings':bindings(a['bindings'])}
    if n in humans:
        key,label,source_stage,shots=humans[n];s['base_source_prefab']=ref(art(26,'Models/MPFB_Claire.prefab' if key in ('claire','raven') else 'Models/MPFB_Ethan.prefab'))
        ev=docs(source_stage,'README.md',*shots)+docs(35,'Nine_Quarter.png')
        add('visual.human.'+key,label,'human_appearance',s,'human_mpfb_cmu',a['budget'],ev,tests(source_stage,35,60) if source_stage!=60 else tests(60,35),'정확한 현재 외형은 fixture selector와 순서 있는 visible mesh/material slots 기준. 연결 prefab/기본 prefab만 복사하면 개별 색·재질 오버라이드가 빠질 수 있음. 53-bone, near/far, 일반 클립 유지; 자동 복사 금지.')
    else:
        key,label,source_stage,shot,lic,prefab=creatures[n];s['base_source_prefab']=ref(prefab)
        add('visual.creature.'+key,label,'fantasy_creature_appearance',s,lic,a['budget'],docs(source_stage,'README.md',shot),tests(source_stage),'원본 scene selector 기준의 순수 외형/일반 시각 루프. 원본 prefab은 연결된 인스턴스가 아니므로 scene의 실제 mesh/material/controller 조합이 우선. 대응 본편 ID·값·행동은 기재/결정하지 않음.')

# Reuse actual imported clip subasset identifiers from the inspected native source rigs.
for label,clip_name in [('idle','Idle'),('walk','Walk'),('jog','Run')]:
    refs=[ref(c) for a in raw['actors'] if a['objectName'] in ('Ethan51','Claire26') for c in a['ordinaryClips'] if c['name']==clip_name];assert len(refs)==2
    add('visual.motion.human.'+label,label,'human_ordinary_motion',{'type':'imported_clip_and_preview','clip_refs':refs,'preview_script':ref(art(17,'VisualGaitTransitionPreview.cs')),'fixture':scene(60)},'human_mpfb_cmu',{'bones':53,'additional_meshes':0},docs(32,'README.md','Visual_Transition_AB.mp4','unity_playmode_result.txt'),tests(32,60),'Run이라는 imported clip 이름을 일반 jog 시각 루프에 사용. CMU 원본 standalone 재판매 금지. 본편 이동과 분리.',['visual.human.ethan','visual.human.claire'])
for n,key,script,video,note in [(57,'jump','VisualJumpPosePreview.cs','Jump_Pose_Comparison.mp4','Ethan26/Claire26의 독자적 일반 점프/착지 시각 스터디, 별도 실제 clip asset 없음.'),(58,'low_pose','VisualFloorPosePreview.cs','Seated_Pose_Comparison.mp4','정지한 일반 낮은 자세/일어서기 시각 스터디.'),(62,'turn','VisualTurnPosePreview.cs','Turn_Pose_Comparison.mp4','Ethan51/Claire26 일반 제자리 회전, 기존 walk 그대로. 독자적 procedural visual pose, 별도 실제 clip asset 없음.')]:
    add('visual.motion.human.'+key,key,'human_procedural_visual_pose',{'type':'procedural_script_preview_only','script':ref(art(17,script)),'existing_clip_refs':None,'fixture':scene(60 if n==62 else 32),'standalone_clip':None},'human_mpfb_cmu',{'bones':53,'additional_meshes':0},docs(n,'README.md',video,'motion_metrics.json'),tests(n),note+' 원본 외부 root 소유권 유지, 본편 입력/동작 연동 미승인.',['visual.human.ethan','visual.human.claire'])

for m in raw['modules']:
    stage=int(m['scene'][5:]);b={k:m[k] for k in ('renderers','nearTriangles','farTriangles','nearSubmeshes','farSubmeshes','nearMaterials','farMaterials')};s={'type':'scene_module_scope','fixture':scene(stage),'scope_selector':m['selector'],'mesh_material_bindings':bindings(m['bindings'])}
    if stage==60:
        add('visual.environment.urban_clinic_harbor_combined','도심·병원·항만 통합 시각 배경','environment_combined',s,'environment_cc0',b,docs(59,'README.md','Urban_Comparison.jpg','Harbor_Comparison.jpg','material_metrics.json')+docs(61,'ART50_vs_ART61_Same_Angle.jpg'),tests(52,53,59,61),'44개 합쳐진 배경 배치 mesh. 개별 지역별 budget으로 사용 금지. 같은 geometry, standard/reduced material arrays만 변경; 실제 배치·경로·본편 연동 미확정.')
    elif stage==46:
        add('visual.environment.woodland_edge','산림 가장자리','environment_module',s,'environment_cc0',b,docs(46,'README.md','Forest_Comparison.jpg'),tests(46),'Art46ForestPreview revised near/far 한 renderer. 거리 임계값·실제 지도 배치 미확정; foliage overdraw 별도 검증.')
    else:
        add('visual.environment.civilian_warehouse','산업·물류 민간 창고','environment_module',s,'environment_cc0',b,docs(63,'README.md','RTS_Comparison.jpg','Close_Comparison.jpg','geometry_metrics.json'),tests(63),'5개 배치 모듈의 near/reduced 외부 시각. 수동 전환 검증, 자동 LOD 기준·실제 지도 크기/배치 미확정.')

combined='visual.environment.urban_clinic_harbor_combined'
add('visual.environment.clinic','민간 병원 외부','environment_component',{'type':'combined_scope_component','fixture':scene(60),'selector':'Map01_EnvironmentModules; clinic visual in ART52/53 retained batches','earlier_art_fixture':scene(52),'source_assets':[ref(art(52,'Materials/Art52_Masonry.mat')),ref(art(52,'Materials/Art52_Roof.mat')),ref(art(52,'Materials/Art52_Window.mat'))]},'environment_cc0',None,docs(52,'README.md','Clinic_Comparison.jpg'),tests(52),'별도 prefab/독립 triangle budget 없음. 결합 배경에서 검증된 외관이며 필요 시 시각 부분 분리 검토.',[combined])
add('visual.environment.civilian_harbor','민간 항만 외부','environment_component',{'type':'combined_scope_component','fixture':scene(60),'selector':'Map01_EnvironmentModules; port visual retained','earlier_art_fixture':scene(31),'source_assets':[ref(art(31,'Materials/Art31_HarborWater.mat'))]},'environment_cc0',None,docs(31,'README.md','Harbor_Comparison.jpg')+docs(59,'Harbor_Comparison.jpg'),tests(31,59),'별도 prefab/독립 triangle budget 없음. 실제 하역·기계·운행 기능 없이 시각 외형만 후보.',[combined])
add('visual.environment.civilian_props','민간 차량 외형과 포장상자','environment_component',{'type':'combined_scope_component','fixture':scene(60),'earlier_art_fixture':scene(53),'selector':'ART53 modified static meshes in combined environment','source_assets':[ref(art(53,'Meshes/Art53_Prop_0_1.asset')),ref(art(53,'Meshes/Art53_Prop_2_-1.asset'))]},'environment_cc0',None,docs(53,'README.md','Prop_Comparison.jpg'),tests(53),'실제 차량/상호작용 없는 고정 장식. 배치 mesh 한 부분으로 존재, 독립 모듈 비용 미측정.',[combined])
add('visual.environment.road_paving','도로·보도·콘크리트 원본 표면','environment_material_set',{'type':'shared_material_set','fixture':scene(59),'source_assets':[ref(art(59,'Materials/Art59_'+x+'.mat')) for x in ('Road','Paving','RoadPatch','Concrete')]},'environment_cc0',{'added_geometry':0,'additional_renderers':0,'replacement_materials':4,'new_shared_textures':6},docs(59,'README.md','Urban_Comparison.jpg','Harbor_Comparison.jpg','material_metrics.json'),tests(59),'표준 재질 참조 11개 슬롯 교체, 저품질 원본 참조 불변. 결합 배경 지표와 독립 비용 혼동 금지.',[combined])
add('visual.environment.district_overview','7개 지역 개념 배치','visual_layout_study',{'type':'scene_only_schematic','fixture':scene(38),'script':ref(art(10,'Art38DistrictPreview.cs'))},'environment_cc0',{'renderers':17,'nearTriangles':33082,'reducedTriangles':15558,'budget_source':'documented ART38 prior capture'},docs(38,'README.md','Overview.png'),tests(38),'실제 Map01 배치 확정/전용 prefab 아님. 개념 시각 참고용으로만 사용.')
add('visual.environment.water_surface','장식용 물 표면 움직임','environment_visual_motion',{'type':'scene_script_preview','fixtures':[scene(47,'TFART47_Harbor.unity'),scene(47,'TFART47_River.unity')],'script':ref(art(10,'Art47WaterPreview.cs'))},'environment_cc0',{'added_geometry':0,'extra_transient_shared_material_per_fixture':1,'budget_source':'documented ART47'},docs(47,'README.md','Water_Motion.mp4'),tests(47),'수면 시각 변화만, static 원본 복원 가능. 실제 수계·월드 동작 아님.', ['visual.environment.civilian_harbor'])

for n,key,mesh,atlas,mat,base,video in [(48,'runner','Runner','RunnerImpostor.png','RunnerImpostor.mat','hollow_runner','Silhouette_Comparison.jpg'),(49,'hound','Hound','HoundImpostor.png','HoundImpostor.mat','mutant_hound','Hound_Comparison.jpg')]:
    mesh_paths=sorted(str(p.relative_to(ROOT)).replace('\\','/') for p in (ROOT/art(n,'Meshes')).glob('*.asset'))
    add('visual.creature.ultra.'+key,key+' 초원거리 이미지 후보','optional_ultra_visual',{'type':'atlas_and_direction_mesh_preview','fixture':scene(n),'atlas':ref(art(n,atlas)),'material':ref(art(n,mat)),'direction_meshes':[ref(p) for p in mesh_paths]},'hollow_gnm' if n==48 else 'original_creature',{'renderers_visible':1,'triangles_per_visible_card':2,'shared_meshes':len(mesh_paths),'atlas_width':512,'atlas_height':256 if n==48 else 512},docs(n,'README.md',video,'atlas_validation.json'),tests(n),'원거리 한정 검토 후보. 고정 이미지/제한적 pose sample, 그림자·실제 live-light와 다름. 기존 far mesh를 기본 비교안으로 유지, Hound optional 움직임은 기본 OFF.',['visual.creature.'+base])

icons=['health','energy','stamina','clock','sun','fog','snow','rain','inventory','campfire','recovery','settings','save','map','journal','sound']
add('visual.ui.icon_atlas','16종 UI 아이콘 아틀라스','ui_atlas',{'type':'texture_atlas','texture':ref(art(43,'IconAtlas.png')),'fixture':scene(43),'preview_script':ref(art(43,'Art43HudPreview.cs'))},'original_ui',{'atlas_width':256,'atlas_height':256,'shared_textures':1,'raw_RGBA_bytes':262144},docs(43,'README.md','Icon_Comparison.jpg'),tests(43),'원본 독자적인 도형 표기. UI 값/실제 입력 연결 없음.',items=[{'id':'visual.ui.icon.'+x,'source_key':x,'uv_xywh':[(i%4)*.25,(3-i//4)*.25,.25,.25]} for i,x in enumerate(icons)])
portraits=['Ethan','Claire','Noah','Alex','Marcus','Owen','Victor','Logan','Raven']
add('visual.ui.portrait_atlas','9인 초상화 아틀라스','ui_atlas',{'type':'texture_atlas','texture':ref(art(44,'PortraitAtlas.png')),'fixture':scene(44),'preview_script':ref(art(44,'Art44PortraitPreview.cs'))},'human_mpfb_cmu',{'atlas_width':512,'atlas_height':512,'shared_textures':1,'raw_RGBA_bytes':1048576},docs(44,'README.md','Portrait_Study.jpg','atlas_validation.json'),tests(44),'기존 ART35 캐릭터의 실제 렌더 초상화. ART60 직물 최종안을 새로 캡처한 그림은 아님.',items=[{'id':'visual.ui.portrait.'+x.lower(),'source_key':x,'uv_xywh':[((i%3)*160+8)/512,1-((i//3)*160+152)/512,144/512,144/512]} for i,x in enumerate(portraits)])
add('visual.vfx.feedback_motifs','장식 피드백 시각 모티프','vfx_visual_set',{'type':'procedural_preview','fixture':scene(45),'script':ref(art(10,'Art45FeedbackPreview.cs')),'shader':ref(art(45,'Feedback45.shader')),'material':ref(art(45,'Feedback45.mat'))},'original_visual_effect',{'standard_triangles':500,'reduced_triangles':206,'visible_renderers':4,'shared_materials':1},docs(45,'README.md','Feedback_Comparison.jpg','Feedback_Motion.mp4'),tests(45),'장식 모티프 비교만. 상태 변화·시스템 효과·입력 연결 없음.',items=[{'id':'visual.vfx.motif.'+x,'source_key':x} for x in ('recovery','acquisition','level','warm_ambience')])
add('visual.vfx.weather_preview','장식용 날씨 시각층','vfx_visual_set',{'type':'procedural_preview','fixture':scene(42),'script':ref(art(10,'Art42WeatherPreview.cs')),'shader':ref(art(42,'Weather42.shader')),'material':ref(art(42,'Weather42.mat'))},'original_visual_effect',{'snow_triangles':640,'rain_triangles':840,'low_added_triangles':0,'max_additional_renderers':1,'shared_materials':1},docs(42,'README.md','Weather_Comparison.jpg','Weather_Motion.mp4'),tests(42),'카메라 상대 시각층만, 실제 날씨/가시성·효과 규칙 없음.')

# ART65 supplement preserves the original inspection and original test evidence.
foliage_xml=ROOT/'TestResults/TFART65.xml'
foliage_run=ET.parse(foliage_xml).getroot()
assert foliage_run.attrib['failed']=='0' and foliage_run.attrib['passed']=='65' and foliage_run.attrib['skipped']=='1'
foliage_tests=[{'name':t.attrib['fullname'],'result':'passed'} for t in foliage_run.iter('test-case') if '.Art65PlayMode.' in t.attrib['fullname'] and t.attrib['result']=='Passed']
assert len(foliage_tests)==1
all_tests['Art65PlayMode']=foliage_tests
foliage_metrics=json.loads((ROOT/docs(65,'motion_metrics.json')[0]).read_text(encoding='utf-8-sig'))
assert len(foliage_metrics['shots'])==4 and all(s['lowStatic'] and s['restored'] and s['solidMaxShift']==0 for s in foliage_metrics['shots'])
add('visual.environment.foliage_ambient_motion','산림·도시 잎의 잔잔한 시각 움직임','environment_visual_motion',{'type':'opt_in_transient_mesh_preview','fixtures':[scene(46),scene(60)],'script':ref(art(10,'Art65FoliagePreview.cs'))},'environment_cc0',{'added_triangles':0,'added_renderers':0,'added_materials':0,'default_enabled':False,'reduced_static':True,'forest_transient_meshes':1,'city_visible_transient_meshes':11,'forest_uploaded_vertices':78465,'city_visible_uploaded_vertices':60259,'performance_scope':'CPU reference authoring study; no game FPS claim'},docs(65,'README.md','Foliage_Motion_AB.mp4','Matched_Day.jpg','Matched_Night.jpg','motion_metrics.json','pixel_metrics.json'),tests(65),'기존 씬의 특정 시각 재질 정점만 변형. 원본 공유 재질/메시 불변, 임시 복제 비용 존재. 실제 RTS 소폭 움직임, CPU 비용으로 본편 권장 OFF. 날씨/이동 연동 없음.',['visual.environment.woodland_edge','visual.environment.urban_clinic_harbor_combined'])

# ART67 is an alternative of the SAME visual ID, not a replacement of ART65 or another production candidate.
shader_run=ET.parse(ROOT/'TestResults/TFART67.xml').getroot()
assert shader_run.attrib['failed']=='0' and shader_run.attrib['passed']=='66' and shader_run.attrib['skipped']=='1'
shader_tests=[{'name':t.attrib['fullname'],'result':'passed'} for t in shader_run.iter('test-case') if '.Art67PlayMode.' in t.attrib['fullname'] and t.attrib['result']=='Passed']
assert len(shader_tests)==1
all_tests['Art67PlayMode']=shader_tests
shader_metrics=json.loads((ROOT/docs(67,'metrics.json')[0]).read_text(encoding='utf-8-sig'))
assert len(shader_metrics['rows'])==4 and all(r['sameMeshRefs'] and r['unchangedNonFoliageMaterials'] and r['lowStatic'] and r['sourceMaterialsRestored'] and r['shaderRejected']==0 for r in shader_metrics['rows'])
assert all(r['shaderTickP95Ms']<.01 and r['cpuTickP95Ms']>.5 for r in shader_metrics['rows'])
shader_pixels=json.loads((ROOT/docs(67,'pixel_metrics.json')[0]).read_text(encoding='utf-8-sig'))
assert len(shader_pixels)==4 and all(r['zero_shader_vs_static']['mean_abs_luma']<.001 and all(p['cpu_shader']['mean_abs_luma']<.005 and p['static_shader']['mean_abs_luma']>.1 for p in r['animation_pairs']) for r in shader_pixels)
foliage_entry=next(e for e in entries if e['id']=='visual.environment.foliage_ambient_motion')
foliage_entry['source']['alternative_shader_candidate']={'type':'opt_in_shared_shader_visual_deformation','script':ref(art(10,'Art67FoliagePreview.cs')),'shader':ref(art(67,'Art67Foliage.shader')),'original_deformation_include':ref(art(67,'Art67Wind.hlsl')),'default_enabled':False,'low_static':True,'shared_source_meshes_unchanged':True}
foliage_entry['shader_alternative_budget']={'added_triangles':0,'added_renderers':0,'transient_meshes':0,'per_tick_uploaded_vertices':0,'forest_scene_unique_materials':[32,32],'city_scene_unique_materials':[53,54],'forest_transient_material_variants':3,'city_visible_transient_material_variants':5,'performance_scope':'CPU Tick only; GPU time N/A; no full FPS improvement claimed'}
foliage_entry['evidence']+=docs(67,'README.md','Matched_Day.jpg','Matched_Night.jpg','metrics.json','pixel_metrics.json')
foliage_entry['test_refs']+=tests(67)

# ART68: read-only bindings are actual Unity capture-side AssetDatabase inspection, distinct from ART64 baseline.
urban_run=ET.parse(ROOT/'TestResults/TFART68.xml').getroot()
assert urban_run.attrib['failed']=='0' and urban_run.attrib['passed']=='67' and urban_run.attrib['skipped']=='1'
urban_tests=[{'name':t.attrib['fullname'],'result':'passed'} for t in urban_run.iter('test-case') if '.Art68PlayMode.' in t.attrib['fullname'] and t.attrib['result']=='Passed']
assert len(urban_tests)==1
all_tests['Art68PlayMode']=urban_tests
urban_metrics=json.loads((ROOT/docs(68,'geometry_metrics.json')[0]).read_text(encoding='utf-8-sig'))
urban_rows=json.loads((ROOT/docs(68,'asset_bindings.json')[0]).read_text(encoding='utf-8-sig'))['rows']
assert len(urban_rows)==4 and urban_metrics['newMaterials']==0 and urban_metrics['newTextures']==0
assert urban_metrics['standard']=={'renderers':4,'triangles':2744,'submeshes':28,'sharedMaterials':12} and urban_metrics['reduced']=={'renderers':4,'triangles':1232,'submeshes':28,'sharedMaterials':12}
add('visual.environment.civilian_lowrise_street','민간 저층 상가·아파트 외관','environment_module',{'type':'scene_module_scope','fixture':scene(68),'scope_selector':'Art68UrbanPreview: three street exterior modules and lot','script':ref(art(10,'Art68UrbanPreview.cs')),'mesh_material_bindings':bindings(urban_rows)},'environment_cc0',{'renderers':4,'nearTriangles':2744,'farTriangles':1232,'nearSubmeshes':28,'farSubmeshes':28,'nearMaterials':12,'farMaterials':12,'new_materials':0,'new_textures':0,'reduced_default':True},docs(68,'README.md','RTS_Comparison.jpg','Close_Comparison.jpg','geometry_metrics.json','asset_bindings.json','capture_metrics.json'),tests(68),'실제 독립 시각 스터디 세 가지 민간 외관. 승인 지도 배치 아님; 공유 재질 재사용, 저디테일 기본. 자동 LOD/전체 게임 성능/실제 내장 기능은 미검증.',['visual.environment.urban_clinic_harbor_combined','visual.environment.road_paving'])

# ART69 visual alternative keeps the original district overview visual ID and baseline evidence.
region_run=ET.parse(ROOT/'TestResults/TFART69.xml').getroot()
assert region_run.attrib['failed']=='0' and region_run.attrib['passed']=='68' and region_run.attrib['skipped']=='1'
region_tests=[{'name':t.attrib['fullname'],'result':'passed'} for t in region_run.iter('test-case') if '.Art69PlayMode.' in t.attrib['fullname'] and t.attrib['result']=='Passed']
assert len(region_tests)==1
all_tests['Art69PlayMode']=region_tests
region_metrics=json.loads((ROOT/docs(69,'geometry_metrics.json')[0]).read_text(encoding='utf-8-sig'))
region_rows=json.loads((ROOT/docs(69,'asset_bindings.json')[0]).read_text(encoding='utf-8-sig'))['rows']
assert len(region_rows)==3 and all(region_metrics[k] for k in ('sourceGeographyMeshSame','sourceGeographyTransformSame','allRegionCentersSame','otherRegionMeshesSame'))
assert region_metrics['baselineOverview']['triangles']==15558 and region_metrics['revisedOverview']['triangles']==18598 and region_metrics['revisedOverview']['renderers']==17
region_entry=next(e for e in entries if e['id']=='visual.environment.district_overview')
region_entry['source']['civilian_region_visual_alternative']={'type':'reversible_isolated_scene_comparison','fixture':scene(69),'script':ref(art(10,'Art69DistrictComparison.cs')),'patch_bindings':bindings(region_rows),'original_geography_and_region_anchors_preserved':True,'production_layout_approved':False}
region_entry['regional_visual_budget']={k:region_metrics[k] for k in ('baselineOverview','revisedOverview','baselineCity','revisedCity','baselineIndustry','revisedIndustry','baselineHarbor','revisedHarbor','newMaterials','newTextures')}
region_entry['evidence']+=docs(69,'README.md','Overview_Summary.jpg','Overview_Comparison.jpg','City_Comparison.jpg','Industry_Comparison.jpg','Harbor_Comparison.jpg','geometry_metrics.json','asset_bindings.json','capture_metrics.json')
region_entry['test_refs']+=tests(69)

# ART70 original idle variants are optional alternatives of the existing idle visual ID.
idle_run=ET.parse(ROOT/'TestResults/TFART70.xml').getroot()
assert idle_run.attrib['failed']=='0' and idle_run.attrib['passed']=='69' and idle_run.attrib['skipped']=='1'
idle_tests=[{'name':t.attrib['fullname'],'result':'passed'} for t in idle_run.iter('test-case') if '.Art70PlayMode.' in t.attrib['fullname'] and t.attrib['result']=='Passed']
assert len(idle_tests)==1
all_tests['Art70PlayMode']=idle_tests
idle_metrics=json.loads((ROOT/docs(70,'motion_metrics.json')[0]).read_text(encoding='utf-8-sig'))
assert idle_metrics['baselineDistinctFrames']==0 and idle_metrics['candidateDistinctFrames']==540 and idle_metrics['candidateEthanNoahMaxJointDifference']>2
assert len(idle_metrics['variants'])==6 and all(v['bones']==53 and v['maxFootResidual']<.002 and v['rootPositionError']<.00001 and v['rootAngleError']<.001 and v['maxJointStep']<1.5 for v in idle_metrics['variants'])
idle_entry=next(e for e in entries if e['id']=='visual.motion.human.idle')
idle_entry['source']['ordinary_idle_variation_study']={'type':'optional_original_procedural_idle_pose_preview','fixture':scene(60),'script':ref(art(17,'VisualIdleVariationPreview.cs')),'variants':['Relaxed','GentleSettle','CasualGlance'],'representatives':['Ethan51','Claire26','Noah33'],'source_clips_unchanged':True,'externally_owned_root_preserved':True,'new_motion_source':False}
idle_entry['idle_variation_budget']={'bones':53,'additional_meshes':0,'additional_materials':0,'new_clip_assets':0,'production_default_enabled':False}
idle_entry['evidence']+=docs(70,'README.md','Idle_Variation_AB.mp4','Comparison_035.jpg','Comparison_122.jpg','Comparison_151.jpg','motion_metrics.json')
idle_entry['test_refs']+=tests(70)
idle_entry['depends_on'].append('visual.human.noah')

legacy=[ref(art(n,'VisualCatalog.asset')) for n in (2,3,4)]
used_tests=sorted({t for e in entries for t in e['test_refs']})
report={'schema_version':1,'catalog_kind':'read_only_visual_integration_candidates','namespace':'visual.* catalog-only; not production IDs','source_revision':BASE,'source_branch':'feature/graphics','unity':raw['unity'],
 'scope':'Only existing art branch assets, original visual prototypes. No import/copy/binding/production access or gameplay changes. Every candidate approval pending.',
 'legacy_visual_registry':{'references':legacy,'relationship':'Existing TFART02/03/04 ArtVisualCatalog slot lookup remains unchanged. This inventory references it only; no legacy entries copied or repurposed.'},
 'verification':{'unity_inspection':'TaskForce.Art.SlicePreview.Art64CatalogInspection.Inspect','inspection_report_local':'TestResults/TFART64Inspection.json','inspection_sha256':hashlib.sha256(INSPECTION.read_bytes()).hexdigest(),'inspected_active_actors':15,'inspected_mesh_scopes':3,'regression_report_local':'TestResults/TFART63.xml','regression_counts':{'passed':64,'failed':0,'skipped':1},'regression_proof':docs(63,'README.md'),'test_index':{k:all_tests[k] for k in used_tests},'inspection_source':'Game/Assets/TaskForce/Art/TFART50/Editor/Art64CatalogInspection.cs','generic_visual_reel':docs(61,'TaskForce_ART61_Visual_Demo.mp4','ART50_vs_ART61_Same_Angle.jpg')},
 'license_profiles':license_profiles,'entries':entries,'asset_refs':dict(sorted(asset_refs.items()))}
report['verification']['supplemental_regression']=[{'report_local':'TestResults/TFART65.xml','counts':{'passed':65,'failed':0,'skipped':1},'test_refs':['Art65PlayMode'],'proof':docs(65,'README.md','motion_metrics.json')},{'report_local':'TestResults/TFART67.xml','counts':{'passed':66,'failed':0,'skipped':1},'test_refs':['Art67PlayMode'],'proof':docs(67,'README.md','metrics.json','pixel_metrics.json')},{'report_local':'TestResults/TFART68.xml','counts':{'passed':67,'failed':0,'skipped':1},'test_refs':['Art68PlayMode'],'proof':docs(68,'README.md','geometry_metrics.json','asset_bindings.json')},{'report_local':'TestResults/TFART69.xml','counts':{'passed':68,'failed':0,'skipped':1},'test_refs':['Art69PlayMode'],'proof':docs(69,'README.md','geometry_metrics.json','asset_bindings.json')},{'report_local':'TestResults/TFART70.xml','counts':{'passed':69,'failed':0,'skipped':1},'test_refs':['Art70PlayMode'],'proof':docs(70,'README.md','motion_metrics.json')}]
report['verification']['supplemental_bindings']=[{'candidate_id':'visual.environment.civilian_lowrise_street','binding_report':docs(68,'asset_bindings.json')[0],'geometry_report':docs(68,'geometry_metrics.json')[0]},{'candidate_id':'visual.environment.district_overview','variant_source':'civilian_region_visual_alternative','binding_report':docs(69,'asset_bindings.json')[0],'geometry_report':docs(69,'geometry_metrics.json')[0]}]
import sys
sys.dont_write_bytecode=True
from license_audit import attach
attach(report)
OUTPUT.write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(f'Generated {OUTPUT.relative_to(ROOT)}: {len(entries)} entries, {len(asset_refs)} distinct asset/subasset references, {len(used_tests)} test groups')
