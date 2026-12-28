"""Original nonfunctional cosmetic face accessories, fitted on existing GNM head; no external assets."""
import bpy, sys, math, json
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline'/'TF-ART-04';docs=root/'Docs'/'Art'/'TFART04'
ns={};exec((root/'ArtPipeline/TF-ART-02/build_modular.py').read_text().split('result=[generate(')[0],ns)
bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline/TF-ART-03/Rifleman_Ethan_Polished.blend'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
base=[o for o in bpy.context.scene.objects if o.type=='MESH']
mat=ns['material'];skin=ns['skin']
frame=mat('Face_Frame',(.025,.031,.030),.58)
lens=mat('Face_Lens',(.012,.020,.022),.22)
goggle=mat('Face_GoggleFrame',(.065,.085,.080),.70)
glen=mat('Face_GoggleLens',(.040,.076,.084),.38)
cover=mat('Face_CoverFabric',(.022,.030,.025),.88)
edge=mat('Face_CoverEdge',(.055,.070,.050),.72)
# Original faceted wrap surfaces; coordinates are purely cosmetic geometry in Blender meters.
def surface(n,points,thickness,material,bevel=.0014):
    vertices=[(x,y,z) for x,y,z in points]+[(x,y+thickness,z) for x,y,z in points]
    k=len(points);faces=[tuple(range(k-1,-1,-1)),tuple(range(k,2*k))]+[(i,(i+1)%k,(i+1)%k+k,i+k) for i in range(k)]
    mesh=bpy.data.meshes.new(n);mesh.from_pydata(vertices,[],faces);mesh.update()
    o=bpy.data.objects.new(n,mesh);bpy.context.collection.objects.link(o);o.data.materials.append(material)
    bpy.context.view_layer.objects.active=o;o.select_set(True)
    b=o.modifiers.new('Rounded rim','BEVEL');b.width=bevel;b.segments=2;bpy.ops.object.modifier_apply(modifier=b.name)
    o.select_set(False)
    for p in o.data.polygons:p.use_smooth=True
    return o
def line(n,points,r,material):
    c=bpy.data.curves.new(n,'CURVE');c.dimensions='3D';c.resolution_u=10;c.bevel_depth=r;c.bevel_resolution=2
    s=c.splines.new('POLY');s.points.add(len(points)-1)
    for p,co in zip(s.points,points):p.co=(*co,1)
    o=bpy.data.objects.new(n,c);bpy.context.collection.objects.link(o);o.data.materials.append(material);bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.convert(target='MESH');return bpy.context.object
def panel_points(cx,cz,w,h,y,tilt=0):
    shape=[(-.48,.35),(-.28,.50),(.34,.47),(.49,.27),(.46,-.33),(.20,-.50),(-.30,-.45),(-.49,-.20)]
    return [(cx+a*w,y+abs(a)*.002+tilt*a,cz+b*h) for a,b in shape]
def combine(parts,n):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name=n
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    skin(o,rig,'head','FaceAccessory')
    return o
def glasses():
    parts=[]
    for sign in [-1,1]:
        cx=sign*.031
        parts.append(surface('GlassesRim',panel_points(cx,1.604,.052,.028,-.141,sign*.012),.006,frame,.002))
        parts.append(surface('GlassesLens',panel_points(cx,1.604,.045,.021,-.143,sign*.012),.002,lens,.001))
        parts.append(line('Temple',[(sign*.055,-.134,1.61),(sign*.072,-.096,1.61),(sign*.076,-.046,1.60),(sign*.070,-.012,1.59)],.0032,frame))
    parts.append(line('Bridge',[(-.009,-.142,1.612),(0,-.146,1.614),(.009,-.142,1.612)],.003,frame))
    return combine(parts,'Face_Shades')
def goggles():
    parts=[]
    for sign in [-1,1]:
        cx=sign*.032
        parts.append(surface('GoggleRim',panel_points(cx,1.604,.064,.041,-.145,sign*.016),.011,goggle,.0035))
        parts.append(surface('GoggleLens',panel_points(cx,1.604,.053,.032,-.148,sign*.016),.003,glen,.0018))
        parts.append(line('GoggleBand',[(sign*.059,-.137,1.607),(sign*.078,-.080,1.610),(sign*.083,-.022,1.607),(sign*.065,.032,1.608),(0,.050,1.608)],.005,goggle))
    parts.append(line('Bridge',[(-.010,-.146,1.612),(0,-.150,1.618),(.010,-.146,1.612)],.005,goggle))
    return combine(parts,'Face_Goggles')
