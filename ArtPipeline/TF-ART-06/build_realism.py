"""TF-ART-06: matching-camera art upgrade, real CC0 PBR textures and original detailed scene mesh."""
import bpy, math, random, sys,json,numpy as np
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline/TF-ART-06';docs=root/'Docs/Art/TFART06';tex=root/'Game/Assets/TaskForce/Art/TFART06/Textures'
bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline/TF-ART-05/Map01_Vignette.blend'))
scene=bpy.context.scene;random.seed(918)
def getimg(name,noncolor=False):
    i=bpy.data.images.load(str(tex/name),check_existing=True)
    if noncolor:i.colorspace_settings.name='Non-Color'
    i.pack();return i
def pbr(name,role,tint=(1,1,1),rough=.8,normal_strength=.75):
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*tint,1);n=m.node_tree.nodes;l=m.node_tree.links;p=n.get('Principled BSDF');p.inputs['Roughness'].default_value=rough
    t=n.new('ShaderNodeTexImage');t.image=getimg(role+'_Albedo.jpg')
    if tint!=(1,1,1):
        mix=n.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1;mix.inputs[2].default_value=(*tint,1);l.new(t.outputs['Color'],mix.inputs[1]);l.new(mix.outputs[0],p.inputs['Base Color'])
    else:l.new(t.outputs['Color'],p.inputs['Base Color'])
    normal=tex/(role+'_Normal.jpg')
    if normal.exists():
        t=n.new('ShaderNodeTexImage');t.image=getimg(normal.name,True);nn=n.new('ShaderNodeNormalMap');nn.inputs['Strength'].default_value=normal_strength;l.new(t.outputs['Color'],nn.inputs['Color']);l.new(nn.outputs['Normal'],p.inputs['Normal'])
    r=tex/(role+'_Rough.jpg')
    if r.exists():
        t=n.new('ShaderNodeTexImage');t.image=getimg(r.name,True);l.new(t.outputs['Color'],p.inputs['Roughness'])
    m['TextureRole']=role;m['Tint']=tint;return m
P={}
for name,role,tint,rough,strength in [
('Asphalt','FineAsphalt',(.52,.59,.67),.95,.65),('Damaged','DamagedAsphalt',(.58,.60,.59),.9,.63),
('Pavement','Pavement',(.50,.55,.53),.88,.8),('Wall','WeatheredWall',(.64,.68,.67),.80,.95),('WallDark','WeatheredWall',(.35,.40,.39),.86,.85),
('Roof','Roof',(.58,.54,.49),.76,.80),('Steel','PaintedSteel',(.64,.78,.87),.72,.60),('SteelOlive','PaintedSteel',(.70,.76,.39),.78,.60),
('Ground','Ground',(.43,.53,.39),.90,.80),('Soil','Soil',(.38,.43,.35),.92,.70),('Bark','Bark',(.84,.81,.72),.90,.65)]:
    P[name]=pbr('Real_'+name,role,tint,rough,strength)
# Original non-photo solid details.
def solid(name,c,rough=.7,metal=0):
    m=bpy.data.materials.new('Real_'+name);m.diffuse_color=(*c,1);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;return m
