using System.Collections;
using UnityEngine;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        bool kitDriving;
        Intent kitInput;

        // Damage the original opening sentry through PlayerStep and EnemyStep,
        // leaving the disk-backed campaign and its current roster untouched.
        internal IEnumerator ExerciseKits(System.Action<string> capture)
        {
            Expect(ExpeditionStore.GuildTesting&&GuildDriving&&CampaignRun&&Initiation,"isolated kit route");
            var saved=run;
            var enemy=foes[0];
            var origin=At(0,-11);
            var pace=Time.captureDeltaTime;
            try{
                run=JsonUtility.FromJson<ExpeditionRun>(JsonUtility.ToJson(saved));
                kitDriving=true;
                Time.captureFramerate=60;
                for(int lead=0;lead<4;lead++){
                    ResetFixture(lead,-1);
                    yield return null;
                    kitInput=new Intent{light=true};
                    yield return null;
                    kitInput=default;
                    while(swing>=0&&enemy.hp==1000)yield return null;
                    Expect(enemy.hp<1000&&run.supportCharge==0,"solo axe or passive reach "+lead);
                    if(lead==0)Expect(enemy.stagger>.21f,"Firstborn stagger");
                    ResetFixture(lead,-1);
                    if(lead==3){
                        kitInput=new Intent{heavy=true};
                        while(charge<.55f)yield return null;
                        kitInput=default;
                        while(enemy.hp==1000)yield return null;
                        Expect(enemy.loft>0,"Ascendant launch");
                    }
                    var startHP=enemy.hp;
                    var startPoint=enemy.p;
                    kitInput=new Intent{phantom=true,gravity=true};
                    yield return null;
                    kitInput=default;
                    Expect(run.signatureCD>0&&callLeft==0,"solo signature "+lead);
                    if(lead==0){
                        while(castLength-castTime<.23f)yield return null;
                        Expect(knight.Knight.Joined&&enemy.hp==startHP,"fuse before contact");
                        capture("Kits-Greataxe");
                        while(castLength-castTime<.405f)yield return null;
                        Expect(startHP-enemy.hp==98,"opening sweep");
                        capture("Kits-Cleave");
                        while(castLength-castTime<.775f)yield return null;
                        capture("Kits-Backswing");
                        while(castTime>0)yield return null;
                        Expect(startHP-enemy.hp==243&&!knight.Knight.Joined,"second sweep and weapon recovery");
                    }else if(lead==1){
                        Expect(AnchorReady&&pos.z>startPoint.z,"phase through target");
                        yield return WaitKit(.2f);
                        capture("Kits-Phantom");
                        kitInput=new Intent{phantom=true};
                        yield return null;
                        kitInput=default;
                        Expect(!AnchorReady&&Distance(origin,pos)<.1f,"anchor return");
                        kitInput=new Intent{dodge=true,walk=forward};
                        yield return null;
                        kitInput=default;
                        Expect(blinkCD>0&&blinkCD<.6f,"Veylith Blink");
                    }else{
                        yield return WaitKit(lead==3?.21f:.28f);
                        if(lead==3)Expect(knight.transform.position.y>city.Surface(pos).y+1,"visible dive");
                        if(lead==2)Expect(Distance(enemy.p,startPoint)>1,"gravity gather");
                        capture("Kits-"+SignatureName(lead));
                        while(castTime>0)yield return null;
                    }
                    Expect(enemy.hp<startHP&&city.Walk(pos),"signature damage and footing "+lead);
                    Debug.Log($"CV KIT solo {lead} damage={startHP-enemy.hp}");

                    for(int ally=0;ally<4;ally++){
                        if(lead==ally)continue;
                        ResetFixture(lead,ally);
                        run.supportCharge=91;
                        kitInput=new Intent{light=true};
                        yield return null;
                        kitInput=default;
                        while(enemy.hp==1000)yield return null;
                        Expect(run.supportCharge==100,"connected swing charged support");
                        startHP=enemy.hp;
                        enemy.push=zero;
                        enemy.stagger=0;
                        enemy.p=pos+forward*3.5f;
                        startPoint=enemy.p;
                        kitInput=new Intent{gravity=true};
                        yield return null;
                        kitInput=default;
                        Expect(callLeft>0&&run.supportCharge==0,"manual support");
                        yield return WaitKit(.27f);
                        if(lead==(ally+1)%4)capture("Kits-Support"+ally);
                        if(ally==1){
                            Expect(Distance(startPoint,enemy.p)>.4f&&projections[1]&&
                                projections[1].gameObject.activeSelf,"decoys draw melee");
                        }else{
                            while(callLeft>0)yield return null;
                            Expect(enemy.hp<startHP,"support hit "+ally);
                            if(ally==2)Expect(startHP-enemy.hp>=115,"returning axe hits twice");
                        }
                        Expect(page==Page.Run&&run.role==lead&&run.support==ally,"stable input ownership");
                        Debug.Log($"CV KIT pair {lead}/{ally} damage={startHP-enemy.hp}");
                    }
                }
                // Move the same practice target after aim locks. Exercise both
                // flanks at different frame rates and the open rear sector.
                foreach(var trial in new[]{(30,5.1f,93f),(120,5.1f,-93f),(60,4f,175f),(60,7.4f,0f)}){
                    Time.captureFramerate=trial.Item1;
                    ResetFixture(0,-1);
                    kitInput=new Intent{phantom=true};
                    yield return null;
                    kitInput=default;
                    enemy.p=pos+Quaternion.AngleAxis(trial.Item3,up)*castAim*trial.Item2;
                    while(castTime>0)yield return null;
                    float expected=Mathf.Abs(trial.Item3)==93?243:0;
                    Expect(1000-enemy.hp==expected,"sweep sector "+trial+" damage="+(1000-enemy.hp));
                }
                Time.captureFramerate=60;
                Debug.Log("CV KIT Great Cleave passed • both flanks, open rear, range and recovery");
                // Begin one swing before the finisher and exercise the actual
                // contact path. Blades must expire and never charge the call.
                ResetFixture(1,0);
                run.growth=(2<<4)|(2<<8); // Crescent + Hunger
                run.relics=16|SpringBit;
                run.spare=true;
                hp=60;
                combo=2;chain=.9f;
                kitInput=new Intent{light=true};
                yield return null;
                kitInput=default;
                while(swing>=0&&enemy.hp==1000)yield return null;
                Expect(moonLife>0&&hp==63&&run.supportCharge==9,"finisher and Hunger");
                float contactHp=enemy.hp;
                enemy.push=zero;
                enemy.p=pos+forward*3.45f;
                enemy.stagger=4;
                yield return WaitKit(.9f);
                capture("Kits-Crescent");
                Expect(enemy.hp<contactHp&&run.supportCharge==9,"orbit contact without feedback");
                GuildStrike(Strike.Charge,true,true,forward,100);
                Expect(fling>0,"Crescent sweep");
                yield return WaitKit(2.3f);
                Expect(moonLife<=0&&run.supportCharge==9,"bounded orbit");
                float blow=20;
                GuildAbsorb(ref blow);
                Expect(blow==8&&run.guardCD>0,"guard ready");
                GuildAbsorb(ref blow);
                Expect(blow==8&&SignatureCharges==2,"guard lockout and spare signature");
                Debug.Log($"CV KIT Crescent + Hunger, guard and spare passed. Orbit damage={contactHp-enemy.hp}");
                // Exercise a whole pack in the open court. The optional frames
                // come directly from the live camera on an isolated QA slot.
                bool record=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvCleaveFrames")>=0;
                ResetFixture(0,-1);
                ResetTechniques();
                run.spare=false;
                run.growth=run.relics=run.awakened=0;
                pos=At(0,-5.2f);
                pairAwake=true;
                for(int i=0;i<3;i++){
                    var foe=foes[i];
                    foe.Reset();
                    foe.rig.gameObject.SetActive(true);
                    foe.life=foe.hp=i==0?1000:180;
                    foe.stagger=3;
                    foe.cooldown=8;
                    foe.p=pos+(i==0?forward*3:At(i==1?-4:4,1.4f));
                    foe.rig.transform.position=city.Surface(foe.p);
                }
                yield return WaitKit(.65f);
                // Hitstop uses unscaled time. A fast headless run can spend
                // many more frames paused on impact than a captured run.
                float from=clock;
                bool pressed=false;
                int frame=0;
                while(clock-from<1.65f){
                    bool press=!pressed&&clock-from>=.2f;
                    kitInput=new Intent{phantom=press};
                    pressed|=press;
                    yield return null;
                    if(record)capture($"Cleave-{frame++:D3}");
                }
                Expect(foes[0].hp==757&&foes[1].hp<=0&&foes[2].hp<=0&&
                    !knight.Knight.Joined&&castTime==0,
                    $"two sweeps through the pack: {foes[0].hp}, {foes[1].hp}, {foes[2].hp}, remaining {castTime}");
                Debug.Log("CV KIT Great Cleave passed • centre and both flanks in one cast");
            }finally{
                Time.captureDeltaTime=pace;
                run=saved;
                kitDriving=false;
                kitInput=default;
                ResetKnightActions();
                ResetTechniques();
            }

            void ResetFixture(int lead,int ally)
            {
                ResetKnightActions();
                effects.Tick(2);
                run.role=lead;run.support=ally;run.signatureCD=run.supportCharge=0;
                pos=origin;
                enemy.Reset();
                enemy.life=enemy.hp=1000;
                enemy.cooldown=10;
                enemy.stagger=3;
                enemy.p=pos+forward*(lead==2?5:2.6f);
                enemy.rig.transform.position=city.Surface(enemy.p);
                knight.transform.forward=forward;
                stride=dash=stun=blinkCD=buffer=heavyBuffer=dodgeBuffer=charge=0;
                combo=0;swing=-1;
                invincible=5;
                ResetCounter();
            }
        }

        IEnumerator WaitKit(float seconds)
        {
            float until=clock+seconds;
            while(clock<until)yield return null;
        }
    }
}
