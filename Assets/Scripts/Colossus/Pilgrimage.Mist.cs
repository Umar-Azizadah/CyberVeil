using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        MeshRenderer mistBanks;
        Mesh mistShell;
        Material suspendedDust;
        Texture3D vapour;
        static readonly int MistClock=Shader.PropertyToID("_Breath");
        static readonly int MistEye=Shader.PropertyToID("_ClearSight");

        void InitMist()
        {
            var shader=Resources.Load<Shader>("VeinMist");
            if(!shader||!shader.isSupported||!SystemInfo.supports3DTextures){
                Debug.LogWarning("Vein mist unavailable. Using distance fog only.");
                return;
            }
            eye.GetUniversalAdditionalCameraData().requiresDepthTexture=true;
            // Two moving octaves sample the same tiny, tileable volume. Keep
            // atmospheric variation out of the encounter and reward RNGs.
            const int side=16;
            var samples=new byte[side*side*side];
            new System.Random(3731).NextBytes(samples);
            vapour=new Texture3D(side,side,side,TextureFormat.R8,false){
                name="Veymar / vapour",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Repeat
            };
            vapour.SetPixelData(samples,0);
            vapour.Apply(false,true);
            suspendedDust=new Material(shader){name="Veymar / suspended dust"};
            suspendedDust.SetTexture("_Eddies",vapour);

            // A single draw. The shell conservatively encloses the smooth
            // ellipsoid integrated by the shader, including from inside it.
            var points=new List<Vector3>();
            var centres=new List<Vector3>();
            var scales=new List<Vector3>();
            var dyes=new List<Color>();
            var indices=new List<int>();
            void Bank(float x,float z,float height,float rx,float ry,float rz,Color pigment,float density){
                var c=new Vector3(x,height,z);
                var size=new Vector3(rx,ry,rz);
                var inv=new Vector3(1/rx,1/ry,1/rz);
                pigment.a=density;
                const int slices=12,rings=8;
                int start=points.Count;
                for(int j=0;j<=rings;j++){
                    float v=PI*(j/(float)rings-.5f);
                    for(int i=0;i<slices;i++){
                        float u=i*2*PI/slices;
                        var n=new Vector3(Cos(v)*Sin(u),Sin(v),Cos(v)*Cos(u));
                        points.Add(c+Vector3.Scale(n,size)*1.07f);
                        centres.Add(c);scales.Add(inv);dyes.Add(pigment);
                        if(j==0)continue;
                        int a=start+(j-1)*slices+i,b=start+(j-1)*slices+(i+1)%slices;
                        indices.Add(a);indices.Add(b);indices.Add(a+slices);
                        indices.Add(a+slices);indices.Add(b);indices.Add(b+slices);
                    }
                }
            }
            // Scattering colours are specified in linear light before ACES.
            var dust=new Color(.33f,.135f,.26f);
            var iris=new Color(.21f,.103f,.54f);
            var glacial=new Color(.078f,.26f,.41f);
            var kiln=new Color(.59f,.125f,.046f);
            var dawn=new Color(.58f,.29f,.17f);
            // Condensation below the grate, cold leaks at each transept, and
            // two slanted shafts meeting the rays already baked into the nave.
            Bank(0,-21,.06f,6,1.6f,10,glacial,.051f);
            Bank(-2,-6,.9f,10,2.4f,7,iris,.066f);
            Bank(6,5,1.3f,9,3,10,dust,.062f);
            Bank(-4,8,7,3.4f,11,4,dawn,.052f);
            Bank(5,13,8,4,13,3.4f,iris,.061f);
            Bank(0,26,1.8f,8,2.9f,9,glacial,.06f);
            Bank(-15,31,2.2f,8,3,6,iris,.08f);
            Bank(-18,0,1.5f,9,3,6,iris,.082f);
            Bank(-38,7,2,12,3.6f,12,glacial,.075f);
            Bank(-30,19,2.1f,13,2.8f,10,iris,.081f);
            Bank(-36,21,8,4.2f,11,4,iris,.068f);
            Bank(19,0,1.6f,8,2.6f,7,kiln,.062f);
            Bank(29,6,1.6f,10,3.2f,10,dust,.062f);
            Bank(39,18,3,11,6,8,kiln,.069f);
            Bank(32,31,1.7f,6,3.2f,8,dawn,.08f);
            Bank(-21,41,1.6f,15,4.3f,9,iris,.058f);
            Bank(3,46,2,13,3,9,dust,.058f);
            Bank(23,43,1.5f,12,3.6f,8,dawn,.05f);
            // Banks under the open bridges frame the silhouette and leave the
            // skyline clear. The two outer pressure lines sit at different levels.
            for(int s=-1;s<=1;s+=2){
                Color tint=s<0?glacial:kiln;
                Bank(s*56,12,2,13,4,6,tint,.064f);
                Bank(s*80,15,6.5f,15,4,14,tint,.058f);
                Bank(s*78,-25,s<0?12:-2,10,5,16,tint,.045f);
                Bank(s*40,-56,3.2f,31,5,11,tint,.03f);
                Bank(s*17,70,-3,15,7,18,dawn,.032f);
            }
            Bank(0,-56,4.7f,19,4,14,dawn,.044f);

            mistShell=new Mesh{name="Veymar / mist boundaries"};
            mistShell.SetVertices(points);
            mistShell.SetUVs(0,centres);
            mistShell.SetUVs(1,scales);
            mistShell.SetColors(dyes);
            mistShell.SetTriangles(indices,0);
            mistShell.UploadMeshData(true);
            var go=new GameObject("Veymar / breath",typeof(MeshFilter),typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh=mistShell;
            mistBanks=go.GetComponent<MeshRenderer>();
            mistBanks.sharedMaterial=suspendedDust;
            mistBanks.shadowCastingMode=ShadowCastingMode.Off;
            mistBanks.receiveShadows=false;
            mistBanks.lightProbeUsage=LightProbeUsage.Off;
            mistBanks.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }

        float mistTime;
        void TickMist(float dt)
        {
            if(!mistBanks)return;
            mistBanks.enabled=pos.z<90&&page!=Page.Title&&page!=Page.Choice&&page!=Page.End;
            if(!mistBanks.enabled)return;
            mistTime+=dt;
            float fade=InverseLerp(90,79,pos.z);
            float reach=Vector3.Distance(eye.transform.position,city.Surface(pos)+Vector3.up);
            suspendedDust.SetVector(MistEye,new Vector4(Max(2.3f,reach-.85f),fade,0,0));
            suspendedDust.SetVector(MistClock,new Vector4(mistTime,contraction,(run?.corruption??0)*.25f,oxygen));
        }

        void DisposeMist()
        {
            if(mistBanks)Destroy(mistBanks.gameObject);
            if(mistShell)Destroy(mistShell);
            if(suspendedDust)Destroy(suspendedDust);
            if(vapour)Destroy(vapour);
        }
    }
}
