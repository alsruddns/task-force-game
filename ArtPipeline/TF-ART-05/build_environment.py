"""Original modular quarantined-city art vignette. No gameplay or external asset dependencies."""
import bpy, math, sys, json, random, numpy as np
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline'/'TF-ART-05';docs=root/'Docs'/'Art'/'TFART05';tex=root/'Game/Assets/TaskForce/Art/TFART05/Textures'
random.seed(56);rng=np.random.default_rng(182);bpy.ops.wm.read_factory_settings(use_empty=True);scene=bpy.context.scene
N=512;y,x=np.mgrid[:N,:N];u=x/N;v=y/N
def noise(k):
    a=rng.random((k+1,k+1));a[-1,:]=a[0,:];a[:,-1]=a[:,0]
    gx=u*k;gy=v*k;i=gx.astype(int);j=gy.astype(int);fx=gx-i;fy=gy-j
    fx=fx*fx*(3-2*fx);fy=fy*fy*(3-2*fy)
    return (a[j,i]*(1-fx)+a[j,i+1]*fx)*(1-fy)+(a[j+1,i]*(1-fx)+a[j+1,i+1]*fx)*fy
f1=noise(6);f2=noise(22);f3=noise(90);grain=rng.random((N,N));fractal=.45*f1+.30*f2+.17*f3+.08*grain
def png(name,a,linear=False):
    img=bpy.data.images.new(name,width=N,height=N,alpha=True)
    if linear:img.colorspace_settings.name='Non-Color'
    if a.ndim==2:a=np.repeat(a[...,None],3,axis=2)
    img.pixels.foreach_set(np.concatenate([np.clip(a,0,1),np.ones((N,N,1))],axis=-1).astype(np.float32).ravel());img.filepath_raw=str(tex/(name+'.png'));img.file_format='PNG';img.save();img.pack();return img
def material(name,base,rough=.85,kind='stone',metal=0):
    m=bpy.data.materials.new(name);m.diffuse_color=(*base,1);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*base,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
    if kind=='solid':return m
    h=(fractal-.5)*.5
    if kind=='road':tone=.58+fractal*.65;h+=grain*.14
    elif kind=='concrete':tone=.60+fractal*.56;h+=f3*.09
    elif kind=='earth':tone=.50+fractal*.85;h+=f3*.20
    elif kind=='grass':tone=.43+fractal*1.0;h+=grain*.12
    elif kind=='metal':
        stripes=(.5+.5*np.cos(2*math.pi*u*13))**6
        tone=.59+fractal*.45+stripes*.16;h+=stripes*.13
    elif kind=='foliage':tone=.43+fractal*.9;h+=f3*.08
    else:tone=.66+fractal*.52;h+=grain*.07
    col=np.array(base)[None,None,:]*tone[...,None]
    albedo=png(name+'_Albedo',col)
    dy,dx=np.gradient(h);normal=np.stack([-dx*3,-dy*3,np.ones_like(h)],axis=-1);normal/=np.linalg.norm(normal,axis=-1)[...,None]
    norm=png(name+'_Normal',normal*.5+.5,True)
    n=m.node_tree.nodes;links=m.node_tree.links;t=n.new('ShaderNodeTexImage');t.image=albedo;links.new(t.outputs['Color'],p.inputs['Base Color']);q=n.new('ShaderNodeTexImage');q.image=norm;nn=n.new('ShaderNodeNormalMap');nn.inputs['Strength'].default_value=.65;links.new(q.outputs['Color'],nn.inputs['Color']);links.new(nn.outputs['Normal'],p.inputs['Normal'])
    return m
