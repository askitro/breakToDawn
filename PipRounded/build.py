import bpy, math, os, bmesh
from math import sin,cos,pi,sqrt
from mathutils import Vector,Matrix
D=os.path.dirname(os.path.abspath(__file__))
def path(name):return os.path.join(D,name)
bpy.ops.wm.read_factory_settings(use_empty=True)
C=bpy.context
scene=C.scene
def mat(name,h):
    m=bpy.data.materials.new(name);m.use_nodes=True
    rgba=tuple((v/255)**2.2 for v in bytes.fromhex(h))+(1,)
    m.diffuse_color=rgba
    b=m.node_tree.nodes['Principled BSDF'];b.inputs['Base Color'].default_value=rgba
    b.inputs['Roughness'].default_value=.76
    b.inputs['Specular IOR Level'].default_value=.12
    return m
mats=[mat(*a) for a in [('Cream','ffe4bc'),('Ink','142442'),('White','fffaff'),('Honey','ffbe09'),('Amber','dd8208'),('Glint','ffffff')]]
arm=bpy.data.armatures.new('PipRig');rig=bpy.data.objects.new('Armature',arm)
C.collection.objects.link(rig);C.view_layer.objects.active=rig;rig.select_set(True)
rig.show_in_front=True;arm.display_type='STICK'
bpy.ops.object.mode_set(mode='EDIT')
def bone(n,a,b,p=None):
    e=arm.edit_bones.new(n);e.head=a;e.tail=b
    if p:e.parent=arm.edit_bones[p]
bone('Root',(0,0,0),(0,0,.14))
bone('Hips',(0,0,.35),(0,0,.5),'Root')
bone('Spine',(0,0,.5),(0,0,.67),'Hips')
bone('Chest',(0,0,.67),(0,0,.81),'Spine')
bone('Head',(0,0,.81),(0,0,1.31),'Chest')
for s,t in [(1,'.L'),(-1,'.R')]:
    def limb(n,a,b,p):
        bone(n+t,(s*a[0],*a[1:]),(s*b[0],*b[1:]),p if p in ('Head','Hips','Chest') else p+t)
    limb('UpperArm',(.127,0,.795),(.32,-.008,.795),'Chest')
    limb('Forearm',(.32,-.008,.795),(.5,0,.795),'UpperArm')
    limb('Hand',(.5,0,.795),(.665,0,.795),'Forearm')
    for i,y in enumerate([-.082,0,.082]):
        limb('Finger'+str(i+1),(.658,y,.795),(.86,y,.795),'Hand')
    limb('Thumb',(.56,-.085,.795),(.68,-.153,.795),'Hand')
    limb('Thigh',(.19,0,.37),(.259,-.029,.237),'Hips')
    limb('Shin',(.259,-.029,.237),(.276,0,.114),'Thigh')
    limb('Foot',(.276,0,.114),(.276,-.178,.06),'Shin')
    limb('Eye',(.232,-.421,1.285),(.232,-.51,1.285),'Head')
    limb('Pupil',(.165,-.47,1.285),(.165,-.53,1.285),'Eye')
    limb('Brow',(.115,-.488,1.43),(.36,-.34,1.56),'Head')
bpy.ops.object.mode_set(mode='OBJECT')
V=[];F=[];W=[];M=[]
def mix(a,b,f):return {a:1-f,b:f}
def vert(v,w):
    V.append(v);W.append({w:1} if isinstance(w,str) else w);return len(V)-1
def face(ids,m=0):F.append(list(ids));M.append(m)
def join(a,b,m=0):
    for i in range(len(a)):face([a[i-1],a[i],b[i],b[i-1]],m)
def tube(rings,m=0):
    face(rings[0],m)
    for a,b in zip(rings,rings[1:]):join(a,b,m)
    face(rings[-1],m)
def oval(x,y,z,a,b,w,n=16,offset=0):
    return [vert((x+a*cos(i*2*pi/n+offset),y+b*sin(i*2*pi/n+offset),z),w) for i in range(n)]
