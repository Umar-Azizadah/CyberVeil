using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        const int ChoirBit=32, EdgeBit=64, WireBit=128;
        int selectedVow;
        int ActiveVow=>profile!=null&&profile.endings!=0?selectedVow:0;
        void CycleVow()
        {
            if(profile.endings==0)return;
            selectedVow=(selectedVow+1)%(profile.vowsWon==0?3:4);
            music.Cue("interact");
        }

        internal static int Pool(int memories,int learned)=>31|((memories&4)!=0?ChoirBit:0)|
            ((memories&learned&1)!=0?EdgeBit:0)|((memories&learned&2)!=0?WireBit:0);
        int EligibleRelics=>Pool(profile.memories,profile.learned);
        float choirLife, edgeLife, wireLife;
        Foe wireA, wireB;
        bool edgeMarked;

        void ResetHeirlooms()
        {
            choirLife=edgeLife=wireLife=0;
            wireA=wireB=null;
            edgeMarked=false;
        }

        void ArmChoir()
        {
            if((run.relics&ChoirBit)!=0)choirLife=5;
        }

        void SoundChoir()
        {
            if(choirLife<=0)return;
            choirLife=0;
            EchoStrike(pos,5.7f,39,amber,zero);
            if(testing)Debug.Log("QA Press Choir rang");
            if((run.awakened&ChoirBit)==0||seamTime<=0||ToSeam(pos,seamStart,seamEnd)>5.7f*5.7f)return;
            var dir=(seamEnd-seamStart).normalized;
            var a=city.Move(seamStart,-dir*4);
            var b=city.Move(seamEnd,dir*4);
            fx.Strand(a+up,b+up,amber,clock);
            for(int i=0;i<=8;i++)fx.Wave(Lerp(a,b,i/8f)+up*.38f,1.55f,amber,.32f,.09f);
            foreach(var e in foes)
                if(Available(e)&&ToSeam(e.p,a,b)<3.24f)
                    Damage(e,52,amber,dir*6,Strike.Finish,true);
            if(testing)Debug.Log("QA Press Choir seam");
        }

        void OnPhantom(Foe e)
        {
            if((run.relics&EdgeBit)==0)return;
            if(edgeLife<=0)edgeMarked=false;
            edgeMarked|=e.fracture>0;
            edgeLife=5;
        }

        void BeginPull()
        {
            wireA=wireB=null;
            wireLife=0;
        }

        void OnPull(Foe e)
        {
            if((run.relics&WireBit)==0||!Available(e))return;
            if(wireA==null)wireA=e;
            else if(wireB==null){
                wireB=e;
                wireLife=4;
                music.Cue("secret");
            }
        }

        // Called once per primary axe contact. Generated cuts never notify this method.
        void OnAxeHit(Foe e,float damage,Strike strike)
        {
            if(wireLife>0&&(wireA==e||wireB==e)){
                Foe other=wireA==e?wireB:wireA;
                wireLife=0;
                if(Available(other)){
                    fx.Wave(other.p+up,1.5f,amber,.22f,.13f);
                    Damage(other,damage,amber,(other.p-e.p).normalized*4,Strike.Finish,true);
                    if(testing)Debug.Log("QA Heartwire shared");
                    if((run.awakened&WireBit)!=0&&(e.hp<=0||other.hp<=0)){
                        fx.Strand(e.p+up,other.p+up,amber,clock);
                        foreach(var t in foes)
                            if(t!=e&&t!=other&&Available(t)&&ToSeam(t.p,e.p,other.p)<4)
                                Damage(t,75,amber,zero,Strike.Finish,true);
                    }
                }
            }
            if(edgeLife<=0||strike!=Strike.Return)return;
            edgeLife=0;
            var aim=(e.p-pos).normalized;
            var behind=city.Move(e.p,aim*1.8f);
            fx.Wave(behind+up,3.8f,counterBlue,.31f,.21f,-aim,168);
            music.Cue("phantom");
            bool pass=(run.awakened&EdgeBit)!=0&&(edgeMarked||e.fracture>0);
            Foe next=null;
            float best=100;
            foreach(var t in foes){
                if(!Available(t))continue;
                Vector3 offset=t.p-behind;
                if(offset.sqrMagnitude<14.44f&&Dot(offset,aim)<=0)
                    Damage(t,54,counterBlue,-aim*4,Strike.Return,true);
                if(!pass||t==e||!Available(t))continue;
                float dist=(t.p-e.p).sqrMagnitude;
                if(dist<best){best=dist;next=t;}
            }
            if(next!=null){
                next.fracture=3.2f;
                fx.Strand(e.p+up,next.p+up,frost,clock);
            }
            if(testing)Debug.Log("QA Borrowed Edge return");
        }

        void TickHeirlooms(float dt)
        {
            if(choirLife>0){
                choirLife-=dt;
                fx.Ring(pos+up*.25f,1.02f,.053f,amber,knight.transform.forward,278);
            }
            if(edgeLife>0){
                edgeLife-=dt;
                fx.Ring(pos+up,1.16f,.09f,counterBlue,-knight.transform.forward,89,.42f);
            }
            if(wireLife<=0)return;
            if(!Available(wireA)||!Available(wireB)){wireLife=0;return;}
            wireLife-=dt;
            fx.Strand(wireA.p+up*.75f,wireB.p+up*.75f,aquaGlow,clock);
        }
    }
}
