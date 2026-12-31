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
for c in 'D9C6A5 CB5841 F1D9B8 998B81 287367 224943 253242 426D88 5083A0 F5B535 FFF1D3 494855 BDAF9F 625E5E C57355 344B5B C16A51 F8C54D 98BFAF 93452F 186075 A47750 664B40 DFAA76 567F75 E88A2A B1D7DD 72998A B5C8D4 D66542'.split():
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
  for i in range(k):
   u=-w/2+(i+.5)*w/k
   for j in range(3):box(u+(j-1)*w/k*.265,-.058,b+.13,w/k*.235,.02,.25+.1*((i+j)%3),[23,14,24,12][(i+j)%4])
   box(u,-.06,t-.38,w/k-.12,.02,.24,2)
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
def ice(x,y):
 start(U,'IceBox',(x,y,0));box(x,y,0,1.76,.99,1.12,10)
 q=[(y-.49,1.12),(y+.49,1.12),(y+.49,1.65),(y+.05,1.65)]
 prism([(i,j,k) for j,k in q for i in [x-.88]],[(x+.88,j,k) for j,k in q],10)
 beam((x,y-.49,1.15),(x,y+.05,1.69),.06,7)
 for i in [-1,1]:
  p=[(x+i*.42+u,y+v,z) for u,v,z in [(-.389,-.475,1.15),(.389,-.475,1.15),(.389,.04,1.66),(-.389,.04,1.66)]]
  prism(p,[(u,v,z+.026) for u,v,z in p],8)
 end();label('ICE',x,y-.52,.63,1.07,.52,1,U)
def shelves(xs,y,L,cx,cy):
 for j,x in enumerate(xs):
  start(G,'Shelf'+str(j),(x,y,0))
  box(x,y,0,.1,L,1.57,21)
  for i in range(4):
   box(x,y,.04+.48*i,1,L,.085,12)
   for t in range(5):box(x,y+L*(t-2)/5,.13+.48*i,.88,L*.175,.24+.06*(t%2),[4,1,9,23,8][(i+t+j)%5])
  end()
 start(G,'Till',(cx,cy,0));box(cx,cy,0,2.15,.8,.91,24);box(cx,cy,.91,2.22,.87,.09,2);box(cx,cy,1,.54,.42,.33,6);end()
def crate(n,x,y,z,c=21):
 start(U,n,(x,y,z));box(x,y,z,.78,.64,.52,c)
 for i in [0,.43]:box(x,y,z+i,.84,.68,.08,22)
 end()
def hvac(x,y,z):
 start(R,'Condenser',(x,y,z));box(x,y,z,2,1.4,1.17,12);box(x,y,z+1.17,2.1,1.5,.11,28)
 for j in range(7):box(x,y-.71,z+.16+j*.135,1.69,.04,.085,15)
 for i in [-.5,.5]:rod(x+i,y,z+1.28,.42,.05,11,12)
 end()
H=pi/2

