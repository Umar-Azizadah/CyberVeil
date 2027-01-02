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
        bool Learned(int index)=>profile!=null&&((profile.learned|(CampaignRun?run.currents:0))&(1<<index))!=0;
        bool CanSuspend=>!InWave&&!OuterBusy&&!ForkCombat&&!SpineBusy&&!SaveBlocked && !engaged && !awakeBoss && !ward && pressure<0 &&
                         arrival<=0 && hp>0 && dash<=0 && stun<=0 && courier==null && stitcher==null;

        void LoadProfile()
        {
            if(testing && !saveProbe){profile=new ExpeditionData();return;}
            if(!testing&&GuildTravel.InGuild){
                store=ExpeditionStore.OpenCampaign();
                profile=store.LoadCampaign();
            }else{
                store=testing?new ExpeditionStore(Path.Combine(Application.temporaryCachePath,"HeartQaSlot")):ExpeditionStore.OpenGuild();
                profile=store.Load(!testing&&!ExpeditionStore.GuildTesting);
            }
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
            WriteSnapshot(index);
            if(!CommitProfile()&&CampaignRun)SetPage(Page.Pause);
        }

        void WriteSnapshot(int index)
        {
            if(GuildRun){
                run.blinkCD=Max(0,blinkCD);
                run.phantomCD=Max(0,phantomCD);
                run.gravityCD=Max(0,gravityCD);
                run.surge=Max(0,surge);
                run.phase=run.pending||run.evolving?ExpeditionPhase.Reward:ExpeditionPhase.Entry;
            }
            checkpointIndex=run.checkpoint=index;
            checkpoint=camps[index];
            run.currents=(found[0]?1:0)|(found[1]?2:0);
            run.memories=(found[2]?1:0)|(found[3]?2:0)|(found[4]?4:0);
            run.seals=0;
            for(int i=0;i<4;i++)if(!city.Closed(i))run.seals|=1<<i;
            var dead=new List<string>();
            foreach(var e in foes)if(e.room!=5&&e.room!=7&&e.room!=10&&e.hp<=0&&(!CampaignRun?(!GuildRun||e.room==GuildZone):LocalDefender(e)))dead.Add(e.id);
            run.fallen=dead.ToArray();
            run.courierCalls=calls;
            run.repairs=repairs;
            run.hp=hp;
            run.veil=gauge;
            run.lung=vented;
            if(!CampaignCrossing){
                run.garden=gardenChoice;
                run.shieldSpent=gardenChoice==1&&!mercyReady;
            }
        }

        void Begin(bool resume)
        {
            resume&=profile.run!=null;
            if(!resume){
                int seed=testing?(east?6893:5122):System.Guid.NewGuid().GetHashCode()&int.MaxValue;
                int pack=seed%3;
                if(pack==profile.lastPack)pack=(pack+1+(seed%2))%3;
                profile.run=new ExpeditionRun{seed=seed,pack=pack,vow=ActiveVow,corruption=ActiveVow&1};
                profile.run.initiation=!profile.inducted&&ActiveVow==0;
                profile.run.Plan();
                profile.lastPack=pack;
            }
            run=profile.run;
            selectedVow=run.vow;
            ResetWorld();
            if(Initiation){
                if(!found[4]&&foes[0].hp>0)pos=At(0,-33);
                if(!resume)Camp(0);
                Say("CyberKnight, reach Veymar's heart before the city goes dark.",5);
                if(testing)Debug.Log("QA first awakening before relic selection");
                return;
            }
            if(!CampaignRun&&!resume)OfferRelics();
            else if(run.pending)SetPage(Page.Draft);
            Say(resume?"Veymar remembers your footsteps.":
                profile.deaths>0?"The cradle kept your memories. Claim both currents again.":
                "Veymar carried our city for a thousand years. Tonight, his heart is failing.",5);
            if(testing)Debug.Log($"QA begin resume={resume} seed={run.seed} pack={run.pack} learned={profile.learned} currents={run.currents} memories={profile.memories}");
        }

        // Keep the expensive saved city and pooled actor rigs alive across deaths.
        void ResetWorld()
        {
            ResetKnightActions();
            ResetTechniques();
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
            gardenChoice=CampaignCrossing?0:run.garden;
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
            PrepareLesson();
            foreach(var e in foes){
                bool active=e.room!=5&&e.room!=7&&e.room!=10&&System.Array.IndexOf(run.fallen,e.id)<0;
                if(CampaignHeart && e==boss)active=!AtAltar;
                e.rig.gameObject.SetActive(active);
                e.Reset();
                if(!active)e.hp=0;
            }
            revealed=gateFired=checkpointIndex>=4;
            finished=boss.hp<=0;
            ResetRelics();
            calls=run.courierCalls;
            repairs=run.repairs;
            ResetGuardians();
            ResetPatrol();
            ResetBonds();
            ResetHeirlooms();
            ResetOutworks();
            ResetWaves();
            ResetFork();
            Respawn();
            stride=foot=pulse=0;
            hitCount=resoundingHits=0;
            lifeGhost=-1;
            hp=Clamp(run.hp,1,MaxHealth);
            gauge=run.veil;
            mercyReady=gardenChoice==1&&!run.shieldSpent;
            if(testing)marked.Clear();
        }

        bool ResolveGuild(ExpeditionOutcome outcome)
        {
            if(profile.run==null)return profile.result.runId==run.id&&profile.result.outcome==outcome;
            if(store.TryResolve(ref profile,run.id,outcome,deathCause)){
                saveNotice="";
                saveFailed=false;
                return true;
            }
            saveFailed=true;
            saveNotice="Could not save the result. Confirm to retry.";
            return false;
        }

        void RecordDeath()
        {
            if(GuildRun){
                ResolveGuild(ExpeditionOutcome.Death);
                return;
            }
            profile.deaths++;
            profile.inducted=true;
            profile.lastDeath=string.IsNullOrEmpty(deathCause)?"Veymar":deathCause;
            profile.run=null;
            CommitProfile();
            if(testing)Debug.Log($"QA death {profile.lastDeath}, profile retained {profile.learned}/{profile.memories}");
        }

        void Reconstruct()
        {
            if(page!=Page.Dead||Transferring)return;
            if(travel){
                if(!GuildRun||ResolveGuild(ExpeditionOutcome.Death))ReturnHome();
                return;
            }
            Begin(false);
            music.Cue("secret");
        }

        void SuspendRun()
        {
            if(page!=Page.Pause||!CanSuspend||Transferring)return;
            Camp(checkpointIndex);
            if(testing&&saveProbe)return;
            if(!SaveBlocked)Restart();
        }

        void AbandonRun()
        {
            if(page!=Page.Pause||Transferring)return;
            if(travel){
                if(ResolveGuild(ExpeditionOutcome.Abandon))ReturnHome();
                else confirmAbandon=true;
                return;
            }
            profile.run=null;
            if(CommitProfile()||store?.Blocked==true)Restart();
            else profile.run=run;
        }

        static int[] Draw(int seed,int draft,int owned,int eligible=31)
        {
            var choices=new List<int>(3);
            for(int id=1;id<=128;id<<=1)if((eligible&id)!=0&&(owned&id)==0)choices.Add(id);
            var rng=new System.Random(unchecked(seed+7919*draft));
            for(int i=choices.Count-1;i>0;i--){
                int k=rng.Next(i+1);
                (choices[k],choices[i])=(choices[i],choices[k]);
            }
            // Keep an alternative in reserve for the exposed conduit.
            int count=Min(choices.Count,draft>=3||draft>=2&&choices.Count<=3?2:3);
            // When a synergy exists, make room for one follow-up without fixing the whole hand.
            int partners=((owned&9)!=0?9|32:0)|((owned&6)!=0?16|128:0)|((owned&32)!=0?8:0)|
                         ((owned&64)!=0?1|16:0)|((owned&128)!=0?4:0);
            if(choices.Count>count&&partners!=0){
                int slot=choices.FindIndex(c=>(c&partners)!=0);
                if(slot>=count)(choices[0],choices[slot])=(choices[slot],choices[0]);
            }
            return choices.GetRange(0,count).ToArray();
        }

        bool CanReroll {
            get{
                if(run==null||!run.pending||run.rerolls==0)return false;
                int used=run.relics;
                foreach(int slot in run.offers)used|=slot;
                return (EligibleRelics&~used)!=0;
            }
        }

        void Reroll()
        {
            if(!CanReroll)return;
            int previous=run.relics;
            foreach(int slot in run.offers)previous|=slot;
            var fresh=Draw(run.seed,run.drafts,previous,EligibleRelics);
            int[] next=(int[])run.offers.Clone();
            for(int i=0;i<Min(fresh.Length,next.Length);i++)next[i]=fresh[i];
            run.offers=next;
            run.rerolls--;
            Camp(checkpointIndex);
            music.Cue("secret");
            if(testing)Debug.Log("QA conduit reroll spent");
        }

        void OfferRelics()
        {
            run.offers=run.initiation&&run.drafts==0?new[]{BellBit,AfterimageBit,LodestoneBit}:Draw(run.seed,run.drafts,run.relics,EligibleRelics);
            run.pending=run.offers.Length>0;
            if(run.pending){
                charge=heavyBuffer=buffer=dodgeBuffer=0;
                SetPage(Page.Draft);
            }
            Camp(checkpointIndex);
        }

        int HeldCandidate {
            get{
                if(run==null||!run.pending||run.offers.Length>=3||run.corruption>=4)return 0;
                int eligible=run.relics&~run.awakened;
                return eligible & -eligible;
            }
        }

        void AwakenHeld()
        {
            if(page==Page.Draft&&HeldCandidate!=0)BindRelic(HeldCandidate,true);
        }

        bool CanMend=>page==Page.Draft&&(run.vow&2)==0&&run.pending&&run.drafts>0&&hp<MaxHealth;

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
            if(run.drafts==0)profile.inducted=true;
            run.drafts++;
            run.pending=false;
            run.offers=System.Array.Empty<int>();
            SetPage(Page.Run);
            Camp(checkpointIndex);
        }

        void SelectRelic(int id,bool awaken)
        {
            if(page!=Page.Draft||!run.pending||System.Array.IndexOf(run.offers,id)<0||
                (awaken&&run.corruption>=4))return;
            BindRelic(id,awaken);
        }

        void BindRelic(int id,bool awaken)
        {
            run.relics|=id;
            if(awaken){
                run.awakened|=id;
                run.latestAwakened=id;
                run.corruption++;
                if(checkpointIndex==1||checkpointIndex==2)run.lastWing=checkpointIndex;
            }
            FinishDraft();
            var color=awaken?veil:amber;
            music.Cue(awaken?"surge":"interact");
            fx.Wave(pos+up*.15f,4,color,.52f,.095f,inward:awaken);
            fx.Spray(pos+up,color,30,6);
            extraction=1;
            extracted=awaken;
            if(run.initiation&&run.drafts==1){
                interlude=1.42f;
                Say(awaken?"A city lamp goes dark. More defenders hear the call.":"Your axes carry the relic. The city keeps its light.",3.3f);
            }
            else if(awaken&&GuildRun)Say("A lamp fades. Veymar hears you.",3);
            else if(awaken)Say(run.corruption switch{
                1=>"One lamp goes dark. Kill the courier before it calls for aid.",
                2=>"Strike the crown at the gold thread’s source to stop repairs.",
                3=>"Your riposte echoes. Beware the second ring.",
                _=>"The last lamp dies. Vesper remembers the "+(run.lastWing==2?"piston.":"glass charge.")
            },4);
            if(testing)Debug.Log($"QA draft {run.drafts} relic={id} awakened={run.awakened} corruption={run.corruption}");
        }

        void TakeShrine(int j)
        {
            if(j<2){
                if(!CampaignRun)profile.learned|=1<<j;
                if(run.route==0)run.route=j+1;
                checkpointIndex=j+1;
                if(CampaignRun)Camp(checkpointIndex);
                else OfferRelics();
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
