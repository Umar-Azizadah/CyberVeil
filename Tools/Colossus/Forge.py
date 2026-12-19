"""CyberVeil • The organs of Veymar. Blender 5.2, no add-ons or external inputs.

blender --background --factory-startup --python-exit-code 1 --python Tools/Colossus/Forge.py
Optional arguments after -- are the names of individual models to regenerate.
Dimensions below are metres in game space (Y up, -Z toward the viewer).
"""
from pathlib import Path
from math import sin, cos, sqrt, pi, tau
from mathutils import Vector
import sys
import bpy
import bmesh

OUT = Path(__file__).resolve().parents[2] / 'Assets/Colossus/Resources/Forge'
OUT.mkdir(exist_ok=True, parents=True)
palette = dict(Iron='23233d', Slate='534f6c', Brass='aa6946', Gold='edb65d',
               Ivory='ebe3cf', Void='100d1d', Glow='ce4bff', Light='ffe097')
materials = {}
for name, rgb in palette.items():
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = tuple((c/255)**2.2 for c in bytes.fromhex(rgb))+(1,)
    mat.metallic = .6 if name in ('Iron','Brass','Gold') else 0
    mat.roughness = .46
    materials[name] = mat

def begin():
    global points, faces, slots, colours
    points, faces, slots, colours = [], [], [], []

def part(colour, verts, polys):
    if colour not in colours:
        colours.append(colour)
    start = len(points)
    points.extend((x,-z,y) for x,y,z in verts)
    for poly in polys:
        faces.append(tuple(start+i for i in poly))
        slots.append(colours.index(colour))

def loft(c, rings, loop=False):
    # Each ring is a cross section. Join the last to the first for annuli.
    n = len(rings[0])
    m = len(rings)
    polys = []
    for k in range(m if loop else m-1):
        a, b = k*n, (k+1)%m*n
        for j in range(n):
            i = (j+1)%n
            polys.append((a+j,a+i,b+i,b+j))
    if not loop:
        polys.extend([tuple(reversed(range(n))), tuple(range(n*(m-1),n*m))])
    part(c, [p for r in rings for p in r], polys)

def shell(c, x, z, rows, n=8):
    # (height, radius[, depth radius, horizontal shift, depth shift]).
    rings = []
    for h,w,*params in rows:
        d,u,v = (params+[0,0,0])[:3]
        rings.append([(x+u+w*sin((i+.5)*tau/n),h,z+v-(d or w)*cos((i+.5)*tau/n)) for i in range(n)])
    loft(c, rings)

def band(c,x,z,y,w,h,n=8):
    shell(c,x,z,[(y,w),(y+h,w)],n)

def polygon(c,xy,z,depth):
    loft(c,[[(x,y,zz) for x,y in xy] for zz in (z-depth/2,z+depth/2)])

def box(c,x,y,z,w,h,d):
    polygon(c,[(x-w/2,y-h/2),(x+w/2,y-h/2),(x+w/2,y+h/2),(x-w/2,y+h/2)],z,d)

def pipe(c,path,r,n=7):
    path = list(map(Vector,path))
    ref = (path[1]-path[0]).orthogonal().normalized()
    rings = []
    for i,p in enumerate(path):
        axis = (path[min(len(path)-1,i+1)]-path[max(0,i-1)]).normalized()
        ref = (ref-axis*ref.dot(axis)).normalized()
        side = axis.cross(ref)
        rings.append([p+r*(ref*cos(tau*j/n)+side*sin(tau*j/n)) for j in range(n)])
    loft(c,rings)

def ann(c,x,y,z,outer,inner,d,n=32):
    b=min((outer-inner)*.18, .24*d)
    rings = []
    for r,t in [(outer-b,-d/2),(outer,-d/2+b),(outer,d/2),(inner,d/2),
                (inner,-d/2+b),(inner+b,-d/2)]:
        rings.append([(x+r*sin(j*tau/n),y+r*cos(j*tau/n),z+t) for j in range(n)])
    loft(c,rings,True)

