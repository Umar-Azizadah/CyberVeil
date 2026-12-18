"""Architectural clockwork for the Heart campaign. All forms are procedural.
blender --background --factory-startup --python-exit-code 1 --python Tools/Colossus/Chancel.py
Axes match Forge. The crankshaft turns about Z and the pump travels along +X.
"""
from pathlib import Path
from math import sin, cos, pi, tau, sqrt
import sys
import bpy

sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
import Forge as f

dark='Iron'
lining='Slate'
silver='Ivory'
vein='Glow'
blood='Light'


def crown(x,y,z,h,r):
    f.shell(dark,x,z,[(y,r),(y+.09*h,.99*r),(y+.24*h,.78*r),
                       (y+.86*h,.12*r),(y+h,.018)],6)
    f.band(silver,x,z,y+.17*h,.94*r,.1)
    for j in (-1,1):
        f.pipe(lining,[(x+j*r*.68,y+.17*h,z-.44*r),(x+j*r*.064,y+.86*h,z-.05*r)],.053,5)
    f.diamond(silver,x,y+h,z,.098,h*.093,.098)


def lancet(x,y,z,w,h,colour):
    # Recessed single-light windows with lead mullions.
    def panes(tint,r,depth):
        f.polygon(tint,[(x+w*r*a,y+b*h) for a,b in
             ((-.5,0),(-.5,.67),(-.34,.86),(0,1),(.34,.86),(.5,.67),(.5,0))],z,depth)
    panes(lining,1,.17)
    panes(colour,.62,.2)
    f.box(dark,x,y+h*.47,z,.057,h*.94,.235)
    f.box(dark,x,y+h*.62,z,.42*w,.053,.23)


def buttress():
    # Deep footing seated under the organic ground. Alternating recessed
    # windows and ribs read even against the sky beyond the spine.
    f.shell(dark,0,0,[(-12,1.87),(-2,1.87),(.7,1.59),(2.5,1.28),(8,1.23),
                      (9,1.42),(10,1.3),(13,1.18),(15,1.09)])
    for y,r,h in ((.58,1.74,.42),(1.12,1.63,.1),(2.6,1.45,.21),
                  (7.6,1.52,.38),(8.2,1.48,.14),(13.3,1.36,.22),(14.2,1.32,.33)):
        f.band(lining,0,0,y,r,h)
        f.band(silver,0,0,y+h,r+.055,.061)
    for s in (-1,1):
        for t in (-1,1):
            x,z=s*.85,t*.85
            f.shell(lining,x,z,[(1,.42),(3,.32),(7.53,.23),(8,.32),(13.21,.16)])
            crown(x,13,z,4.14,.34)
            f.box(silver,x,4.68,z*1.32,.095,4.72,.13)
        for j in (-1,0,1):
            lancet(j*.46,9.48,1.13*s,.37,3.29-abs(j)*.79,vein)
        f.diamond(lining,0,6.85,1.17*s,.59,1.36,.44)
        f.diamond(silver,0,6.85,1.43*s,.3,.98,.25)
        f.diamond(vein,0,6.85,1.62*s,.124,.51,.14)
        f.box(lining,0,4.0,1.21*s,.29,2.82,.24)
        f.box(vein,0,4.16,1.35*s,.079,2.44,.07)
    crown(0,14.5,0,7.2,1.25)


def vault():
    # Two intersecting circle segments form a pointed Gothic arch.
    # Their bearing faces land on the buttresses at x = +/- 7.2.
    for s in (-1,1):
        def arc(extra):
            return [(s*((9.2+extra)*cos(i*1.231/20)-3.17),7.48+(9.2+extra)*sin(i*1.231/20))
                    for i in range(21)]
        for lo,hi,depth,c in ((0,1.82,1.13,dark),(.1,.28,1.46,silver),(.5,.75,1.42,lining),
                              (.83,.89,1.27,vein),(1.48,1.86,1.47,lining)):
            f.polygon(c,arc(lo)+arc(hi)[::-1],0,depth)
        for i in (1,5,9,13,17):
            f.polygon(lining,[arc(r)[k] for r,k in ((.31,i),(.31,i+1),(1.36,i+1),(1.36,i))],0,1.43)
        # Tension arteries merge into the central pendant.
        for t in (-1,1):
            f.pipe(lining,[(s*7.2,12,t*.94),(s*6.4,14.6,t*.94),(s*3.2,17.4,t*.93),
                            (s*1.35,17.9,t*.76),(0,17,t*.71)],.18)
            f.pipe(vein,[(s*6.9,13,t*.84),(s*5.38,15.4,t*.84),(s*2.1,18.3,t*.81),
                          (0,18.84,t*.7)],.062)
        f.pipe(dark,[(s*7.2,12,0),(s*11.4,11,1),(s*14.7,8,2),
                     (s*16.6,2,3),(s*16.6,-5,3)],.68,8)
        f.pipe(lining,[(s*7.2,12.45,0),(s*11.77,11.45,1),(s*15.25,8.42,2),
                       (s*17.15,2,3),(s*17.15,-5,3)],.25,6)
    f.diamond(lining,0,16.95,0,1,3.1,1.32)
    for t in (-1,1):
        f.diamond(silver,0,16.93,t*1.17,.54,1.86,.59)
        f.diamond(vein,0,16.93,t*1.61,.29,1.15,.3)
    f.diamond(silver,0,13.77,0,.18,.45,.18)


