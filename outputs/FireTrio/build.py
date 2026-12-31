import bpy as B, bmesh, math, os, json
from mathutils import Vector
from math import sin,cos,pi
import sys
from mathutils import Matrix
key=sys.argv[-1]
D=os.path.join(os.path.dirname(os.path.abspath(__file__)),key)
os.makedirs(D+'/Parts',exist_ok=True)
B.ops.wm.read_factory_settings(use_empty=True)
B.context.preferences.filepaths.save_version=0
s=B.context.scene
s.unit_settings.system='METRIC'
mats=[]
for c in 'D9C6A5 CB5841 F1D9B8 998B81 287367 224943 253242 426D88 5083A0 F5B535 FFF1D3 494855 BDAF9F 625E5E C57355 344B5B C16A51 F8C54D 98BFAF 93452F 186075 A47750 664B40 DFAA76 567F75 E88A2A B1D7DD 72998A B5C8D4 D66542 AB513A B7352C 7092A3 76B9AF E3BD76 384964 C89059'.split():
 m=B.data.materials.new('PB_'+c);m.diffuse_color=[((int(c[i:i+2],16)/255+.055)/1.055)**2.4 for i in [0,2,4]]+[1];m.roughness=.91;m.use_nodes=True;bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=m.diffuse_color;bs.inputs['Roughness'].default_value=.91;mats.append(m)
def empty(name,parent=None):
 ob=B.data.objects.new(name,None);s.collection.objects.link(ob);ob.parent=parent;ob.empty_display_size=.18;return ob
root=empty(key+'Root')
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
def label(n,x,y,z,w,h,c,g=P):
 t=B.data.curves.new(n,'FONT');t.body=n;t.align_x='CENTER';t.align_y='CENTER';t.size=1;t.extrude=.026;t.resolution_u=2;t.materials.append(mats[c])
 if os.path.exists('C:/Windows/Fonts/arialbd.ttf'):t.font=B.data.fonts.load('C:/Windows/Fonts/arialbd.ttf')
 o=B.data.objects.new(n,t);s.collection.objects.link(o);o.location=(x,y,z);o.rotation_euler.x=pi/2;B.context.view_layer.objects.active=o;o.select_set(True);B.ops.object.convert(target='MESH');B.context.view_layer.update();o.scale.x*=w/o.dimensions.x;o.scale.y*=h/o.dimensions.y;B.context.view_layer.update();B.ops.object.transform_apply(location=False,rotation=True,scale=True);o.parent=groups[g];objs.append(o);o.select_set(False)

def turn(x,y,a):
 o=objs[-1];r=Matrix.Rotation(a,4,'Z');o.data.transform(r);o.location=Vector((x,y,0))+r@o.location
def poly(q,z,h,c):
 prism([(x,y,z) for x,y in q],[(x,y,z+h) for x,y in q],c)