def spoke(c,x,y,z,a,r1,r2,w1,w2,d):
    polygon(c,[(x+r*sin(a)+w*cos(a),y+r*cos(a)-w*sin(a)) for r,w in
               [(r1,-w1),(r2,-w2),(r2,w2),(r1,w1)]], z,d)

def diamond(c,x,y,z,w,h,d):
    ring=[(x-w,y,z),(x,y+h,z),(x+w,y,z),(x,y-h,z)]
    part(c,ring+[(x,y,z-d),(x,y,z+d)],[(i,(i+1)%4,j) for i in range(4) for j in (4,5)])

def fin(x,z,y,h,w):
    shell('Iron',x,z,[(y,w),(y+h*.43,w*.85),(y+h*.8,w*.42),(y+h,w*.05)])
    shell('Brass',x,z,[(y+h*.4,w*.87),(y+h*.51,w),(y+h*.56,w*.72)])
    shell('Gold',x,z,[(y+h*.79,w*.45),(y+h+.02,w*.04)])

def arc():
    # A paired pointed vault. The central suspended drop is the house seal.
    for s in (-1,1):
        x=6.15*s
        for y,w,h,c in [(0,2.45,.42,'Iron'),(.42,2.19,.14,'Brass'),(.56,2,1.2,'Slate'),
                        (1.76,1.97,.22,'Gold'),(1.98,1.63,7.88,'Iron'),(9.8,2.22,.3,'Brass'),
                        (10.1,2.32,.46,'Slate'),(10.56,2.17,.16,'Gold')]:
            box(c,x,y+h/2,0,w,h,min(2,w))
        for dx in (-.65,0,.65):
            for z in (-.77,.77):
                band('Slate',x+dx,z,1.96,.205,7.86)
                if dx==0:
                    for c,r,y,h in [('Brass',.245,2.35,6.75),('Gold',.3,8.87,.18),('Gold',.32,2.32,.18)]:
                        band(c,x,z,y,r,h)
            for t in (-1,1):
                box('Glow',x+dx,5.8,t*.986,.061,6.32,.055)
        fin(x+s*.45,0,10.67,5.95,.88)
        for t in (-1,1):
            fin(x+s*.92,t*.65,10.67,3.33,.42)
            diamond('Brass',x,9.3,t, .55,1.12,.23)
            diamond('Glow',x,9.3,t*1.13,.27,.75,.24)
        def edge(u):
            return [(s*((5.04+u)*cos(a)),10.23+(5.22+u)*sin(a)+1.35*(1-cos(a))) for a in
                    [pi/2*i/14 for i in range(15)]]
        for c,low,high,depth in [('Iron',0,1.55,1.37),('Brass',0,.18,1.67),('Slate',.39,1.17,1.6),
                                 ('Glow',.55,.63,1.67),('Gold',1.18,1.36,1.77)]:
            polygon(c,edge(low)+edge(high)[::-1],0,depth)
        for j in (2,5,8,11,13):
            polygon('Brass',[edge(r)[i] for r,i in ((.26,j),(.26,j+1),(1.06,j+1),(1.06,j))],0,1.71)
        for t in (-1,1):
            pipe('Brass',[(s*6.42,14,t*.5),(s*6.15,15,t*.5),(s*4.4,16.18,t*.5),(s*2.9,16.71,t*.5)],.12)
    ann('Gold',0,16.6,0,1.17,.98,1.92)
    diamond('Brass',0,16.62,0,.69,1.73,1.2)
    for s in (-1,1):
        diamond('Glow',0,16.62,s*.97,.33,1.04,.47)
    diamond('Gold',0,14.7,0,.21,.56,.28)

