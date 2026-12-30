using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Profiling;

namespace CyberVeil.Colossus
{
    // Each process can stop at a named save boundary. A second launch with
    // the same QA slot must continue exclusively from the bytes on disk.
    internal sealed partial class GuildProbe
    {
        internal static bool Driving { get; private set; }
        internal static bool Fresh { get; private set; }
        internal static bool Idle { get; private set; }
        internal static int FallAt { get; private set; }

        static void TakeInventory(int cycle)
        {
            Owners(false);
            int Count<T>() where T:Object => FindObjectsByType<T>(FindObjectsInactive.Include).Length;
            Check(Count<HollowNave>()==1 && Count<GuildTravel>()==1 && Count<VeilAudio>()==1 &&
                Count<Pilgrimage>()==0 && Count<BodyRig>()==1 && Count<GuildProbe>()==1 &&
                Count<Systems.SceneProgressManager>()==0 && Count<Systems.VeilRunManager>()==0 &&
                Count<Player.PlayerStatsUpgradeManager>()==0, "stale scene owner");
            int All<T>() where T:Object => Resources.FindObjectsOfTypeAll<T>().Length;
            Debug.Log($"CV LOOP inventory cycle={cycle} objects={Count<GameObject>()} meshes={All<Mesh>()} materials={All<Material>()} " +
                $"audio={Count<AudioSource>()} clips={All<AudioClip>()} allocated={Profiler.GetTotalAllocatedMemoryLong()} " +
                $"managed={Profiler.GetMonoUsedSizeLong()}");
        }

        static string Scenario(string route,int cycle)
        {
            if(route!="Mixed") return route;
            return cycle switch {
                0=>"Death1", 1=>"Short", 2=>"Death2", 3=>"Full",
                _=> cycle%2==0 ? "Abandon" : "Suspend"
            };
        }

        static void VerifyReceipt(ExpeditionData before,ExpeditionData after,string mode,string id)
        {
            var r = after.result;
            bool loss = mode=="Death1" || mode=="Death2" || mode=="Fall";
            bool quit = mode=="Abandon" || mode=="Suspend";
            int gain = loss||quit ? 0 : mode=="Short" || mode=="Result" ? 3 : 8;
            int xp = mode=="Death2" ? 1 : gain==8 ? 4 : gain==3 ? 2 : 0;
            Check(after.run==null && r.runId==id && !r.acknowledged && r.knightId==ExpeditionStore.Founder &&
                r.banked==gain && r.lost==(mode=="Death2"?3:0) && r.xp==xp &&
                after.secured==before.secured+gain && after.founderXp==before.founderXp+xp &&
                after.founderFallen==loss && after.deaths==before.deaths+(loss?1:0) &&
                (!loss || !string.IsNullOrEmpty(r.cause)) &&
                r.outcome==(loss?ExpeditionOutcome.Death:quit?ExpeditionOutcome.Abandon:ExpeditionOutcome.Extract) &&
                (after.memories & before.memories)==before.memories && (after.learned & before.learned)==before.learned,
                $"invalid receipt {mode}, bank={after.secured}, lost={r.lost}, xp={r.xp}, cause={r.cause}");
            Debug.Log($"CV LOOP receipt {mode} id={id} bank={after.secured} earned={r.banked} lost={r.lost} xp={after.founderXp} cause={r.cause}");
        }