M={}
for name,c,r,k,metal in [
('Asphalt',(.075,.080,.075),.91,'road',0),('Concrete',(.30,.30,.27),.89,'concrete',0),('ConcreteDark',(.19,.19,.17),.90,'concrete',0),('Soil',(.18,.15,.09),.97,'earth',0),('Grass',(.13,.17,.055),.92,'grass',0),('Brick',(.27,.135,.08),.94,'concrete',0),('SteelBlue',(.11,.17,.20),.68,'metal',.25),('SteelRust',(.30,.13,.07),.82,'metal',.18),('SteelOlive',(.14,.18,.10),.76,'metal',.2),('Canvas',(.20,.22,.135),.93,'concrete',0),('Wood',(.22,.15,.08),.94,'earth',0),('Foliage',(.09,.17,.055),.92,'foliage',0),('FoliageGold',(.19,.22,.07),.92,'foliage',0),('Bark',(.115,.08,.045),.93,'earth',0),('DarkMetal',(.045,.06,.06),.72,'solid',.25),('Glass',(.027,.055,.065),.3,'solid',.22),('Marking',(.47,.43,.29),.91,'solid',0),('Crack',(.034,.028,.020),.98,'solid',0),('Rubble',(.33,.28,.21),.96,'earth',0),('White',(.47,.46,.39),.9,'solid',0)]:
    M[name]=material('Env_'+name,c,r,k,metal)
# Creation helpers with tile UV projection consistent across world-oriented surfaces.
groups={}
def collect(o,g):
    groups.setdefault(g,[]).append(o);return o
def uv(o,scale=.5):
    me=o.data;uv=me.uv_layers.active or me.uv_layers.new(name='SurfaceUV')
    for p in me.polygons:
        axis=max(range(3),key=lambda i:abs(p.normal[i]));a,b=[i for i in range(3) if i!=axis]
        for li in p.loop_indices:
            co=me.vertices[me.loops[li].vertex_index].co;uv.data[li].uv=(co[a]*scale,co[b]*scale)
def box(n,loc,size,ma,g,bevel=.025,rot=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=n;o.dimensions=size;o.rotation_euler[2]=rot;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    if bevel:
        b=o.modifiers.new('Edge','BEVEL');b.width=bevel;b.segments=1;bpy.ops.object.modifier_apply(modifier=b.name)
    o.data.materials.append(M[ma]);uv(o);return collect(o,g)
def mesh(n,verts,faces,ma,g):
    d=bpy.data.meshes.new(n);d.from_pydata(verts,[],faces);d.update();o=bpy.data.objects.new(n,d);scene.collection.objects.link(o);d.materials.append(M[ma]);uv(o);return collect(o,g)
def plane(n,x0,y0,x1,y1,z,ma,g):
    return mesh(n,[(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)],[(0,1,2,3)],ma,g)
def cylinder(n,loc,r,depth,ma,g,vertices=8,rot=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=r,depth=depth,location=loc);o=bpy.context.object;o.name=n
    if rot:o.rotation_euler=rot
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.data.materials.append(M[ma]);uv(o);return collect(o,g)
def branch(a,b,r,ma,g):
    q=Vector(b)-Vector(a);o=cylinder('Branch',(Vector(a)+Vector(b))*.5,r,q.length,ma,g,7,q.to_track_quat('Z','Y').to_euler());return o
def ico(n,loc,s,ma,g):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=loc);o=bpy.context.object;o.name=n;o.scale=s
    for v in o.data.vertices:v.co*=random.uniform(.8,1.16)
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.data.materials.append(M[ma]);uv(o);return collect(o,g)
# Terrain footprint 72x60, framed neighborhood area approx 50x35.
plane('Ground',-75,-75,75,75,-.03,'Soil','Ground')
plane('MainRoad',-75,-4.9,75,4.9,.004,'Asphalt','Road')
plane('CrossRoad',8,-75,16,75,.006,'Asphalt','Road')
for y0,y1 in [(-7.0,-5.0),(5,7)]:
    for xa,xb in [(-75,6.1),(17.8,75)]:
        plane('Sidewalk',xa,y0,xb,y1,.11,'Concrete','Street')
        box('Kerb',((xa+xb)/2,(y0 if y0>0 else y1),.09),(xb-xa,.20,.19),'ConcreteDark','Street',.035)
for x0,x1 in [(6.1,7.9),(16,17.8)]:
    for ya,yb in [(-75,-7),(7,75)]:
        plane('Sidewalk',x0,ya,x1,yb,.105,'Concrete','Street')
for x0 in range(-34,34,4):
    if 8<x0<16:continue
    box('Faded lane stripe',(x0,0,.015),(2.3,.12,.012),'Marking','Markings',0)