def pier():
    shell('Iron',0,0,[(0,1.62),(.48,1.62),(.74,1.46),(1.75,1.46),(2.2,1.12),
                       (8.3,1.12),(8.86,1.46),(9.55,1.46),(10,1),(10.8,1)])
    for y,r,h,c in [(.36,1.64,.18,'Slate'),(.7,1.48,.13,'Gold'),(1.58,1.49,.22,'Brass'),
                    (2.23,1.18,.14,'Gold'),(7.9,1.16,.15,'Brass'),(8.5,1.38,.13,'Glow'),
                    (9.03,1.57,.32,'Brass'),(9.54,1.48,.11,'Gold'),(10.16,1.18,.25,'Slate')]:
        band(c,0,0,y,r,h)
    for i in range(8):
        a=tau*i/8
        def pos(r,h): return (sin(a)*r,h,-cos(a)*r)
        pipe('Brass',[pos(1.29,1.65),pos(1.22,2.2),pos(1.22,8.24),pos(1.36,8.99)],.145)
        pipe('Glow',[pos(1.37,2.35),pos(1.37,7.8)],.046,5)
        if i%2:
            x,_,z=pos(1.45,0)
            fin(x,z,.87,4.74,.48)
            fin(x,z,9.25,2.67,.41)
    fin(0,0,10.45,1.52,.85)

def wheel():
    for r,q,d,c in [(5.34,4.23,.81,'Iron'),(5.26,4.93,.89,'Slate'),
                     (4.9,4.84,.94,'Glow'),(4.53,4.14,.96,'Brass'),(3.34,3.14,.52,'Gold'),
                     (1.7,.73,1.19,'Iron'),(1.51,.86,1.32,'Brass'),(1.17,1.05,1.35,'Glow')]:
        ann(c,0,0,0,r,q,d,48)
    for i in range(32):
        a=i*tau/32
        spoke('Iron',0,0,0,a,5.28,6,.33,.22,.73)
        spoke('Brass',0,0,0,a,5.78,6,.25,.23,.75)
        if i%2:
            spoke('Gold',0,0,0,a,4.59,4.76,.07,.07,.96)
        if i%4==0:
            spoke('Iron',0,0,0,a,1.25,4.3,.44,.29,.71)
            spoke('Brass',0,0,0,a,1.68,4.18,.27,.12,.79)
            spoke('Glow',0,0,0,a,1.98,3.98,.085,.035,.81)
            for s in (-1,1):
                pipe('Slate',[(r*sin(a+j*s),r*cos(a+j*s),0) for r,j in [(2.4,0),(3.24,.22),(4.26,.26)]],.124)

def lamp():
    shell('Iron',0,0,[(0,.53),(.19,.53),(.32,.34),(1.24,.18),(1.41,.48),(1.55,.48)])
    for y,r,h,c in [(.14,.54,.08,'Gold'),(.37,.33,.16,'Brass'),(.56,.31,.05,'Glow'),
                    (1.35,.47,.11,'Brass'),(1.59,.48,.065,'Gold'),(2.39,.49,.11,'Brass')]:
        band(c,0,0,y,r,h)
    shell('Glow',0,0,[(1.53,.19),(1.93,.39),(2.42,.24)])
    for i in range(6):
        a=i*tau/6
        pipe('Gold',[(r*sin(a),y,r*cos(a)) for r,y in [(.45,1.45),(.5,1.95),(.43,2.43)]],.034,5)
        diamond('Light',.36*sin(a),1.96,.36*cos(a),.06,.24,.06)
    fin(0,0,2.48,.5,.46)

def altar():
    for y,r,h,c in [(0,1.06,.15,'Iron'),(.15,.92,.055,'Gold'),(.2,.79,.11,'Slate'),
                    (.3,.69,.36,'Iron'),(.58,.74,.1,'Brass'),(.7,.78,.09,'Glow'),(.8,.83,.12,'Gold'),
                    (.92,.72,.06,'Void')]:
        band(c,0,0,y,r,h,10)
    for i in range(10):
        a=tau*i/10
        pipe('Brass',[(sin(a)*r,h,cos(a)*r) for h,r in [(.21,.89),(.52,.7),(.93,.81)]],.064)
        if i%2==0:fin(.72*sin(a),.72*cos(a),.88,.44,.13)
    diamond('Glow',0,1.3,0,.38,.34,.38)
    ann('Gold',0,1.29,0,.36,.33,.08,20)