if key=='SunDeli':
 q=[(-6,-5),(3.5,-5),(6,-2.5),(6,5),(-6,5)]
 for n,z,d,c,g in [('Floor',-.11,.11,12,A),('UpperFloor',4.1,.2,21,R),('Roof',8,.25,2,R)]:
  start(g,n,(0,0,z));poly([(x*.991,y*.991) for x,y in q],z,d,c);end()
 wall('Street',-1.25,-4.9,9.5,8,16,[(1.3,6,.72,3.12),(-2,1.28,5,7.13),(1.9,1.28,5,7.13)])
 pane('Display',.05,-4.9,6,.72,3.12,0,4)
 for i,x in enumerate([-3.25,.65]):pane('Upper'+str(i),x,-4.9,1.28,5,7.13)
 wall('Alley',5.9,1.25,7.5,8,16,[(-2,2.74,.72,3.12),(1.97,1.35,0,2.57),(-1.45,1.24,5,7.13)],H)
 pane('SideDisplay',5.9,-.75,2.74,.72,3.12,H,2);pane('EscapePane',5.9,-.2,1.24,5,7.13,H)
 door('Service',5.9,3.22,1.35,0,2.57,H,24,False)
 wall('Back',0,4.9,12,8,16,[(-2,1.4,0,2.6)]);door('RearDoor',-2,4.9,1.4,0,2.6,pi,5,False)
 wall('West',-5.9,0,9.6,8,16,[],H)
 wall('Corner',4.68,-3.68,3.56,8.57,16,[(0,1.52,.34,3.1),(0,1.32,5,7.13)],H/2)
 door('Entry',4.68,-3.68,1.52,.34,2.76,H/2,24);pane('CornerPane',4.68,-3.68,1.32,5,7.13,H/2)
 start(E,'Steps',(0,0,0));box(0,-.59,0,3,1.3,.17,12);box(0,-.38,.17,2.63,.88,.17,2);end();turn(4.68,-3.68,H/2)
 start(R,'Cornice',(0,0,8))
 for u,v in zip(q,q[1:]+q[:1]):
  beam((*u,8.12),(*v,8.12),.37+u[0]*.001,2)
  if u==q[1]:beam((*u,8.57),(*v,8.57),.4,2)
 end()
 start(P,'CornerCanopy',(0,-5,3.18))
 p=[(-5.93,-5),(3.5,-5),(6,-2.5),(6,1.5)]
 r=[(-5.93,-6.29),(4.04,-6.29),(7.29,-3.04),(7.29,1.5)]
 for i in range(3):
  f=[(*p[i],4.11),(*p[i+1],4.11),(*r[i+1],3.35),(*r[i],3.35)]
  prism(f,[(x,y,z-.14) for x,y,z in f],17)
  u,v=Vector(r[i]),Vector(r[i+1]);t=v-u;d=Vector((t.y,-t.x)).normalized()*.056
  for j in range(round(t.length*1.65)):
   points=[u+t*((j+k/6)/round(t.length*1.65)) for k in range(7)]
   face=[(*pt,3.18-.146*sin(k*pi/6)) for k,pt in enumerate(points)]+[(*points[-1],3.35),(*points[0],3.35)]
   prism(face,[(x+d.x,y+d.y,z) for x,y,z in face],17)
 for x in [-5.5,-1,3]:beam((x,-5,2.75),(x,-6.18,3.24),.105,22)
 end()
 for j in [0,1]:
  label('SUN DELI',0,0,0,4.6 if j==0 else 3.7,.55,19)
  o=objs[-1];o.data.transform(Matrix.Rotation(j*H,4,'Z')@Matrix.Rotation(-1.035,4,'X'));o.location=(-.72,-5.69,3.76) if not j else (6.69,-.87,3.76)
 start(U,'Escape',(6,-.35,4.69));box(6.84,-.35,4.59,1.74,3.39,.15,6)
 for i in range(12):box(7.65,-1.99+i*.3,4.74,.054,.054,1.15,6)
 for y in [-2,1.3]:
  box(6.84,y,5.87,1.74,.08,.09,6);beam((6,y,3.97),(7.56,y,4.59),.12,6)
  for x in [6.3,6.65,7,7.35]:box(x,y,4.74,.06,.06,1.15,6)
 box(7.65,-.35,5.87,.09,3.42,.09,6);end()
 start(U,'Ladder',(7.78,-1.45,4.74))
 for y in [-1.89,-1.01]:box(7.78,y,2.68,.08,.08,2.2,6)
 for i in range(7):box(7.78,-1.45,2.71+i*.33,.08,.96,.055,6)
 end()
 start(R,'Laundry',(0,0,8.25))
 for x in [-1,4]:rod(x,1,8.25,.05,1.82,22)
 box(1.5,1,9.84,5,.04,.04,22);box(.45,1,8.72,1.7,.06,1.13,10);box(2.61,1,9,.83,.07,.86,8);box(2.61,1,9.55,1.25,.086,.3,8)
 rod(-3,-1,8.25,.045,2.72,6)
 for z in [10.4,10.83]:box(-3,-1,z,1.78,.065,.048,6)
 end()
 ice(0,0)
 for o in objs[-2:]:
  o.data.transform(Matrix.Rotation(H,4,'Z'));o.location=Vector((6.61,.14,0))+Matrix.Rotation(H,4,'Z')@o.location
 start(U,'Drainpipe',(6.16,4.62,0));rod(6.16,4.62,.18,.088,7.85,22);end()
 crate('Stack',3.89,-5.52,0,24);crate('FruitCrate',-4,-5.65,0)
 start(U,'Oranges',(-4,-5.7,0))
 for x in [-5.27,-2.73]:
  for y in [-5.3,-6.12]:box(x,y,0,.12,.12,.93,21)
 box(-4,-5.7,.85,2.87,1.22,.21,21)
 for i in range(10):
  for j in range(4):rod(-5.2+i*.265,-6.1+j*.26,1.06,.139,.22,[25,9,25,24][(i+j)%4],8)
 end()
 shelves([-3,0],.1,4,2,-2.87)
 view=(36,-38,13);scale=23;mid=4.9