# continuous pelvis with split topology at the crotch
torso=[oval(0,0,z,a,b,w,20) for z,a,b,w in [
(.856,.124,.119,'Chest'),(.786,.14,.13,'Chest'),(.686,.19,.157,mix('Chest','Spine',.55)),(.56,.263,.199,mix('Spine','Hips',.32)),(.447,.34,.227,mix('Spine','Hips',.84)),(.367,.37,.228,'Hips')]]
face(torso[0])
for a,b in zip(torso,torso[1:]):join(a,b)
edge=torso[-1]
bridge=[vert((0,y,z),'Hips') for y,z in [(.164,.285),(.083,.253),(0,.248),(-.083,.253),(-.164,.285)]]
for s,t in [(1,'.L'),(-1,'.R')]:
    th,sh,ft=[n+t for n in ['Thigh','Shin','Foot']]
    start=[edge[(i if s==1 else 10-i)%20] for i in range(-5,6)]+bridge
    for i in range(-4,5):
        W[start[i+5]]=mix('Hips',th,.47*cos(i*pi/10))
    for z,x,y,a,b,w in [(.292,.217,-.006,.157,.198,mix('Hips',th,.73)),(.25,.244,-.025,.137,.156,mix(th,sh,.31)),(.217,.258,-.022,.125,.14,mix(th,sh,.68)),(.17,.27,-.006,.116,.116,sh),(.122,.276,0,.11,.101,mix(sh,ft,.65)),(.087,.276,0,.093,.09,ft)]:
        r=oval(x*s,y,z,a*s,b,w,16,-5*pi/8)
        if z==.292:
            for j in range(11,16):
                k=r[j];u,v,h=V[k];V[k]=(u,v,h-.049*cos((j-13)*pi/6))
        join(start,r);start=r
    face(start)
    tube([oval(.276*s,-.053,z,a,b,ft) for z,a,b in [(0,.161,.197),(.014,.178,.214),(.074,.17,.204),(.13,.142,.167),(.174,.087,.097),(.183,.039,.048)]])
    up,lo,hand=[n+t for n in ['UpperArm','Forearm','Hand']]
    def hoop(x,y,z,a,b,w,n=12):
        return [vert((x*s,y+a*cos(i*2*pi/n),z+b*sin(i*2*pi/n)),w) for i in range(n)]
    tube([hoop(x,y,.795,r,r,w) for x,y,r,w in [(.083,0,.048,mix('Chest',up,.3)),(.138,0,.061,mix('Chest',up,.82)),(.211,-.004,.058,up),(.281,-.007,.056,mix(up,lo,.08)),(.32,-.008,.055,mix(up,lo,.5)),(.359,-.007,.056,mix(up,lo,.92)),(.445,-.003,.061,lo),(.5,0,.061,mix(lo,hand,.35)),(.566,0,.059,hand)]])
    tube([hoop(x,0,.795,r,r,lo,16) for x,r in [(.452,.083),(.465,.098),(.514,.098),(.529,.083)]],3)
    # rounded palm and separate articulated digits
    def pad(x1,x2,y,z,ry,rz,w,dy=0):
        rings=[]
        for f,k in [(0,.56),(.09,.88),(.22,1),(.76,1),(.93,.88),(1,.55)]:
            ring=[]
            for i in range(12):
                q=i*pi/6
                def curve(u):return math.copysign(abs(u)**.65,u)
                ring.append(vert((s*(x1+(x2-x1)*f),y+dy*f+ry*k*curve(cos(q)),z+rz*k*curve(sin(q))),w))
            rings.append(ring)
        tube(rings)
    pad(.51,.708,0,.795,.124,.078,hand)
    for i,y in enumerate([-.082,0,.082]):pad(.635,[.86,.874,.841][i],y,.795,.043,.064,'Finger'+str(i+1)+t)
    pad(.552,.688,-.084,.779,.056,.052,'Thumb'+t,-.061)