for y0 in range(-28,29,4):
    if abs(y0)<6:continue
    box('Cross lane stripe',(12,y0,.016),(.12,2.3,.012),'Marking','Markings',0)
for x0 in [6.4,17.0]:
    for z in range(7):box('Crosswalk',(x0,-3.7+z*1.1,.022),(.55,.60,.015),'Marking','Markings',0)
# Large block paving and uneven pavement repairs.
plane('Depot paving',-31,7,-2,24,.02,'ConcreteDark','Yard')
plane('Forward plaza',-30,-23,6,-7,.02,'ConcreteDark','Yard')
plane('Rear industrial pad',17.8,7,34,24,.02,'ConcreteDark','Yard')
for i in range(42):
    xx=random.uniform(-30,31);yy=random.uniform(-4.7,4.7)
    if 6<xx<18:continue
    pts=[(xx,yy,.020)]
    for j in range(random.randint(3,6)):
        xx+=random.uniform(.1,.6);yy+=random.uniform(-.6,.6);pts.append((xx,yy,.020))
    for a,b in zip(pts,pts[1:]):
        q=Vector(b)-Vector(a);box('Hairline asphalt crack',(Vector(a)+Vector(b))*.5,(q.length,.016+random.random()*.025,.006),'Crack','RoadWear',0,math.atan2(q.y,q.x))
for i in range(26):
    xx=random.uniform(-32,32);yy=random.choice([-1,1])*random.uniform(2.8,4.6)
    box('Road repair',(xx,yy,.011),(random.uniform(.4,1.7),random.uniform(.22,.85),.006),'ConcreteDark','RoadWear',0,random.uniform(-.25,.25))
# Buildings: room modules are separated, realistic door/window proportions with wall segments.
def warehouse(cx,cy,w,d,h,g,ruined=False):
    box('Foundation',(cx,cy,.15),(w,d,.30),'ConcreteDark',g)
    box('Back wall',(cx,cy+d/2,h/2),(w,.30,h),'Concrete',g)
    for sign in [-1,1]:
        x=cx+sign*w/2
        if ruined and sign==1:
            box('Broken side wall',(x,cy+d*.26,.95),(.30,d*.48,1.9),'Brick',g)
            box('Side pillar',(x,cy+d*.43,2.4),(.42,.55,4.8),'ConcreteDark',g)
            box('Fractured upper beam',(x,cy+d*.17,4.7),(.45,d*.50,.45),'ConcreteDark',g,rot=.01)
        else:
            box('Side wall',(x,cy,h*.5),(.30,d,h),'Concrete',g)
    y=cy-d/2; bays=4; span=w/bays
    for i in range(bays):
        x=cx-w/2+span*(i+.5)
        if ruined and i==2:
            box('Low broken wall',(x,y,.50),(span*.82,.30,1),'Brick',g)
            continue
        box('Front lower wall',(x,y,.46),(span*.88,.30,.92),'Concrete',g)
        box('Front lintel',(x,y,h-.66),(span*.90,.31,1.32),'Concrete',g)
        for s in [-1,1]:
            box('Front frame',(x+s*span*.43,y,h*.5),(.35,.40,h),'ConcreteDark',g)
        if i==1 and not ruined:
            box('Closed depot shutter',(x,y+.14,2.1),(span*.76,.10,3.45),'SteelBlue',g,.02)
            for k in range(9):box('Shutter horizontal',(x,y-.03,.55+k*.35),(span*.76,.035,.035),'DarkMetal',g,.005)
        else:
            box('Window panel',(x,y+.10,h*.53),(span*.72,.095,h-2.25),'Glass',g,.01)
            for a in [-1,0,1]:box('Window mullion',(x+a*span*.23,y-.03,h*.53),(.06,.08,h-2.25),'DarkMetal',g,.001)
    # Roof panels: damaged warehouse leaves an open slice behind parapet.
    if ruined:
        box('Remaining roof',(cx-w*.20,cy+d*.05,h+.12),(w*.60,d*.94,.25),'SteelRust',g,.025)
        box('Roof end beam',(cx+w*.11,cy,h+.06),(.35,d,.36),'ConcreteDark',g,.02)
        for i in range(3):box('Exposed roof crossbeam',(cx+w*.26,cy-d*.35+i*d*.30,h+.06),(w*.38,.27,.25),'DarkMetal',g,.01)
    else:
        box('Roof slab',(cx,cy,h+.12),(w+.32,d+.32,.26),'ConcreteDark',g,.03)
        for s in [-1,1]:
            box('Roof parapet',(cx+s*(w/2-.1),cy,h+.43),(.20,d,.55),'Concrete',g,.02)
            box('Parapet',(cx,cy+s*(d/2-.10),h+.43),(w,.20,.55),'Concrete',g,.02)
        box('Roof ventilation',(cx+1.8,cy+.5,h+.53),(2,1.45,.80),'SteelBlue',g,.05)
        for i in range(5):box('Vent grille',(cx+1.2+i*.26,cy-.25,h+.56),(.11,.03,.48),'DarkMetal',g,.005)
        cylinder('Roof exhaust',(cx-2,cy+1.5,h+.6),.26,1.0,'SteelRust',g,12)
    box('Entry canopy',(cx-w*.18,y-.48,3.55),(w*.27,1.1,.18),'SteelOlive',g,.02)
    box('Facility sign',(cx,y-.19,h-.45),(w*.38,.10,.45),'SteelBlue',g,.03)
    for i in range(5):box('Sign strip',(cx-w*.13+i*w*.06,y-.25,h-.45),(.18,.03,.09),'White',g,0)