P['Window']=solid('Window',(.018,.035,.040),.26,.30);P['Frame']=solid('Frame',(.055,.064,.060),.69,.25);P['GlassHighlight']=solid('GlassHighlight',(.075,.115,.13),.33,.2)
P['Marking']=solid('Marking',(.23,.225,.19),.96);P['Rubber']=solid('Rubber',(.026,.028,.025),.94);P['RoadPatch']=pbr('Real_RoadPatch','FineAsphalt',(.43,.50,.58),.91,.65);P['Vehicle']=pbr('Real_Vehicle','PaintedSteel',(.73,.72,.68),.72,.40)
P['Brick']=solid('Brick',(.28,.14,.09),.91);P['Cement']=solid('Cement',(.26,.255,.23),.91)
# Preserve original mesh and geometry, switch material per polygon and rescale UV for photogrammetry tiling.
env=[o for o in scene.objects if o.type=='MESH' and o.name.startswith('Env_')]
old_count=len(env)
replacement={'Env_Asphalt':'Asphalt','Env_Concrete':'Wall','Env_ConcreteDark':'WallDark','Env_Soil':'Ground','Env_Grass':'Ground',
'Env_Brick':'WallDark','Env_SteelBlue':'Steel','Env_SteelRust':'Roof','Env_SteelOlive':'SteelOlive','Env_Glass':'Window','Env_Marking':'Marking','Env_Crack':'Damaged','Env_Rubble':'WallDark','Env_Bark':'Bark'}
old_tree=[]
for o in list(env):
    if o.name.startswith('Env_Tree_'):
        old_tree.append(o);continue
    if o.name in ('Env_RoadWear','Env_CivilianCart','Env_CivilianCartB'):
        env.remove(o);bpy.data.objects.remove(o,do_unlink=True);continue
    me=o.data;prev=list(me.materials)
    new=list(prev)
    for i,m in enumerate(prev):
        role=replacement.get(m.name)
        if role:new[i]=P[role]
    # Horizontals of street and pavement use dedicated texture, architecture walls use cast concrete.
    if o.name in ('Env_Street','Env_Yard','Env_Ground','Env_GreenPatches'):
        for i,m in enumerate(prev):
            if m.name.startswith('Env_Concrete'):new[i]=P['Pavement']
    for i,m in enumerate(new):me.materials[i]=m
    uv=me.uv_layers.active
    if uv:
        for poly in me.polygons:
            nm=me.materials[poly.material_index].name
            factor={'Real_Asphalt':.63,'Real_Pavement':.69,'Real_Wall':.75,'Real_WallDark':.75,'Real_Soil':.80,'Real_Ground':.45,'Real_Steel':.46,'Real_SteelOlive':.46,'Real_Roof':.58}.get(nm,1)
            for li in poly.loop_indices:uv.data[li].uv*=factor
# Build low-cost custom foliage meshes from licensed leaves, not huge upstream 2M triangle mesh.
# Crop one actual twig/leaf cluster from source atlas, keep the original alpha.
leaf=getimg('Leaf_Albedo.jpg');alpha=getimg('Leaf_Alpha.png',True)
w,h=leaf.size;rgba=np.array(leaf.pixels[:],dtype=np.float32).reshape(h,w,4);am=np.array(alpha.pixels[:],dtype=np.float32).reshape(h,w,4)
# Right-hand complete twig cluster, source image bottom-origin coordinates.
x0,x1,y0,y1=526,870,h-650,h-12
cut=rgba[y0:y1,x0:x1,:].copy();cut[:,:,3]=am[y0:y1,x0:x1,0]
# Remove low-alpha atlas padding.
cut[:,:,3]=np.where(cut[:,:,3]>.48,cut[:,:,3],0)
img=bpy.data.images.new('LeafCard_Albedo',width=x1-x0,height=y1-y0,alpha=True);img.pixels.foreach_set(cut.ravel());img.filepath_raw=str(tex/'LeafCard_Albedo.png');img.file_format='PNG';img.save();img.pack()
fol=solid('LeafCard',(.15,.25,.09),.88);fol.surface_render_method='DITHERED';n=fol.node_tree.nodes;l=fol.node_tree.links;p=n.get('Principled BSDF')
t=n.new('ShaderNodeTexImage');t.image=img;l.new(t.outputs['Color'],p.inputs['Base Color']);l.new(t.outputs['Alpha'],p.inputs['Alpha'])
p.inputs['Roughness'].default_value=.89;p.inputs['Subsurface Weight'].default_value=.05
# Lightweight mesh builders (no per-leaf Blender operators).
def create(n,vs,fs,mat,uvs=None):
    d=bpy.data.meshes.new(n);d.from_pydata(vs,[],fs);d.update();o=bpy.data.objects.new(n,d);scene.collection.objects.link(o);o.data.materials.append(mat)
    ul=d.uv_layers.new(name='SurfaceUV')
    for p in d.polygons:
        if uvs:
            for li in p.loop_indices:ul.data[li].uv=uvs[d.loops[li].vertex_index]
        else:
            axis=max(range(3),key=lambda i:abs(p.normal[i]));a,b=[k for k in range(3) if k!=axis]
            for li in p.loop_indices:
                co=d.vertices[d.loops[li].vertex_index].co;ul.data[li].uv=(co[a]*.65,co[b]*.65)
    env.append(o);return o
