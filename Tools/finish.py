import bpy,sys
from pathlib import Path
from mathutils import Vector
s=bpy.context.scene;cam=s.camera
s.world.use_nodes=True
bg=s.world.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.57,.74,1,1);bg.inputs[1].default_value=1.05
s.view_settings.exposure=.35
cam.data.lens=40
s.cycles.samples=12;s.cycles.use_denoising=True
for a in bpy.context.screen.areas:
 if a.type=='VIEW_3D':
  v=a.spaces.active;v.region_3d.view_perspective='CAMERA';v.overlay.show_overlays=False;v.clip_end=6000;v.clip_start=.02;v.shading.color_type='MATERIAL'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(Path(sys.argv[-1]).resolve()))
