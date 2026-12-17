"""Twelve-joint weights shared by the FBX preview and game mesh."""
import numpy as np

def ease(a,b,t):
    x=np.clip((t-a)/(b-a),0,1)
    return x*x*(3-2*x)

def skin(xyz):
    # The chibi proportions need a rigid helmet and flexible joints. Blend only
    # across the short neck, shoulder, elbow, hip and knee transitions.
    x,depth,z=xyz.T
    d=np.abs(x)
    head=ease(.798,.905,z)
    arm=ease(.155,.30,d)*np.maximum(ease(.29,.39,d),ease(.26,.42,z))*(1-head)
    knee=ease(.20,.045,z)
    leg=ease(.405,.198,z)*(1-arm)*(1-head)*ease(.02,.095,d)
    elbow=ease(.68,.467,z)
    spine=1-leg-arm-head
    w=np.zeros((len(x),12))
    w[:,0]=spine*ease(.535,.28,z)
    w[:,2]=spine*ease(.50,.76,z)
    w[:,1]=np.maximum(0,spine-w[:,0]-w[:,2])
    w[:,3]=head
    for side in [0,1]:
        a=(x<0) if side==0 else (x>=0)
        w[a,4+side*2]=(arm*(1-elbow))[a]
        w[a,5+side*2]=(arm*elbow)[a]
        w[a,8+side*2]=(leg*(1-knee))[a]
        w[a,9+side*2]=(leg*knee)[a]
    ids=np.argsort(-w,axis=1)[:,:4]
    weights=np.take_along_axis(w,ids,axis=1)
    weights=np.round(weights/weights.sum(axis=1,keepdims=True)*255).astype(int)
    weights[:,0]+=255-weights.sum(axis=1)
    assert np.all(weights.sum(axis=1)==255)
    assert np.all(ids[z > .92,0]==3) and np.all(weights[z > .92,0]==255)
    return np.column_stack([ids,weights]).astype(np.uint8)