def boxgeo(vs,fs,center,size,angle=0):
    cx,cy,cz=center;dx,dy,dz=[v/2 for v in size];ca=math.cos(angle);sa=math.sin(angle);k=len(vs)
    for x,y,z in [(-dx,-dy,-dz),(dx,-dy,-dz),(dx,dy,-dz),(-dx,dy,-dz),(-dx,-dy,dz),(dx,-dy,dz),(dx,dy,dz),(-dx,dy,dz)]:
        vs.append((cx+x*ca-y*sa,cy+x*sa+y*ca,cz+z))
    for p in [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]:fs.append(tuple(k+i for i in p))
def conegeo(vs,fs,a,b,r1,r2,segments=7):
    a=Vector(a);b=Vector(b);w=(b-a).normalized();u=w.cross(Vector((0,1,0))).normalized()
    if u.length<.01:u=w.cross(Vector((1,0,0))).normalized()
    v=w.cross(u).normalized();k=len(vs)
    for c,r in [(a,r1),(b,r2)]:
        for i in range(segments):
            t=math.tau*i/segments;vs.append(tuple(c+r*(math.cos(t)*u+math.sin(t)*v)))
    for i in range(segments):fs.append((k+i,k+(i+1)%segments,k+segments+(i+1)%segments,k+segments+i))
def tree(x,y,h,name):
    vs=[];fs=[];branch_centers=[]
    base=Vector((x,y,0));knee=base+Vector((.15,-.07,h*.38));top=base+Vector((.07,.13,h*.82))
    conegeo(vs,fs,base,knee,h*.035,h*.022);conegeo(vs,fs,knee,top,h*.022,h*.008)
    # Layered branch structure: 12 primary tips and secondary forks.
    for i in range(12):
        a=math.tau*i/12+random.uniform(-.22,.22);rad=h*random.uniform(.18,.29)
        z=h*random.uniform(.56,.91);tip=base+Vector((rad*math.cos(a),rad*math.sin(a),z))
        start=base+Vector((.12,-.04,h*random.uniform(.35,.65)))
        middle=start.lerp(tip,.62)+Vector((0,0,-.12))
        conegeo(vs,fs,start,middle,h*.012,h*.006);conegeo(vs,fs,middle,tip,h*.006,h*.0025)
        for j in range(3):
            t2=tip+Vector((random.uniform(-.33,.33),random.uniform(-.33,.33),random.uniform(-.12,.25)))
            conegeo(vs,fs,middle,t2,h*.0045,h*.0018,5);branch_centers.append(t2)
        branch_centers.append(tip)
    branch_centers.append(top)
    create(name+'_Bark',vs,fs,P['Bark'])
    vs=[];fs=[];uv=[]
    # Many small branch cards with varied angle and depth; no spherical polygon blobs.
    for c in branch_centers:
        for j in range(10):
            center=c+Vector((random.uniform(-.38,.38),random.uniform(-.38,.38),random.uniform(-.27,.40)))
            a=random.uniform(0,math.tau);tilt=random.uniform(-.46,.75)
            u=Vector((math.cos(a),math.sin(a),random.uniform(-.20,.20))).normalized()
            v=Vector((-math.sin(a)*math.sin(tilt),math.cos(a)*math.sin(tilt),math.cos(tilt))).normalized()
            w=h*random.uniform(.085,.13);l=h*random.uniform(.13,.19);k=len(vs)
            for sx,sy in [(-1,-1),(1,-1),(1,1),(-1,1)]:vs.append(tuple(center+u*w*sx/2+v*l*sy/2))
            fs.append((k,k+1,k+2,k+3));uv.extend([(0,0),(1,0),(1,1),(0,1)])
    create(name+'_Leaves',vs,fs,fol,uv)
# Use actual previous tree locations (bounding box approximated from previous module), preserve original environment layout.
for i,o in enumerate(old_tree):
    corners=[o.matrix_world@Vector(c) for c in o.bound_box]
    x=(min(v.x for v in corners)+max(v.x for v in corners))/2;y=(min(v.y for v in corners)+max(v.y for v in corners))/2
    h=max(v.z for v in corners)*.92
    env.remove(o);bpy.data.objects.remove(o,do_unlink=True)
    tree(x,y,h,'Env_RealTree_%02d'%i)
    # Irregular leaf litter patch under each canopy, not a repeating broad terrain tile.
    vs=[]
    for j in range(14):
        a=math.tau*j/14;rr=h*.30*random.uniform(.72,1.18);vs.append((x+rr*math.cos(a),y+rr*.75*math.sin(a),.012))
    create('Env_LeafLitter_%02d'%i,vs,[tuple(range(14))],P['Soil'])
