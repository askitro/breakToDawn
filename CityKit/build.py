"""Break To Dawn - original low poly city kit. blender -b -t 4 -P build.py"""
import bpy,bmesh,os,math,json
from math import sin,cos,pi
from mathutils import Vector,Matrix
P=os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.read_factory_settings(use_empty=True)
colors='172337 25374A 344961 466882 719FBA AADBE5 E3F7F3 F5E9CA D7C6AC A69081 715551 A94E3C C87050 813E35 BF3740 E44835 F79829 FFC951 FFF5CD 15615C 298782 77C7AD 365681 457ED4 554F51 979395 C4C6C0 71767A 22252E 101624 414A59 59667A E5AD66 FFE3A0 C2AD8B 956345 87523F 6F392E A23D2B DAA369 94B7C9 C4E2EE D49E66 495D72 EBDDB7 329783 4EACA3 132A44 BDB3AC 737473'.split()
materials=[]
for h in colors:
 m=bpy.data.materials.new(h)
 m.diffuse_color=[(int(h[i:i+2],16)/255)**2.2 for i in (0,2,4)]+[1]
 materials.append(m)
models=[]
I=Matrix.Identity(4)
T=Matrix.Translation
R=lambda a: Matrix.Rotation(a,4,'Y')
def start(name,w,h,d):
 global dims,key,verts,faces,mi,frame
 dims=[w,h,d];key=name;verts=[];faces=[];mi=[];frame=I
def add(v,f,m):
 n=len(verts);verts.extend([tuple(frame@Vector(p)) for p in v]);faces.extend([[i+n for i in face] for face in f]);mi.extend([m]*len(f))
def solid(a,b,m):
 n=len(a)
 add(a+b,[list(range(n))[::-1],list(range(n,n*2))]+[[i,(i+1)%n,(i+1)%n+n,i+n] for i in range(n)],m)
def box(x,y,z,w,h,d,m,bev=0):
 a,b=w/2,h/2;c=min(bev,a*.8,b*.8)
 p=[(-a,-b),(a,-b),(a,b),(-a,b)] if not c else [(-a+c,-b),(a-c,-b),(a,-b+c),(a,b-c),(a-c,b),(-a+c,b),(-a,b-c),(-a,-b+c)]
 solid(*[[(x+i,y+j,z+s*d*.5) for i,j in p]for s in (-1,1)],m)
def rod(a,b,r,m,n=10):
 u=Vector(a);v=Vector(b);axis=(v-u).normalized();q=axis.orthogonal().normalized()*r;j=axis.cross(q)
 solid(*[[tuple(o+q*cos(2*pi*i/n)+j*sin(2*pi*i/n)) for i in range(n)] for o in (u,v)],m)
def letters(s,x,y,z,size,m):
 cu=bpy.data.curves.new("type","FONT");cu.body=s;cu.align_x="CENTER";cu.align_y="CENTER";cu.size=size;cu.resolution_u=2
 ob=bpy.data.objects.new("Sign",cu);bpy.context.collection.objects.link(ob)
 mesh=ob.to_mesh();mesh.calc_loop_triangles()
 add([(x-v.co.x,y+v.co.y,z) for v in mesh.vertices],[list(t.vertices)[::-1] for t in mesh.loop_triangles],m)
 ob.to_mesh_clear();bpy.data.objects.remove(ob,do_unlink=True)
