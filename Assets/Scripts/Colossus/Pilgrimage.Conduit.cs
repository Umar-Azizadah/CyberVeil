using UnityEngine;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Two pairs of lamps in each chamber shares the four live circuit materials.
        readonly Material[] filaments=new Material[4];
        readonly Vector3[] stations={At(0,-14),At(-32,19),At(32,19),At(0,42)};
        static readonly Vector3 returnPoint=At(-2.35f,42);
        Material fitting,brass;
        float extraction;
        bool extracted;

        static Vector3 LampOffset(int i)=>right*(i%2==0?-2.35f:2.35f)+forward*(i<2?0:3.55f);

        void InitConduit()
        {
            fitting=new Material(lit){name="Smoked iron"};
            fitting.SetColor("_BaseColor",new Color(.17f,.13f,.22f));
            fitting.SetFloat("_Metallic",.6f);
            brass=new Material(lit){name="Votive brass"};
            brass.SetColor("_BaseColor",new Color(.87f,.57f,.25f));
            brass.SetFloat("_Metallic",.45f);
            var lamp=Resources.Load<GameObject>("Forge/Lamp");
            for(int i=0;i<4;i++){
                filaments[i]=new Material(unlit){name="City circuit "+(i+1)};
                foreach(var place in stations){
                    var fixture=Instantiate(lamp,city.Surface(place+LampOffset(i)),
                        Quaternion.identity,transform);
                    fixture.name="City lamp "+(i+1);
                    fixture.transform.localScale*=.88f;
                    foreach(var r in fixture.GetComponentsInChildren<Renderer>()){
                        var slots=r.sharedMaterials;
                        for(int j=0;j<slots.Length;j++){
                            string key=slots[j]?slots[j].name.Split('.')[0]:"";
                            slots[j]=key switch{
                                "Glow" or "Light"=>filaments[i],
                                "Brass" or "Gold"=>brass,
                                _=>fitting
                            };
                        }
                        r.sharedMaterials=slots;
                    }
                }
            }
        }

        void DisposeConduit()
        {
            foreach(var mat in filaments)if(mat)Destroy(mat);
            if(fitting)Destroy(fitting);
            if(brass)Destroy(brass);
        }

        void DrawConduit(float dt)
        {
            int count=run?.corruption??0;
            for(int i=0;i<4;i++){
                bool dark=i<count;
                filaments[i].SetColor("_BaseColor",dark?new Color(.095f,.035f,.12f):
                    new Color(3.1f,1.46f,.32f)*(1+.35f*contraction));
            }
            if(page!=Page.Run)return;
            if(extraction>0){
                extraction=Max(0,extraction-dt);
                var socket=stations[checkpointIndex<=3?checkpointIndex:3];
                var lamp=socket+LampOffset(extracted?count-1:count)+up*1.72f;
                fx.Strand(lamp,pos+up,extracted?veil:aquaGlow,clock);
                fx.Ring(lamp,.32f+.75f*(1-extraction),.055f*extraction,extracted?veil:aquaGlow);
            }
            if(!CanReturn||Distance(pos,returnPoint)>15)return;
            fx.Ring(returnPoint+up*.18f,1.46f,.07f,aquaGlow);
            fx.Ring(returnPoint+up*(1.51f+.32f*Sin(clock*2)),.53f,.055f,aquaGlow);
            fx.Strand(returnPoint+up*1.7f,returnPoint+right*4.7f+up*1.7f,aquaGlow,clock);
        }

        bool CanReturn=>run!=null&&!ForkCombat&&!run.returned&&run.corruption>(run.vow&1)&&!city.Closed(2);
        bool ReturnCurrent(Intent cmd)
        {
            if(!CanReturn||engaged||Distance(pos,returnPoint)>3.4f||stitcher!=null||courier!=null)return false;
            string price=run.latestAwakened!=0?SigilName(run.latestAwakened)+" awakening":"the wound's gift";
            hint=Interact("Restore a lamp   /   Lose "+price+" and one notch");
            if(!cmd.use)return false;
            run.corruption--;
            run.returned=true;
            if(run.latestAwakened!=0)run.awakened&=~run.latestAwakened;
            else if(gardenChoice==2)gardenChoice=3;
            run.latestAwakened=0;
            extraction=1;
            extracted=false;
            music.Cue("secret");
            fx.Wave(returnPoint+up*.15f,5,aquaGlow,.75f,.16f);
            Say("Light climbs the veins. A window opens far above.",4);
            Camp(3);
            if(testing)Debug.Log($"QA returned current, corruption={run.corruption} awakened={run.awakened}");
            return true;
        }
    }
}