# Realistic detail modules are merged by surface for low object count.
detail={}
def detailbox(m,center,size,angle=0):
    vs,fs=detail.setdefault(m,([],[]));boxgeo(vs,fs,center,size,angle)
# Industrial facade: mullions, deep sill caps, lintels, roller door panels, aged drainpipes, support struts.
for cx,cy,w,d,h,damaged in [(-15,14,14,10,5.8,True),(24,13.4,11.6,10,5.3,False),(-23,-17,11,8,4.7,False)]:
    y=cy-d/2-.22;span=w/4
    for i in range(4):
        x=cx-w/2+span*(i+.5)
        if damaged and i==2:continue
        # Darkened window subdivisions; original panels behind remain.
        for sy in [-1,1]:
            detailbox('Frame',(x+sy*span*.355,y,h*.52),(.075,.15,h-2.18))
        for z in [1.12,2.14,3.18,h-1.29]:
            if z<h-1.17:detailbox('Frame',(x,y,z),(span*.70,.14,.085))
        detailbox('Cement',(x,y-.06,1.02),(span*.82,.30,.15))
        # Broken glazing in abandoned warehouse; small opaque dark panel shapes, architectural rather than decal.
        if damaged and i%2==0:
            detailbox('Window',(x-.24,y-.02,2.69),(span*.26,.07,.92))
            detailbox('GlassHighlight',(x+.37,y-.03,3.37),(span*.20,.03,.48))
    # Roof drains and pipes; roof ribs visible from gameplay camera.
    for s in [-1,1]:
        xx=cx+s*(w/2-.28)
        detailbox('Frame',(xx,y-.10,h*.51),(.13,.13,h*.94))
        detailbox('Frame',(xx,cy,h+.29),(.10,d*.83,.10))
    for i in range(6):
        xx=cx-w/2+.6+i*(w-1.2)/5
        if damaged and xx>cx+w*.09:continue
        detailbox('Frame',(xx,cy,h+.28),(.075,d*.91,.085))
    # Roof skylight/vent on intact structure and additional facade band.
    if not damaged:
        detailbox('Frame',(cx-1.8,cy+.25,h+.38),(2.1,1.30,.45))
        detailbox('GlassHighlight',(cx-1.8,cy+.25,h+.62),(1.87,1.06,.10))
        for k in range(4):detailbox('Frame',(cx-2.58+k*.52,cy+.25,h+.69),(.07,1.05,.09))
    detailbox('WallDark',(cx,y-.02,h-.98),(w*.95,.09,.16))
# Add narrow sidewalk contraction joints and darker curb stains, small utility covers.
for xx in np.arange(-30,6,1.9):
    for yy in [-6.0,6.0]:detailbox('Frame',(float(xx),yy,.116),(.018,1.86,.006))
for xx in np.arange(18,33,1.9):
    for yy in [-6.0,6.0]:detailbox('Frame',(float(xx),yy,.116),(.018,1.86,.006))
for x,y in [(-14.3,-2.7),(3.2,2.5),(12.0,-8.1),(21.2,1.8)]:
    detailbox('Frame',(x,y,.021),(.64,.64,.025),.1)
    for k in range(5):detailbox('Cement',(x-.23+k*.115,y,.039),(.027,.48,.008),.1)
# Road damage patches with soft irregular outline, photogrammetry material and localized placement.
vs=[];fs=[]
for x,y,r in [(-21,3.5,1.5),(-11,2.8,1.1),(2.8,-1.1,1.2),(13.2,7.9,1.3),(20,-3.6,1.5),(9.7,-10.9,.8)]:
    k=len(vs)
    for j in range(13):
        t=math.tau*j/13;rr=r*random.uniform(.72,1.17);vs.append((x+rr*math.cos(t),y+.52*rr*math.sin(t),.025))
    fs.append(tuple(range(k,k+13)))
