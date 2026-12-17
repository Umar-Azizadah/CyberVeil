"""CyberVeil. Run via Blender 5.2 --background --factory-startup --python.

Frame of reference is the unscaled creature. The exposed eye, chitin spurs
and black sun are assembled around the animated joints by BestiaryRig.
"""
import sys
from math import pi, sin, cos, tau
from pathlib import Path
import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import Forge as f

def witness():
    # Floating red pod enclosed in two petals around a single burning iris.
    f.shell('Brass',0,0,[(-.137,.008),(-.057,.10),(.013,.116),(.10,.047),(.13,.004)],10)
    for s in [-1,1]:
        f.polygon('Iron',[(.015*s,-.137),(.133*s,-.008),(.096*s,.1),(.02*s,.124),
                          (.037*s,.052),(.073*s,-.003)],-.065,.044)
        f.diamond('Gold',.13*s,0,-.094,.043,.009,.013)
        f.diamond('Gold',.092*s,.1*s,-.085,.009,.067,.011)
    f.ann('Gold',0,0,-.1,.071,.053,.022,12)
    f.diamond('Light',0,0,-.116,.049,.063,.021)
    f.diamond('Void',0,0,-.14,.011,.044,.004)

def quill():
    # Kyanite shard cluster on the tail or shoulders.
    for x,y,z,w,h,u,v in [(0,0,0,.085,.39,.04,-.07),(.06,0,.008,.057,.30,.14,.06),
                          (-.046,.013,0,.064,.26,-.126,.056),(.005,0,.026,.047,.25,0,.158)]:
        f.shell('Glow',x,z,[(y,.01),(y+.08,w,0,u*.35,v*.35),(y+h*.71,w*.75,0,u*.67,v*.67),
                            (y+h,.001,0,u,v)],5)
        f.shell('Iron',x,z,[(y-.04,w*.6),(y+.06,w*1.1,0,u*.3,v*.3),
                            (y+.117,w,0,u*.37,v*.37)],5)
        f.shell('Gold',x,z,[(y+.066,w*1.23,0,u*.3,v*.3),
                            (y+.087,w*1.2,0,u*.32,v*.32)],5)
    f.diamond('Light',.042,.213,-.106,.016,.11,.013)

def corona():
    # The empty cardinal spaces let the silhouette of the shoulders read
    # between the two bands and the twelve damaged hour markers.
    f.ann('Gold',0,0,0,1.077,1.052,.056,72)
    f.ann('Glow',0,0,0,.952,.933,.028,72)
    f.ann('Brass',0,0,0,.91,.87,.06,72)
    for i in range(48):
        a=i*tau/48
        if i%4:
            f.spoke('Gold',0,0,0,a,.984,1.043,.007,.012,.029)
            continue
        f.spoke('Iron',0,0,0,a,.826,1.136,.039,.084,.092)
        f.spoke('Gold',0,0,-.012,a,1.103,1.41 if i%12==0 else 1.246,.088,.003,.109)
        f.diamond('Glow',1.085*sin(a),1.085*cos(a),-.068,.064,.064,.028)

def diadem():
    f.shell('Iron',0,0,[(.142,.447,.455),(.24,.451,.462),(.35,.359,.375)],16)
    f.band('Gold',0,0,.197,.471,.037,16)
    for i in range(10):
        a=i*tau/10
        x,z=sin(a),-cos(a)
        h=.62 if i in (1,9) else .54 if i%2==0 else .43
        f.shell('Brass',.415*x,.415*z,[(.224,.105),(.36,.079,0,.057*x,.057*z),
                                       (h,.003,0,.121*x,.121*z)],5)
        f.diamond('Glow',x*.517,.32,z*.517,.046,.096,.048)
    f.diamond('Gold',0,.216,-.486,.098,.21,.052)
    f.diamond('Light',0,.213,-.537,.057,.128,.025)

def mantle():
    # One wing of fluted, broken organ pipes. The other is mirrored at runtime.
    for j in range(5):
        x=.22*j
        y=.12-j*.19
        tip=1.12-j*.27
        pts=[(x,y),(.41+x,y+.405),(.716+x,tip),(.565+x,tip-.276),
             (.47+x,tip-.20),(.195+x,y+.118)]
        f.polygon('Iron',pts,-.015*j,.105)
        f.polygon('Brass',[(x,y),(x+.41,y+.405),(x+.716,tip),
                          (x+.343,y+.345)],-.061-.015*j,.023)
        f.polygon('Glow',[(x+.327,y+.294),(x+.595,tip-.217),
                          (x+.451,tip-.294)],-.083-.015*j,.016)
        f.diamond('Gold',x+.403,y+.325,-.116-.015*j,.045,.088,.03)
    f.pipe('Gold',[(0,.13,0),(.423,-.058,0),(1.19,-.563,0)],.037)
    f.ann('Brass',.19,.111,-.143,.189,.148,.114,16)
    f.diamond('Glow',.19,.111,-.149,.13,.181,.086)

if __name__ == '__main__':
    if bpy.data.filepath:
        raise RuntimeError('Use a fresh --factory-startup session')
    f.OUT = f.OUT.parent / 'Bestiary'
    f.OUT.mkdir(exist_ok=True,parents=True)
    for name,recipe in [('Witness',witness), ('Quill',quill), ('Corona',corona),
                        ('Diadem',diadem), ('Mantle',mantle)]:
        f.forge(name,recipe,0,True)
