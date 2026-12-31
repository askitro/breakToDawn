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
for c in 'A95844 904736 F1D9B8 998B81 245684 193C61 253242 426D88 5083A0 F5B535 FFF1D3 494855 BDAF9F 625E5E C57355 344B5B'.split():
 m=B.data.materials.new('PB_'+c);m.diffuse_color=[((int(c[i:i+2],16)/255+.055)/1.055)**2.4 for i in [0,2,4]]+[1];m.roughness=.91;m.use_nodes=True;bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=m.diffuse_color;bs.inputs['Roughness'].default_value=.91;mats.append(m)
def empty(name,parent=None):
 ob=B.data.objects.new(name,None);s.collection.objects.link(ob);ob.parent=parent;ob.empty_display_size=.18;return ob
root=empty('PB_Precinct03')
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
A='01_Main';G='02_Garage';W='03_Windows';E='04_Entry';P='05_Sign';R='06_Roof';U='07_Details'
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
# main office 20.6 x 10
slab(A,'MainFloor',-4,.7,0,20.08,9.48,.28,3)
fw=[-11.48,-8.81,4.8]
wall(A,'StreetWall',-4,-4.17,20.6,6.24,[(x+4,.77,1.72,5.32) for x in fw]+[(2.36,4.25,.53,3.04)])
for i,x in enumerate(fw):window('Slit_'+str(i+1),x,-4.17,1.72,.77,3.6)
wall(A,'RearWall',-4,5.57,20.6,6.24,[(5.56,1.61,.28,2.83),(-4,1.19,2.2,1.76+2.2),(-.23,1.19,2.2,3.96)])
for i,x in enumerate([-8,-4.23]):window('RearPane_'+str(i+1),x,5.57,2.2,1.19,1.76)
for sign,x in [(-1,-14.17),(1,6.17)]:
 wall(A,'EastWall' if sign>0 else 'WestWall',x,.7,9.48,6.24,[(2.12,.74,4.42,5.92)],True)
 window('UpperSide'+str(sign),x,2.82,4.42,.74,1.5,True)
slab(R,'MainRoof',-4,.7,6.24,20.84,10.22,.74,2)
slab(R,'RoofStep',-2.0,-.9,6.98,5.84,5.95,.63,2)
start(A,'EntryPier',(2.54,-4.3,0))
box(2.54,-4.68,0,3.17,.76,.68,3);box(2.54,-4.68,.68,3.17,.76,6.9,0)
box(2.54,-3.11,6.98,3.17,2.38,.6,0);box(2.54,-3.51,7.58,3.44,3.37,.46,2);end()
start(R,'Antenna',(3,-3.6,8.04));box(3,-3.6,8.04,.53,.54,.45,13);rod(3,-3.6,8.49,.055,1.22,6);rod(3,-3.6,9.71,.085,.19,6);end()
# Garage: two independent overhead doors
slab(G,'GarageFloor',10.3,.63,0,7.48,9.12,.07,3)
wall(G,'GarageFront',10.3,-3.92,8,3.03,[(-1.97,3.23,0,2.81),(1.97,3.23,0,2.81)])
wall(G,'GarageBack',10.3,5.32,8,3.03,[])
wall(G,'GarageInner',6.43,.7,8.98,3.03,[],True)
wall(G,'GarageSide',14.17,.7,8.98,3.03,[],True)
for i,x in enumerate([8.33,12.27]):
 start(G,'BayFrame_'+str(i+1),(x,-4,0))
 for a in [-1.55,1.55]:box(x+a,-3.95,0,.13,.31,2.81,6)
 box(x,-3.95,2.68,2.97,.31,.13,6);end()
 start(G,'Shutter_'+str(i+1),(x,-3.93,2.68))
 box(x,-3.9,.02,2.97,.12,2.66,13)
 for j in range(6):box(x,-3.99,.04+.44*j,2.96,.085,.405,12)
 end()
start(G,'HipRoof',(10.3,.7,3.03));box(10.3,.7,3.03,8.22,9.76,.35,2)
shape([(6.21,-4.18,3.38),(14.41,-4.18,3.38),(14.41,5.58,3.38),(6.21,5.58,3.38),(8.74,-1.58,4.61),(11.88,-1.58,4.61),(11.88,2.98,4.61),(8.74,2.98,4.61)],[[0,1,2,3],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]],11);end()

