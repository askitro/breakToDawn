import os
from pathlib import Path
f=Path("Pip/build.py").read_text(encoding="utf-8-sig")
f=f.replace("head=[oval","face_start=len(F)\nhead=[oval").replace("i*pi/16),R*cos(i*pi/16),R*cos(i*pi/16),'Head',24) for i in range(-7,8)","i*pi/24),R*cos(i*pi/24),R*cos(i*pi/24),'Head',48) for i in range(-11,12)").replace("range(24):face","range(48):face")
f=f.replace("    # tapered dimensional brows","    # tapered dimensional brows").replace("    def disk","    eye_start=len(F)\n    def disk").replace("    # tapered dimensional brows","    smooth_faces.update(range(eye_start,len(F)))\n    # tapered dimensional brows").replace("def surface","smooth_faces=set(range(face_start,len(F)))\ndef surface")
f=f.replace("for i in range(32):","for i in range(48):").replace("q=i*pi/16;u","q=i*pi/24;u")
f=f.replace(".046+.375*f-.034*k*f",".046+.35*f-.026*k*f").replace("-.544+.054*f+.205*f*f","surface(x,z)-.043+.024*f").replace("range(9):","range(17):").replace("(end-start)*i/8","(end-start)*i/16").replace("wedge(0,1,1,0,.044","wedge(0,1,1,0,.024").replace("-.012,.002,3","-.004,.002,3")
f=f.replace("bm=bmesh.new()", "for i in smooth_faces:mesh.polygons[i].use_smooth=True\nbm=bmesh.new()")
Path("PipSmooth/build.py").write_text(f,encoding="utf8")