warehouse(-15,14,14,10,5.8,'Warehouse_A',True)
warehouse(24,13.4,11.6,10,5.3,'Warehouse_B',False)
warehouse(-23,-17,11,8,4.7,'Office_C',False)
# Small disused utility kiosk with gabled roof.
def kiosk(x,y,g):
    box('Kiosk',(x,y,1.35),(3.4,3.2,2.7),'Concrete',g,.025)
    box('Kiosk door',(x+.85,y-1.62,1.1),(.8,.08,2.2),'SteelBlue',g)
    box('Kiosk glass',(x-.68,y-1.62,1.48),(1.1,.08,.95),'Glass',g)
    for s in [-1,1]:
        box('Gable roof',(x+s*.83,y,2.95),(1.93,3.65,.20),'SteelRust',g,.01)
kiosk(-1,12,'Kiosk')
# Original corrugated cargo modules and abandoned freight crates.
def container(x,y,z,ma,g,rot=0):
    # complete cargo silhouette using a rigid box and decorative ribs.
    c=Vector((x,y,z+1.24));ca=math.cos(rot);sa=math.sin(rot)
    def p(a,b,h):return (x+a*ca-b*sa,y+a*sa+b*ca,z+h)
    box('Cargo shell',c,(5.8,2.35,2.48),ma,g,.04,rot)
    for s in [-1,1]:
        for i in range(13):
            box('Corrugated rib',p(-2.65+i*.43,s*1.18,1.23),(.07,.085,2.30),ma,g,.008,rot)
    for a in [-1,1]:
        for b in [-1,1]:
            box('Cargo corner',p(a*2.89,b*1.15,1.24),(.15,.15,2.5),'DarkMetal',g,.01,rot)
    box('Cargo door',p(2.94,0,1.24),(.06,2.06,2.15),ma,g,.015,rot)
    for b in [-.55,.55]:box('Door stripe',p(2.99,b,1.24),(.06,.065,2.05),'DarkMetal',g,0,rot)