def mask():
    parts=[]
    # Distinctive smooth angular fictional face-cover silhouette, no functional components.
    # Fitted curved grid covering the face envelope (no protruding cheeks/nose).
    rows=[(1.584,.058,[-.169,-.168,-.141,-.132]),(1.562,.069,[-.174,-.172,-.145,-.137]),(1.540,.069,[-.160,-.159,-.145,-.137]),(1.520,.061,[-.159,-.159,-.145,-.126]),(1.500,.042,[-.153,-.151,-.135,-.112])]
    def profile(x,ys):
        a=abs(x); k=min(2,int(a/.02)); t=max(0,min(1,(a-k*.02)/.02))
        return ys[k]*(1-t)+ys[k+1]*t
    v=[]
    for z,w,ys in rows:
        for k in range(9):
            x=w*(k-4)/4;v.append((x,profile(x,ys),z))
    f=[(r*9+k,r*9+k+1,(r+1)*9+k+1,(r+1)*9+k) for r in range(4) for k in range(8)]
    m=bpy.data.meshes.new('CoverSurface');m.from_pydata(v,[],f);m.update();o=bpy.data.objects.new('CoverSurface',m);bpy.context.collection.objects.link(o);o.data.materials.append(cover)
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    so=o.modifiers.new('Visual thickness','SOLIDIFY');so.thickness=.003;bpy.ops.object.modifier_apply(modifier=so.name)
    for p in o.data.polygons:p.use_smooth=True
    parts.append(o)
    boundary=list(range(9))+[17,26,35,44]+list(range(43,35,-1))+[27,18,9,0]
    parts.append(line('CoverRim',[v[k] for k in boundary],.0022,edge))
    for sign in [-1,1]:
        parts.append(line('CoverSide',[(sign*.069,-.137,1.562),(sign*.079,-.027,1.566),(sign*.065,.013,1.552)],.0036,cover))
        k=2 if sign<0 else 6
        parts.append(line('CoverSeam',[(v[r*9+k][0],v[r*9+k][1]-.001,v[r*9+k][2]) for r in range(5)],.0014,edge))
    # Slim dark brow visor as part of this full face-cover cosmetic variant.
    visor=[(-.063,-.132,1.622),(-.037,-.145,1.625),(0,-.149,1.622),(.037,-.145,1.625),(.063,-.132,1.622),(.060,-.133,1.591),(.025,-.146,1.589),(0,-.145,1.597),(-.025,-.146,1.589),(-.060,-.133,1.591)]
    parts.append(surface('CoverVisorFrame',visor,.006,frame,.0024))
    inset=[(x*.91,y-.0018,1.606+(z-1.606)*.75) for x,y,z in visor]
    parts.append(surface('CoverVisorLens',inset,.0018,lens,.0014))
    for sign in [-1,1]:
        parts.append(line('VisorBand',[(sign*.061,-.133,1.608),(sign*.079,-.060,1.609),(sign*.070,.02,1.605)],.004,goggle))
    return combine(parts,'Face_Cover')
accessories=[glasses(),goggles(),mask()]
tri=lambda o:sum(len(p.vertices)-2 for p in o.data.polygons)
counts={o.name:{'triangles':tri(o),'materials':len(o.data.materials)} for o in accessories}
allmesh=base+accessories
idle=next(a for a in bpy.data.actions if a.name.endswith('_Idle'));hit=next(a for a in bpy.data.actions if a.name.endswith('_Hit'))
rig.animation_data.action=idle;bpy.context.scene.frame_set(1)
for o in allmesh:o.hide_render=False;o.hide_viewport=False
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Rifleman_Ethan_Face.blend'))
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
for o in allmesh:o.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(out/'Rifleman_Ethan_Face.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.0,path_mode='STRIP')
s=ns['set_studio']();s.render.resolution_x=s.render.resolution_y=1200
for title,face,armor,held in [('Shades','Face_Shades','Light','Amber'),('Goggles','Face_Goggles','Heavy','Ice'),('FaceCover','Face_Cover','Heavy','Ice')]:
    ns['select_config'](base,armor,held)
    for o in accessories:o.hide_render=o.name!=face
    rig.animation_data.action=idle;s.frame_set(11)
    s.camera.data.ortho_scale=.60;s.camera.location=(1.25,-4.2,1.90);s.camera.rotation_euler=(Vector((0,0,1.55))-s.camera.location).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=str(docs/(title+'_Close.png'));bpy.ops.render.render(write_still=True)
    s.camera.location=(2.8,-4.6,3.5);s.camera.rotation_euler=(Vector((0,0,.88))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=2.2
    s.render.filepath=str(docs/(title+'_RTS.png'));bpy.ops.render.render(write_still=True)
(docs/'metrics.json').write_text(json.dumps({'bones':len(rig.data.bones),'base_parts':len(base),'accessories':counts,'unique_materials':6},indent=2))
print('TFART04_GEOMETRY',counts)