create('Env_RealRoadDamage',vs,fs,P['RoadPatch'])
# Derelict nonfunctional civilian vans, realistic proportions, slanted cabin front.
def van(x,y,n):
    vs=[];fs=[]
    rows=[(-2.2,.78,.48,1.12),(-1.92,.91,.36,1.33),(-1.30,.91,.39,1.43),(-.67,.91,.39,2.12),(1.70,.91,.40,2.12),(2.05,.85,.50,1.98)]
    for a,w,z0,z1 in rows:
        vs.extend([(x+a,y-w,z0),(x+a,y+w,z0),(x+a,y+w,z1-.13),(x+a,y+w-.12,z1),(x+a,y-w+.12,z1),(x+a,y-w,z1-.13)])
    for i in range(len(rows)-1):
        for k in range(6):fs.append((i*6+k,i*6+(k+1)%6,(i+1)*6+(k+1)%6,(i+1)*6+k))
    fs.extend([tuple(range(5,-1,-1)),tuple(range((len(rows)-1)*6,len(rows)*6))])
    create(n+'_Shell',vs,fs,P['Vehicle'])
    # Face window on sloped front panel.
    vs=[(x-1.28,y-.70,1.45),(x-1.28,y+.70,1.45),(x-.71,y+.71,2.06),(x-.71,y-.71,2.06)]
    create(n+'_Windshield',vs,[(0,1,2,3)],P['Window'])
    for s in [-1,1]:
        detailbox('Window',(x-.33,y+s*.922,1.76),(.62,.025,.50))
        detailbox('Frame',(x+.03,y+s*.94,1.10),(.14,.03,.055))
        detailbox('Frame',(x+.36,y+s*.931,1.27),(.07,.025,1.25))
        detailbox('GlassHighlight',(x-2.21,y+s*.57,.92),(.045,.25,.15))
        detailbox('Brick',(x+2.06,y+s*.66,.94),(.045,.15,.22))
    detailbox('Frame',(x-2.25,y,.52),(.20,1.68,.17));detailbox('Frame',(x+2.12,y,.53),(.18,1.70,.19))
    vv=[];ff=[]
    for a in [-1.30,1.28]:
        for s in [-1,1]:
            conegeo(vv,ff,(x+a,y+s*.82,.41),(x+a,y+s*1.03,.41),.39,.39,15)
    create(n+'_Tires',vv,ff,P['Rubber'])
van(23,-2.5,'Env_RealVan_A');van(-27,3.1,'Env_RealVan_B')
for role,(vs,fs) in detail.items():create('Env_RealDetails_'+role,vs,fs,P[role])
# Place a few irregular grass card clusters near the natural yard, based on original leaf texture.
for j,(x,y) in enumerate([(5,8.5),(4.6,11.4),(18.4,-8.2),(31,-9.4),(-1,9.4)]):
    vs=[];fs=[];uv=[]
    for k in range(35):
        a=random.uniform(0,math.tau);center=Vector((x+random.uniform(-.75,.75),y+random.uniform(-.55,.55),random.uniform(.14,.48)))
        u=Vector((math.cos(a),math.sin(a),0));v=Vector((0,0,1));w=random.uniform(.22,.42);h=random.uniform(.30,.60);idx=len(vs)
        for sx,sy in [(-1,-1),(1,-1),(1,1),(-1,1)]:vs.append(tuple(center+u*w*sx*.5+v*h*sy*.5))
        fs.append((idx,idx+1,idx+2,idx+3));uv.extend([(0,0),(1,0),(1,1),(0,1)])
    create('Env_RealShrub_%02d'%j,vs,fs,fol,uv)
# Localized irregular broken concrete around ruin and scuffed facade base.
vs=[];fs=[]
for i in range(52):
    x=random.uniform(-9.6,-5.3);y=random.uniform(8.3,17.8);r=random.uniform(.08,.26);k=len(vs)
    for j in range(5):
        a=math.tau*j/5;rr=r*random.uniform(.65,1.3);vs.append((x+rr*math.cos(a),y+rr*math.sin(a),.03))
    vs.append((x+random.uniform(-r*.35,r*.35),y+random.uniform(-r*.35,r*.35),r*.55))
    for j in range(5):fs.append((k+j,k+(j+1)%5,k+5))
create('Env_RealRubble',vs,fs,P['WallDark'])
# Additional patchy moss at natural edge geometrically separated from tarmac.
for i,(x,y) in enumerate([(3.1,8.6),(5.2,10.8),(19.0,-8.1),(29.2,-9.9),(-31,7.9)]):
    vs=[]
    for k in range(11):
        a=math.tau*k/11;rr=random.uniform(.8,1.5);vs.append((x+rr*math.cos(a),y+rr*.65*math.sin(a),.014))
    create('Env_EdgeMoss_%02d'%i,vs,[tuple(range(11))],P['Ground'])