container(-4,19,0,'SteelRust','Cargo_Rust')
container(2,19,0,'SteelBlue','Cargo_Blue')
container(2,22,0,'SteelOlive','Cargo_Olive')
container(-17,-9,0,'SteelOlive','Cargo_Plaza',rot=.10)
# Pitched canvas shelters in yard; purely scenic.
def tent(x,y,w,d,g):
    z0=.05;z1=2.0;z2=3.15;hw=w/2;hd=d/2
    vert=[(x-hw,y-hd,z0),(x+hw,y-hd,z0),(x+hw,y+hd,z0),(x-hw,y+hd,z0),(x-hw,y-hd,z1),(x+hw,y-hd,z1),(x+hw,y+hd,z1),(x-hw,y+hd,z1),(x,y-hd,z2),(x,y+hd,z2)]
    mesh('Canvas shelter',vert,[(0,3,7,4),(1,5,6,2),(4,7,9,8),(5,8,9,6),(3,2,6,9,7),(0,4,8,5,1)],'Canvas',g)
    box('Entrance flap',(x,y-hd-.025,1.10),(1.85,.035,2.02),'DarkMetal',g,.025)
    for s in [-1,1]:
        branch((x+s*hw,y-hd,0),(x+s*hw,y-hd,2.05),.045,'DarkMetal',g)
        branch((x+s*hw,y+hd,0),(x+s*hw,y+hd,2.05),.045,'DarkMetal',g)
tent(-6,-16,5,5.5,'Shelter_A');tent(1,-17.5,5,5.2,'Shelter_B')
# Weathered walls, concrete blocks, separated modular street furniture and wood pallets.
for i in range(10):
    x=-28+i*2.3; box('Yard wall segment',(x,8.0,.85),(2.04,.32,1.7),'Concrete', 'Yard_Wall',.055)
    if i%3==0:box('Wall post',(x-1.1,8.0,1.13),(.40,.48,2.26),'ConcreteDark','Yard_Wall',.035)
for i in range(8):
    x=19.0+i*1.65;box('Abandoned concrete block',(x,-6.7,.47),(1.45,.72,.90),'ConcreteDark','Roadside',.09)
for i in range(14):
    x=random.uniform(-26,-9);y=random.uniform(-12,-7.4);d=random.uniform(.4,.85)
    box('Freight crate',(x,y,d/2+.05),(d,d,d),'Wood','Crates',.035,random.uniform(-.5,.5))
for i in range(5):
    x=3+i*.9;y=-8.3
    cylinder('Drum',(x,y,.49),.30,.90,'SteelRust','Drums',12)
    for z in [.21,.76]:cylinder('Drum rim',(x,y,z),.317,.055,'DarkMetal','Drums',12)
# Pavement drains, sparse street lamps (not weapon or tactical systems).
for x in [-24,-2,21]:
    for y0 in [-6.6,6.6]:
        cylinder('Street post',(x,y0,2.15),.065,4.3,'DarkMetal','StreetLamps',8)
        branch((x,y0,4.20),(x,y0*.82,4.3),.055,'DarkMetal','StreetLamps')
        box('Lamp head',(x,y0*.82,4.30),(.36,.62,.17),'DarkMetal','StreetLamps',.04)
        box('Drain grate',(x+.8,y0,.125),(.7,.37,.025),'DarkMetal','Street',.005)
        for j in range(5):box('Drain slot',(x+.55+j*.12,y0,.148),(.05,.30,.022),'ConcreteDark','Street',0)
# Abandoned civilian utility cart silhouettes without technical details.
def cart(x,y,g,rot=0):
    box('Utility cart base',(x,y,.55),(3.3,1.65,.62),'SteelRust',g,.17,rot)
    box('Utility cab',(x-.71,y,1.20),(1.47,1.53,1.20),'SteelBlue',g,.17,rot)
    box('Cab glass',(x-1.45,y,1.42),(.055,1.19,.56),'Glass',g,.03,rot)
    for a in [-1,1]:
        for s in [-1,1]:cylinder('Wheel',(x+a*1.03,y+s*.85,.39),.39,.23,'DarkMetal',g,14,(math.pi/2,0,0))
cart(23,-2.5,'CivilianCart');cart(-27,3.1,'CivilianCartB')
# Ground debris: small realistic-scale rubble fragments near damaged wall.
for i in range(70):
    xx=random.uniform(-9.2,-5.2);yy=random.uniform(7.5,18.5);s=random.uniform(.08,.34)
    ico('Concrete fragment',(xx,yy,s*.42),(s, s*.7,s*.48),random.choice(['Rubble','Concrete','Brick']),'Rubble')
