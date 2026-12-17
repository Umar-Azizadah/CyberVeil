"""Aureon's left gauntlet. Blender 5.2, factory startup. Uses only authored geometry.
Run blender --background --factory-startup --python-exit-code 1 --python Tools/Colossus/Stride.py
Each part pivots at the bearing below it. Local Y points toward the fingertips.
"""
import sys
from math import sin, cos, tau
from pathlib import Path
import bpy

sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
import Forge as f

def bearing(width):
    for coat,d,r in (('Iron',1,1.0),('Ivory',1.06,.8),('Iron',1.10,.57),('Light',1.12,.28)):
        f.pipe(coat,[(-width*d,0,0),(width*d,0,0)],r*width,12)

def phalanx(tip=False):
    bearing(1.55)
    f.shell('Iron',0,0,[(.25,1.38),(2.04,1.81),(5.86,1.29),(6.54,1.15)])
    f.shell('Ivory',0,0,[(.94,1.70,1.74),(1.72,2,2),(4.75,1.72,1.88),(5.25,1.57,1.49)],8)
    f.shell('Iron',0,0,[(2.28,2,2.07),(2.78,1.93,2.03)],8)
    f.diamond('Iron',0,3,-1.84,.61,2.95,.39)
    f.diamond('Light',0,3.45,-2.1,.20,1.73,.13)
    if tip:
        f.shell('Ivory',0,0,[(4.63,1.84,1.94),(6.54,1.46,1.52),(8.84,.133,.27,0,1.48)])
        f.shell('Iron',0,0,[(5.02,1.87,1.99),(5.55,1.75,1.90)])
    else:
        for side in (-1,1):
            f.pipe('Iron',[(1.11*side,3,1.02),(1.44*side,5.6,1.1),(1.41*side,6.37,0)],.33)
        f.band('Light',0,0,5.41,1.53,.33,12)

def palm():
    f.shell('Iron',0,0,[(-1,5,3),(3,7.4,3.9),(8.57,9.68,4.1),(14.45,9.32,3.23)],12)
    for side in (-1,1):
        def facet(coat,path,depth,thick):
            f.polygon(coat,[(x*side,y) for x,y in path],depth,thick)
        facet('Ivory',[(.25,2),(5,1),(9.77,9),(9.08,13.48),(.25,11.55)],-2.85,2.57)
        facet('Iron',[(.11,6.09),(6.68,9.27),(8.11,12.49),(.11,9.68)],-4.18,.4)
        facet('Light',[(2,7.31),(6.72,9.94),(7.21,11.29),(2,8.77)],-4.44,.17)
        facet('Iron',[(4.33,2.15),(7.88,5.69),(8.7,8.34),(5.53,6.81)],-4.24,.35)
        for j in (1,2):
            x=side*(j-.5)*4.75
            f.pipe('Iron',[(x*.4,1,2),(x,10,3),(x,14,1.2)],.79)
            f.pipe('Glow',[(x*.4,1,2.7),(x,10,3.7),(x,14,1.8)],.18)
            f.shell('Ivory',x,-.73,[(10,1.92,2.43),(12.7,2.37,3.64),(14.26,2.04,2.17)],8)
            f.diamond('Iron',x,12.44,-4.06,.49,1.72,.28)
    f.ann('Iron',0,6.86,-4.36,4.04,2.71,.82)
    f.ann('Light',0,6.86,-4.98,3.55,3.16,.28)
    f.diamond('Iron',0,6.86,-5,2.82,5.84,1.35)
    f.diamond('Glow',0,6.86,-6.04,1.82,4.41,.7)
    f.diamond('Light',0,6.86,-6.84,.42,2.85,.27)

def tower(x,z,y,h,w):
    f.shell('Iron',x,z,[(y,w*1.42),(y+h*.27,w),(y+h*.68,w),(y+h*.71,w*1.19)],8)
    f.shell('Slate',x,z,[(y+h*.70,w*1.35),(y+h*.83,w*.41),(y+h,.046)],8)
    for side in (-1,1):
        f.diamond('Light',x+side*w*.39,y+h*.52,z-w*.97,w*.16,h*.135,.16)
    f.band('Ivory',x,z,y+h*.66,w*1.19,.23)
    f.band('Iron',x,z,y+h*.4,w*1.05,.14)

def bracer():
    f.shell('Iron',0,0,[(-62,12,10,-11,24),(-38,11,9,-6,12),(-19,8,7),(-6,6,6),(1.65,4.74,3.89)],16)
    for j in range(12):
        t=tau*j/12
        def axis(y,r):
            return (sin(t)*r,y,-cos(t)*r)
        f.pipe('Iron',[axis(-26,9),axis(-10,8),axis(-2,6),axis(1,4.5)],.96)
        f.pipe('Glow',[axis(-13,8.19),axis(-6,8),axis(-1.6,6.89)],.22)
    for coat,y,r,h in (('Ivory',-24,11.91,9),('Iron',-17,12,1.42),('Ivory',-15,11,4),
                       ('Iron',-10,11,2),('Light',-8,11,.32),('Ivory',-7.63,10.87,1.32),
                       ('Ivory',-2.41,8.72,1.2),('Light',-1.38,8.56,.41)):
        f.band(coat,0,0,y,r,h,20)
    # Domed watch towns on cantilevered ledges. Narrow arches admit warm light.
    for s in (-1,1):
        for j in range(3):
            x=s*(10.11+j*2.4)
            z=1.37-j*2
            f.pipe('Iron',[(s*6,-27,z),(x,-12,z),(x,-7,z)],1.4)
            f.pipe('Ivory',[(s*5,-21,z),(x,-10,z),(x,-8,z)],.44)
            tower(x,z,-8,(13.1,16.28,10.94)[j]*(1 if s==1 else .81),1.55)
            tower(x-.9*s,z+1.47,-8,9.51,.99)
        for y in (-9,-7):
            f.box('Iron',s*12.5,y,-.55,9.3,.56,7.5)
            f.box('Ivory',s*12.5,y+.27,-.65,9.31,.22,7.5)
    for j in range(6):
        x=-8.29+j*3.32
        tower(x,-8.1,-15,(8.3,10.2,12.62,14,9.13,7.75)[j],1.65)
        f.pipe('Iron',[(x,-24,-6),(x,-15,-8)],.83)
    f.box('Ivory',0,-14,-8.28,19,.73,4.53)

if __name__=='__main__':
    if bpy.data.filepath:
        raise RuntimeError('Use --factory-startup in an empty session')
    f.OUT=f.OUT.parent/'Stride'
    f.OUT.mkdir(parents=True,exist_ok=True)
    for name,make in (('Watchtown',bracer),('Gauntlet',palm),('Hinge',phalanx),('Talon',lambda:phalanx(True))):
        f.forge(name,make,.057,True)
