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
                Debug.Log("QA PASS storage migration / interrupted write / backup / newer schema");
            }
        }

        void CaptureHud()
        {
            if(!hudProbe||elapsed<.48f)return;
            string label=page switch{
                Page.Draft=>"Draft"+run.drafts,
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

        void AssertRebuilt()
        {
            Expect(page==Page.Draft&&run.drafts==0&&run.relics==0&&run.corruption==0&&run.pending,"fresh draft");
            Expect(run.currents==0&&run.seals==0&&run.garden==0&&!run.lung&&run.memories==0,"clear run");
            Expect(pos==camps[0]&&hp==100&&gauge==0&&profile.deaths>0&&Learned(0),"Nave retains Phantom");
            for(int j=0;j<4;j++)Expect(city.Closed(j),"gate "+j);
            for(int j=0;j<5;j++)Expect(!found[j]&&city.shrines[j].gameObject.activeSelf,"shrine "+j);
            foreach(var e in foes)Expect(e.room==5?e.hp==0:e.hp==e.life&&e.rig.gameObject.activeSelf,"spawn "+e.id);
            Debug.Log($"QA reconstructed at Nave, learned={profile.learned}, last={profile.lastDeath}");
        }

        void CheckSuspended()
        {
            var saved=store.Load(false);
            Expect(!store.Blocked&&saved.run!=null&&saved.run.id==run.id&&saved.run.currents==1&&
                saved.run.checkpoint==1&&saved.run.drafts==2&&saved.run.awakened==3&&
                saved.run.hp==hp&&saved.run.veil==gauge&&saved.run.pack==run.pack,"suspend");
            Debug.Log($"QA PASS suspended {run.id}, hp={hp}, veil={gauge}");
            FinishTest(0);
        }

        void CheckResume()
        {
            Expect(page==Page.Run&&checkpointIndex==1&&found[0]&&!found[1]&&Learned(0)&&
                run.drafts==2&&run.awakened==3&&run.corruption==2&&Names==2&&RoomCleared(1),"relaunch");
            step=7;
            Debug.Log($"QA resumed {run.id}, hp={hp}, veil={gauge}");
        }

        // Isolated tests. The regular campaign pilots still have to walk and fight.
        void ProbeReset()
        {
            for(int i=0;i<1000;i++){
                var a=Draw(i,0,0);
                Expect(a.Length==3&&(a[0]|a[1]|a[2])==7&&Draw(i,0,0)[0]==a[0],"seeded choices");
                var b=Draw(i,1,a[0]);
                Expect(b.Length==2&&(b[0]|b[1])==(7^a[0]),"no repeated relic");
            }
            profile.learned=3;
            Begin(false);
            for(int i=0;i<20;i++){
                int before=run.pack;
                SelectRelic(1,true);
                PlayerStep(new Intent{phantom=true,gravity=true},.016f);
                Expect(gauge==0&&city.Closed(0)&&city.Closed(1),"empty cast");
                hp=50;
                OfferRelics();
                MendInstead();
                Expect(hp==74&&run.relics==1&&run.drafts==2&&page==Page.Run,"mend instead");
                found[0]=found[2]=true;
                TakeShrine(2);
                city.Open(0);
                vented=true;
                gardenChoice=2;
                invincible=0;
                Wound(200,Vector3.back);
                Expect(profile.run==null&&profile.deaths==i+1&&profile.remembrances==1,"once-only memory");
                Reconstruct();
                AssertRebuilt();
                Expect(run.pack!=before&&Learned(1),"formation change");
            }
            Debug.Log("QA PASS 20 reconstructions, empty casts, 1000 draws and durable unlocks");
            FinishTest(0);
        }
    }
}