elif key=='DayMart24':
 slab(A,'Floor',0,1,-.12,15.6,7.6,.12,12)
 for x,w in [(-6.3,3.4),(3.4,8.8)]:slab(A,'WingFloor'+str(x),x,-3.9,-.12,w,2.2,.12,12)
 wall('West',-7.9,0,10,3.49,0,[],H);wall('East',7.9,0,10,5.28,0,[],H)
 wall('Inset',-2.8,-2.9,3.6,5.28,0,[(0,2.32,0,2.77)])
 for j in [-1,1]:door('Entry'+str(j),-2.8+j*.58,-2.9,1.16,0,2.77,0,6)
 wall('WestReturn',-4.55,-4,2,3.5,0,[],H);wall('EastReturn',-1,-3.9,1.8,5.28,0,[],H)
 wall('Front',3.45,-4.9,8.7,5.28,0,[(0,8,.58,3.06)]);pane('Display',3.5,-4.9,8,.58,3.06,0,5,6)
 wall('LowWing',-6.26,-4.9,3.32,3.49,0)
 wall('Rear',0,4.9,15.6,5.28,0,[(-2.8,1.7,0,2.68),(4.9,3.6,0,2.97)])
 door('BackDoor',-2.8,4.9,1.7,0,2.68,pi,20,False)
 start(E,'Roller',(4.9,4.91,2.97));box(4.9,4.91,0,3.6,.16,2.97,6)
 for i in range(11):box(4.9,5.01,.02+i*.268,3.55,.07,.24,13)
 end()
 slab(U,'DockHood',4.9,5.51,3.1,4.04,1.1,.14,20)
 for i in [2.7,7.1]:start(U,'Post'+str(i),(i,5.42,0));rod(i,5.42,0,.12,1.04,9);end()
 wall('HighReturn',-7.9,1,8,5.28,0,[],H,3.49)
 slab(A,'CornerTrim',-7.91,-2.945,3.57,.25,.24,1.74,2)
 wall('Transom',-6.18,-2.9,3.24,5.28,0,[],0,3.49)
 start(R,'Roof',(0,0,5.26));poly([(-8,-3),(-1,-3),(-1,-5),(8,-5),(8,5),(-8,5)],5.26,.16,13)
 for x,y,w,d in [(0,5,15.76,.17),(-7.97,1,.17,8),(7.97,0,.17,10),(-4.5,-3,6.72,.17),(3.5,-5,8.72,.17),(-1,-4,.17,2)]:
  box(x,y,5.41,w,d,.31,0);box(x,y,5.72,w+.062,d+.061,.09,2)
 end()
 slab(R,'LowRoof',-6.27,-4,3.49,3.62,2.2,.19,2);hvac(5.24,2.28,5.42)
 start(P,'Fin',(-6.97,-5.23,0))
 for x,w,h in [(-7.98,.48,7.8),(-7.06,1.36,8.85),(-6.13,.5,7.47)]:box(x,-5.23,0,w,.43,h,20)
 end()
 label('24',-7.06,-5.49,6.23,1.73,2.14,17)
 start(P,'Dot',(-7.06,-5.47,4.47));q=[(-7.06+.35*cos(i*pi/10),4.47+.35*sin(i*pi/10)) for i in range(20)];prism([(x,-5.47,z) for x,z in q],[(x,-5.54,z) for x,z in q],25);end()
 start(P,'YellowBrow',(0,-5,3.12))
 q=[(-4.64,-6.22)]+[(7.36+.68*cos(-H+i*pi/12),-5.54+.68*sin(-H+i*pi/12)) for i in range(13)]+[(-1,-4.86),(-1,-3),(-4.64,-3)]
 poly(q,3.12,.66,17);box(1.3,-5.56,3.78,11.83,1.17,.025,13);end()
 label('DAY MART',3.21,-6.27,3.46,4.83,.48,20)
 ice(-6.13,-6.01)
 start(U,'Soda',(-1.53,-4.12,0));box(-1.63,-4.12,0,1.02,.97,2.23,1);box(-1.63,-4.62,1.3,.8,.06,.71,19)
 for i in range(3):
  for j in range(3):box(-1.89+.26*i,-4.66,1.38+.22*j,.18,.046,.15,[2,9,8][j])
 box(-1.63,-4.62,.3,.68,.04,.21,6);end()
 start(U,'Baskets',(-4.07,-4.35,0))
 for i in range(5):box(-4.07,-4.35,i*.16,.59,.53,.14,17)
 end()
 shelves([.12,3.1,6.15],-.23,4.55,1.42,-3.64)
 slab(G,'StockPanel',5.42,2.93,0,4.74,.15,3.23,23)
 view=(-19,-48,16);scale=24;mid=3.88

