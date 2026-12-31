import bpy as B, bmesh, math, os, json
from mathutils import Vector
from math import sin,cos,pi
D=os.path.dirname(os.path.abspath(__file__))
os.makedirs(D+'/Parts',exist_ok=True)
B.ops.wm.read_factory_settings(use_empty=True)
B.context.preferences.filepaths.save_version=0
s=B.context.scene
s.unit_settings.system='METRIC'
mats=[]
for c in 'D9C6A5 CB5841 F1D9B8 998B81 287367 224943 253242 426D88 5083A0 F5B535 FFF1D3 494855 BDAF9F 625E5E C57355 344B5B'.split():
 m=B.data.materials.new('PB_'+c);m.diffuse_color=[((int(c[i:i+2],16)/255+.055)/1.055)**2.4 for i in [0,2,4]]+[1];m.roughness=.91;m.use_nodes=True;bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=m.diffuse_color;bs.inputs['Roughness'].default_value=.91;mats.append(m)
def empty(name,parent=None):
 ob=B.data.objects.new(name,None);s.collection.objects.link(ob);ob.parent=parent;ob.empty_display_size=.18;return ob
root=empty('DayMartRoot')
groups={};objs=[];book=[]
def start(g,n,p):
 global group,name,pivot,V,F,M
 group=groups.setdefault(g,None)
 if not group:group=groups[g]=empty(g,root)
 name=n;pivot=Vector(p);V=[];F=[];M=[]
def shape(v,f,c):
 k=len(V);V.extend([Vector(pt)-pivot for pt in v])
 for t in f:F.append([k+i for i in t]);M.append(c)
def prism(a,b,c):
 n=len(a);shape(a+b,[list(range(n)),list(range(n,2*n))]+[[i,(i+1)%n,(i+1)%n+n,i+n] for i in range(n)],c)