# Vegetation patches irregularly placed outside paved surfaces.
for i in range(34):
    x=random.uniform(-34,34);y=random.choice([-1,1])*random.uniform(7.5,28)
    if (y>7 and (-31<x<-2 or x>17)) or (y< -7 and -30<x<6) or 6<x<18:continue
    rx=random.uniform(1.1,3.4);ry=random.uniform(.7,2.1);points=[]
    for j in range(12):
        t=math.tau*j/12;r=random.uniform(.75,1.15);points.append((x+rx*math.cos(t)*r,y+ry*math.sin(t)*r,.005))
    mesh('Irregular grass island',points,[tuple(range(len(points)))],'Grass','GreenPatches')
def tree(x,y,h,g):
    trunk=.13*h/4;branch((x,y,0),(x+.12,y-.05,h*.68),trunk,'Bark',g)
    for i in range(13):
        a=math.tau*i/13+random.random()*.3;r=h*random.uniform(.14,.24)
        pos=(x+math.cos(a)*r,y+math.sin(a)*r,h*.69+random.uniform(-.45,.45))
        branch((x+.10,y,h*.37),pos,trunk*.48,'Bark',g)
        ico('Canopy cluster',pos,(h*.18,h*.16,h*.19),random.choice(['Foliage','FoliageGold']),g)
    ico('Crown',(x,y,h*.90),(h*.30,h*.27,h*.25),'Foliage',g)
for i,(x0,y0,h) in enumerate([(-31,-8,4.1),(-32,7.9,4.3),(-30,25,5),(-22,25,4.6),(-9,26,4.8),(4,25,4.8),(19,26,5.0),(31,23,4.7),(31,-9,4.4),(23,-17,4.2),(20,-24,4.9),(33,-21,4.6),(-13,-26,4.6),(-2,-25,4.4),(5,9.5,3.4),(-2,9.6,3.8),(3,12.8,4.3),(19,-8.6,3.7)]):tree(x0,y0,h,'Tree_%02d'%i)
# Brush clusters and tufts use sparse low cost triangles.
for i in range(32):
    xx=random.uniform(-34,34);yy=random.choice([-1,1])*random.uniform(7.8,27)
    if (yy>7 and (-31<xx<-2 or xx>17)) or (yy< -7 and -30<xx<6) or 6<xx<18:continue
    for j in range(5):ico('Low brush',(xx+random.uniform(-.5,.5),yy+random.uniform(-.5,.5),random.uniform(.14,.30)),(.32,.28,.23),random.choice(['Foliage','FoliageGold']),'Brush')
# Reclaimed grassy roadside detail: tapered blade clumps and natural worn vegetation.
for j in range(200):
    x0=random.choice([random.uniform(-5,5),random.uniform(18,31)])
    y0=random.choice([random.uniform(8,15),random.uniform(-20,-8)])
    if y0>7 and x0>17:continue
    if y0< -7 and x0<6:continue
    for k in range(3):
        dx=random.uniform(-.19,.19);dy=random.uniform(-.19,.19);h=random.uniform(.16,.43)
        a=random.uniform(0,math.tau);w=.045;xx=x0+dx;yy=y0+dy
        mesh('Grass blade',[(xx-w*math.cos(a),yy-w*math.sin(a),.018),(xx+w*math.cos(a),yy+w*math.sin(a),.018),(xx+.12*math.sin(a),yy-.12*math.cos(a),h)],[(0,1,2)],'FoliageGold' if k==0 else 'Foliage','GrassTufts')
# Extra utility architecture to create natural wear rather than empty plazas.
for i in range(9):
    xx=-21.4+i*1.25
    box('Damaged parapet lip',(xx,19.0,6.02),(.95,.30,.45),'ConcreteDark','Warehouse_A',.035)
for j in range(12):
    x0=random.uniform(-25,-10);y0=random.uniform(-11.5,-8);s=random.uniform(.05,.10)
    box('Weathered fragments',(x0,y0,s*.6),(.22,.10,s),'Rubble','YardWear',.016,random.uniform(0,math.tau))