def beam(a,b,r,c):
 u=Vector(a);v=Vector(b);m=(v-u).to_track_quat('Z','Y').to_matrix()
 p=[m@Vector((i*r/2,j*r/2,0)) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
 prism([u+k for k in p],[v+k for k in p],c)
def wall(n,x,y,l,h,c,holes=[],a=0,z=0):
 start(A,n,(0,0,z));prev=-l/2
 def span(u,v,b,t):
  for lo,hi,col in [(0,.48,3),(.48,20,c)]:
   f=max(b,lo);g=min(t,hi)
   if g-f>.001 and v-u>.001:box((u+v)/2,0,f,v-u,.2,g-f,col)
 cuts=sorted(set([-l/2,l/2]+[X+i*w/2 for X,w,b,t in holes for i in [-1,1]]))
 for u,v in zip(cuts,cuts[1:]):
  last=z
  for b,t in sorted((b,t) for X,w,b,t in holes if abs((u+v)/2-X)<w/2):
   span(u,v,last,b);last=t
  span(u,v,last,h)
 end();turn(x,y,a)
def pane(n,x,y,w,b,t,a=0,k=1,trim=22):
 start(W,n,(0,0,b));h=t-b
 box(0,0,b,w,.09,h,15)
 for j in range(k+1):box((w-.09)*(j/k-.5),0,b,.09,.25,h,trim)
 for z in [b,t-.1]:box(0,0,z,w,.26,.1,trim)
 box(0,-.04,b-.1,w+.29,.37,.11,2)
 if b>3:
  box(0,0,t,w+.34,.39,.24,2);box(0,0,b+.93,w,.19,.07,trim)
  box(0,-.055,b+.98,w-.18,.03,h-1.1,7)
 else:
  box(0,0,t-.47,w,.2,.08,trim)
  box(0,-.055,b+.14,w-.23,.02,.46,7)
 end();turn(x,y,a)
def door(n,x,y,w,z,h,a=0,col=5,glass=True):
 start(E,n,(-w/2,0,z));box(0,0,z,w,.13,h,col)
 if glass:
  for s in [-1,1]:box(0,.074*s,z+.39,w-.25,.025,h-.59,15)
  box(0,-.1,z+h*.69,w-.2,.04,.065,col)
 box(w*.35,-.119,z+.91,.065,.12,.39,2);end();turn(x,y,a)
 start(E,n+'Jamb',(0,0,z))
 for s in [-1,1]:box(s*(w/2+.056),0,z,.11,.275,h,22)
 box(0,0,z+h,w+.32,.31,.115,22);end();turn(x,y,a)

H=pi/2
def face(q,y,d,c):
 prism([(x,y,z) for x,z in q],[(x,y+d,z) for x,z in q],c)
def disc(x,y,z,r,d,c):
 face([(x+r*cos(i*pi/12),z+r*sin(i*pi/12)) for i in range(24)],y,d,c)
def bay(n,x,y,w,c,lift=0,trim=2,h=4.4):
 start(E,'Trim'+n,(x,y,0))
 for s1 in [-1,1]:box(x+s1*(w/2+.115),y,0,.23,.42,h,trim)
 box(x,y,h,w+.46,.42,.22,trim);end()
 start(E,'Shutter'+n,(x,y,h))
 box(x,y,h-h+lift,w,.118,h-lift,6)
 for i in range(8):
  z=i*h/8
  if z+.01>=lift:box(x,y-.055,z+.008,w-.04,.088,h/8-.016,c)
 if lift<h*.46:
  for i in [-1,0,1]:
   box(x+i*w*.303,y-.13,1.72,w*.278,.08,.78,trim);box(x+i*w*.303,y-.181,1.79,w*.244,.04,.64,15)
 end()
def post(n,x,y):
 start(U,n,(x,y,0));rod(x,y,0,.151,1.21,9);rod(x,y,1.21,.115,.075,17);end()
def flight(n,x,y,z,h,L,a=0,w=1.34):
 start(U,n,(0,0,z));N=round(h/.185)
 for i in range(N):box(0,L*(i+.5)/N,z+h*(i+1)/N-.105,w,L/N,.105,13)
 for k in [-1,1]:
  u=k*(w-.08)/2
  for t in [0,1.08]:beam((u,0,z+t),(u,L,z+h+t),.094,6)
  for i in range(5):box(u,L*i/4,z+h*i/4,.065,.065,1.1,6)
 end();turn(x,y,a)
def gear(x,y):
 start(G,'Lockers',(x,y,0))
 for i in range(4):
  u=x+i*.76;box(u,y,0,.73,.7,2.05,15);box(u,y-.37,.15,.65,.07,1.8,32);box(u+.22,y-.43,.93,.06,.08,.23,6)
  for j in range(3):box(u,y-.413,1.56+j*.095,.38,.028,.042,6)
 end()
def truck(x,y):
 start(G,'Pumper',(x,y,0))
 box(x,y+3.45,.53,2.51,6.9,.65,6);box(x,y+1.21,1.04,2.65,2.42,1.86,31)
 box(x,y+1.21,2.19,2.68,2.44,.78,10);box(x,y+1.21,2.97,2.71,2.48,.1,2)
 for i in [-1,1]:
  box(x+i*.631,y-.027,1.94,1.19,.07,.88,15);box(x+i*1.344,y+.9,1.96,.046,1.48,.82,7)
  box(x+i*.97,y-.05,1.19,.65,.16,.4,12);disc(x+i*.97,y-.15,1.39,.14,.04,10)
  box(x+i*.64,y+.69,3.07,.89,.34,.22,1)
  for v in [1.41,5.67]:
   def wheel(r,t,c):
    q=[(y+v+r*cos(j*pi/8),.584+r*sin(j*pi/8)) for j in range(16)]
    prism([(x+i*t,u,z) for u,z in q],[(x+i*(t-.32),u,z) for u,z in q],c)
   wheel(.578,1.395,6);wheel(.294,1.41,12)
  for j in range(3):box(x+i*1.274,y+3.21+j*1.45,1.32,.07,1.32,1.07,12)
 box(x,y+4.72,1.1,2.53,4.48,1.57,31);box(x,y-.12,.73,2.8,.34,.3,12)
 box(x,y-.082,1.03,1.21,.14,.8,6)
 for i in range(8):box(x-.527+.15*i,y-.166,1.06,.055,.045,.73,12)
 for j in [-1,1]:box(x+j*.54,y+4.73,2.71,.1,4.45,.14,3)
 for j in range(12):box(x,y+2.73+j*.36,2.72,1.08,.07,.09,3)
 end()
def pitched(n,x,y,z,w,d,h,wallc,c):
 start(R,n,(x,y,z))
 for j in [-1,1]:
  face([(x-w/2,z),(x+w/2,z),(x,z+h)],y+j*(d/2-.11)-.09,.18,wallc)
  p=[(x,y-d/2-.42,z+h+.18),(x,y+d/2+.42,z+h+.18),(x+j*(w/2+.46),y+d/2+.42,z),(x+j*(w/2+.46),y-d/2-.42,z)]
  prism(p,[(u,v,k-.17) for u,v,k in p],c)
  beam(p[0],p[3],.22,2);beam(p[2],p[3],.17,2)
 end()
def lamp(n,x,y,z):
 start(U,n,(x,y,z));beam((x,y,z),(x,y-.53,z),.075,6);rod(x,y-.53,z-.36,.14,.35,6);rod(x,y-.53,z-.39,.32,.11,6);rod(x,y-.53,z-.49,.22,.1,17);end()

if key=='Engine17':
 slab(A,'Floor',0,0,-.12,8.8,12,.12,12)
 holes=[(-3,1.43,0,2.92),(.93,4.83,0,5.4)]
 for z in [6.52,10.06]:
  for x in [-2.07,2.07]:
   holes.append((x,1.74,z,z+2.44));pane('Window'+str(x)+str(z),x,-5.9,1.74,z,z+2.44)
 wall('Street',0,-5.9,8.8,13.48,30,holes)
 wall('East',4.3,0,11.6,13.48,30,[(-2,1.32,5.97,8.32),(3,1.42,0,2.6)],H)
 wall('West',-4.3,0,11.6,13.48,30,[],H)
 wall('Rear',0,5.9,8.8,13.48,30,[(1.7,1.6,0,2.7)])
 door('Exit',1.7,5.9,1.6,0,2.7,pi);door('WatchDoor',-3,-5.9,1.43,0,2.92,0,5)
 door('LandingDoor',4.3,-2,1.32,5.97,2.35,H);door('Service',4.3,3,1.42,0,2.6,H)
 for z in [5.97,9.58,13.48]:slab(R,'Deck'+str(z),0,0,z-.17,8.4,11.6,.17,12)
 for n,x,r,z in [('Arch',.93,2.415,2.985),('SmallArch',-3,.715,2.92)]:
  start(P,n,(x,-6,z));w=.36 if r>1 else .23
  for j in range(16):
   def pt(u,v):return (x+v*cos(pi*u/16),z+v*sin(pi*u/16))
   face([pt(j,r),pt(j+1,r),pt(j+1,r+w),pt(j,r+w)],-6.23,.31,2)
   if r>1:
    f=pt(j,r);g=pt(j+1,r);face([f,g,(g[0],5.41),(f[0],5.41)],-6,.2,30)
  for j in [-1,1]:
   u=x+j*(r+w/2);box(u,-6.08,0,w,.31,z,2);box(u,-6.08,0,w+.17,.42,.73,0);box(u,-6.08,z-.12,w+.18,.41,.26,0)
  if r<1:face([pt(j,r) for j in range(17)],-6.033,.04,15)
  end()
 start(E,'RedGate',(.93,-5.89,5.4));face([(-1.485,0),(3.345,0)]+[(.93+2.415*cos(pi*i/16),2.985+2.415*sin(pi*i/16)) for i in range(17)],-5.98,.17,31)
 for x in [-.48,.93,2.34]:box(x,-6,1.84,.88,.065,.46,6);box(x,-6.04,1.91,.72,.025,.32,7)
 for z in [.91,1.74,2.65,3.49,4.24]:box(.93,-5.989,z,4.72 if z<3.5 else 3.81,.021,.023,19)
 end()
 start(R,'DutchCrown',(0,-5.9,13.4))
 p=[(-4.38,13.49),(-3.91,13.97),(-3.91,14.47),(-3.28,14.47),(-3.28,14.12),(-2.68,14.19),(-2.1,14.48),(-1.72,14.91),(-1.59,15.47),(-1.14,15.47)]+[(1.14*cos(pi-i*pi/16),15.47+1.12*sin(pi-i*pi/16)) for i in range(1,9)]
 p=p+[(-u,v) for u,v in reversed(p[:-1])]
 face([(-4.38,13.35)]+p+[(4.38,13.35)],-6.01,.33,30)
 for i,(f,g) in enumerate(zip(p,p[1:])):beam((f[0],-6.05,f[1]),(g[0],-6.05,g[1]),.21+.002*(i%2),2)
 disc(0,-6.18,14.84,.67,.19,2);disc(0,-6.2,14.84,.57,.03,34);end()
 label('17',0,-6.24,14.84,.68,.55,22,R)
 slab(P,'NameFrame',0,-6.15,5.66,5.62,.2,.86,34);slab(P,'Plate',0,-6.28,5.73,5.47,.09,.72,5)
 label('ENGINE 17',0,-6.37,6.1,4.88,.48,34)
 lamp('PorchLamp',-3,-6,4.31)
 start(U,'Bell',(-2.09,-6.3,2.37));rod(-2.09,-6.33,2.13,.16,.32,9);rod(-2.09,-6.33,2.09,.23,.09,9);beam((-2.09,-6,2.47),(-2.09,-6.33,2.47),.086,22);end()
 start(U,'Pennant',(0,-6,9));beam((0,-6,9),(0,-7.54,10.9),.075,21);face([(0,10.9),(0,10.19),(1.53,10.12)],-7.54,.05,35);end()
 start(U,'Hydrant',(-3.68,-7.65,0));rod(-3.68,-7.65,0,.27,1.07,9);rod(-3.68,-7.65,.97,.34,.12,17);rod(-3.68,-7.65,1.09,.22,.17,9);box(-3.68,-7.65,.51,.87,.31,.28,9);end()
 start(U,'Apron',(.93,-6,0))
 for j in range(6):poly([(-1.63+j*.85,-6.23),(-1.33+j*.85,-6.23),(-.48+j*.85,-8.33),(-.78+j*.85,-8.33)],.004,.01,9)
 end()
 flight('FirstFlight',6.65,-1.72,0,3,4.46);flight('Return',5.17,2.74,3,2.97,4.46,pi)
 slab(U,'MidLanding',5.92,3.49,2.83,3.04,1.5,.17,6);slab(U,'UpperLanding',5.2,-2.5,5.8,1.64,1.56,.17,6)
 start(U,'Guards',(4.4,3,3))
 for x in [4.57,5.93,7.34]:box(x,4.16,0,.11,.11,4.07,6)
 box(5.92,4.16,4,3.01,.1,.1,6)
 for y in [-3.23,-2.53,-1.81]:box(5.95,y,5.95,.08,.08,1.12,6)
 box(5.95,-2.52,7.03,.085,1.51,.09,6);box(5.18,-3.22,7.03,1.59,.09,.09,6);end()
 slab(U,'Driveway',.93,-7.22,-.01,5.88,2.45,.011,12)
 slab(A,'RearStore',-1.64,7.36,0,5.2,2.72,3.23,30);slab(R,'AnnexRoof',-1.64,7.36,3.23,5.44,2.98,.21,2)
 gear(-3.68,4.92);truck(.93,-4.72)
 view=(21,-52,16);mid=8;scale=28

elif key=='Volunteer':
 x=-3.75
 slab(A,'Floor',x,0,-.13,12.5,13,.13,12)
 wall('Front',x,-6.4,12.5,5.21,32,[(-2.91,4.96,0,4.4),(2.91,4.96,0,4.4)])
 wall('West',-9.9,0,12.6,5.21,32,[],H);wall('East',2.4,0,12.6,5.21,32,[(1,1.5,0,2.64)],H)
 wall('Rear',x,6.4,12.5,5.21,32,[(2.91,4.96,0,4.4)])
 bay('Left',-6.66,-6.41,4.96,31);bay('Right',-.84,-6.41,4.96,31,2.2)
 bay('Back',-.84,6.47,4.96,31,3.85)
 pitched('Barn',x,0,5.21,12.5,13,3.82,32,35)
 start(P,'Sign',(x,-6.68,5.52));box(x,-6.69,5.52,7.07,.26,1.08,2);end()
 label('VOLUNTEER FIRE',x,-6.86,6.06,6.49,.56,31)
 lamp('GarageLight',x,-6.53,7.31)
 for i in [-9.52,2.04]:post('Bollard'+str(i),i,-6.99)
 start(R,'Cupola',(x,-.4,8.55));box(x,-.4,8.55,1.55,1.62,1.77,2)
 for i in range(5):
  box(x,-1.226,9.31+i*.16,1.06,.065,.08,15);box(x+.78,-.4,9.31+i*.16,.08,1.1,.08,15)
 shape([(x+i,-.4+j,10.32) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]+[(x,-.4,11.12)],[[0,1,2,3],[0,1,4],[1,2,4],[2,3,4],[3,0,4]],21)
 rod(x,-.4,11.12,.053,.86,22);box(x,-.4,11.57,1.52,.06,.065,22);face([(x-.96,11.6),(x-.58,11.78),(x-.58,11.42)],-.45,.1,22)
 disc(x,-.48,12.06,.24,.13,21);disc(x-.19,-.47,12.31,.12,.13,21);face([(x+.09,12.11),(x+.48,12.46),(x+.34,12)],-.46,.13,21);end()
 slab(A,'OfficeFloor',6.64,.3,0,8.16,8.77,.46,3)
 wall('Office',6.65,-4.1,8.3,3.47,2,[(-2,1.37,.46,2.92),(1.7,2.48,1.13,2.88)])
 door('Entry',4.65,-4.1,1.37,.46,2.46,0,31)
 pane('PairedWindow',8.35,-4.1,2.48,1.13,2.88,0,2,22)
 wall('OfficeRear',6.65,4.7,8.3,3.47,2,[(1,1.32,.46,2.9)])
 door('BackEntry',7.65,4.7,1.32,.46,2.44,pi,31)
 wall('OfficeSide',10.7,.3,8.6,3.47,2,[],H)
 pitched('OfficeRoof',0,0,3.47,9,8.32,1.91,2,35);turn(6.65,.3,H)
 pitched('Porch',4.65,-5.18,3.06,3.23,1.99,1.04,2,35)
 start(E,'Steps',(4.65,-5,0));box(4.65,-5.21,0,3.21,2.07,.46,21)
 for i in range(3):box(4.65,-6.4-i*.37,0,3.1,.37,.35-i*.115,36)
 for u in [3.21,6.09]:
  box(u,-6,.46,.17,.17,2.55,2);box(u,-7.22,0,.12,.12,1.02,21);beam((u,-7.22,1.01),(u,-6,1.51),.135,21)
 end()
 lamp('EntryLight',4.65,-5.23,3.15)
 start(U,'DryingRack',(11.94,-3,0))
 for i in [10.86,14.17]:box(i,-3.36,0,.16,.16,2.69,21)
 box(12.51,-3.36,2.41,3.43,.17,.16,21)
 for x,c in [(11.71,9),(13.28,1)]:
  for r in [.36,.55]:
   q=[(x-r,-3.51,2.47)]+[(x-r*cos(j*pi/10),-3.51,1.34-r*sin(j*pi/10)) for j in range(11)]+[(x+r,-3.51,2.47)]
   for a,b in zip(q,q[1:]):beam(a,b,.15,c)
 end()
 gear(-8,5.8);truck(-.84,-5.39)
 slab(G,'DutyTable',7,1,.46,2.6,.88,.96,21)
 view=(22,-56,17);mid=5.32;scale=32

else:
 slab(A,'Floor',5.5,0,-.12,23,14,.12,12)
 wall('Front',5.5,-6.9,23,5.23,0,[(-7.98,4.91,1.4,2.75),(-2,4.62,0,4.4),(3.2,4.62,0,4.4),(8.4,4.62,0,4.4)])
 pane('Watch',-2.48,-6.9,4.91,1.4,2.75,0,4,6)
 wall('Rear',5.5,6.9,23,5.23,0,[(3.2,4.62,0,4.4),(-8,1.56,0,2.6)])
 door('Service',-2.5,6.9,1.56,0,2.6,pi)
 wall('Left',-5.9,0,13.6,5.23,0,[(-3,1.56,0,2.67)],H)
 door('Crew',-5.9,-3,1.56,0,2.67,-H,20)
 wall('Right',16.9,0,13.6,5.23,0,[],H)
 for i in range(3):
  x=3.5+i*5.2;bay('Bay'+str(i),x,-6.9,4.62,33,3.85 if i==1 else 0,1)
 for x in [.9,6.1,11.3,16.5]:slab(U,'Pier'+str(x),x,-7.08,0,.48,.57,5.17,1)
 bay('Exit',8.7,6.95,4.62,33,3.85,1)
 for x in [6.21,11.12]:post('Guard'+str(x),x,-7.7)
 start(P,'NameBoard',(-2.56,-7,3.37));box(-2.56,-7,3.37,6.11,.08,1.28,0);end()
 label('FIRE RESCUE',-2.56,-7.11,4,5.56,.72,1)
 def rise(x):return 5.34+3.14*sin((x+6.6)*H/24.9)
 start(R,'WaveRoof',(-6,-7,5.34))
 for i in range(20):
  u=-6.58+1.239*i;v=u+1.239
  q=[(u,rise(u)),(v,rise(v)),(v,rise(v)+.22),(u,rise(u)+.22)]
  face(q,-8.65,16.16,4)
  for y in [-7.01,6.8]:
   a=max(u,-6);b=min(v,17)
   if b>a:face([(a,5.23),(b,5.23),(b,rise(b)+.035),(a,rise(a)+.035)],y,.2,0)
  box(u,-.57,rise(u)+.2,.045,16.14,.08,5)
  if i%4==2:beam((u,-8.46,rise(u)-.11),(u,-6.99,rise(u)-.79),.21,2)
 box(16.9,0,5.23,.2,13.6,3.25,0);box(-5.9,0,5.23,.2,13.6,.25,0);end()
 start(R,'Terrace',(-7.42,1,5.26));box(-7.42,1,5.15,3.1,6,.23,12);end()
 slab(A,'Support',-7.45,2.13,0,2.81,3.61,5.15,0)
 T='08_Tower'
 wall('TowerFront',-13,-3.9,5.28,14.7,1,[(0,2.83,z,z+2.32) for z in [5.38,8.72,12.09]])
 wall('TowerRear',-13,1.35,5.28,14.7,1,[(0,1.57,0,2.54)])
 wall('TowerEnd',-15.54,-1.27,5.05,14.7,1,[],H)
 wall('TowerBridgeDoor',-10.46,-1.27,5.05,14.7,1,[(.36,1.94,5.38,8)],H)
 for z in [5.38,8.72,12.09]:
  start(T,'Landing'+str(z),(-13,0,z));box(-12.43,-1.29,z-.2,3.74,5.04,.2,13);box(-14.87,-2.08,z-.2,1.14,3.46,.2,13);end()
  start(T,'Rail'+str(z),(-13,-4,z));box(-13,-3.97,z+.89,2.89,.075,.08,2)
  for j in [-1,0,1]:box(-13+j*.75,-3.97,z,.06,.075,.91,2)
  end()
 slab(R,'TowerCap',-13,-1.28,14.68,5.89,5.98,.59,2)
 start(T,'Radio',(-13,0,15.27));box(-13,0,15.27,1.4,.85,.65,13);rod(-13,0,15.9,.052,1.94,6);end()
 label('8',0,0,10,2.99,4.19,10,T);turn(-15.72,-1.29,-H)
 flight('Stairs1',-9.63,-6.55,0,2.69,4.02,H)
 flight('Stairs2',-13.65,-5,2.69,2.69,4.02,-H)
 slab(U,'Turn',-14.4,-5.77,2.49,1.5,3,.2,13)
 start(U,'Bridge',(-9.58,-5,5.38))
 box(-8.93,-3.81,5.18,1.4,3.65,.2,13);box(-9.66,-.99,5.18,1.38,1.99,.2,13)
 for x,y,h in [(-14.97,-7,2.5),(-14.97,-4.5,2.5),(-8.52,-5.33,5.18),(-9.41,-5.33,5.18)]:
  box(x,y,0,.16,.16,h,13)
 for a,b,z in [((-15.07,-7.2),(-15.07,-4.36),2.69),((-8.26,-5.6),(-8.26,-2.04),5.38),((-9.58,-4.27),(-9.58,-2.04),5.38),((-9.58,-5.6),(-8.26,-5.6),5.38),((-10.34,-.03),(-8.94,-.03),5.38)]:
  for t in [.51,1.04]:beam((*a,z+t),(*b,z+t),.07,5)
  for t in [0,.5,1]:box(a[0]+t*(b[0]-a[0]),a[1]+t*(b[1]-a[1]),z,.063,.063,1.08,5)
 end()
 start(T,'TowerLadder',(-15.1,.44,0))
 for y in [0,.88]:box(-15.12,y,0,.08,.08,13.13,6)
 for i in range(39):box(-15.12,.44,.25+i*.33,.065,.96,.07,6)
 end()
 truck(8.7,-5.64);gear(-4.7,5.96)
 start(G,'Reel',(9.73,-6.14,4.5))
 for x in [9.51,10.31]:
  pts=[(x+.34*cos(j*pi/12),-6.12,4.52-1.06*sin(j*pi/12)) for j in range(13)]
  for a,b in zip(pts,pts[1:]):beam(a,b,.09,9)
 box(9.91,-6.12,4.5,1.92,.26,.2,6);end()
 view=(-19,-55,16);mid=7.39;scale=42


B.ops.object.select_all(action='DESELECT')
for area in B.context.screen.areas:
 if area.type=='VIEW_3D':
  sp=area.spaces.active;sp.shading.color_type='MATERIAL';sp.overlay.show_overlays=False;rv=sp.region_3d;rv.view_distance=41;rv.view_location=(0,0,3.8);rv.view_rotation=Vector((-16,46,-17)).to_track_quat('-Z','Y')
B.ops.wm.save_as_mainfile(filepath=D+'/'+key+'.blend')
B.ops.export_scene.fbx(filepath=D+'/'+key+'.fbx',object_types={'MESH','EMPTY'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
def gl(path,sel=False):B.ops.export_scene.gltf(filepath=D+'/'+path+'.glb',export_format='GLB',export_yup=True,use_selection=sel)
gl(key)
for ob in objs:
 p=ob.parent;v=ob.location.copy()
 book.append(dict(name=ob.name,group=p.name,xyz_blender=list(v),xyz_gltf=[v.x,v.z,-v.y],triangles=sum(len(f.vertices)-2 for f in ob.data.polygons)))
 ob.parent=None;ob.location=(0,0,0);ob.select_set(True);B.context.view_layer.update();gl('Parts/'+ob.name,True);ob.select_set(False);ob.parent=p;ob.location=v
json.dump(book,open(D+'/Assembly.json','w'),indent=2)
print(len(book),sum(t['triangles'] for t in book))
s.render.engine='CYCLES';s.cycles.samples=3;s.cycles.use_denoising=True;s.world=B.data.worlds.new('Studio');s.world.use_nodes=True;bg=s.world.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.89,.92,1,1);bg.inputs[1].default_value=.93;s.view_settings.view_transform='Standard'
B.ops.object.light_add(type='SUN');sun=B.context.object;sun.data.energy=2.05;sun.data.angle=.14;sun.rotation_euler=Vector((.45,.78,-1)).to_track_quat('-Z','Y').to_euler()
B.ops.object.camera_add();cam=s.camera=B.context.object;cam.data.type='ORTHO';s.render.resolution_x=1040;s.render.resolution_y=700
def shot(n,pos,h,w):
 cam.location=pos;cam.rotation_euler=(Vector((0,0,h))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=w;s.render.filepath=D+'/'+n+'.png';B.ops.render.render(write_still=True)

shot('Preview',view,mid,scale)
s.render.resolution_y=655;s.render.resolution_x=940
for n,v in [('Front',(0,-50,mid)),('Side',(50,0,mid)),('Rear',(0,50,mid))]:shot(n,v,mid,scale)
for o in objs:
 if o.parent in (groups[R],groups[P]):o.hide_render=True
s.render.resolution_y=850
shot('Plan',(0,-.001,50),0,scale+2)
for o in objs:o.hide_render=False
for k,v in [(R,(0,0,4)),(P,(0,-4,1)),(E,(0,-2,0)),(W,(0,-1,0)),(U,(3,0,0))]:groups[k].location=v
shot('Exploded',((-27 if key=='Rescue8' else 30),-52,29),mid+1,scale+8)

