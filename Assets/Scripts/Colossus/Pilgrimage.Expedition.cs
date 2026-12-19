using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        ExpeditionStore store;
        ExpeditionData profile;
        ExpeditionRun run;
        string saveNotice="";
        bool SaveBlocked=>store?.Blocked==true||saveFailed;
        bool saveFailed;
        bool HasSave=>padProbe!=null||profile?.run!=null;
        bool Learned(int index)=>profile!=null&&(profile.learned&(1<<index))!=0;
        bool CanSuspend=>!SaveBlocked && !engaged && !awakeBoss && !ward && pressure<0 &&
                         arrival<=0 && hp>0 && dash<=0 && stun<=0 && courier==null && stitcher==null;

        void LoadProfile()
        {
            if(testing && !saveProbe){profile=new ExpeditionData();return;}
            string folder=testing?Path.Combine(Application.temporaryCachePath,"HeartQaSlot"):
                                  Path.Combine(Application.persistentDataPath,"Heart");
            store=new ExpeditionStore(folder);
            profile=store.Load(!testing);
            saveNotice=store.Notice;
        }

        bool CommitProfile()
        {
            if(store==null)return true;
            if(store.Blocked)return false;
            try{
                store.Save(profile);
                saveFailed=false;
                saveNotice="";
                return true;
            }catch(System.Exception error){
                saveFailed=true;
                saveNotice="Could not save. Check free space and folder access.";
                Debug.LogWarning(saveNotice+" "+error.Message);
                if(testing)throw;
                return false;
            }
        }

        // Spawn identities are independent of encounter positions. Reserve guards
        // belong to Vesper's phase and never persist as individually cleared foes.
        void Camp(int index)
        {
            if(page==Page.Dead||hp<=0||profile.run==null)return;
            checkpointIndex=run.checkpoint=index;
            checkpoint=camps[index];
            run.currents=(found[0]?1:0)|(found[1]?2:0);
            run.memories=(found[2]?1:0)|(found[3]?2:0)|(found[4]?4:0);
            run.seals=0;
            for(int i=0;i<4;i++)if(!city.Closed(i))run.seals|=1<<i;
            var dead=new List<string>();
            foreach(var e in foes)if(e.room!=5&&e.hp<=0)dead.Add(e.id);
            run.fallen=dead.ToArray();
            run.hp=hp;
            run.veil=gauge;
            run.lung=vented;
            run.garden=gardenChoice;
            run.shieldSpent=gardenChoice==1&&!mercyReady;
            CommitProfile();
        }

        void Begin(bool resume)
        {
            resume&=profile.run!=null;
            if(!resume){
                int seed=testing?(east?6893:5122):System.Guid.NewGuid().GetHashCode()&int.MaxValue;
                int pack=profile.lastPack<0?seed%2:1-profile.lastPack;
                profile.run=new ExpeditionRun{seed=seed,pack=pack};
                profile.lastPack=pack;
            }
            run=profile.run;
            ResetWorld();
            if(!resume)OfferRelics();
            else if(run.pending)SetPage(Page.Draft);
            Say(resume?"Veymar remembers your footsteps.":
                profile.deaths>0?"The cradle kept your memories. Claim both currents again.":
                "Veymar carried our city for a thousand years. Tonight, his heart is failing.",5);
            if(testing)Debug.Log($"QA begin resume={resume} seed={run.seed} pack={run.pack} learned={profile.learned} currents={run.currents} memories={profile.memories}");
        }

        // Keep the expensive saved city and pooled actor rigs alive across deaths.
        void ResetWorld()
        {
            extraction=0;
            fx.ResetRun();
            visited.Clear();
            district=0;
            hint=story=lastHint=lastStory="";
            startedAt=-1;
            notice=areaTime=shake=guide=beatAge=oxygen=contraction=0;
            gardenSeen=false;
            decidedAt=-10;
            beats=0;
            gardenChoice=run.garden;
            vented=run.lung;
            checkpointIndex=run.checkpoint;
            checkpoint=camps[checkpointIndex];
            int flags=run.currents|(run.memories<<2);
            for(int i=0;i<5;i++){
                found[i]=(flags&(1<<i))!=0;
                city.shrines[i].gameObject.SetActive(!found[i]);
            }
            city.RestoreSeals(run.seals);
            strideScene.ResetStep();
            ConfigurePack();
            foreach(var e in foes){
                bool active=e.room!=5&&System.Array.IndexOf(run.fallen,e.id)<0;
                e.rig.gameObject.SetActive(active);
                e.Reset();
                if(!active)e.hp=0;
            }
            revealed=gateFired=checkpointIndex>=4;
            finished=boss.hp<=0;
            ResetRelics();
            Respawn();
            stride=foot=pulse=0;
            hitCount=resoundingHits=0;
            lifeGhost=-1;
            hp=Clamp(run.hp,1,MaxHealth);
            gauge=run.veil;
            mercyReady=gardenChoice==1&&!run.shieldSpent;
            if(testing)marked.Clear();
        }

        void RecordDeath()
        {
            profile.deaths++;
            profile.lastDeath=string.IsNullOrEmpty(deathCause)?"Veymar":deathCause;
            profile.run=null;
            CommitProfile();
            if(testing)Debug.Log($"QA death {profile.lastDeath}, profile retained {profile.learned}/{profile.memories}");
        }

        void Reconstruct()
        {
            if(page!=Page.Dead)return;
            Begin(false);
            music.Cue("secret");
        }

        void SuspendRun()
        {
            if(page!=Page.Pause||!CanSuspend)return;
            Camp(checkpointIndex);
            if(testing&&saveProbe)return;
            if(!SaveBlocked)Restart();
        }

        void AbandonRun()
        {
            if(page!=Page.Pause)return;
            profile.run=null;
            if(CommitProfile()||store?.Blocked==true)Restart();
            else profile.run=run;
        }

        static int[] Draw(int seed,int draft,int owned)
        {
            var choices=new List<int>(3);
            for(int id=1;id<=4;id<<=1)if((owned&id)==0)choices.Add(id);
            var rng=new System.Random(unchecked(seed+7919*draft));
            for(int i=choices.Count-1;i>0;i--){
                int k=rng.Next(i+1);
                (choices[k],choices[i])=(choices[i],choices[k]);
            }
            return choices.ToArray();
        }

        void OfferRelics()
        {
            run.offers=Draw(run.seed,run.drafts,run.relics);
            run.pending=run.offers.Length>0;
            if(run.pending){
                charge=heavyBuffer=buffer=dodgeBuffer=0;
                SetPage(Page.Draft);
            }
            Camp(checkpointIndex);
        }

        bool CanMend=>page==Page.Draft&&run.pending&&run.offers.Length<3&&hp<MaxHealth;

        void MendInstead()
        {
            if(!CanMend)return;
            hp=Min(MaxHealth,hp+24);
            FinishDraft();
            music.Cue("secret");
            fx.Wave(pos+up*.12f,3,aquaGlow,.58f,.13f,inward:true);
            Say("A vein closes. The relic stays with Veymar.",3);
        }

        void FinishDraft()
        {
            run.drafts++;
            run.pending=false;
            run.offers=System.Array.Empty<int>();
            SetPage(Page.Run);
            Camp(checkpointIndex);
        }

        void SelectRelic(int id,bool awaken)
        {
            if(page!=Page.Draft||!run.pending||System.Array.IndexOf(run.offers,id)<0||
                (awaken&&run.corruption>=2))return;
            run.relics|=id;
            if(awaken){
                run.awakened|=id;
                run.latestAwakened=id;
                run.corruption++;
            }
            FinishDraft();
            var color=awaken?veil:amber;
            music.Cue(awaken?"surge":"interact");
            fx.Wave(pos+up*.15f,4,color,.52f,.095f,inward:awaken);
            fx.Spray(pos+up,color,30,6);
            extraction=1;
            extracted=awaken;
            if(awaken)Say(run.corruption==1?"One lamp goes dark. Stop the red courier before it calls for aid.":
                "Another light dies. Strike the crown at the gold thread’s source.",4);
            if(testing)Debug.Log($"QA draft {run.drafts} relic={id} awakened={run.awakened} corruption={run.corruption}");
        }

        void TakeShrine(int j)
        {
            if(j<2){
                profile.learned|=1<<j;
                if(run.route==0)run.route=j+1;
                checkpointIndex=j+1;
                OfferRelics();
            }else{
                int bit=1<<(j-2);
                if((profile.memories&bit)==0){
                    profile.memories|=bit;
                    profile.remembrances++;
                }
                Camp(checkpointIndex);
            }
        }
    }
}