x=-1.64
slab(E,'InsideLanding',x,-3.44,.28,4.25,1.2,.25,12)
slab(E,'InsideStep',x,-2.64,.28,4.25,.4,.125,12)
start(E,'Portal',(x,-4.17,.53))
for i in [-1,1]:
 box(x+i*2.055,-4.17,.53,.14,.33,2.51,6)
 box(x+i*1.222,-4.17,.53,.124,.33,2.51,6)
 box(x+i*1.634,-4.17,.64,.701,.12,2.21,15)
 box(x+i*1.634,-4.17,.53,.701,.32,.11,6)
box(x,-4.17,2.85,3.97,.32,.19,6);end()
for i,n in [(-1,'L'),(1,'R')]:
 a=x+i*.58
 start(E,'Door_'+n,(x+i*1.16,-4.17,.53))
 for j in [-1,1]:box(a+j*.505,-4.17,.53,.14,.22,2.32,6)
 for z in [.53,2.69]:box(a,-4.17,z,.87,.22,.16,6)
 box(a,-4.17,.69,.87,.09,2,15);box(x+i*.21,-4.345,1.38,.15,.14,.5,12);end()
 start(E,'Guard_'+n,(x+i*1.94,-5.94,0))
 rod(x+i*1.94,-5.94,0,.2,1.19,9,12);rod(x+i*1.94,-5.94,1.19,.16,.065,9,12);end()
start(E,'FrontSteps',(x,-4.3,0))
for i in range(3):box(x,-5.32+.195*i,.177*i,4.8,2.04-.39*i,.177,12)
end()
slab(P,'BlueCanopy',x,-5.33,3.04,7.05,2.26,1.02,4)
slab(P,'BluePanel',x,-4.63,4.06,3.8,.70,3.16,4)
start(P,'Shield',(x,-4.98,5.65))
def badge(pts,y,d,c):
 prism([(x+a,y,5.65+b) for a,b in pts],[(x+a,y-d,5.65+b) for a,b in pts],c)
q=[(0,1.15),(.45,.96),(.99,.86),(.97,.1),(.87,-.32),(.64,-.7),(.31,-.98),(0,-1.16)]
q+= [(-a,b) for a,b in q[-2:0:-1]]
badge(q,-4.98,.105,9);badge([(a*.855,b*.85) for a,b in q],-5.085,.03,4);end()
start(P,'Star',(x,-5.115,5.65))
badge([(r*sin(i*pi/5),r*cos(i*pi/5)) for i,r in enumerate([.68,.31]*5)],-5.115,.11,9);end()
curve=B.data.curves.new('POLICE','FONT');curve.body='POLICE';curve.align_x='CENTER';curve.align_y='CENTER';curve.size=1.18;curve.extrude=.035;curve.resolution_u=3;curve.materials.append(mats[10])
if os.path.exists('C:/Windows/Fonts/arialbd.ttf'):curve.font=B.data.fonts.load('C:/Windows/Fonts/arialbd.ttf')
ob=B.data.objects.new('POLICE',curve);s.collection.objects.link(ob);ob.rotation_euler.x=pi/2;ob.location=(x,-6.485,3.55);B.context.view_layer.objects.active=ob;ob.select_set(True);B.ops.object.convert(target='MESH');ob.dimensions.x=3.2;B.context.view_layer.update();B.ops.object.transform_apply(location=False,rotation=True,scale=True);ob.parent=groups[P];objs.append(ob)
start(U,'ServiceFrame',(1.56,5.57,.28))
for i in [-1,1]:box(1.56+i*.74,5.57,.28,.13,.33,2.55,6)
box(1.56,5.57,2.69,1.35,.33,.14,6);end()
start(U,'ServiceDoor',(2.235,5.57,.28));box(1.56,5.57,.28,1.35,.2,2.41,13);box(1.08,5.72,1.22,.13,.11,.4,12);end()
start(U,'BackSteps',(1.56,5.7,0));box(1.56,6.13,0,2.4,.86,.14,12);box(1.56,5.94,.14,2.1,.48,.14,12);end()
start(U,'Vent',(-1.36,5.7,3.64));box(-1.36,5.78,3.64,1.58,.16,1.24,12);box(-1.36,5.88,3.77,1.3,.04,.98,6)
for i in range(4):box(-1.36,5.95,3.79+i*.24,1.3,.12,.13,12)
end()
for n,y,pts in [('Front',-4.32,[(-13.5,4),(-7.26,5),(-8,2)]),('Pier',-5.08,[(1.7,5.4),(3,6.89),(3,1.45)]),('Back',5.72,[(-12,5),(-12.5,1.75),(4,4.72)])]:
 start(U,'Brick_'+n,(pts[0][0],y,pts[0][1]))
 for a,z in pts:
  for i in range(2):box(a+i*.33,y,z+i*.21,.49,.045,.18,14)
 end()