def box(x,y,z,w,d,h,c):
 pts=[(x+i*w/2,y+j*d/2) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
 prism([(u,v,z) for u,v in pts],[(u,v,z+h) for u,v in pts],c)
def rod(x,y,z,r,h,c,n=10):
 pts=[(x+r*cos(2*pi*i/n),y+r*sin(2*pi*i/n)) for i in range(n)]
 prism([(u,v,z) for u,v in pts],[(u,v,z+h) for u,v in pts],c)
def end():
 mesh=B.data.meshes.new(name);mesh.from_pydata(V,[],F)
 for i in sorted(set(M)):mesh.materials.append(mats[i])
 for f,c in zip(mesh.polygons,M):f.material_index=sorted(set(M)).index(c)
 bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
 ob=B.data.objects.new(name,mesh);s.collection.objects.link(ob);ob.location=pivot;ob.parent=group;objs.append(ob)
def slab(g,n,x,y,z,w,d,h,c):
 start(g,n,(x,y,z));box(x,y,z,w,d,h,c);end()
A='01_Main';G='02_Interior';W='03_Windows';E='04_Entry';P='05_Sign';R='06_Roof';U='07_Details'
# front faces -Y, heights in metres. Shell assembled from spans between actual openings.
def wall(g,n,x,y,width,h,holes,side=False):
 start(g,n,(x,y,0))
 def span(a,b,z,t):
  if b-a<.001:return
  u=(a+b)/2
  for low,hi,c in [(0,.68,3),(.68,h,0)]:
   l,r=max(z,low),min(t,hi)
   if r>l:box(x if side else x+u,y+u if side else y,l,.26 if side else b-a,b-a if side else .26,r-l,c)
 prev=-width/2
 for k,w,z,t in sorted(holes):
  a=k-w/2;b=k+w/2;span(prev,a,0,h);span(a,b,0,z);span(a,b,t,h);prev=b
 span(prev,width/2,0,h);end()
def window(n,x,y,z,w,h,side=False):
 start(W,n,(x,y,z))
 def rect(a,b,c,d,e,f):
  box(x if side else x+a,y+a if side else y,z+b,e if side else c,c if side else e,d,f)
 for sign in [-1,1]:rect(sign*(w-.095)/2,0,.095,h,.32,6)
 for b in [0,h-.095]:rect(0,b,w-.19,.095,.32,6)
 rect(0,.095,w-.19,h-.19,.10,7)
 if not side:
  a=w/2-.095;t=h-.095
  q=[(-a,t-h*.65),(a,t-h*.42),(a,t-h*.23),(-a,t-h*.46)]
  prism([(x+i,y+j,z+k) for i,k in q for j in [-.053]],[(x+i,y+.053,z+k) for i,k in q],8)
 end()

I='02_Interior'
slab(A,'Floor',0,0,-.12,15.48,9.48,.12,12)
wall(A,'Facade',0,-4.87,16,4.46,[(-4.46,4.4,.65,3.17),(0,2.54,0,3.17),(3.47,3.2,.65,3.17)])
wall(A,'Rear',0,4.87,16,4.46,[(0,1.65,0,2.55),(5,3.25,0,2.95)])
for j in [-1,1]:wall(A,'Side'+str(j),j*7.87,0,9.48,4.46,[],True)
for i,(x,w) in enumerate([(-4.46,4.4),(3.47,3.2)]):
 window('Glass'+str(i),x,-4.87,.65,w,2.52)
 start(W,'Mullion'+str(i),(x,-5,.65))
 for a in ([-.73,.73] if i==0 else [0]):box(x+a,-5, .75,.09,.12,2.32,6)
 box(x,-5.07,.55,w+.2,.21,.11,2);end()
start(E,'Entry',(0,-4.87,0))
for j in [-1,1]:box(1.21*j,-4.87,0,.12,.34,3.17,6)
box(0,-4.87,2.59,2.3,.3,.58,6);box(0,-5.03,2.68,2.14,.04,.4,7);end()
for j in [-1,1]:
 start(E,'Door'+str(j),(j*1.15,-4.87,0))
 for a in [.06,1.09]:box(a*j,-4.87,0,.12,.18,2.59,6)
 for z in [0,2.43]:box(.575*j,-4.87,z,.91,.18,.16,6)
 box(.575*j,-4.87,.16,.91,.08,2.27,15);box(.18*j,-5.01,.98,.075,.12,.56,2);end()
 start(E,'Bollard'+str(j),(j*1.55,-6.18,0));rod(j*1.55,-6.18,0,.12,.94,9);rod(j*1.55,-6.18,.94,.12,.12,2);end()
slab(R,'FlatRoof',0,0,4.46,16.18,10.18,.22,2)
start(R,'HVAC',(-4,2,4.68));box(-4,2,4.68,2.5,1.6,.85,3);box(-4,2,5.53,2.6,1.7,.12,12)
for a in [-4.6,-3.4]:rod(a,2,5.65,.48,.06,11,16)
end()
start(P,'Fascia',(0,-5,3.26))
for a,b,w,d in [(0,-5.7,16.34,1.5),(8.08,-3,.18,4),(-8.08,-3,.18,4)]:
 for z,h,c in [(3.26,.11,5),(3.37,.13,9),(3.5,.98,4),(4.48,.09,2)]:box(a,b,z,w,d,h,c)
end()
def label(n,x,y,z,w,h,c,g=P):
 t=B.data.curves.new(n,'FONT');t.body=n;t.align_x='CENTER';t.align_y='CENTER';t.size=1;t.extrude=.026;t.resolution_u=2;t.materials.append(mats[c])
 if os.path.exists('C:/Windows/Fonts/arialbd.ttf'):t.font=B.data.fonts.load('C:/Windows/Fonts/arialbd.ttf')
 o=B.data.objects.new(n,t);s.collection.objects.link(o);o.location=(x,y,z);o.rotation_euler.x=pi/2;B.context.view_layer.objects.active=o;o.select_set(True);B.ops.object.convert(target='MESH');B.context.view_layer.update();o.dimensions.x=w;o.dimensions.y=h;B.context.view_layer.update();B.ops.object.transform_apply(location=False,rotation=True,scale=True);o.parent=groups[g];objs.append(o);o.select_set(False)
label('DAY MART',.35,-6.49,4,4.68,.59,10)
start(P,'Sun',(-2.76,-6.46,3.8))
q=[(-2.76+.53*cos(i*pi/12),3.84+.53*sin(i*pi/12)) for i in range(13)]
prism([(a,-6.46,b) for a,b in q],[(a,-6.54,b) for a,b in q],9)
box(-2.76,-6.5,3.66,1.17,.08,.09,10);end()
slab(P,'Flag',6.7,-6.02,4.36,1.66,.35,1.66,1)
label('24',6.7,-6.23,5.23,1.22,.83,10)
start(U,'IceBox',(6.5,-5.54,0));box(6.5,-5.54,0,2.06,1.04,1.73,10);box(6.5,-5.54,1.73,2.17,1.12,.14,7)
for x in [6.02,6.98]:box(x,-6.09,.16,.89,.075,.98,12);box(x,-6.14,.16,.89,.03,.12,7)
end()
label('ICE',6.5,-6.1,1.43,1.15,.38,7,U)
start(U,'Vending',(-7.2,-5.47,0));box(-7.2,-5.47,0,1.17,.91,2.08,1);box(-7.2,-5.94,.76,1.01,.06,1.16,6);box(-7.2,-5.95,.2,.74,.05,.26,6)
for i in range(4):
 for j in range(3):box(-7.54+i*.226,-5.99,.85+j*.34,.16,.05,.24,[9,10,4,1][(i+j)%4])
end()
slab(E,'Exit',0,4.87,0,1.65,.16,2.55,5)
slab(E,'ExitHandle',0,5,.99,1.32,.15,.1,12)
start(E,'RollDoor',(5,4.87,2.95));box(5,4.87,0,3.25,.17,2.95,11)
for j in range(9):box(5,5,.03+j*.32,3.12,.12,.29,3)
end()
slab(U,'DockHood',5,5.32,3,3.68,.85,.24,4)
for i,(x,y,z) in enumerate([(8.69,-3.4,.85),(8.69,-1.85,1.66),(8.69,-.3,2.45)]):
 start(U,'Crates'+str(i),(x,y,0));box(x,y,0,1.34,1.38,z-.1,14);box(x,y,z-.1,1.41,1.45,.1,8);end()
slab(U,'ServiceLedge',8.55,1.55,3.25,1.58,2.08,.15,8)
for i,x in enumerate([-3.25,3.25]):
 start(I,'Aisle'+str(i),(x,-.65,0));box(x,-.65,0,.18,4,1.61,3)
 for j in range(4):
  box(x,-.65,.09+j*.48,1.25,4,.085,2)
  for k in range(5):box(x,-2.22+.78*k,.18+j*.48,1.02,.69,.3,[1,4,9,14,7][(k+j)%5])
 end()
slab(I,'Counter',-5.96,-2.95,0,3.11,.88,1,4)
slab(I,'Register',-5.4,-2.95,1,.6,.4,.38,6)
for i in range(3):
 x=-6.7+i*1.4;start(I,'Chiller'+str(i),(x,4,0));box(x,4,0,1.35,1.23,2.41,6);box(x,3.35,.19,1.19,.09,1.91,7);box(x,3.36,2.17,1.22,.08,.18,10);end()
slab(I,'StockWall',3,2.3,0,1.8,.18,3.66,0)
slab(I,'BreakPanel',4.85,2.3,0,1.9,.18,3.66,14)
slab(I,'StockEnd',6.77,2.3,0,1.94,.18,3.66,0)
B.ops.object.select_all(action='DESELECT')
for area in B.context.screen.areas:
 if area.type=='VIEW_3D':
  sp=area.spaces.active;sp.shading.color_type='MATERIAL';sp.overlay.show_overlays=False;rv=sp.region_3d;rv.view_distance=37;rv.view_location=(0,0,3.8);rv.view_rotation=Vector((-16,46,-17)).to_track_quat('-Z','Y')
B.ops.wm.save_as_mainfile(filepath=D+'/DayMart.blend')
B.ops.export_scene.fbx(filepath=D+'/DayMart.fbx',object_types={'MESH','EMPTY'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
def gl(path,sel=False):B.ops.export_scene.gltf(filepath=D+'/'+path+'.glb',export_format='GLB',export_yup=True,use_selection=sel)
gl('DayMart')
for ob in objs:
 p=ob.parent;v=ob.location.copy()
 book.append(dict(name=ob.name,group=p.name,xyz_blender=list(v),xyz_gltf=[v.x,v.z,-v.y],triangles=sum(len(f.vertices)-2 for f in ob.data.polygons)))
 ob.parent=None;ob.location=(0,0,0);ob.select_set(True);B.context.view_layer.update();gl('Parts/'+ob.name,True);ob.select_set(False);ob.parent=p;ob.location=v
json.dump(book,open(D+'/Assembly.json','w'),indent=2)
print(len(book),sum(t['triangles'] for t in book))
s.render.engine='CYCLES';s.cycles.samples=4;s.cycles.use_denoising=True;s.world=B.data.worlds.new('Studio');s.world.use_nodes=True;bg=s.world.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.89,.92,1,1);bg.inputs[1].default_value=.93;s.view_settings.view_transform='Standard'
B.ops.object.light_add(type='SUN');sun=B.context.object;sun.data.energy=2.05;sun.data.angle=.14;sun.rotation_euler=Vector((.45,.78,-1)).to_track_quat('-Z','Y').to_euler()
B.ops.object.camera_add();cam=s.camera=B.context.object;cam.data.type='ORTHO';s.render.resolution_x=1100;s.render.resolution_y=580
def shot(n,pos,h,w):
 cam.location=pos;cam.rotation_euler=(Vector((0,0,h))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=w;s.render.filepath=D+'/'+n+'.png';B.ops.render.render(write_still=True)
shot('Preview',(22,-48,19),2.7,23)
s.render.resolution_y=420
shot('Front',(0,-50,3),3,20)
shot('Side',(50,0,3),3,20)
shot('Rear',(0,50,3),3,20)
s.render.resolution_y=850
groups[R].location.z=6
for o in objs:
 if o.parent==groups[R]:o.hide_render=True
shot('Plan',(0,-.001,50),0,21)
for o in objs:
 if o.parent==groups[R]:o.hide_render=False
groups[R].location.z=4;groups[P].location.y=-4;groups[W].location.y=-3;groups[E].location.y=-2
shot('Exploded',(29,-54,35),3.7,29)

