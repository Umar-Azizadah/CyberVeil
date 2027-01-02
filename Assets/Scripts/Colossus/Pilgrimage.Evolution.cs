using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Each choice changes how an action behaves in the crowd. Generated
        // hits never route through OnAxeHit or prime the next chain.
        internal static readonly int[] links={BellBit,WireBit,LodestoneBit,AfterimageBit,SutureBit,WakeBit};
        internal static readonly string[] evolutions={"Toll","Arc","Iron Moon","Backdraft","Red Feast","Glass Rain"};
        readonly int[] growthSlots=new int[6];
        readonly Foe[] conductive=new Foe[5];
        int growthCount,growthIndex,streak,bestStreak;
        float chainClock,cinderLife,orbitBeat,arcLife;
        Vector3 cinder,arcRoot;
        int jumps;
        int Rank(int id)=>(run.growth>>(id*2))&3;
        bool Linked(int id)=>(run.relics&links[id])!=0;
        int GrowthLevel{
            get{
                int total=0;
                for(int i=0;i<links.Length;i++)total+=Rank(i);
                return total;
            }
        }
        // A clean six-kill opening always earns its first choice, even without a shield bearer.
        int NextLevel=>(GuildRun?6:7)+GrowthLevel;
        void ResetEvolution()
        {
            growthCount=growthIndex=streak=bestStreak=jumps=0;
            chainClock=cinderLife=orbitBeat=arcLife=0;
        }

        void Harvest(Foe e,bool primary)
        {
            run.hiveKills++;
            // Legacy XP and its overflow stay out of campaign combat.
            if(!CampaignRun){
                int reward=e.kind==Bearer?2:1;
                int ceiling=NextLevel+3;
                if(run.experience>=ceiling){
                    if(primary)Feed(2);
                }else run.experience=Min(ceiling,run.experience+reward);
            }
            if(chainClock<=0)streak=0;
            chainClock=2.9f;
            bestStreak=Max(bestStreak,++streak);
            if(CampaignRun)return;
            int feast=Rank(4);
            if(feast==0||!primary)return;
            if(surge>0)surge=Min(7,surge+.12f*feast);
            else Feed(feast*2);
            if(Linked(4)&&(run.vow&2)==0&&streak%3==0){
                hp=Min(MaxHealth,hp+3);
                fx.Wave(pos+up*.4f,1.8f,aquaGlow,.35f,.12f,inward:true);
            }
        }

        void BurstCrowd(Vector3 center,float radius,float damage,Color tint,bool mark=false)
        {
            fx.Wave(center+up*.32f,radius,tint,.32f,.14f);
            foreach(var other in foes){
                if(!ActiveDefender(other)||!Available(other))continue;
                var d=other.p-center;
                if(d.sqrMagnitude>radius*radius)continue;
                Damage(other,damage,tint,d.normalized*4,Strike.Finish,true);
                if(mark&&other.hp>0)other.fracture=Max(other.fracture,2.45f);
            }
        }

        void EvolvedHit(Foe e,bool heavy)
        {
            if(CampaignRun||!ActiveDefender(e))return;
            int toll=Rank(0);
            if(heavy&&toll>0)BurstCrowd(e.p,4.7f+toll*.52f,13+toll*8,amber,Linked(0));
            int arc=Rank(1);
            if(arc==0)return;
            arcLife=.21f;arcRoot=e.p+up;
            var head=e.p;
            jumps=0;
            while(jumps<arc+1+(Linked(1)?1:0)){
                float range=41;
                Foe best=null;
                foreach(var next in foes){
                    if(next==e||!ActiveDefender(next)||!Available(next)||
                       System.Array.IndexOf(conductive,next,0,jumps)>=0)continue;
                    float d=(head-next.p).sqrMagnitude;
                    if(d>=range)continue;
                    range=d;best=next;
                }
                if(best==null)break;
                Damage(best,9+arc*4,frost,zero,Strike.Return,true);
                conductive[jumps++]=best;
                head=best.p;
            }
        }

        void LeaveCinder()
        {
            if(CampaignRun){GuildBlink();return;}
            if(!InWave||Rank(3)==0)return;
            cinder=pos;cinderLife=.37f;
        }
        void TickEvolution(float dt)
        {
            chainClock-=dt;
            if(CampaignRun){TickTechniques(dt);return;}
            if(!InWave){cinderLife=arcLife=orbitBeat=chainClock=0;return;}
            if(arcLife>0){
                arcLife-=dt;
                var last=arcRoot;
                for(int i=0;i<jumps;i++){
                    var target=conductive[i].p+up;
                    fx.Strand(last,target,frost,clock);
                    last=target;
                }
            }
            if(cinderLife>0){
                cinderLife-=dt;
                float radius=Linked(3)?5.5f:3.95f;
                fx.Ring(cinder+up*.15f,radius,.08f,frost);
                if(cinderLife<=0)BurstCrowd(cinder,radius,17+Rank(3)*15,frost);
            }
            int moons=Rank(2);
            if(moons==0)return;
            orbitBeat-=dt;
            for(int i=0;i<moons;i++){
                float angle=clock*3.7f+i*2*PI/moons;
                var dir=At(Cos(angle),Sin(angle));
                var mid=pos+dir*3.45f;
                fx.Ring(pos+up*.79f,3.45f,.105f,veil,dir,38,.12f);
                fx.Ring(mid+up*.79f,.35f,.14f,amber,dir,210,.19f);
                if(orbitBeat>0)continue;
                foreach(var e in foes){
                    if(!ActiveDefender(e)||!Available(e)||(mid-e.p).sqrMagnitude>3.45f)continue;
                    Damage(e,20,veil,Linked(2)?(pos-e.p)*4:zero,Strike.Return,true);
                }
            }
            if(orbitBeat<=0)orbitBeat=.16f;
        }

        void ShatterRiposte()
        {
            if(CampaignRun){
                if(Rank(5)==2)blinkCD=0;
                if(Rank(5)==3)hp=Min(MaxHealth,hp+6);
                return;
            }
            if(InWave&&Rank(5)>0)
                BurstCrowd(pos,Linked(5)?9:6,28+17*Rank(5),aquaGlow);
        }
        void OfferEvolution()
        {
            int n=0;
            var rng=new System.Random(unchecked(run.seed+9241*GrowthLevel));
            for(int i=0;i<links.Length;i++){
                if(Rank(i)==3)continue;
                int slot=rng.Next(++n);
                growthSlots[n-1]=growthSlots[slot];
                growthSlots[slot]=i;
            }
            // Teach the first link through a working pair, keeping the other two rolls seeded.
            if(GuildRun&&GrowthLevel==0){
                for(int i=0;i<n;i++){
                    if(!Linked(growthSlots[i]))continue;
                    (growthSlots[0],growthSlots[i])=(growthSlots[i],growthSlots[0]);
                    break;
                }
            }
            growthCount=Min(3,n);
            growthIndex=0;
            music.Cue("secret");
            SetPage(Page.Evolve);
            if(GuildRun&&!run.evolving){
                run.restRank=volley;
                run.evolving=true;
                Camp(checkpointIndex);
            }
        }
        void TakeEvolution(int slot)
        {
            if(page!=Page.Evolve||slot<0||slot>=growthCount)return;
            int id=growthSlots[slot];
            if(run.experience<NextLevel||Rank(id)>=3)return;
            run.experience-=NextLevel;
            run.growth+=1<<(id*2);
            invincible=Max(invincible,.46f);
            buffer=heavyBuffer=dodgeBuffer=0;
            fx.Wave(pos+up*.24f,3.7f,SigilColor(links[id]),.42f,.12f,inward:true);
            music.Cue("interact");
            if(testing)Debug.Log($"QA evolution {evolutions[id]} {Rank(id)} level {GrowthLevel} chain {bestStreak}");
            SetPage(Page.Run);
            if(GuildRun){
                run.evolving=false;
                Camp(checkpointIndex);
            }
        }
        void ChooseEvolution(Gamepad gp,bool ok)
        {
            bool left=Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A)||
                gp!=null&&(gp.leftShoulder.wasPressedThisFrame||gp.dpad.left.wasPressedThisFrame||gp.leftStick.left.wasPressedThisFrame);
            bool right=Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D)||
                gp!=null&&(gp.rightShoulder.wasPressedThisFrame||gp.dpad.right.wasPressedThisFrame||gp.leftStick.right.wasPressedThisFrame);
            if(left||right){
                growthIndex=(growthIndex+(left?growthCount-1:1))%growthCount;
                music.Cue("ui");
            }
            if(elapsed<.2f)return;
            for(int i=0;i<growthCount;i++)
                if(Input.GetKeyDown(KeyCode.Alpha1+i)){TakeEvolution(i);return;}
            if(ok)TakeEvolution(growthIndex);
        }
        internal static string GrowthText(int i,int level)=>i switch{
            0=>$"Heavy hits erupt for {13+8*level} damage.",
            1=>$"Arc to {level+1} more foes per swing.",
            2=>level==1?"A blade orbits you.":$"{level} blades orbit you.",
            3=>$"Blink leaves a {17+15*level} damage blast.",
            4=>$"Kills extend Surge by {level*.12f:F2}s.",
            _=>$"Ripostes burst for {28+17*level} damage."
        };
        internal static string GrowthLink(int i)=>i switch{
            0=>"The blast fractures survivors.",1=>"Lightning jumps once more.",
            2=>"Blades drag enemies inward.",3=>"The blast reaches farther.",
            4=>"Every third kill in a chain heals.",_=>"Shards reach farther."
        };

        void DrawEvolution()
        {
            float mid=width*.5f,w=Min(328,(width-56)/3);
            Box(0,0,width,720,Fade(ink,.94f));
            Center("Evolve",114,37,paper,true);
            Center(GrowthLevel==0?"Kills earn powers for this expedition.":"Wave power   /   "+(GrowthLevel+1),153,18,gold);
            for(int i=0;i<growthCount;i++){
                float cx=mid+w*(i-(growthCount-1)*.5f),x=cx-w*.5f;
                int id=growthSlots[i],sigil=links[id];
                var rect=new Rect(x,187,w,251);
                bool selected=i==growthIndex,hot=!testing&&!pad&&rect.Contains(Event.current.mousePosition);
                var tint=SigilColor(sigil);
                if(selected||hot)Stamp(halo,cx,270,315,Fade(tint,selected?.22f:.12f));
                float y=269+SmoothStep(18,0,(elapsed-.043f*i)*5);
                Medal(cx,y,sigil,selected?152:125,tint,selected?1:.2f);
                Label(evolutions[id],x,363,w,24,selected?paper:tint,true,TextAnchor.MiddleCenter);
                Label(GrowthText(id,Rank(id)+1),x,396,w,w<289?16:18,paper,false,TextAnchor.MiddleCenter);
                for(int k=0;k<3;k++)Gem(cx+17*(k-1),428,k==Rank(id)?8:5,k<Rank(id)?paper:k==Rank(id)?tint:Fade(dim,.3f));
                if(!pad)Label((i+1).ToString(),x,197,w,16,selected?gold:dim,false,TextAnchor.MiddleCenter);
                if(!testing&&GUI.Button(rect,GUIContent.none,GUIStyle.none))growthIndex=i;
            }
            int key=growthSlots[growthIndex];
            if(Linked(key))Center(SigilName(links[key])+"   /   "+GrowthLink(key),493,20,seaglass);
            else Center("Pairs with "+SigilName(links[key]),493,19,dim);
            if(Command(Key("Enter","A"),"Take "+evolutions[key],mid-145,567,290,true,SigilColor(links[key]))&&elapsed>.2f)TakeEvolution(growthIndex);
            Center(Key("A  /  D     Select","LB  /  RB     Select"),625,16,dim);
        }

        void ResponseHud()
        {
            if(!InWave&&aftermath<=0)return;
            float x=width-232;
            Argent.Mist(new Rect(x-77,-28,360,161));
            Argent.Rule(x-6,18,204,Argent.Violet);
            Label(InWave?EliteHunt?"Elite hunt":$"Wave   {volley} / {packCount}":"Cleared",x,46,120,20,paper,true);
            bool countFoes=InWave&&(CampaignRun||volley==packCount&&(response==4||GuildRun&&run.depth==2));
            int remaining=survivors;
            if(countFoes&&GuildRun)
                foreach(var e in foes)
                    if(e.hp>0&&LocalDefender(e)&&(!CampaignRun||!IsGuardian(e)||volley==packCount))remaining++;
            string status=!InWave?(run.hiveKills-lastWaveKills)+" slain":countFoes?remaining+" left":GrowthLevel==0?"XP":"Lv. "+GrowthLevel;
            Label(status,x+113,46,75,18,seaglass,false,TextAnchor.MiddleRight);
            int total=openingCount+(CampaignRun?namedCount:GuildRun?1:0);
            float progress=countFoes?1-remaining/(float)Max(1,total):run.experience/(float)NextLevel;
            Bar(x,68,188,4,InWave?progress:1,seaglass);
            if(chainClock>0&&streak>=3)Label(streak+"  chain",x,96,188,19,paper,false,TextAnchor.MiddleRight);
        }
    }
}