        IEnumerator RunLoop(string route)
        {
            pad = InputSystem.AddDevice<Gamepad>();
            Driving = true;
            var initial = Read();
            Fresh = initial.run==null;
            int cycles=0, reviews=0;
            Step("enter " + route);
            float next = Time.unscaledTime + .65f;
            bool held=false, visited=false, settled=false, suspended=false;
            string state="", carry="", id="";
            float report=0;
            bool captured=false;
            while(true)
            {
                yield return null;
                if(held){ Release(); held=false; continue; }
                if(Time.unscaledTime<next)continue;
                string mode=Scenario(route,cycles);
                FallAt=mode=="Death1"||mode=="Fall"?1:mode=="Death2"?2:0;
                Idle=mode=="Abandon"||mode=="Suspend";
                var input=GamepadButton.South;
                var hq=FindAnyObjectByType<HollowNave>();
                if(hq)
                {
                    if(hq.Loading || !hq.GetComponent<GuildTravel>())continue;
                    if(state!=hq.Panel)
                    {
                        state=hq.Panel;
                        Step("home "+state);
                        next=Time.unscaledTime+(Idle?.18f:.55f);
                        continue;
                    }
                    var home=Read();
                    if(state=="Result")
                    {
                        if(visited && !settled)
                        {
                            VerifyReceipt(initial,home,mode,id);
                            settled=true;
                            if(!Idle)Capture("Result"+mode);
                            if(mode=="Result"||mode=="Fall")break;
                        }
                        if(mode=="Review" && home.result.acknowledged)reviews++;
                    }
                    if(state=="Chamber")
                    {
                        Check(home.founderFallen && home.result.acknowledged && home.run==null,"fallen recovery target");
                        Capture("Chamber");
                        if(mode=="Chamber")break;
                    }
                    if(mode=="Review")
                    {
                        Check(home.secured==initial.secured && home.founderXp==initial.founderXp &&
                            home.result.runId==initial.result.runId && home.run==null,"result replay changed bank");
                        if(state=="None")input=GamepadButton.Start;
                        if(state=="Order")
                        {
                            if(reviews==2)break;
                            input=GamepadButton.North;
                        }
                    }
                    if(state=="None" && mode=="Recover" && !home.founderFallen)
                    {
                        Check(home.secured==initial.secured && home.result.acknowledged,"free recovery");
                        break;
                    }
                    if(state=="None" && visited && !settled)
                    {
                        Check(mode=="Suspend" && home.run?.id==id && home.secured==initial.secured,"suspend changed attempt");
                        suspended=true;
                    }
                    if(state=="Portal" && suspended)input=GamepadButton.West;
                    if(state=="None" && settled)
                    {
                        Check(home.result.acknowledged && !home.founderFallen && home.run==null,"not ready");
                        TakeInventory(++cycles);
                        if(route!="Mixed" || cycles==20)break;
                        initial=home;
                        Fresh=true;
                        carry="";
                        visited=settled=suspended=false;
                    }
                    Button(input);
                    held=true;
                    next=Time.unscaledTime+(Idle?.15f:.34f);
                    continue;
                }

                var fight=FindAnyObjectByType<Pilgrimage>();
                if(!fight || fight.Transferring || fight.GuildPage=="Title")continue;
                if(!visited)
                {
                    var active=Read().run;
                    Check(active!=null && active.knightId==ExpeditionStore.Founder &&
                        (!Fresh||active.id!=initial.result.runId),"wrong deployed knight or reused ID");
                    visited=true;
                    id=active.id;
                }
                if(state!=fight.GuildPage)
                {
                    state=fight.GuildPage;
                    Step(fight.FightState);
                    captured=false;
                    if(state=="Arrival" && fight.Depth==2)
                    {
                        if(carry!="")Check(fight.Carry==carry,"changed on continuation: "+fight.Carry);
                        Debug.Log("CV LOOP carry "+fight.Carry);
                        if(mode=="Entry")break;
                    }
                    next=Time.unscaledTime+(state=="Arrival"?.09f:Idle?.29f:.7f);
                    continue;
                }
                if(state=="Run")
                {
                    if(Time.unscaledTime>=report)
                    {
                        Debug.Log("CV LOOP "+fight.FightState);
                        report=Time.unscaledTime+5;
                    }
                    if(!captured && fight.RankNumber>0 && fight.Hits>0)
                    {
                        Capture("Fight"+fight.Depth);
                        captured=true;
                    }
                    if(!Idle)continue;
                    input=GamepadButton.Start;
                }
                else if(state=="Pause")
                {
                    input=mode=="Suspend"?GamepadButton.North:fight.Confirming?GamepadButton.South:GamepadButton.West;
                }
                else if(state=="Draft")
                {
                    var saved=Read();
                    Check(saved.run.pending && saved.run.phase==ExpeditionPhase.Reward,"draft was not saved");
                    if(!initial.inducted && Fresh && fight.Depth==1)Check(fight.Hits>0,"draft before first exchange");
                    if(mode=="Draft")break;
                    input=GamepadButton.North;
                }
                else if(state=="Evolve")
                {
                    var saved=Read();
                    Check(saved.run.evolving && saved.run.phase==ExpeditionPhase.Reward,"evolution was not saved");
                    if(mode=="Evolve")break;
                }
                else if(state=="Decision")
                {
                    var saved=Read();
                    Check(saved.run.phase==ExpeditionPhase.Decision && saved.run.cargo==(fight.Depth==1?3:8) &&
                        saved.secured==initial.secured,"invalid decision");
                    Debug.Log("CV LOOP decision "+fight.Carry);
                    Capture("Decision"+fight.Depth);
                    if(fight.Depth==2)
                    {
                        Check((saved.learned&1)==1 && (saved.run.seals&1)==1,"Phantom missing");
                        if(mode=="Both")break;
                    }
                    else
                    {
                        if(mode=="Decision")break;
                        if(mode!="Short" && mode!="Result")
                        {
                            carry=fight.Carry;
                            input=GamepadButton.West;
                        }
                    }
                }
                else if(state=="Dead")
                {
                    Check(fight.Depth==FallAt,"unexpected death");
                    Capture("Fallen"+fight.Depth);
                }
                Button(input);
                held=true;
                next=Time.unscaledTime+(Idle?.15f:.39f);
            }
            yield return null;
            Driving=Fresh=false;
            Debug.Log("CV LOOP PASS "+route);
        }
    }
}