# Fine hairline cracks: sparse and irregular, contrast deliberately low.
crack=solid('RoadCrack',(.045,.049,.050),.97);vs=[];fs=[]
for i in range(24):
    x=random.uniform(-29,30);y=random.uniform(-4.4,4.4)
    if 6<x<17:continue
    for j in range(random.randint(2,5)):
        nx=x+random.uniform(.18,.65);ny=y+random.uniform(-.33,.33);delta=Vector((nx-x,ny-y,0));length=delta.length
        boxgeo(vs,fs,((x+nx)/2,(y+ny)/2,.028),(length,random.uniform(.014,.025),.004),math.atan2(delta.y,delta.x))
        x=nx;y=ny
create('Env_RealRoadCracks',vs,fs,crack)
# Export original modular environment only, with CC0 map filenames tracked separately.
bpy.ops.object.select_all(action='DESELECT')
for o in env:o.select_set(True)
bpy.context.view_layer.objects.active=env[0]
bpy.ops.export_scene.fbx(filepath=str(out/'Map01_Realism.fbx'),use_selection=True,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='STRIP')
# Match existing camera and character arrangement. Physically plausible daylight with accent soft shadow.
sun=bpy.data.objects['Sun'];fill=bpy.data.objects['SkyFill'];bg=scene.world.node_tree.nodes['Background']
scene.view_settings.view_transform='AgX';scene.view_settings.look='AgX - Medium High Contrast';scene.view_settings.exposure=.35
sun.data.energy=3.9;sun.data.angle=math.radians(3.5);sun.data.color=(1,.93,.82);fill.data.energy=10000;bg.inputs[1].default_value=.8
# Add broad diffuse contact shade via Eevee GTAO-like raytracing where supported.
if hasattr(scene,'eevee') and hasattr(scene.eevee,'use_gtao'):scene.eevee.use_gtao=True
scene.render.resolution_x=1920;scene.render.resolution_y=1080
scene.render.filepath=str(docs/'Map01_Realism_Daylight.png');bpy.ops.render.render(write_still=True)
sun.rotation_euler=(math.radians(59),math.radians(-23),math.radians(-35));sun.data.energy=2.0;sun.data.color=(1,.61,.35);fill.data.energy=11000;fill.data.color=(.59,.74,1);bg.inputs[0].default_value=(.24,.34,.55,1);bg.inputs[1].default_value=.47;scene.view_settings.exposure=.63
for o in scene.objects:
    if o.name.startswith('Dusk street glow'):o.hide_render=False
scene.render.filepath=str(docs/'Map01_Realism_Dusk.png');bpy.ops.render.render(write_still=True)
# Restore daylight; source uses same camera and actual character rigs.
for o in scene.objects:
    if o.name.startswith('Dusk street glow'):o.hide_render=True
sun.rotation_euler=(math.radians(32),math.radians(-28),math.radians(-32));sun.data.energy=3.9;sun.data.color=(1,.93,.82);fill.data.energy=10000;fill.data.color=(1,1,1);bg.inputs[0].default_value=(.48,.58,.68,1);bg.inputs[1].default_value=.8;scene.view_settings.exposure=.35
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Map01_Realism.blend'),compress=True)
previous=json.loads((root/'Docs/Art/TFART05/metrics.json').read_text());metrics=dict(previous)
metrics.update({'modules':len(env),'triangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in env),'materials':len({m.name for o in env for m in o.data.materials if m}),'previous_modules':old_count,'original_tree_count':len(old_tree),'leaf_card_count':sum(len(o.data.polygons) for o in env if o.name.endswith('_Leaves'))})
(docs/'metrics.json').write_text(json.dumps(metrics,indent=2));(root/'Game/Assets/TaskForce/Art/TFART06/Placement.json').write_text(json.dumps(metrics,indent=2))
# Material recipe used by Unity importer.
recipes={}
for o in env:
    for m in o.data.materials:
        if m and m.name.startswith('Real_'):
            recipes[m.name]={'role':m.get('TextureRole','LeafCard' if m==fol else None),'tint':list(m.get('Tint',m.diffuse_color[:3])),'cutout':m==fol}
(root/'Game/Assets/TaskForce/Art/TFART06/MaterialRecipes.json').write_text(json.dumps({'entries':[dict(name=k,**v) for k,v in recipes.items()]},indent=2))
print('TFART06_REALISM',metrics)
