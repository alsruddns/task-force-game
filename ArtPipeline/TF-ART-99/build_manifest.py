"""Validate previously verified visual-only portable handoff bytes, without Unity."""
import json,hashlib
from pathlib import Path
import sys
d=Path(sys.argv[1]);b=d.parent
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
a=json.loads((b/'art82/checks.json').read_text());p=json.loads((b/'art89/ART89_StaticSupportManifest.json').read_text());t=json.loads((b/'art97/ART97_TreeStaticManifest.json').read_text())
rows=[]
def check(path,expect,repo,group):
 actual=sha(path);assert actual==expect,(path,actual,expect)
 rows.append({'group':group,'repo_path':repo,'filename':path.name,'bytes':path.stat().st_size,'sha256':actual,'status':'SHA MATCH'})
check(b/'MPFB_Claire_Comparison.fbx',a['source_sha256'],'Game/Assets/TaskForce/Art/TFART26/Models/MPFB_Claire_Comparison.fbx','ART82 original')
check(b/'art82/ART82_Claire_KneelRise_RigOnly.fbx',a['export_sha256'],'ArtPipeline/TF-ART-82/ART82_Claire_KneelRise_RigOnly.fbx','ART82 candidate')
for q in p['assets']:check(b/'art89'/q['fbx_file'],q['fbx_sha256'],'ArtPipeline/TF-ART-89/'+q['fbx_file'],'ART89 support')
for q in t['assets']:check(b/'art97'/q['file'],q['sha256'],'ArtPipeline/TF-ART-97/'+q['file'],'ART97 trees')
for n,h in t['source_texture_provenance'].items():check(b/'art96/base_assets'/n,h,'Existing ART06 original texture (resolve by verified basename + SHA)','ART97 existing source texture')
m={'status':'13/13 SHA match; Unity replay blocked / not run','preexisting_cloud_unity':'Not found in PATH, standard editor/hub install locations, dpkg packages; standard license/Hub metadata paths absent, no license content read','unity_import_replay':False,'runtime_integration':False,'assets':rows,'bytes_total':sum(q['bytes'] for q in rows),'prior_offline_records':{'ART82':{'commit':'cdd8891d1803b8309bfc5e0a254feebcde8443e2','fps':a['fps'],'frames':a['source_frames'],'duration_s':a['duration_s'],'bone_path_count':len(a['bone_paths']),'parent_relative_matrix_max_error':a['reimport_parent_relative_matrix_error'],'original_bind_deformation_max_error':a['reimport_original_bind_deformation_error'],'inferred_bind_deformation_error_not_for_use':a['reimport_inferred_rest_deformation_error_not_for_use'],'root_delta':a['reimport_root_matrix_max_delta'],'start_end_matrix_error':a['source_start_end_matrix_max_error']},'ART89':{'commit':'608f3d0cbf','meshes':p['total_meshes'],'triangles':p['total_triangles'],'external_images':p['total_external_images']},'ART97':{'commit':'334232180913a01e221f86373fd64ab605392e91','variants':[(q['variant'],q['triangles']) for q in t['assets']],'source_textures':len(t['source_texture_provenance'])}}}
assert len(rows)==13
(d/'ART99_DisposableVisualHandoff.json').write_text(json.dumps(m,indent=2))
print(m['status'])