def heart():
    # Tilted split ventricles. A chain of helical ribs holds them in suspension.
    shell('Glow',0,0,[(.24,.32,.31,-.82), (1.63,1.25,.97,-.43), (3.4,2.19,1.51,-.1),
                       (5.18,2.55,1.83,.04),(6.2,2.23,1.57,.1),(6.75,1.36,1.26,.27)],12)
    shell('Light',0,0,[(.2,.19,.15,-.83), (2.1,.6,.65,-.35), (4.49,1.92,2,.32),
                        (6.15,1.25,1.71,.5), (6.71,.52,.48,.87)],7)
    for s in (-1,1):
        diamond('Glow',s*1.35,5.39,.06,1.56,1.91,1.76)
        # Outer atrium, flared inlet, and artery with a triple collar.
        end_y=7.67-.31*s
        path=[(1.96*s,4,.45),(2.81*s,4.89,.64),(2.91*s,6.31,.61),(2.5*s,6.97,.45),(2.42*s,end_y,.45)]
        pipe('Iron',path,.5,12)
        for i in range(3):
            band('Gold' if i==2 else 'Brass',2.42*s,.45,end_y-.36+i*.18,.6,.125,12)
        band('Void',2.42*s,.45,end_y+.12,.51,.045,12)
        band('Light',2.42*s,.45,end_y+.15,.37,.034,12)
        # Spinal tubes running down the sides.
        pipe('Brass',[(2.46*s,7.43,.46),(2.91*s,7.32,-.19),(3.4*s,6.58,-.43),
                      (3.42*s,4.45,-.49),(3*s,3.48,-.36),(1.67*s,2.76,-.4)],.14)
        for t in (-1,1):
            for i in range(4):
                k=i*.8
                bank=[(-.28+.18*i,1.27+k,1.15+.34*i),(.9+.27*i,1.89+k,1.13+.22*i),
                      (1.79+.3*i,2.6+k,.73+.13*i),(2.11+.29*i,3.3+k,.03)]
                path=[(s*x-.27+.12*i,y,t*z) for x,y,z in bank]
                pipe('Iron',path,.25,6)
                pipe('Gold',[(x,y+.1,z+.19*t) for x,y,z in path],.081,5)
            if s<0:
                continue
            pipe('Brass',[(-.76,.61,t*.66),(-.27,1.9,t*1.37),
                          (.12,3.7,t*2.07),(.12,5.6,t*2.1),(.58,6.5,t*1.33)],.29)
            ann('Gold',.11,4.45,t*2.25,1.13,.9,.51,12)
            ann('Void',.11,4.45,t*2.25,.98,.21,.45,12)
            diamond('Glow',.11,4.45,t*2.42,.78,1.37,.6)
            diamond('Light',.11,4.45,t*2.87,.33,.81,.29)
    # Aorta, pulmonary arteries, arterial branches emerging from sleeves.
    arch=[(-.83,5.63,-1.66),(-1.38,7.21,-1.32),(-1.3,7.82,-1.02),
          (-.84,8.13,-.2),(.41,7.96,.15),(1.44,7.23,1.11),(1.75,6.15,1.21)]
    pipe('Iron',arch,.73,12)
    pipe('Brass',[(x,y,z-.62) for x,y,z in arch],.17)
    for x,z,h in [(-.93,-.58,8.5),(-.27,-.14,8.74),(.51,.14,8.48)]:
        band('Brass',x,z,7.8,.26,h-7.8)
        band('Gold',x,z,h,.35,.15)
        band('Light',x,z,h+.15,.24,.055)
    pipe('Iron',[(.67,5.25,-1.84),(.28,6.1,-1.79),(.5,6.99,-1.38),
                 (1.13,7.29,-.83),(2.54,6.98,-.54)],.51)
    pipe('Gold',[(.73,5.36,-2.3),(.3,6.1,-2.25),(.51,7.11,-1.82),
                  (1.11,7.59,-1.18),(2.57,7.23,-.91)],.089)
    for x,y,z in [(-1.41,7.31,-1.27),(-1.37,7.56,-1.16),(.38,6.5,-1.51)]:
        band('Brass',x,z,y,.81 if x<0 else .62,.17,12)
    for t in (-1,1):
        for branch in [
            [(-.96,6.74,1.89),(-1.21,5.97,1.89),(-2.02,5.52,1.5),(-2.19,4.94,1.13)],
            [(-1.28,5.97,1.9),(-1.32,5.24,1.79),(-.8,4.43,1.7)],
            [(.49,6.37,2.06),(.94,5.74,1.78),(1.52,5.41,1.6),(1.49,4.96,1.45),(1.9,4.34,1.2)],
            [(1.5,5.38,1.61),(1.89,5.65,1.57),(2.31,5.7,1.18)]
        ]:
            pipe('Brass',[(x,y,z*t) for x,y,z in branch],.11,6)
            pipe('Light',[(x,y,(z+.09)*t) for x,y,z in branch],.032,5)
    shell('Iron',-.82,0,[(0,.1),(.53,.96),(1.27,1.31),(1.47,1.15)],10)
    band('Brass',-.82,0,.89,1.22,.27,10)
    band('Glow',-.82,0,.59,1.012,.13,10)

