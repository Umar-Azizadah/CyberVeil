using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        bool suspendProbe,resumeProbe,soakProbe,hudProbe;
        bool saveProbe=>suspendProbe||resumeProbe;
        readonly HashSet<string> hudShots=new();

        void InitExpeditionProbe()
        {
            string[] args=Environment.GetCommandLineArgs();
            suspendProbe=Array.IndexOf(args,"-cvSuspend")>=0;
            resumeProbe=Array.IndexOf(args,"-cvResume")>=0;
            soakProbe=Array.IndexOf(args,"-cvSoak")>=0;
            hudProbe=Application.isEditor||Array.IndexOf(args,"-cvHud")>=0;
            if(suspendProbe||soakProbe){
                ExpeditionStore.SelfTest();
                CheckDraftMigration();
                Debug.Log("QA PASS storage migration / M2 pending draft / M3 fork / interrupted write / backup / newer schema");
            }
        }

        void CaptureHud()
        {
            if(!hudProbe||elapsed<.48f)return;
            string label=page switch{
                Page.Draft=>"Draft"+run.drafts,
                Page.Run when Initiation&&pairAwake=>"Pair",
                Page.Run when Initiation&&engaged&&pos.z> -18=>"Lesson",
                Page.Run when !InWave&&WaveWon(0)&&run.drafts==1&&pos.z> -8&&Mathf.Abs(pos.x)>5=>"Branch",
                Page.Run when InWave&&fighting>1=>"Horde"+response,
                Page.Run when waveLive=>"Pressure",
                Page.Run when spineActive=>"Patrol",
                Page.Run when counterTime>0=>"Blink",
                Page.Run when district==2=>"Orchard",
                Page.Run when awakeBoss=>"Vesper",
                Page.Run when CanReturn&&Vector3.Distance(pos,returnPoint)<3.4f=>"Conduit",
                _=>page.ToString()
            };
            if(hudShots.Add(label))ScreenCapture.CaptureScreenshot(Path.Combine(capturePath,"HUD-"+label+".png"));
        }

        static void Expect(bool condition,string check)
        {
            if(!condition)throw new InvalidOperationException("Expedition QA failed: "+check);
        }

        // Real schema 2 shape. Missing fields matter here, so don't construct
        // the fixture with the current ExpeditionRun serializer.
        static void CheckDraftMigration()
        {
            const string oldSave=
                "{\"schema\":2,\"active\":true,\"payload\":\"{\\\"learned\\\":2,\\\"memories\\\":4,\\\"endings\\\":0,"+
                "\\\"deaths\\\":2,\\\"remembrances\\\":1,\\\"lastPack\\\":1,\\\"lastDeath\\\":\\\"Hammer blow\\\","+
                "\\\"run\\\":{\\\"id\\\":\\\"m2-relaunch\\\",\\\"seed\\\":6893,\\\"checkpoint\\\":2,\\\"currents\\\":2,"+
                "\\\"memories\\\":4,\\\"seals\\\":0,\\\"garden\\\":0,\\\"route\\\":2,\\\"relics\\\":2,\\\"awakened\\\":2,"+
                "\\\"latestAwakened\\\":2,\\\"drafts\\\":1,\\\"pack\\\":1,\\\"corruption\\\":1,\\\"rerolls\\\":0,"+
                "\\\"lung\\\":false,\\\"returned\\\":false,\\\"shieldSpent\\\":false,\\\"pending\\\":true,"+
                "\\\"courierStopped\\\":false,\\\"hp\\\":94,\\\"veil\\\":35,\\\"fallen\\\":[\\\"f6\\\",\\\"f7\\\",\\\"f8\\\",\\\"f9\\\"],"+
                "\\\"offers\\\":[4,1]}}\",\"checksum\":\"v7vR7SCO1YLBwBgtIpOf/ncqjBkwwYPCC8VROHU9QDM=\"}";
            string folder=Path.Combine(Path.GetTempPath(),"CyberVeil-draft-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try{
                string path=Path.Combine(folder,"expedition.json");
                File.WriteAllText(path,oldSave);
                var slot=new ExpeditionStore(folder);
                var data=slot.Load(false);
                var earlier=data.run;
                Expect(!slot.Blocked&&earlier!=null&&earlier.id=="m2-relaunch"&&earlier.lastWing==2&&
                    earlier.pending&&earlier.offers.Length==2&&earlier.offers[0]==4&&earlier.offers[1]==1&&
                    earlier.fallen.Length==4&&earlier.fallen[0]=="f6"&&earlier.currents==2&&earlier.hp==94&&
                    earlier.fork==0&&!earlier.frontCleared&&!earlier.finalDraft,"M2 unspent wing draft");
                data.run=new ExpeditionRun{
                    seed=6893,route=2,pack=2,lungPack=2,crossingPack=2,spinePack=1,frontSide=1,
                    currents=3,checkpoint=3,seals=7,lastWing=1,fork=2,conduitWon=true,
                    drafts=3,corruption=3,relics=25,awakened=25,latestAwakened=16,suture=true,
                    waves=15,hiveKills=71,experience=8,growth=201,pending=true,offers=new[]{4,2},courierCalls=6,repairs=4,rerolls=1
                };
                data.learned=3;
                slot.Save(data);
                var restored=slot.Load(false);
                Expect(!slot.Blocked&&JsonUtility.ToJson(data.run)==JsonUtility.ToJson(restored.run)&&
                       restored.learned==3&&restored.deaths==2,"M3 late draft round trip");
                Expect(File.ReadAllText(path+".bak")==oldSave,"preserve previous save on migration");
            }finally{
                foreach(string file in Directory.GetFiles(folder))File.Delete(file);
                Directory.Delete(folder);
            }
        }

        void AssertRebuilt()
        {
            if(GuildRun){
                Expect(run.knightId==ExpeditionStore.Founder&&!profile.founderFallen&&run.id!=profile.result.runId,"available founder");
                Expect(run.depth==1&&run.cargo==0&&run.cleared==0&&run.drafts==0&&run.relics==0&&
                    run.corruption==0&&run.waves==0&&run.hiveKills==0&&run.growth==0&&run.experience==0&&
                    run.currents==0&&run.seals==0&&run.memories==0&&run.fallen.Length==0&&
                    hp==100&&gauge==0&&surge==0&&phantomCD==0&&blinkCD==0&&gravityCD==0,"clean deployment");
                Expect(Initiation||page==Page.Draft&&run.pending,"opening or returning draft");
                Debug.Log("QA PASS guild redeploy "+run.id);
                return;
            }
            Expect(page==Page.Draft&&run.drafts==0&&run.relics==0&&run.corruption==0&&run.pending,"fresh draft");
            Expect(!InWave&&run.growth==0&&run.experience==0&&run.hiveKills==0&&run.waves==0,"reset waves");
            Expect(run.currents==0&&run.seals==0&&run.garden==0&&!run.lung&&run.memories==0,"clear run");
            Expect(run.fork==0&&!run.conduitWon&&!run.finalDraft&&!run.frontCleared&&!run.suture&&
                   run.rerolls==0&&run.awakened==0&&run.fallen.Length==0&&!SpineBusy&&!ForkCombat,
                   "clear fork, patrol and temporary effects");
            Expect(pos==camps[0]&&hp==100&&gauge==0&&profile.deaths>0&&Learned(0),"Nave retains Phantom");
            for(int j=0;j<4;j++)Expect(city.Closed(j),"gate "+j);
            for(int j=0;j<5;j++)Expect(!found[j]&&city.shrines[j].gameObject.activeSelf,"shrine "+j);
            foreach(var e in foes){
                bool reserve=e.room==5||e.room==7||e.room==10;
                bool visible=!reserve&&e.room!=6&&!Sleeping(e);
                Expect(e.hp==(reserve?0:e.life)&&e.rig.gameObject.activeSelf==visible,"spawn "+e.id);
            }
            Debug.Log($"QA reconstructed at Nave, learned={profile.learned}, last={profile.lastDeath}");
        }

        void CheckSuspended()
        {
            var saved=store.Load(false);
            Expect(!store.Blocked&&saved.run!=null&&saved.run.currents==1&&saved.run.checkpoint==1&&
                saved.run.drafts==2&&!saved.run.pending&&saved.run.hp==hp&&saved.run.veil==gauge&&
                JsonUtility.ToJson(saved.run)==JsonUtility.ToJson(run),"suspend");
            Debug.Log($"QA PASS suspended {run.id}, hp={hp}, veil={gauge}");
            FinishTest(0);
        }

        void CheckResume()
        {
            var expected=new ExpeditionRun{seed=run.seed};
            expected.Plan();
            Expect(page==Page.Run&&checkpointIndex==1&&found[0]&&!found[1]&&Learned(0)&&
                run.drafts==2&&!run.pending&&run.relics!=0&&WaveWon(0)&&WaveWon(1)&&GrowthLevel>0&&Names==2&&RoomCleared(1)&&
                hp==run.hp&&gauge==run.veil&&run.lungPack==expected.lungPack&&
                run.crossingPack==expected.crossingPack&&run.spinePack==expected.spinePack&&
                run.frontSide==expected.frontSide&&!SpineBusy&&run.fork==0,"relaunch");
            step=7;
            Debug.Log($"QA resumed {run.id}, hp={hp}, veil={gauge}");
        }

        void ProbeHeirlooms()
        {
            Expect(Pool(7,3)==255&&Pool(7,0)==63&&Pool(2,1)==31,"memory gates");
            int before=profile.endings;
            profile.endings=1;
            CycleVow();Expect(ActiveVow==1,"price");
            CycleVow();Expect(ActiveVow==2,"famine");
            CycleVow();Expect(ActiveVow==0,"combined vow locked");
            profile.endings=before;
            var a=foes[0];var b=foes[1];var c=foes[2];
            var saved=run;
            run=new ExpeditionRun{relics=255,awakened=255,corruption=4};
            pos=At(0,0);a.p=At(-3,0);b.p=At(3,0);c.p=At(0,0);
            a.hp=b.hp=c.hp=160;
            BeginPull();OnPull(a);OnPull(b);
            a.hp=0;
            OnAxeHit(a,40,Strike.Forehand);
            Expect(b.hp==120&&c.hp==85&&wireLife==0,"shared strike and wire break");
            b.fracture=2;
            OnPhantom(b);OnAxeHit(b,28,Strike.Return);
            Expect(b.hp==66&&c.fracture>0&&edgeLife==0,"edge transfers fracture");
            ArmChoir();seamStart=Vector3.left*2;seamEnd=Vector3.right*2;seamTime=1;
            SoundChoir();
            Expect(choirLife==0&&c.hp<=0&&gauge==0,"choir travels the seam without generating Veil");
            run=saved;
            ResetWorld();
            SetPage(Page.Draft);
            Debug.Log("QA PASS memory gating, vows, Heartwire, Borrowed Edge and Press Choir");
        }

        void ProbeOpening()
        {
            Begin(false);
            Expect(Initiation&&page==Page.Run&&run.drafts==0&&Sleeping(foes[1])&&
                !Sleeping(foes[0])&&pos.z< -30,"first visit starts on foot");
            Begin(true);
            Expect(Initiation&&run.drafts==0,"unclaimed opening restored");
            var shield=swarm.Find(x=>x.kind==Bearer);
            shield.Reset();
            shield.hp=180;
            shield.p=At(0,0);pos=At(0,-2);
            shield.rig.transform.forward=Vector3.back;
            shield.wind=shield.duration=.86f;
            Damage(shield,30,amber,Vector3.forward*3,Strike.Forehand);
            Damage(shield,30,amber,Vector3.forward*3,Strike.Finish,true);
            Expect(shield.wind>0&&shield.fauna.open<=0&&shield.hp>150,"shield holds against glancing cuts");
            Damage(shield,30,amber,Vector3.forward*3,Strike.Charge);
            Expect(shield.wind==0&&shield.fauna.open>0&&shield.hp<=130,"heavy breaks a rush");
            shield.hp=0;
            ProbeFauna();
            // Exercise the obstructed camera path through the moving pump
            // across a complete crank rotation and a full orbit of the hero.
            var pivot=city.Surface(At(30,14));
            var lens=eye.transform;
            var original=lens.position;
            int obscured=0;
            for(int i=0;i<72;i++){
                lens.position=pivot+Vector3.up*6.6f+Quaternion.Euler(0,i*5,0)*Vector3.back*9.6f;
                chancel.Tick(pivot,i*.14f);
                obscured+=chancel.CheckSight(pivot);
            }
            Expect(obscured>0,"camera sweep intersects pump");
            lens.position=original;
            chancel.Tick(pos,clock);
            Debug.Log($"QA PASS first visit, shield stagger and 72 Lung angles, {obscured} occlusions");
            profile.run=null;
            run=null;
        }

        void ProbeWaves()
        {
            var saved=run;
            run=new ExpeditionRun{seed=5122,corruption=4,route=1};
            for(int zone=0;zone<5;zone++){
                response=zone;
                volley=0;packCount=3;
                for(int n=0;n<packCount;n++){
                    pos=WaveCenter;
                    QueueRank();
                    int count=0;
                    foreach(var e in swarm)if(e.spawn>0){
                        Expect(city.Walk(e.home),"spawn "+zone+"/"+e.id+" at "+e.home);
                        e.spawn=0;count++;
                    }
                    Expect(count>=10&&count==openingCount,"wave roster "+zone);
                }
            }
            for(int level=0;level<18;level++){
                run.experience=NextLevel;
                OfferEvolution();
                Expect(growthCount>0&&growthCount<=3,"choice size");
                for(int k=0;k<growthCount;k++)
                    Expect(Rank(growthSlots[k])<3&&Array.IndexOf(growthSlots,growthSlots[k])==k,"distinct choices");
                TakeEvolution(level%growthCount);
                Expect(GrowthLevel==level+1&&run.experience==0,"one rank per draft");
            }
            Expect(run.growth==4095,"all ranks capped");
            run=saved;
            ResetWorld();
            SetPage(Page.Draft);
            Debug.Log("QA PASS wave sockets and all evolution ranks");
        }

        static void ProbePlans()
        {
            var plans=new HashSet<(int,int,int,int)>();
            int available=0;
            var plan=new ExpeditionRun{route=1};
            var reverse=new ExpeditionRun{route=2};
            for(int i=0;i<1000;i++){
                plan.seed=reverse.seed=i;
                plan.Plan();
                plans.Add((plan.lungPack,plan.crossingPack,plan.spinePack,plan.frontSide));
                int owned=0;
                for(int draft=0;draft<4;draft++){
                    var cards=Draw(i,draft,owned);
                    var again=Draw(i,draft,owned);
                    Expect(cards.Length==(draft<2?3:2)&&again.Length==cards.Length,"draft size");
                    int seen=owned;
                    for(int slot=0;slot<cards.Length;slot++){
                        int id=cards[slot];
                        Expect(id==again[slot]&&id>0&&id<=16&&(id&(id-1))==0&&(seen&id)==0,
                               "deterministic distinct offers");
                        seen|=id;
                    }
                    available|=seen;
                    owned|=cards[(i+draft)%cards.Length];
                }
                reverse.Plan();
                Expect(reverse.lungPack==plan.lungPack&&reverse.crossingPack==plan.crossingPack&&
                    reverse.spinePack==plan.spinePack&&reverse.frontSide==plan.frontSide,
                    "encounter seed independent of route and draft");
            }
            Expect(available==31&&plans.Count==36,"five relics and all seeded formations");
        }

        // Isolated tests. The regular campaign pilots still have to walk and fight.
        void ProbeReset()
        {
            ProbePlans();
            ProbeTactics();
            ProbeOpening();
            profile.learned=3;
            profile.inducted=true;
            Begin(false);
            ProbeHunters();
            ProbeWaves();
            ProbeHeirlooms();
            var opening=run;
            for(int variant=0;variant<3;variant++){
                run=new ExpeditionRun{pack=variant,lungPack=variant,crossingPack=variant,spinePack=variant%2};
                ConfigurePack();
                ResetPatrol();
                foreach(var e in foes)
                    Expect(city.Walk(e.home),"inaccessible formation "+variant+" / "+e.id);
            }
            run=opening;
            ConfigurePack();
            ResetPatrol();
            for(int i=0;i<20;i++){
                int before=run.pack;
                int chosen=run.offers[0];
                SelectRelic(chosen,true);
                PlayerStep(new Intent{phantom=true,gravity=true},.016f);
                Expect(gauge==0&&city.Closed(0)&&city.Closed(1),"empty cast");
                hp=50;
                OfferRelics();
                MendInstead();
                Expect(hp==74&&run.relics==chosen&&run.drafts==2&&page==Page.Run,"mend instead");
                run.fork=2;
                run.conduitWon=true;
                run.rerolls=1;
                OfferRelics();
                var original=run.offers;
                Reroll();
                Expect(!CanReroll&&run.rerolls==0&&Array.IndexOf(original,run.offers[0])<0,
                       "reroll once without repeating the first offer");
                int held=run.offers[0];
                SelectRelic(held,false);
                OfferRelics();
                Expect(HeldCandidate==held,"held awakening eligibility");
                AwakenHeld();
                Expect(run.drafts==4&&run.awakened==(chosen|held)&&run.corruption==2&&!run.pending,
                       "awaken held relic on last draft");
                run.frontCleared=run.suture=run.finalDraft=true;
                run.waves=31;run.hiveKills=64;run.experience=6;run.growth=701;
                found[0]=found[2]=true;
                TakeShrine(2);
                city.Open(0);
                foreach(var e in foes){
                    if(e.room==6)e.hp=0;
                    if(e.room==7)e.Reset();
                    if(e.room==6||e.room==7)e.rig.gameObject.SetActive(true);
                }
                vented=true;
                gardenChoice=2;
                invincible=0;
                Wound(200,Vector3.back);
                Expect(profile.run==null&&profile.deaths==i+1&&profile.remembrances==1,"once-only memory");
                Reconstruct();
                AssertRebuilt();
                Expect(run.pack!=before&&Learned(1),"formation change");
            }
            Debug.Log("QA PASS 20 reconstructions, empty casts, 1000 seeded plans per order, rerolls and durable unlocks");
            FinishTest(0);
        }
    }
}