def cam():
    # Twelve traceried apertures frame the moving drive pin. The wheel's
    # axle is held by the gantry behind it. Tooth tips are 5.2 m from centre.
    for c,r,q,d in ((dark,4.69,3.78,1),(lining,4.59,4.29,1.09),
                    (silver,4.26,4.07,1.15),(lining,3.93,3.7,1.06),
                    (dark,1.52,.12,1.45),(silver,1.32,1.04,1.51),
                    (vein,.93,.82,1.54),(lining,.79,.05,1.62)):
        f.ann(c,0,0,0,r,q,d,48)
    for j in range(48):
        a=tau*j/48
        f.spoke(lining,0,0,0,a,4.6,5.2,.169,.128,.92)
        if j%4==0:
            f.spoke(dark,0,0,0,a,1.3,3.88,.276,.127,.88)
            f.spoke(silver,0,0,0,a,1.42,3.45,.121,.052,.95)
            f.spoke(vein,0,0,0,a,4.29,4.57,.063,.063,1.15)
            for s in (-1,1):
                f.pipe(lining,[(r*sin(a+s*t),r*cos(a+s*t),0) for r,t in
                              ((2.36,0),(3.1,.059),(3.54,.157),(3.86,.262))],.134,6)
    f.spoke(lining,0,0,-.82,pi/2,0,2,.49,.36,.33)
    f.pipe(silver,[(1.97,0,.34),(1.97,0,-1.58)],.27,12)


def crank():
    # Connecting rod. Centre-to-centre length 6.6 m.
    f.box(lining,3.3,0,0,6.62,.59,.42)
    for t in (-1,1):
        f.box(silver,3.3,t*.23,0,5.97,.12,.56)
        f.box(blood,3.3,0,t*.22,5.27,.073,.032)
    for x in (0,6.6):
        f.ann(dark,x,0,0,.675,.24,.74,16)
        f.ann(silver,x,0,0,.594,.386,.79,16)
        f.pipe(lining,[(x,0,-.49),(x,0,.49)],.27,8)


def plunger():
    f.pipe(silver,[(.02,0,0),(8.72,0,0)],.427,12)
    for s in (-1,1):
        f.pipe(lining,[(.41,s*.48,0),(7.1,s*.48,0)],.13)
    for x in (.68,1.17,1.52):
        f.pipe(dark,[(x,0,0),(x+.26,0,0)],.72,10)
    f.pipe(blood,[(.95,0,0),(1.16,0,0)],.655,12)


def housing():
    # Plunger bearing at 10.8 m. Behind the flywheel a two-pronged fork
    # takes the thrust to the bedrock. Bridle carries red fluid to the pump.
    f.pipe(dark,[(0,0,.04),(0,0,3.5)],1.29,12)
    for s in (-1,1):
        f.pipe(lining,[(s*2,-21,2.33),(s*1.75,-4,2.33),(0,0,2.21),(s*1.91,7,2.28)],.77)
    f.box(dark,6.42,0,2.25,13,1.55,1.44)
    f.pipe(dark,[(10.8,0,-1.25),(15,0,-1.25)],1.23,12)
    for i in range(7):
        x=10.74+i*.66
        f.pipe(silver if i in (0,6) else lining,[(x,0,-1.25),(x+.29,0,-1.25)],1.47,12)
    for y in (-1,1):
        f.pipe(blood,[(10.91,.65*y,-2.34),(14.92,.65*y,-2.34)],.093,6)
    f.shell(lining,14,-1.25,[(-2,1.58),(1.51,1.32),(5.5,1.01)])
    f.pipe(lining,[(14,0,-1.25),(14,0,2.18),(7,-6,2.18),(2,-9,2.33)],.81,8)
    crown(14,5.3,-1.25,5.66,1.12)
    for j in range(3):
        f.pipe(dark,[(12+j*.67,0,-1.7),(11+j*.67,-2.49,-1.55),(9,-5+j*.31,-1),
                     (6,-6+j*.37,0),(4,-7+j*.31,1),(2,-16,1)],.29)
    f.pipe(blood,[(11.9,0,-1.82),(10.85,-2.49,-1.88),(9,-5,-1.29),
                  (6,-6,-.32),(4,-7,.67),(2,-16,.68)],.1,6)


if __name__=='__main__':
    if bpy.data.filepath:
        raise RuntimeError('Use --factory-startup in an empty session')
    f.OUT=f.OUT.parent/'Chancel'
    f.OUT.mkdir(parents=True,exist_ok=True)
    for name,recipe in (('Buttress',buttress),('Vault',vault),('Escapement',cam),
                        ('Piston',plunger),('Coupler',crank),('Gantry',housing)):
        f.forge(name,recipe,.035,True)