def spine():
    # The god's brass death mask. Raised planes leave a deep black recess for the eyes.
    shell('Iron',0,.28,[(.19,2.1,2.51,0,-3.65),(3.6,5.67,5.31,0,-1.55),(7.5,8,7.11),
                         (18.9,9.2,8.8),(22.5,8.44,8.04),(26,4.84,6.4),(27.3,2.55,4.13)],16)
    # Recessed visor, composed of sloping cheek and brow plates around each eye.
    shell('Void',0,-5.42,[(7.8,4.31,2.54),(13.4,7.71,3.54),(17.86,8.09,3.91),
                          (21.17,7.94,3.2),(23.8,4.11,2.13)],12)
    def mask(c, outline, thickness=.42):
        for s in (-1,1):
            pts=[(s*x,y,z) for x,y,z in outline]
            loft(c,[pts,[(x,y,z+thickness) for x,y,z in pts]])
    def accent(c, path, r):
        for s in (-1,1): pipe(c,[(s*x,y,z) for x,y,z in path],r,6)
    # Patinated bronze lower face, layered vented plates and teeth.
    mask('Slate',[(.12,1.02,-7),(2.48,1.89,-6.93),(6.56,8.2,-6.25),(4.7,11.84,-8.94),
                  (.13,10.77,-10.1)],2.96)
    for s in (-1,1):
        for i in range(4):
            x=.45+i*.83
            pipe('Void',[(s*x,2.23+i*.54,-8.2+i*.25),(s*(x+.2),7.83+i*.23,-10.25+i*.31)],.32)
            pipe('Brass',[(s*x,2.34+i*.54,-8.51+i*.25),(s*(x+.2),7.85+i*.23,-10.5+i*.31)],.093)
    for j in range(3):
        mask(('Gold','Brass','Iron')[j],
             [(0,j*.57,-7.98-j*.21),(2.83,1.5+j*.57,-6.97-j*.21),(3.38,2.53+j*.57,-7.19-j*.21),
              (0,.64+j*.57,-8.29-j*.21)],2.3)
    mask('Ivory',[(.35,9.67,-10.33),(2.1,8.03,-10.81),(4.11,8.95,-9.07),
                  (6.37,13.33,-7.37),(1.84,12.56,-10.12)],1.8)
    mask('Brass',[(1.61,13.02,-10.07),(2.81,11.45,-10.38),(8.55,13.75,-6.96),
                  (8.76,17.47,-6.59),(5.87,15.19,-8.56)],1.55)
    mask('Gold',[(1.69,13.12,-10.14),(2.02,12.63,-10.24),(6.41,14.97,-8.2),
                 (8.88,16.91,-6.63),(8.87,17.52,-6.7),(5.98,15.35,-8.59)])
    mask('Light',[(1.58,14.73,-9.45),(2.55,14.1,-9.4),(6.6,16.23,-7.79),
                  (6.92,17.51,-7.7),(2.91,15.58,-9.41)],.76)
    # Crown, divided ivory face and radiant forehead ornament.
    mask('Ivory',[(.04,16.56,-10.62),(6.97,18.43,-7.7),(8.16,26.03,-4.14),
                  (2.32,27.58,-6.09),(.04,26.4,-7.22)],3.1)
    mask('Brass',[(.05,15.29,-10.83),(7.98,17.97,-7.62),(8.01,19.58,-7.48),
                  (.05,17.67,-10.21)],1.9)
    mask('Gold',[(.14,15.3,-10.89),(8.41,18.09,-7.42),(8.31,18.51,-7.58),
                 (.17,16.02,-10.8)],.9)
    mask('Brass',[(.04,7.29,-11.86),(1.71,10.48,-10.86),(1.31,15.32,-10.31),
                  (2.45,18.51,-10.09),(.04,23.33,-9.88)],2.71)
    accent('Gold',[(.09,7.48,-11.9),(.13,15.71,-10.99),(.18,18.71,-10.82)],.19)
    ann('Brass',0,20.41,-10.16,3.12,2.54,.69,16)
    ann('Gold',0,20.41,-10.4,2.65,2.39,.48,16)
    diamond('Iron',0,20.41,-10.61,2.48,4.33,1.02)
    diamond('Glow',0,20.41,-11.25,1.34,3.37,1.11)
    diamond('Light',0,20.41,-12.04,.45,1.93,.49)
    # Sweeping side vanes.
    mask('Iron',[(3.37,3.89,-8.32),(9.12,.48,-6.63),(10.5,19.36,-4.31),
                 (7.66,18.66,-7.34),(6.97,12.49,-8.09)],4.15)
    mask('Brass',[(5.52,6.96,-8.27),(8.84,1.22,-6.86),(9.92,16.93,-6.04),
                  (7.66,14.52,-7.78)],1.55)
    accent('Gold',[(4.17,4.36,-8.9),(7.86,13.53,-8.1),(8.45,17.58,-7.42)],.28)
    accent('Glow',[(7.66,5.78,-8.23),(8.31,13.62,-7.88)],.14)
    for s in (-1,1):
        for i in range(4):
            x=(6.63+.62*i)*s
            path=[(x,3+i*.35,4.6),(x,7.61,4.23),(x,11.71,2.53),(x,17.69,1.34)]
            pipe('Brass' if i%2 else 'Void',path,.45)
        for x,r,c in [(8.6,4.92,'Iron'),(9.97,4.26,'Brass'),(10.88,3.62,'Iron'),
                      (11.48,2.55,'Gold'),(11.86,1.91,'Glow')]:
            pipe(c,[(s*(x-1.93),15,-2.8),(s*x,15,-2.8)],r,12)
    # Crest spines lean increasingly away from the centre.
    for i in range(-3,4):
        x=i*2.35
        length=abs(i)
        top=[35,31.8,29.2,33.2][length]
        lean=x*.68
        shell('Brass',x,-5.5+length*.51,
              [(19.5,1.57,3.48),(23.83,1.96,3.07,lean*.32),
               (top-3,1.01,2.3,lean*.8,1.12),(top,.19,.57,lean,1.62)],6)
        pipe('Gold',[(x,19.8,-8.57+length*.51),(x+lean*.32,23.83,-8.32+length*.51),
                     (x+lean*.8,top-3,-6.43+length*.51),(x+lean,top-.2,-4.39+length*.51)],.21,6)
        diamond('Glow',x+lean*.32,24.1,-8.36+length*.51,.46,1.43,.44)
    # Broken sun disk behind the crown.
    ann('Brass',0,17,4.54,14.76,13.77,.93,64)
    ann('Light',0,17,4.02,14.49,14.29,.17,64)
    for i in range(28):
        a=tau*i/28
        spoke('Iron',0,17,4.52,a,12.24,15.17,.84,.36,1.29)
        spoke('Gold',0,17,4.52,a,13.51,16.33 if i%2==0 else 15,.47,.1,1.55)