else:
 slab(A,'Floor',-1,.4,-.1,9.6,7.6,.32,12)
 wall('Shop',-1,-3.5,10,3.8,18,[(-1.52,4.45,.95,3.04),(1.93,1.46,.22,2.99)])
 pane('Display',-2.52,-3.5,4.45,.95,3.04,0,3,5);door('ScreenDoor',.93,-3.5,1.46,.22,2.77,0,22)
 wall('West',-5.9,.4,7.6,3.8,18,[],H);wall('East',3.9,.4,7.6,3.8,18,[(.9,1.66,.22,2.91)],H)
 door('StockDoor',3.9,1.3,1.66,.22,2.69,H,24,False)
 wall('Rear',-1,4.3,10,3.8,18,[(-1.3,1.56,.22,2.9)]);door('Exit',-2.3,4.3,1.56,.22,2.68,pi,5,False)
 start(A,'Gables',(-1,.4,3.8))
 for x in [-6,3.8]:
  q=[(-3.6,3.8),(.4,6.13),(4.4,3.8)]
  prism([(x,y,z) for y,z in q],[(x+.2,y,z) for y,z in q],18)
  for i in range(11):
   z=.64+.315*i
   for y,l in [(-1.73,3.32),(3.32,1.74)]:box(x+(.21 if x>0 else -.01),y,z,.04,l,.021,27)
  for i in range(6):box(x+(.24 if x>0 else -.04),.4,4.63+i*.1,.09,.8,.07,5)
 end()
 def roof(n,x,w,y,z,u,v,c):
  start(R,n,(x,y,z));f=[(x-w/2,y,z),(x+w/2,y,z),(x+w/2,u,v),(x-w/2,u,v)];prism(f,[(a,b,d-.18) for a,b,d in f],c)
  for j in range(1,int(w)):beam((x-w/2+j,y,z+.014),(x-w/2+j,u,v+.014),.046,19)
  for i in [-1,1]:beam((x+i*w/2,y,z-.21),(x+i*w/2,u,v-.21),.16,2)
  box(x,y,z-.25,w+.12,.15,.16,2);end()
 roof('SouthPitch',-1,10.94,-3.75,3.95,.4,6.32,29);roof('NorthPitch',-1,10.94,4.84,3.8,.4,6.32,29)
 roof('PorchRoof',-1,10.94,-6.64,3.41,-3.75,3.95,29)
 slab(E,'Porch',-1,-5.03,0,10.3,2.86,.22,12)
 for j,x in enumerate([-5.79,-1.03,3.93]):
  start(E,'Pillar'+str(j),(x,-6.08,.22));box(x,-6.08,.22,.24,.24,3,2);box(x,-6.08,.22,.4,.4,.43,10);box(x,-6.08,2.92,.38,.38,.21,2);beam((x,-6.08,3.15),(x,-3.6,3.64),.17,21);end()
 start(P,'Hang',(1,-6.37,3.18))
 for u in [-.54,2.5]:rod(u,-6.37,3.15,.034,.23,22)
 end()
 slab(P,'Board',.98,-6.37,2.47,3.83,.14,.71,2);label('TIDE MART',.98,-6.47,2.81,3.41,.48,19)
 ice(2.82,-4.28)
 start(U,'Bench',(-2.8,-4.41,.22))
 for x in [-4,-1.6]:
  box(x,-4.49,.22,.11,.69,.45,22);box(x,-4.18,.22,.1,.12,1.14,22)
 for i in range(3):box(-2.8,-4.49-i*.16,.67,2.9,.15,.11,27);box(-2.8,-4.27,.85+i*.19,2.9,.12,.17,18)
 end()
 start(P,'Sunrise',(-6.94,-5.45,0));rod(-6.94,-5.45,0,.098,4.8,19)
 for y,r,c in [(-5.45,1,19),(-5.57,.89,2)]:
  q=[(-6.94+1.47*r*cos(i*pi/12),4.84+r*sin(i*pi/12)) for i in range(24)];prism([(x,y+.12,z) for x,z in q],[(x,y-.09,z) for x,z in q],c)
 q=[(-6.94+.54*cos(i*pi/12),4.74+.54*sin(i*pi/12)) for i in range(13)]
 prism([(x,-5.66,z) for x,z in q],[(x,-5.69,z) for x,z in q],25)
 for i in range(9):
  t=i*pi/8;beam((-6.94+.65*cos(t),-5.68,4.74+.65*sin(t)),(-6.94+.88*cos(t),-5.68,4.74+.88*sin(t)),.054,25)
 for j in [0,1]:
  for i in range(6):beam((-7.96+j*.18+i*(.34-.06*j),-5.7,4.56-j*.21+.05*(-1)**i),(-7.96+j*.18+(i+1)*(.34-.06*j),-5.7,4.56-j*.21-.05*(-1)**i),.107,8)
 end()
 slab(A,'AnnexBase',5.59,1.66,0,2.97,4.94,.68,21)
 wall('StoreFront',5.58,-.96,3.17,3.13,2,[(0,1.46,.68,2.86)])
 door('LoadingDoor',5.58,-.96,1.46,.68,2.18,0,21,False)
 wall('StoreSide',7.08,1.66,5.05,3.13,2,[],H);wall('StoreRear',5.58,4.24,3.17,3.13,2)
 roof('ShedRoof',5.72,3.49,-1.37,3.21,4.52,3.97,29)
 start(A,'AnnexTop',(7,1,3.13));q=[(-1,3.13),(4.31,3.13),(4.31,3.8)]
 prism([(7,y,z) for y,z in q],[(7.17,y,z) for y,z in q],2);box(5.5,4.24,3.13,3,.2,.61,2);end()
 start(U,'Dock',(5.67,-2,0));box(5.67,-1.97,.52,3.55,1.84,.16,21)
 for x in [4.32,5.59,7.2]:
  for y in [-1.34,-2.61]:box(x,y,0,.19,.19,.52,22)
 end()
 start(U,'Ramp',(5.53,-2.89,.68));q=[(-2.89,.68),(-5.51,.08),(-5.51,0),(-2.89,.53)]
 prism([(4.76,y,z) for y,z in q],[(6.3,y,z) for y,z in q],23);end()
 crate('Supply',6.89,-1.72,.68);crate('Drinks',3.52,-5.32,.22,1)
 start(U,'Trolley',(6.49,-2.38,.68))
 for i in [-1,1]:
  x=6.49+i*.215;box(x,-2.38,.74,.052,.06,1.06,1)
  q=[(-2.38+.12*cos(j*pi/6),.8+.12*sin(j*pi/6)) for j in range(12)];prism([(x-.038,y,z) for y,z in q],[(x+.038,y,z) for y,z in q],6)
 box(6.49,-2.38,1.76,.48,.06,.06,1);box(6.49,-2.54,.72,.44,.35,.06,1);end()
 shelves([-3.72,-.32],.34,3.48,2.42,-1.89)
 view=(33,-48,11);scale=22;mid=2.85


B.ops.object.select_all(action='DESELECT')
for area in B.context.screen.areas:
 if area.type=='VIEW_3D':
  sp=area.spaces.active;sp.shading.color_type='MATERIAL';sp.overlay.show_overlays=False;rv=sp.region_3d;rv.view_distance=25;rv.view_location=(0,0,3.8);rv.view_rotation=Vector((-16,46,-17)).to_track_quat('-Z','Y')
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
for n,v in [('Front',(0,-50,mid)),('Side',(50,0,mid)),('Rear',(0,50,mid))]:shot(n,v,mid,scale-2)
for o in objs:
 if o.parent in (groups[R],groups[P]):o.hide_render=True
s.render.resolution_y=850
shot('Plan',(0,-.001,50),0,19.5)
for o in objs:o.hide_render=False
for k,v in [(R,(0,0,4)),(P,(0,-4,1)),(E,(0,-2,0)),(W,(0,-1,0)),(U,(3,0,0))]:groups[k].location=v
shot('Exploded',(30,-52,29),mid+1,30)

