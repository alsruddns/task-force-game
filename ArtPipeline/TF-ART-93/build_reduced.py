"""Derive ART93 from the authored ART92 mesh generator, retaining silhouette endpoints.
Run through Blender: script -- output_dir exact_ART92_build_crow.py
No indiscriminate decimation or gameplay."""
import sys,hashlib
from pathlib import Path
args=sys.argv[sys.argv.index('--')+1:];out=Path(args[0]);src=Path(args[1]);code=src.read_text()
# Guard exact original script; the derived generator is opt-in, not overwritten.
expected='54a2f34b0d485765dbe3fa2bf59aae5522f17b03912ea616eb11b46062281f4b'
assert hashlib.sha256(src.read_bytes().replace(b'\r\n',b'\n')).hexdigest()==expected
def sub(a,b):
 global code
 assert a in code,a;code=code.replace(a,b)
# Preserve every large primary/secondary/tail feather path and its endpoints.
# Fewer radial rings and contour samples, with internal coverts reduced separately.
sub("p0,p1,p2=map(Vector,(p0,p1,p2));V=[];F=[]",
"""p0,p1,p2=map(Vector,(p0,p1,p2));V=[];F=[]
 if n.startswith(('Primary','Secondary','Tail')):steps=5;rad=6
 elif n.startswith('W '):steps=7;rad=8
 else:steps=5;rad=4""")
sub("bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=rings", "seg=min(seg,12 if not name.startswith('Eye') else 8);rings=min(rings,8 if not name.startswith('Eye') else 5)\n bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=rings")
sub("v=[];f=[];ring=10","v=[];f=[];ring=6")
sub("for j in range(5):\n  rx=.10+.09*j","for j in (0,2,4):\n  rx=.10+.09*j")
sub("for j in range(4):\n x=-.058+.035*j","for j in (0,2,3):\n x=-.058+.035*j")
sub("for j in range(3):\n  root=(sign*(.060+.008*j)","for j in (0,2):\n  root=(sign*(.060+.008*j)")
# Group near-matching muted colors for fewer named material slots; no new image atlas.
sub("def mesh(name,V,F,m):","ash=slate\nbeak=dark\nsocket=dark\ndef mesh(name,V,F,m):")
sub('TF_ART92_InfectedCrow_StaticCandidate','TF_ART93_InfectedCrow_ReducedCandidate')
sub('ART92 original fantasy bird','ART93 reduced fantasy bird')
sub('ART92_InfectedCrow_Candidate.blend','ART93_InfectedCrow_Reduced.blend')
# Use original review camera, save source and metrics but do not regenerate near/head renders.
code=code[:code.index("for n,vec,sc,cen in [('RTS'")]+"""
rec['source']='Derived from exact ART92 procedural source. All primary/secondary/tail feather paths retained, smaller ring subdivisions and selected interior coverts; no decimation.'
rec['render_count']=0
(d/'reduced_checks.json').write_text(json.dumps(rec,indent=2))
print('ART93 REDUCED',rec)
"""
exec(compile(code,str(src),'exec'))