# Additional realistic civil cart silhouette detailing.
for x0,y0,g in [(23,-2.5,'CivilianCart'),(-27,3.1,'CivilianCartB')]:
    box('Utility lower bumper',(x0-1.72,y0,.42),(.18,1.55,.19),'DarkMetal',g,.025)
    box('Utility rear bumper',(x0+1.72,y0,.42),(.18,1.55,.19),'DarkMetal',g,.025)
    for sign in [-1,1]:
        box('Side glass',(x0-.73,y0+sign*.78,1.45),(.76,.035,.45),'Glass',g,.035)
        box('Door panel',(x0-.73,y0+sign*.80,.91),(.95,.035,.58),'SteelBlue',g,.02)
        box('Headlight',(x0-1.72,y0+sign*.52,.73),(.035,.24,.17),'White',g,.025)
        box('Rear light',(x0+1.72,y0+sign*.52,.73),(.035,.24,.13),'SteelRust',g,.025)
        for a in [-1,1]:
            cylinder('Wheel hub',(x0+a*1.03,y0+sign*.982,.39),.19,.04,'DarkMetal',g,10,(math.pi/2,0,0))
# Combine each logical scene module for sensible renderer count; original generated source remains reproducible.
env=[]
for name,objs in groups.items():
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objs:obj.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    if len(objs)>1:bpy.ops.object.join()
    obj=bpy.context.object;obj.name='Env_'+name;obj['Module']=name;env.append(obj)
# Static modular FBX, no characters or scene lighting bundled.
bpy.ops.object.select_all(action='DESELECT')
for o in env:o.select_set(True)
bpy.context.view_layer.objects.active=env[0]
bpy.ops.export_scene.fbx(filepath=str(out/'Map01_Vignette.fbx'),use_selection=True,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='STRIP')
# Existing actual GNM body/rig assets imported by loading Blender data, not remade.
def load_template(file):
    with bpy.data.libraries.load(str(file),link=False) as (src,dst):dst.objects=src.objects
    objects=[o for o in dst.objects if o and o.type in {'ARMATURE','MESH'}];r=next(o for o in objects if o.type=='ARMATURE')
    return r,[o for o in objects if o.type=='MESH']
human,hm=load_template(out/'Rifleman_Ethan_Hood.blend')
infected,im=load_template(root/'ArtPipeline/TF-ART-03/Infected_Grunt_Polished.blend')
def instantiate(template,parts,name,x,y,angle,armor=None,held=None,face=None,frame=8):
    r=template.copy();r.data=template.data;scene.collection.objects.link(r);r.name=name+'_Rig'
    r.location=(x,y,.04);r.rotation_euler[2]=angle
    if r.animation_data:
        action=r.animation_data.action
        # choose actual stored Walk clip for representation, preserving animation.
        prefix='Infected_Grunt' if name.startswith('Infected') else 'Rifleman_Ethan'
        a=next((a for a in bpy.data.actions if a.name.startswith(prefix) and '_Walk' in a.name),None)
        if a:r.animation_data.action=a
    for p in parts:
        n=p.name.split('.')[0]
        if not (n.startswith('Base_') or armor and n.startswith(armor+'_') or held and n.startswith(held+'_') or face and n=='Face_'+face):continue
        o=p.copy();o.data=p.data;scene.collection.objects.link(o);o.parent=r
        for modifier in o.modifiers:
            if modifier.type=='ARMATURE':modifier.object=r
        o.hide_render=False;o.hide_viewport=False
    return r
units=[]
def add(name,x,y,angle,armor=None,held=None,face=None):
    isenemy=name.startswith('Infected');instantiate(infected if isenemy else human,im if isenemy else hm,name,x,y,angle,armor,held,face)
    units.append({'name':name,'x':x,'y':y,'angle':angle,'armor':armor,'held':held,'face':face,'infected':isenemy})
# Scene composition only, not tactical arrangement: figures scale the original neighborhood.
for i,(x0,y0,armor,held,face) in enumerate([(-9,-2.9,'Light','Amber','Hood'),(-6.7,-3.1,'Heavy','Ice','Goggles'),(-4.8,-1.6,'Light','Amber','Shades'),(-8.2,-.9,'Heavy','Ice','Hood'),(-1.8,-3.1,'Light','Amber','Hood'),(-11.2,-4.0,'Light','Amber','Goggles')]):
    add('Operator_%02d'%i,x0,y0,-.35+i*.20,armor,held,face)