start(U,'GarageBrick',(14.32,-2,1.47));box(14.32,-2,1.47,.05,.53,.18,14);box(14.32,3,1.83,.05,.53,.18,14);end()
B.ops.object.select_all(action='DESELECT')
for area in B.context.screen.areas:
 if area.type=='VIEW_3D':
  sp=area.spaces.active;sp.shading.color_type='MATERIAL';sp.overlay.show_overlays=False;rv=sp.region_3d;rv.view_distance=37;rv.view_location=(0,0,3.8);rv.view_rotation=Vector((-16,46,-17)).to_track_quat('-Z','Y')
B.ops.wm.save_as_mainfile(filepath=D+'/Station03.blend')
B.ops.export_scene.fbx(filepath=D+'/Station03.fbx',object_types={'MESH','EMPTY'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
def gl(path,sel=False):B.ops.export_scene.gltf(filepath=D+'/'+path+'.glb',export_format='GLB',export_yup=True,use_selection=sel)
gl('Station03')
for ob in objs:
 p=ob.parent;v=ob.location.copy()
 book.append(dict(name=ob.name,group=p.name,xyz_blender=list(v),xyz_gltf=[v.x,v.z,-v.y],triangles=sum(len(f.vertices)-2 for f in ob.data.polygons)))
 ob.parent=None;ob.location=(0,0,0);ob.select_set(True);B.context.view_layer.update();gl('Parts/'+ob.name,True);ob.select_set(False);ob.parent=p;ob.location=v
json.dump(book,open(D+'/Assembly.json','w'),indent=2)
print(len(book),sum(t['triangles'] for t in book))
s.render.engine='CYCLES';s.cycles.samples=8;s.cycles.use_denoising=True;s.world=B.data.worlds.new('Studio');s.world.use_nodes=True;bg=s.world.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.89,.92,1,1);bg.inputs[1].default_value=.93;s.view_settings.view_transform='Standard'
B.ops.object.light_add(type='SUN');sun=B.context.object;sun.data.energy=2.05;sun.data.angle=.14;sun.rotation_euler=Vector((.45,.78,-1)).to_track_quat('-Z','Y').to_euler()
B.ops.object.camera_add();cam=s.camera=B.context.object;cam.data.type='ORTHO';s.render.resolution_x=1500;s.render.resolution_y=800
def shot(n,pos,h,w):
 cam.location=pos;cam.rotation_euler=(Vector((0,0,h))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=w;s.render.filepath=D+'/'+n+'.png';B.ops.render.render(write_still=True)
shot('Preview',(18,-52,19),3.85,35)
shot('Rear',(-17,52,16),3.85,35)
for g,v in [(R,(0,0,5)),(G,(5,0,0)),(P,(0,-9,3)),(E,(0,-6,0)),(U,(0,0,0))]:groups[g].location=v
for o in objs:
 if o.name.startswith('Shutter'):o.location.y-=4
 if o.name.startswith('Slit'):o.location.y-=3
 if o.name=='Antenna':o.location.z+=.4
 if o.name=='HipRoof':o.location.z+=3
 if o.name in ['Shield','Star','POLICE']:o.location.y-=2
s.render.resolution_y=1020
shot('Exploded',(29,-54,33),5,46)