def finish():
 mesh=bpy.data.meshes.new(key);mesh.from_pydata([(x,-z,y) for x,y,z in verts],[],faces)
 for m in materials:mesh.materials.append(m)
 for f,i in zip(mesh.polygons,mi):f.material_index=i
 mesh.validate();mesh.update();mesh.calc_loop_triangles()
 ob=bpy.data.objects.new(key,mesh);bpy.context.collection.objects.link(ob)
 ob.location=(len(models)%5*18,len(models)//5*20,0)
 # Flat normals. Duplicate vertices at polygon boundaries to retain crisp edges.
 vv=[];tt=[];mm=[]
 for tri in mesh.loop_triangles:
  n=len(mm)
  for ix in tri.vertices:
   x,y,z=mesh.vertices[ix].co;vv.extend([round(x,5),round(z,5),round(-y,5)]);mm.append(tri.material_index)
  tt.extend([n,n+1,n+2])
 models.append(dict(name=key,size=dims,points=vv,colors=mm))
 print("KIT",key,len(tt)//3)
def wheels(xs,d,r):
 for x in xs:
  for s in (-1,1):
   for size,start,end,m in [(r,-.22,.015,29),(r*.72,.014,.036,28),(r*.6,.036,.058,26),(r*.37,.058,.067,30),(r*.18,.067,.08,25)]:
    rod((x,r,s*(d/2+start)),(x,r,s*(d/2+end)),size,m,16)
   for i in range(6):
    a=pi*i/3;box(x+cos(a)*r*.465,r+sin(a)*r*.465,s*(d/2+.061),r*.115,r*.115,.02,28)
def auto(name,paint,pickup=False):
 global frame
 start(name,4.6,1.72,2.16)
 # chamfered wheelbase, hood and roof silhouette
 def hull(rows,m):
  vs=[];fs=[]
  for x,low,hi,r in rows:
   vs.extend([(x,low,-r+.09),(x,low+.09,-r),(x,hi-.08,-r),(x,hi,-r+.09),(x,hi,r-.09),(x,hi-.08,r),(x,low+.09,r),(x,low,r-.09)])
  for k in range(1,len(rows)):
   for i in range(8):
    j=(i+1)%8;n=8*k;fs.append([n-8+i,n+i,n+j,n-8+j])
  fs+=[list(range(8)),list(range(len(vs)-8,len(vs)))[::-1]]
  add(vs,[f[::-1] for f in fs],m)
 hull([(-2.29,.38,.93,.96),(-2.15,.29,1.01,1.06),(-1.65,.26,1.05,1.08),(1.22,.26,1.01,1.08),(2.12,.31,.91,1.03),(2.3,.39,.8,.93)],paint)
 rear=-.38 if pickup else -2.07
 hull([(rear,.91,1.08,.97),(rear+.24,.94,1.65,.89),(.54,.94,1.63,.9),(1.31,.93,1.01,1)],0)
 box((rear+.75)/2,1.666,0,.66-rear,.105,1.79,paint,.05)
 for s in [-1,1]:
  def pane(p):
   poly=[(x,y,s*(.983-(y-.98)*.144+.012)) for x,y in p]
   add(poly,[list(range(len(p)))[::s]],40)
  pane([(-.19,1.05),(1.15,1.05),(.51,1.565),(-.19,1.565)])
  if not pickup:
   pane([(-1.18,1.05),(-.28,1.05),(-.28,1.565),(-1.18,1.565)])
   pane([(-1.994,1.05),(-1.27,1.05),(-1.27,1.565),(-1.76,1.565)])
  box(.84,1.086,s*1.093,.25,.15,.27,paint,.04)
  box(0,.325,s*1.073,2.25,.105,.05,28)
  for x in ([-.02] if pickup else [-.02,-1.02]):box(x,.89,s*1.083,.21,.046,.024,26,.016)
  box(-2.286,.72,s*.777,.04,.31,.235,14,.014)
  box(2.28,.715,s*.7,.06,.163,.395,18,.025)
  box(2.283,.695,s*.886,.062,.13,.06,16)
  if not pickup:box(-.72,1.739,s*.65,2.2,.047,.064,1)
  else:box(-1.32,1.056,s*.96,1.88,.1,.15,paint)
 if pickup:box(-1.32,1.043,0,1.8,.04,1.78,28)
 add([(1.29,1.056,-.87),(1.29,1.056,.87),(.602,1.607,.804),(.602,1.607,-.804)],[[0,3,2,1]],5)
 add([(rear,1.084,-.82),(rear,1.084,.82),(rear+.208,1.575,.78),(rear+.208,1.575,-.78)],[[0,1,2,3]],4)
 for s in (-1,1):
  box(2.28*s,.392,0,.086,.134,1.895,28,.036);box(2.33*s,.473,0,.032,.137,.408,17)
 box(2.303,.692,0,.036,.274,1.05,0)
 for i in range(-4,5):box(2.328,.7,i*.105,.03,.183,.035,25)
 wheels([-1.464,1.434],2.16,.401);finish()
auto('SUV',23);auto('Pickup',15,True)

def van(big):
 global frame
 w,h,d=(8,3.92,3.66) if big else (4.58,2.69,2.64)
 start('BoxTruck' if big else 'Rescue',w,h,d)
 a=w*.5;r=d*.5;c=16 if big else 7;b=w*.33;f=a-b
 box(0,.52,0,w-.16,.41,d-.24,1,.12)
 box(-b/2,.4+h*.5,0,w-b,h-.8,d,8 if big else 6,.079)
 box(a-b*.5,.8,0,b,.95,d-.18,c,.13)
 box(a-b*.56,1.32+h*.185,0,b*.84,h*.37,d-.26,0,.16)
 box(a-b*.56,1.32+h*.37,0,b*.84,.134,d-.17,c,.062)
 box(a-.11,.72,0,.24,.27,d,25,.065)
 box(a-.01,1,0,.08,.35,d*.47,29)
 box(a-b*.14+.01,1.29+h*.185,0,.036,h*.286,d-.54,5)
 box(-a-.01,h*.54,0,.05,h-.99,d-.24,26)
 for i in range(9):box(-a-.043,.92+(h-1.1)*i/9,0,.024,.025,d-.27,27)
 for s in [-1,1]:
  box(-b/2,1.23,s*r,w-b,.26,.029,19 if big else 15)
  box(-b/2,h-.19,s*r,w-b,.1,.03,16)
  box(a-b*.56,1.29+h*.185,s*(r-.12),b*.666,h*.275,.05,4,.08)
  box(a-.006,1.048,s*d*.36,.038,.178,d*.156,18)
  box(-a-.04,.64,s*(r-.23),.04,.19,.32,15)
  box(a-b*.28,1.52,s*r,.19,.32,.21,1,.04)
  frame=T((-b/2,h*.65,s*(r+.025)))@R(0 if s>0 else pi)
  if big:letters('EAST  /  BAY',0,.14,0,.759,19);letters('LOCAL   FREIGHT',0,-.35,0,.255,10)
  else:
   box(0,0,0,.6,.19,.036,15);box(0,0,.012,.19,.6,.036,15)
  frame=I
 wheels([-a*.57,a*.67],d,.535 if big else .409);finish()
van(False);van(True)
def hvac():
 start('Condenser',1.76,1.31,1.35)
 box(0,.74,0,1.72,1.11,1.31,26,.065)
 box(0,1.275,0,1.76,.07,1.35,7,.03)
 for x in [-.64,.64]:
  box(x,.124,0,.13,.24,1.32,2);rod((x,-.36,-.62),(x,.052,.56),.046,2,6)
 rod((-.259,.714,.65),(-.259,.714,.68),.476,1,20)
 for i in range(7):
  a=i*2*pi/7
  v=[(-.259+cos(a+p)*r,.714+sin(a+p)*r,.69) for p,r in [(0,.07),(.08,.425),(.67,.36),(.5,.1)]]
  solid(v,[(x,y,z+.02)for x,y,z in v],27)
 rod((-.259,.714,.69),(-.259,.714,.73),.116,26,12)
 for i in range(-5,6):
  x=i*.077;r=math.sqrt(.465**2-x*x);box(x-.259,.714,.744,.016,r*2,.014,30)
 for i in range(8):box(.536,.427+i*.054,.659,.39,.026,.022,24)
 box(.543,1.043,.657,.39,.115,.034,20)
 for s in [-1,1]:
  for i in range(8):box(.862*s,.67,-.49+i*.127,.021,.71,.04,30)
 finish()
hvac()
start('SteelCanopy',11.76,.39,1.76)
box(0,.18,0,11.76,.03,1.76,19);box(0,0,0,11.74,.354,1.73,19)
for i in range(30):
 x=(i-14.5)*.392;m=7 if i%2 else 15
 box(x,.19,0,.392,.011,1.756,m);box(x,-.02,.87,.392,.411,.048,m,.04)
for x in (-5,-2.5,0,2.5,5):
 rod((x,-.82,-.83),(x,-.19,.74),.045,0,6)
finish()
start('Landing',4.04,.78,1.76)
box(0,.69,0,4.04,.18,1.76,1)
for i in range(23):box((i-11)*.173,.575,0,.081,.064,1.67,0)
for s in (-1,1):
 box(0,.546,s*.843,4.04,.16,.086,0);rod((-1.87,.48,s*.81),(-.6,-.21,s*.81),.042,0,6)
box(1.977,1.72,0,.085,.105,1.765,0)
for i in range(8):box(1.98,1.26,(i-3.5)*.232,.064,.93,.054,1)
box(1.981,.81,0,.088,.063,1.76,17)
finish()
start('SteelFlight',2.375,.78,4.22)
for s in (-1,1):
 box(s*1.128,.566,0,.11,.34,4.22,0)
 box(s*1.128,1.586,0,.067,.073,4.19,1)
 for i in range(8):box(s*1.128,1.12,(i-3.5)*.577,.047,.96,.055,1)
for i in range(13):box(0,.713,(i-6)*.324,2.26,.134,.289,2)
finish()
start('ServiceDoor',.84,1.8,.5)
box(0,.894,0,.84,1.788,.49,13);box(0,.89,.24,.731,1.71,.08,15)
box(.025,1.28,.296,.44,.441,.04,0);box(.025,1.28,.321,.367,.38,.025,4)
box(0,.87,.312,.687,.07,.085,25);box(0,.089,.29,.68,.122,.04,26)
for s in (-1,1):box(.418*s,.91,.26,.068,1.82,.12,1)
box(0,1.827,.26,.925,.063,.121,1);finish()
start('Barrier',3,.8,.5)
box(0,.4,0,3,.8,.5,15,.05)
for s in [-1,1]:
 for i in range(6):box((i-2.5)*.48,.535,.253*s,.27,.176,.015,7)
finish()
start('Pipe',1,6.07,1.21)
rod((0,0,0),(0,6.07,0),.44,27,12)
for y in (.25,2.8,5.85):rod((0,y-.072,0),(0,y+.072,0),.5,2,12)
finish()

def building(name,w,h,d,wall,trim,shop,style):
 global frame
 start(name,w,h,d)
 tower=h>20;upper=not shop
 floors=round((h-(3.45 if shop else 0))/3.25)
 base=3.45 if shop else 0
 step=(h-base)/floors
 box(0,h/2,0,w,h,d,wall)
 for level in [h]:
  box(0,level-.161,0,w+.48,.267,d+.48,trim)
  box(0,level-.43,0,w+.22,.107,d+.22,trim)
  box(0,level-.023,0,w+.08,.06,d+.08,30)
 if shop:
  box(0,3.337,0,w+.41,.268,d+.41,1)
  box(0,.16,0,w+.15,.32,d+.15,24)
 for side in range(4):
  span=(w,d)[side%2]
  frame=R(side*pi/2)@T((0,0,(d,w)[side%2]*.5))
  cols=max(2,round(span/2.36))
  bay=(span-.84)/cols
  if shop:
   # Continuous framed storefront and inset transoms
   box(0,1.63,.038,span-.44,3.11,.114,0)
   for i in range(cols):
    x=(i-(cols-1)/2)*bay
    door=i==cols//2
    box(x,1.347,.114,bay-.15,2.16,.063,3 if door else 4,.034)
    box(x,2.79,.126,bay-.15,.48,.043,40)
    box(x,.577,.151,bay-.14,.439,.045,3 if door else 43)
    box(x,1.35,.159,.062,2.26,.09,1)
    if door:
     for j in [-1,1]:box(x+j*.108,1.256,.25,.036,.41,.07,26)
    elif style!=2:
     box(x,1.099,.165,bay-.23,.061,.056,8)
   for sign in [-1,1]:box(sign*(span/2-.17),1.621,.055,.34,3.21,.212,trim)
   box(0,3.106,.237,min(4.76,span-.9),.627,.239,19 if style==0 else 0,.064)
   letters(shop,0,3.12,.378,.427 if len(shop)<12 else .36,18 if style==0 else 17)
   if style==0 and side in (0,2):
    for i in range(18):
     x=(i-8.5)*(span-.74)/18
     m=7 if i%2==0 else 15
     box(x,2.684,.574,(span-.74)/18,.097,1.06,m)
     box(x,2.559,1.088,(span-.74)/18,.219,.068,m,.044)
  for j in range(floors):
   y=base+(j+.48)*step
   if j>0 and (j%3==0 or style==2):box(0,base+j*step,.037,span,.126,.148,trim)
   for i in range(cols):
    x=(i-(cols-1)*.5)*bay
    if tower and side==0 and ((j==3 and i>=1) or (j==5 and i<=1)):continue
    width=bay*(.86 if style==2 else .577)
    hh=min(1.94,step*.61)
    tint=[3,4,4,3,40,4,3,32,4,3,4,4,40,4,33][(j*7+i*2+side*5+style)%15]
    box(x,y,.045,width+.14,hh+.12,.114,0)
    box(x,y,.107,width,hh,.048,tint)
    box(x,y+.27*hh,.138,width,hh*.13,.012,41 if tint in (32,33) else 40)
    box(x,y,.163,.055,hh,.054,1)
    box(x,y+.14,.158,width,.063,.053,1)
    box(x,y-hh/2-.105,.121,width+.38,.154,.32,trim)
    if style!=2:
     box(x,y+hh/2+.088,.083,width+.36,.178,.232,trim)
     if (i+j*3+side)%6==0:
      box(x+.135,y-hh/2+.149,.323,.69,.393,.442,26,.024)
      rod((x+.02,y-hh/2+.156,.54),(x+.02,y-hh/2+.156,.558),.145,30,10)
   if style!=2:
    for s in (-1,1):
     for k in range(4):box(s*(span/2-.118),base+(j+(k+.35)/4)*step,.027,.235 if k%2 else .415,.283,.095,trim)
  if tower and side==0:
   for x,y,z in [(1.85,12.91,2.12),(-2.89,15.73,4.07),(2.32,18.01,4.02),(-2.48,21.11,2.83)]:
    for dx in (-.66,.66):
     rod((x+dx,y,0),(x+dx,y,z),.072,0,6)
     rod((x+dx,y-1.93,0),(x+dx,y,z-.1),.071,1,6)
     box(x+dx,y-1,.068,.152,2.27,.15,0)
   for y,x in [(14.49,1.78),(22.52,-2.7)]:
    box(x,y,.036,1.32,2.32,.147,1)
    box(x,y+1.18,.14,1.53,.161,.35,trim)
  if shop and style!=2 and side in (0,2):
   # projecting illuminated flag and canopy lamps
   x=-span*.5+.69
   box(x,3.94,.54,.079,.083,1.17,1)
   box(x,3.54,1.02,.19,.71,.76,0,.045)
   box(x,3.54,1.02,.206,.54,.56,17,.032)
   for q in [-1,1]:
    x=q*(span/2-.29)
    box(x,2.31,.33,.18,.38,.191,18)
    for y in (2.1,2.53):box(x,y,.33,.22,.064,.246,0)
  if style!=2:
   for i in range(round(span/.55)):box(-span*.5+.35+i*.55,h-.352,.171,.16,.304,.23,trim)
 frame=I
 if shop in ('NORTH  BEAN','MOTOR  WORKS','PIER   OFFICES'):
  for x in [-1.52,1.52]:
   box(x,h+.437,-1,2.16,.868,2.38,26,.047)
   for z in [-1.52,-.48]:rod((x,h+.866,z),(x,h+.925,z),.45,2,12)
   for i in range(6):box(x,h+.181+i*.091,.217,1.83,.046,.054,27)
 if tower:
  for x in [-1.025,1.025]:
   for z in [-1.025,1.025]:box(x,h+.95,z,.18,1.9,.18,1)
  rod((0,h+1.75,0),(0,h+4.83,0),1.68,35,14)
  for y in (1.8,2.42,4.23,4.8):rod((0,h+y,0),(0,h+y+.104,0),1.71,1,14)
  rod((0,h+4.8,0),(0,h+4.97,0),1.97,0,14)
  solid(*[[(cos(i*pi/7)*r,h+y,-sin(i*pi/7)*r)for i in range(14)] for r,y in [(1.91,4.965),(.12,5.99)]],2)
 finish()
building('Deli',8.03,8.45,11.58,11,8,'CORNER   DELI',0)
building('Coffee',7.84,6.14,9.95,34,7,'NORTH  BEAN',1)
building('Workshop',7.84,6.14,9.95,25,26,'MOTOR  WORKS',2)
building('Residence',8.88,26.73,8.81,11,8,'HUDSON  COURT',1)
building('Loft',4.49,8.45,11.58,12,8,'',1)
building('Offices',8.03,8.45,11.58,2,30,'PIER   OFFICES',2)
def street():
 global frame
 start('City1Road',137.787,0,108.603)
 box(0,-.081,0,137.787,.16,108.603,30)
 # road at x=-2, cross street centred at z=5
 for i in range(-15,16):
  if abs(i*3-5)>7:box(-2,.011,i*3,.122,.016,1.48,17)
  if abs(i*3+2)>8:box(i*3,.011,5,1.47,.016,.123,17)
 for side in (-1,1):
  for other in (-1,1):
   x=-2+side*5.4;z=5+other*3.31
   box(x+side*22,.013,z+other*20,44,.03,40,27)
   box(x,.036,z+other*20,.24,.073,40,25)
   box(x+side*22,.036,z,44,.073,.24,25)
   box(x-side*.45,.006,z+other*20,.09,.012,40,8)
   for j in range(20):
    box(x+side*1.22,.031,z+other*j*1.99,2.38,.007,.027,24)
    box(x+side*j*2,.031,z+other*.7,.026,.007,1.42,24)
   X=x+.52*side;Z=z+.52*other
   rod((X,0,Z),(X,4.67,Z),.067,1,8)
   rod((X,0,Z),(X,.59,Z),.134,1,8)
   rod((X,4.62,Z),(X-1.73*side,4.62,Z),.051,1)
   box(X-1.44*side,4.55,Z,.72,.114,.313,0)
   box(X-1.44*side,4.47,Z,.65,.062,.273,18)
   box(X,3.029,Z,.373,.96,.334,0)
   for i in range(3):
    rod((X,3.34-i*.311,Z),(X,3.34-i*.311,Z-other*.212),.116,[15,16,19][i],8)
  for j in range(12):box(-2+(j-5.5)*.806,.014,5+side*4.55,.384,.02,1.857,17)
  for j in range(8):box(-2+side*6.71,.014,5+(j-3.5)*.74,1.8,.02,.343,17)
 for x,z in [(4.84,10.7),(4.84,17.67),(-9.4,18.5),(-9.42,13.52),(-9.1,-2.9),(5.14,-8.3),(5.1,-14)]:
  box(x,.29,z,.66,.58,1.21,24,.067)
  box(x,.61,z,.73,.08,1.29,8)
  for i in [-1,0,1]:
   u=(x,.65,z+i*.36)
   rod(u,(x+.086*i,1.13-i*.133,z+i*.4),.29,19,6)
   rod((x+.086*i,1.13-i*.133,z+i*.4),(x,1.42-i*.133,z+i*.42),.177,20,5)
 for x,z in [(4,17),(-8.17,11.4),(-8.26,-3.2)]:
  rod((x,0,z),(x,.92,z),.174,15,10);rod((x,.76,z),(x,.86,z),.216,13,10)
  rod((x-.27,.55,z),(x+.27,.55,z),.092,15)
  rod((x,.92,z),(x,1,z),.095,17)
 for x,z in [(1.8,12.4),(-5.13,-4.5),(1.24,28)]:
  rod((x,.002,z),(x,.017,z),.454,28,16)
  for j in range(-2,3):box(x,.022,z+j*.106,.59,.01,.034,2)
 finish()
street()
def backdrop():
 global frame
 start('Backdrop',137.787,0,108.603)
 def tower(x,z,w,h,d,m,classic):
  global frame
  frame=T((x,0,z));box(0,h/2,0,w,h,d,m)
  box(0,h-.168,0,w+.5,.45,d+.5,8 if classic else 2)
  box(0,h+.83,0,w*.6,1.65,d*.63,30)
  box(0,h+1.98,0,w*.39,1.3,d*.41,27)
  rod((1,h+2,1),(1,h+4,1),.065,1)
  for side in range(4):
   if side==0 and z>10 or side==2 and z<0 or side==1 and x>12 or side==3 and x< -12:continue
   frame=T((x,0,z))@R(side*pi/2)@T((0,0,(d,w)[side%2]*.5))
   span=[w,d][side%2];cols=max(3,int(span/2.3))
   count=round(h/3.3)
   box(0,1.67,.048,span-.35,3.28,.143,1)
   for k in range(cols):box((k-(cols-1)/2)*span/cols,1.6,.127,span/cols-.27,2.77,.08,4)
   box(0,3.45,.25,span,.27,.67,19 if classic else 0)
   for i in range(1,count):
    y=(i+.5)*h/count
    if i%3==0 or not classic:box(0,i*h/count,.048,span,.226,.229,8 if classic else 1)
    for k in range(cols):
     xc=(k-(cols-1)/2)*span/cols;gw=span/cols*(.56 if classic else .86)
     box(xc,y,.067,gw,h/count*.62,.153,[3,4,4,3,4,40,3,4,32][(i*7+side+k*3)%9])
     if classic:box(xc,y-.995,.142,gw+.17,.122,.317,7)
  frame=I
 for i,(x,z,w,h,d) in enumerate([
  (-15,-24,11,18,14),(11,-25,11,24,16),(11,34,11,18,16),(-14,47,12,25,14),
  (-28,-7,12,16,15),(-28,17,12,27,17),(-28,34,12,12,14),
  (24,18,12,24,17),(24,-6,12,31,15),(24,-25,12,22,14),
  (6,-43,15,36,15),(-13,-44,19,42,16),(4,54,19,44,17),
  (44,-17,19,45,28),(44,18,19,29,21),(-48,-6,17,43,27),(-48,24,17,39,20),
  (-2,-57,18,18,8),(-2,67,16,22,9)]):
  tower(x,z,w,h,d,[34,2,10,13,31,9,2,25][i%8],i%3!=1)
 finish()
backdrop()
with open(os.path.join(P,'library.json'),'w') as out:json.dump(dict(palette=colors,models=models),out,separators=(',',':'))
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(P,'CityKit.blend'),compress=True)