for i,(x0,y0) in enumerate([(3.8,3.4),(6.1,1.8),(9.0,5.7),(13.7,6.1),(20.5,4.6)]):add('Infected_%02d'%i,x0,y0,2.1+i*.28)
scene.frame_set(8)
# Lighting: consistent directional sun, broad sky fill and gentle warm/cool dusk.
scene.render.engine='BLENDER_EEVEE';scene.render.resolution_x=1920;scene.render.resolution_y=1080;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('OutdoorSky');world.use_nodes=True;scene.world=world;bg=world.node_tree.nodes['Background']
sun_data=bpy.data.lights.new('Sun','SUN');sun=bpy.data.objects.new('Sun',sun_data);scene.collection.objects.link(sun)
sun.rotation_euler=(math.radians(32),math.radians(-28),math.radians(-32));sun_data.angle=math.radians(7);sun_data.energy=4.5;sun_data.color=(1,.91,.77)
bg.inputs[0].default_value=(.48,.58,.68,1);bg.inputs[1].default_value=.70
# Ambient fill from huge area sources to soften shadows.
fill_data=bpy.data.lights.new('SkyFill','AREA');fill_data.energy=18000;fill_data.shape='DISK';fill_data.size=45
fill=bpy.data.objects.new('SkyFill',fill_data);scene.collection.objects.link(fill);fill.location=(-12,8,30);fill.rotation_euler=(Vector((0,0,0))-fill.location).to_track_quat('-Z','Y').to_euler()
camd=bpy.data.cameras.new('RTS_Quarter');cam=bpy.data.objects.new('RTS_Quarter',camd);scene.collection.objects.link(cam);scene.camera=cam
camd.type='ORTHO';camd.ortho_scale=49;cam.location=(25,-47,54);cam.rotation_euler=(Vector((-1,2,.6))-cam.location).to_track_quat('-Z','Y').to_euler()
scene.view_settings.view_transform='AgX';scene.view_settings.look='AgX - Medium High Contrast';scene.view_settings.exposure=.85
scene.render.filepath=str(docs/'Map01_Daylight.png');bpy.ops.render.render(write_still=True)
# Dusk: no combat effects, only cool ambient and muted sun.
sun.rotation_euler=(math.radians(59),math.radians(-23),math.radians(-35));sun_data.energy=2.4;sun_data.color=(1,.57,.31);bg.inputs[0].default_value=(.23,.34,.55,1);bg.inputs[1].default_value=.47;fill_data.energy=11000;fill_data.color=(.56,.72,1);scene.view_settings.exposure=1.0
for x0 in [-24,-2,21]:
    for y0 in [-6.6,6.6]:
        ld=bpy.data.lights.new('Dusk street glow','POINT');ld.energy=620;ld.color=(1,.68,.35);ld.shadow_soft_size=.55
        lo=bpy.data.objects.new('Dusk street glow',ld);scene.collection.objects.link(lo);lo.location=(x0,y0*.82,4.10)
scene.render.filepath=str(docs/'Map01_Dusk.png');bpy.ops.render.render(write_still=True)
# Restore daylight for edit-ready .blend.
for l in bpy.data.objects:
    if l.name.startswith('Dusk street glow'):l.hide_render=True
sun.rotation_euler=(math.radians(32),math.radians(-28),math.radians(-32));sun_data.energy=4.5;sun_data.color=(1,.91,.77);bg.inputs[0].default_value=(.48,.58,.68,1);bg.inputs[1].default_value=.70;fill_data.energy=18000;fill_data.color=(1,1,1);scene.view_settings.exposure=.85
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Map01_Vignette.blend'),compress=True)
metrics={'modules':len(env),'triangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in env),'materials':len(M),'units':units,'camera':{'location':[25,-47,54],'target':[-1,2,.6],'ortho_width':49},'resolution':[1920,1080]}
(docs/'metrics.json').write_text(json.dumps(metrics,indent=2));(root/'Game/Assets/TaskForce/Art/TFART05/Placement.json').write_text(json.dumps(metrics,indent=2))
print('TFART05_ENVIRONMENT',metrics)