def forge(name, recipe, chamfer, write):
    begin()
    recipe()
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(points, [], faces)
    for c in colours:
        mesh.materials.append(materials[c])
    mesh.polygons.foreach_set('material_index', slots)
    mesh.update()
    assert not mesh.validate(verbose=True), name
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.normal_update()
    if chamfer:
        # One chamfer along sharp silhouette edges only. Small trims retain their facets.
        sharp=[e for e in bm.edges if e.calc_length()>chamfer*4 and
               e.calc_face_angle()>1.15 and
               all(link.calc_length()>chamfer*2.6 for v in e.verts for link in v.link_edges)]
        bmesh.ops.bevel(bm,geom=sharp,offset=chamfer,segments=1,affect='EDGES',clamp_overlap=True)
    bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>3],ngon_method='BEAUTY')
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.update()
    print(name, 'dimensions (XYZ game)', tuple(round(obj.dimensions[i],3) for i in [0,2,1]),
          'tris',len(mesh.polygons),'slots',colours, flush=True)
    if write:
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True)
        bpy.context.view_layer.objects.active=obj
        result=bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')),
                use_selection=True, object_types={'MESH'}, global_scale=1, apply_unit_scale=True,
                apply_scale_options='FBX_SCALE_ALL', use_space_transform=True, bake_space_transform=True,
                axis_forward='-Z',axis_up='Y', mesh_smooth_type='OFF', bake_anim=False,
                add_leaf_bones=False, use_custom_props=False, use_triangles=True)
        assert 'FINISHED' in result
    return obj

