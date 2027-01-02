using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // The raised outer deck branches off the approach before either seal.
        // Keep the dial clear of the central walk and the memory at x = +/-54.
        Vector3 WingDial => At(WingZone==1?-46:46,14.7f);
        Transform wingDial;
        Material dialMetal;
        Mesh dialMesh;

        void BuildWingDial()
        {
            dialMetal=new Material(surface){name="Veymar   /   branch mechanism"};
            dialMetal.SetTexture("_BaseMap",Resources.Load<Texture2D>("Rock"));
            var m=new Masonry(dialMetal,transform);
            var iron=Masonry.Ink("42374F");
            var silver=Masonry.Ink("C1BED0");
            var brass=Masonry.Ink("AE7657");
            var glow=WingZone==1?orchardLight:lungLight;
            m.Spire(down*.4f,up*.22f,1.03f,.86f,iron,12);
            m.Spire(up*.22f,up*.33f,.86f,.61f,brass,12);
            m.Spire(up*.33f,up*.84f,.48f,.43f,iron,8);
            m.Spire(up*.84f,up*.95f,.67f,.78f,silver,12);
            m.Spire(up*.95f,up*.98f,.78f,.02f,iron,12);
            m.Orbit(up,.47f,.055f,glow,24);
            for(int i=0;i<8;i++){
                var turn=Quaternion.Euler(0,i*45,0);
                var edge=turn*forward;
                m.Beam(up*.9f+edge*.7f,up*1.13f+edge*.84f,.1f,brass);
                m.Block(up*1.13f+edge*.84f,new Vector3(.21f,.11f,.18f),silver,turn);
                if(WingZone==2)m.Beam(up*1.08f,up*1.08f+edge*.66f,.087f,brass);
            }
            if(WingZone==1){
                for(int i=-1;i<=1;i++){
                    var tilt=up*(i==0?.97f:.6f)+right*i*.27f;
                    var start=up+right*i*.24f;
                    m.Spire(start,start+tilt*.59f,.06f,.19f,brass,5);
                    m.Spire(start+tilt*.59f,start+tilt,.19f,.004f,glow,5);
                }
            }else{
                m.Spire(up,up*1.23f,.25f,.17f,silver,8);
                m.Spire(up*1.23f,up*1.25f,.17f,.003f,glow,8);
                for(int i=0;i<16;i++){
                    Vector3 Rim(int j)=>up*1.08f+Quaternion.Euler(0,j*22.5f,0)*forward*.67f;
                    m.Beam(Rim(i),Rim(i+1),.088f,brass);
                }
            }
            var dial=m.Finish(WingZone==1?"Orchard   /   roost chime":"Red Lung   /   relief valve");
            wingDial=dial.transform;
            dialMesh=dial.GetComponent<MeshFilter>().sharedMesh;
            wingDial.position=city.Surface(WingDial);
        }

        void DisposeWingDetour()
        {
            if(dialMesh)Destroy(dialMesh);
            if(dialMetal)Destroy(dialMetal);
            if(wingDial)Destroy(wingDial.gameObject);
        }

        bool TryWingDetour(Intent input)
        {
            if(!CampaignRun || !GuildLesson || BonusFight)return false;
            if(!wingDial)BuildWingDial();
            if(run.routeChoice!=0)return false;

            var target=WingDial;
            var color=WingZone==1?orchardLight:lungLight;
            float d=(pos-target).sqrMagnitude;
            fx.Ring(target+up*.13f,1.12f,.069f,color);
            for(int i=0;i<3;i++){
                float a=clock*1.2f+i*2*PI/3;
                var axis=At(Sin(a),Cos(a));
                fx.Ring(target+up*(1.25f+.09f*Sin(clock*3)),.59f,.076f,color,axis,85,.43f);
            }
            if(d>2.26f*2.26f)return false;
            bool orchard=WingZone==1;
            hint=Interact(orchard?"Silence the roost   ·   Ground foes replace bats":"Vent the furnace   ·   Disable floor blasts");
            if(input.use){
                run.routeChoice=WingZone;
                fx.Wave(target+up*.3f,4.1f,color,.55f,.12f,inward:true);
                fx.Spray(target+up*1.2f,color,22,5);
                music.Cue("interact");
                Say(orchard?"The roost falls silent. Biters will answer in place of bats.":
                    "Pressure drains into the channels. The floor is safe for this assault.",4.6f);
                Camp(checkpointIndex);
                if(GuildDriving)Debug.Log("CV wing detour "+run.routeChoice);
            }
            return true;
        }
    }
}