# One Catmull-Clark pass on closed skin shells only. Cuffs keep their bevel.
from collections import defaultdict
def round_body():
    old=[(Vector(v),w) for v,w in zip(V,W)]
    def avg(items):
        weights=defaultdict(float)
        pos=Vector((0,0,0))
        for p,w in items:
            pos+=p
            for n,f in w.items():weights[n]+=f/len(items)
        return pos/len(items),dict(weights)
    def edge(a,b): return (min(a,b),max(a,b))
    adj=defaultdict(list); around=defaultdict(list); neighbors=defaultdict(set)
    faces=list(zip(F,M)); F.clear();M.clear()
    for ids,m in faces:
        if m:face(ids,m);continue
        center=avg([old[i] for i in ids])
        for i,a in enumerate(ids):
            b=ids[i-1]
            adj[edge(a,b)].append(center)
            neighbors[a].add(b);neighbors[b].add(a)
            around[a].append(center)
    mid={}
    for (a,b),centers in adj.items():
        assert len(centers)==2
        mid[a,b]=vert(*avg([old[a],old[b]]+centers))
    for a,centers in around.items():
        n=len(centers)
        V[a],W[a]=avg([avg(centers),avg([old[b] for b in neighbors[a]])]+[old[a]]*(n-2))
    for ids,m in faces:
        if m:continue
        c=vert(*avg([old[i] for i in ids]))
        for i,a in enumerate(ids):
            face([a,mid[edge(a,ids[(i+1)%len(ids)])],c,mid[edge(a,ids[i-1])]])
round_body()

# spherical head, curved face plates
R=.493;Z=1.307
face_start=len(F)
head=[oval(0,0,Z+R*sin(i*pi/24),R*cos(i*pi/24),R*cos(i*pi/24),'Head',48) for i in range(-11,12)]
for a,b in zip(head,head[1:]):join(a,b)
for s,r in [(-1,head[0]),(1,head[-1])]:
    pole=vert((0,0,Z+s*R),'Head')
    for i in range(48):face([pole,r[i-1],r[i]])
smooth_faces={i for i,m in enumerate(M) if m==0}
def surface(x,z):return -sqrt(max(.01,R*R-x*x-(z-Z)**2))
for s,t in [(1,'.L'),(-1,'.R')]:
    eye_start=len(F)
    def disk(x,z,a,b,h,w,m,rim=False):
        rings=[]
        for f in [1,.905,.71,.48,.24]:
            r=[]
            for i in range(48):
                q=i*pi/24;u=s*(x+f*a*cos(q));v=z+f*b*sin(q)*(0.82 if rim and sin(q)>0 else 1)
                r.append(vert((u,surface(u,v)-h-.009*(1-f*f),v),w+t))
            if rings:join(rings[-1],r,1 if rim and len(rings)==1 else m)
            rings.append(r)
        face(r,m)
    disk(.231,1.285,.177,.19,.005,'Eye',2,True)
    disk(.167,1.283,.108,.115,.021,'Pupil',1)
    disk(.122,1.334,.021,.043,.035,'Pupil',5)
    smooth_faces.update(range(eye_start,len(F)))
    # tapered dimensional brows
    def band(f,k):
        x=.046+.35*f-.026*k*f;z=1.377+.158*f+(.01+.053*f)*k
        return (s*x,surface(x,z)-.043+.024*f,z)
    def wedge(start,end,width,front,back,m):
        rings=[]
        for i in range(17):
            f=start+(end-start)*i/16
            r=[]
            for k,d in [(-width,front),(width,front),(width,back),(-width,back)]:
                x,y,z=band(f,k);r.append(vert((x,y+d,z),'Brow'+t))
            rings.append(r)
        tube(rings,m)
    wedge(0,1,1,0,.024,1)
    wedge(.055,.96,.72,-.004,.002,3)
mesh=bpy.data.meshes.new('PipSkin');mesh.from_pydata(V,[],F)
for m in mats:mesh.materials.append(m)
for p,m in zip(mesh.polygons,M):p.material_index=m
obj=bpy.data.objects.new('Pip',mesh);C.collection.objects.link(obj)
groups={b.name:obj.vertex_groups.new(name=b.name) for b in arm.bones}
for i,w in enumerate(W):
    assert abs(sum(w.values())-1)<1e-5
    for n,k in w.items():
        if k>0:groups[n].add([i],k,'REPLACE')