RECIPES={'Lamp':(lamp,.011),'Pier':(pier,.025),'Arcade':(arc,.032),'Wheel':(wheel,0),
         'Reliquary':(altar,.012),'Heart':(heart,.044),'Spine':(spine,.118)}

def render_sheet(models):
    # Inspect proportions at different scales with material tints approximating the game.
    scene=bpy.context.scene
    scene.render.engine='CYCLES'
    scene.cycles.samples=5
    scene.cycles.use_denoising=True
    scene.render.resolution_x=1760
    scene.render.resolution_y=1210
    scene.render.resolution_percentage=100
    scene.world.color=(.055,.049,.088)
    scene.world.use_nodes=True
    scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.055,.049,.088,1)
    for name,m in materials.items():
        m.use_nodes=True
        node=m.node_tree.nodes.get('Principled BSDF')
        node.inputs['Base Color'].default_value=m.diffuse_color
        if name in ('Glow','Light'):
            node.inputs['Emission Color'].default_value=m.diffuse_color
            node.inputs['Emission Strength'].default_value=4
    for kind,energy,tint,angle in [('SUN',5,(1,.87,.7),(.86,0,-.65)),
                                   ('SUN',3,(.56,.71,1),(.89,0,1.38)),
                                   ('SUN',5,(.75,.53,.98),(2.36,0,3.64))]:
        bpy.ops.object.light_add(type=kind,rotation=angle)
        bpy.context.object.data.energy=energy
        bpy.context.object.data.color=tint
    bpy.ops.object.camera_add(location=(0,-70,4),rotation=(pi/2-.057,0,0))
    scene.camera=bpy.context.object
    scene.camera.data.type='ORTHO'
    scene.camera.data.ortho_scale=34.9
    layout={'Spine':(-10.6,.86,.289), 'Arcade':(.95,1,.505), 'Pier':(8.2,1,.76),
            'Lamp':(13.02,1,2.43),'Wheel':(-11.3,-5.6,.756),'Heart':(-1.92,-10.2,1.027),
            'Reliquary':(9,-9.67,4.39)}
    for name,obj in models.items():
        x,h,k=layout[name]
        obj.location=(x,0,h)
        obj.rotation_euler=(0,0,pi+.3)
        obj.scale=(k,k,k)
    path=OUT.parents[3]/'Build'/'Forge.png'
    path.parent.mkdir(exist_ok=True)
    scene.render.filepath=str(path)
    bpy.ops.render.render(write_still=True)

if __name__ == '__main__':
    if bpy.data.filepath:
        raise RuntimeError('Use --factory-startup in an empty session')
    opts=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    targets=[name for name in opts if name in RECIPES] or list(RECIPES)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    preview='preview' in opts or 'preview-only' in opts
    models={key:forge(key,*RECIPES[key],key in targets and 'preview-only' not in opts)
            for key in RECIPES if preview or key in targets}
    if preview:
        render_sheet(models)
