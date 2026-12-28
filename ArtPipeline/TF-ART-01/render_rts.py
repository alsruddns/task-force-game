"""Render actual exported character models from an RTS-height camera."""
import bpy,sys
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index("--")+1]); out=root/'Docs'/'Art'/'TFART01'; models=root/'ArtPipeline'/'TF-ART-01'
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
for name,x in [('Rifleman_Ethan',-.85),('Infected_Grunt',.85)]:
    bpy.ops.import_scene.fbx(filepath=str(models/(name+'.fbx')))
    rig=next(o for o in bpy.context.selected_objects if o.type=='ARMATURE')
    holder=bpy.data.objects.new(name+"_Offset",None);scene.collection.objects.link(holder);holder.location.x=x;rig.parent=holder
    rig.animation_data.action=next(a for a in bpy.data.actions if name in a.name and 'Walk' in a.name)
scene.frame_set(8)
def mat(name,c):
    m=bpy.data.materials.new(name);m.diffuse_color=(*c,1);m.use_nodes=True;m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(*c,1);return m
ground=mat('Slate',(.045,.055,.06))
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.03));bpy.context.object.data.materials.append(ground)
left=mat('Squad Ring',(.15,.35,.33));right=mat('Hostile Ring',(.40,.12,.09))
for x,m in [(-.85,left),(.85,right)]:
    bpy.ops.mesh.primitive_torus_add(major_radius=.43,minor_radius=.012,major_segments=40,minor_segments=6,location=(x,0,.007));bpy.context.object.data.materials.append(m)
def lamp(pos,power,clr,size):
    l=bpy.data.lights.new('Softbox','AREA');l.energy=power;l.color=clr;l.size=size;o=bpy.data.objects.new('Softbox',l);scene.collection.objects.link(o);o.location=pos;o.rotation_euler=(Vector((0,0,.7))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((2,-3,5),600,(1,.88,.78),4);lamp((-3,-1,3),400,(.64,.8,1),3);lamp((2,3,4),300,(.8,.9,1),2)
scene.world=bpy.data.worlds.new('RTS Studio');scene.world.use_nodes=True;scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.055,.07,.09,1)
scene.render.engine='BLENDER_EEVEE';scene.render.resolution_x=1280;scene.render.resolution_y=800;scene.render.resolution_percentage=100
cdata=bpy.data.cameras.new('RTS Quarter');c=bpy.data.objects.new('RTS Quarter',cdata);scene.collection.objects.link(c);scene.camera=c;cdata.type='ORTHO';cdata.ortho_scale=6.4;c.location=(3,-5,6.0);c.rotation_euler=(Vector((0,0,.65))-c.location).to_track_quat('-Z','Y').to_euler()
scene.render.filepath=str(out/'RTS_Actual_Models.png');bpy.ops.render.render(write_still=True)