for i in smooth_faces:mesh.polygons[i].use_smooth=True
bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
for p in bm.faces:
    if p.material_index in (1,2,5) and all(v.co.y<-.18 for v in p.verts) and p.normal.y>0 and p.calc_center_median().z<1.476 and all(any(g.group in [groups[n].index for n in groups if n.startswith(('Eye','Pupil'))] for g in mesh.vertices[v.index].groups) for v in p.verts):p.normal_flip()
bm.to_mesh(mesh);bm.free();mesh.update()
obj.parent=rig;obj.modifiers.new('Skin','ARMATURE').object=rig
rig.select_set(False);obj.select_set(True);C.view_layer.objects.active=obj
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(island_margin=.003)
bpy.ops.object.mode_set(mode='OBJECT');rig.select_set(True);C.view_layer.objects.active=rig
print('RIG',len(arm.bones),len(mesh.vertices),len(mesh.loop_triangles))
bpy.ops.export_scene.fbx(filepath=path('Pip.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,bake_anim=False,use_mesh_modifiers=False)
scene.view_settings.exposure=-.49
scene.view_settings.view_transform='Khronos PBR Neutral'
scene.render.engine='CYCLES';scene.cycles.samples=10;scene.cycles.use_denoising=True
scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Studio');scene.world.color=(.54,.62,.78)
def lamp(loc,energy,size,color):
    bpy.ops.object.light_add(type='AREA',location=loc);o=C.object;o.data.energy=energy;o.data.shape='DISK';o.data.size=size;o.data.color=color;o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((-3,-4,5),430,4,(1,.88,.73));lamp((3,-2,3),220,3,(.77,.87,1));lamp((0,2,4),550,3,(1,.96,.86))
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));floor=C.object;floor.data.materials.append(mat('Backdrop','a9bdd6'))
bpy.ops.object.camera_add(location=(0,-8,.9));cam=C.object;scene.camera=cam;cam.data.type='ORTHO';cam.rotation_euler=(pi/2,0,0)
def render(name,w,h,scale):
    cam.data.ortho_scale=scale;scene.render.resolution_x=w;scene.render.resolution_y=h;scene.render.filepath=path(name+'.png');bpy.ops.render.render(write_still=True)
floor.hide_set(True);cam.hide_set(True)
for o in scene.objects:
    if o.type=='LIGHT':o.hide_set(True)
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True);C.view_layer.objects.active=rig
cam.data.ortho_scale=2.25;scene.render.resolution_x=1024;scene.render.resolution_y=1024
scene.render.filepath='//Pip.png'
C.preferences.filepaths.save_version=0
for area in C.screen.areas:
    if area.type=="VIEW_3D":
        space=area.spaces.active;space.shading.color_type="MATERIAL";space.overlay.show_overlays=False
        reg=space.region_3d;reg.view_distance=3.35;reg.view_location=(0,0,.9);reg.view_rotation=(.70710678,.70710678,0,0);reg.view_perspective="ORTHO"
bpy.ops.wm.save_as_mainfile(filepath=path('Pip.blend'))
copies=[]
def duplicate(x,angle):
    r=rig.copy();C.collection.objects.link(r);o=obj.copy();C.collection.objects.link(o);o.parent=r;o.modifiers[0].object=r;r.location.x=x;r.rotation_euler.z=angle;copies.append(o)
duplicate(-1.51,0);duplicate(1.51,pi);rig.rotation_euler.z=-pi/2
render('Turnaround',1600,700,5.01)
for o in copies:o.hide_render=True
def rotate(n,axis,degrees):
    p=rig.pose.bones[n];a=p.bone.matrix_local.to_3x3().inverted()@Vector(axis)
    p.rotation_mode='QUATERNION';p.rotation_quaternion=Matrix.Rotation(math.radians(degrees),3,a).to_quaternion()
rig.rotation_euler.z=.33
rotate('Head',(0,0,1),-17)
for s,t in [(1,'.L'),(-1,'.R')]:
    rotate('UpperArm'+t,(0,1,0),s*34)
    rotate('Forearm'+t,(0,0,1),-s*96)
    for i in range(3):rotate('Finger'+str(i+1)+t,(0,1,0),s*68)
rotate('Thigh.L',(1,0,0),-48);rotate('Shin.L',(1,0,0),74)
render('PoseTest',760,760,2.1)


