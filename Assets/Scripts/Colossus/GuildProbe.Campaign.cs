using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CyberVeil.Colossus
{
    internal sealed partial class GuildProbe
    {
        static ExpeditionData CampaignRead()
        {
            var s=ExpeditionStore.OpenCampaign();
            var d=s.LoadCampaign();
            Check(!s.Blocked&&d.IsCampaign&&d.revision>0,"campaign save "+s.Notice);
            return d;
        }

        // Isolated field regression. Start from a fixed build without changing
        // the real profile or depending on UI navigation or the shop seed.
        IEnumerator CampaignField(string mode)
        {
            Driving=true;
            if(!Application.isEditor){
                QualitySettings.vSyncCount=0;
                Application.targetFrameRate=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvThirty")>=0?30:120;
            }
            pad=InputSystem.AddDevice<Gamepad>();
            Idle=false;
            FallAt=0;
            var home=FindAnyObjectByType<HollowNave>();
            float start=Time.unscaledTime;
            while(home.Loading||Time.unscaledTime-start<.6f)yield return null;
            var s=ExpeditionStore.OpenCampaign();
            var data=s.LoadCampaign();
            int wing=mode.Contains("Lung")?2:mode.Contains("Crown")?1:0;
            if(data.revision==0)Check(s.StartCampaign(ref data,false),"start");
            if(data.run==null){
                if(wing!=0&&data.campaign.stage==0){
                    if(wing==2)data.campaign.seed=5123;
                    Check(s.Launch(ref data,0),"fixture Nave");
                    data.run.waves=1;
                    string id=data.run.id;
                    Check(s.TryClear(ref data,id,1)&&s.TryResolve(ref data,id,ExpeditionOutcome.Extract)&&
                        s.TryAcknowledge(ref data,id),"fixture first shop");
                }
                if(wing==2)Check(s.SelectKnight(ref data,1),"reserve");
                if(wing!=0){
                    var c=data.campaign;
                    int item=c.shop.stock[c.selected];
                    Check(item<0&&ExpeditionStore.Owner(item)==c.selected&&
                        s.TryTrade(ref data,data.revision,Trade.Buy,item)&&data.campaign.cash==3&&
                        data.campaign.Effective(c.selected)==1<<(2*ExpeditionStore.Line(item))&&
                        data.campaign.Effective(1-c.selected)==0,"personal technique purchase");
                }
                Check(s.Launch(ref data,wing),"launch");
            }
            Step("field "+mode);
            string attempt=data.run.id;
            home.GetComponent<GuildTravel>().Go(GuildTravel.Heart);
            while(home)yield return null;
            string carry="";
            bool held=false;
            int rank=0;
            float report=0;
            while(true){
                yield return null;
                if(held){Release();held=false;continue;}
                var game=FindAnyObjectByType<Pilgrimage>();
                if(!game||game.Transferring){
                    if(FindAnyObjectByType<HollowNave>())break;
                    continue;
                }
                if(game.GuildPage=="Title")continue;
                Check(game.GuildPage!="Draft"&&game.GuildPage!="Evolve"&&game.GuildPage!="Dead",game.FightState);
                if(Time.unscaledTime>report){
                    report=Time.unscaledTime+4;
                    Debug.Log("CV M6 "+game.FightState);
                }
                if(game.GuildPage=="Arrival"&&carry.Length>0){
                    Check(carry==game.Carry,"damaged carry");
                    Debug.Log("CV M6 carry "+game.Carry);
                    carry="";
                }
                if(game.GuildPage=="Run"){
                    if(game.Dense&&rank!=game.Depth*10+game.RankNumber){
                        rank=game.Depth*10+game.RankNumber;
                        Capture(mode+rank);
                        if(mode.EndsWith("Pause")&&rank==12){
                            Check(CampaignRead().run.restRank==1,"second rank checkpoint");
                            Debug.Log("CV M6 PASS "+mode);
                            yield break;
                        }
                    }
                    continue;
                }
                if(game.GuildPage!="Decision")continue;
                float ready=Time.unscaledTime+.65f;
                while(Time.unscaledTime<ready)yield return null;
                var saved=CampaignRead();
                Check(saved.run.id==attempt&&saved.run.phase==ExpeditionPhase.Decision&&!saved.run.pending&&
                    saved.run.experience==0&&saved.learned==0&&saved.run.hiveKills>0,"clear state");
                Capture(mode+"Clear"+game.Depth);
                bool push=wing>0&&game.Depth==1;
                if(push)carry=game.Carry;
                Button(push?GamepadButton.West:GamepadButton.South);
                held=true;
                yield return null;
            }
            var final=CampaignRead();
            Check(final.run==null&&final.result.runId==attempt&&final.result.banked==(wing==0?5:wing==1?9:8)&&
                final.campaign.cash==final.result.banked+(wing==0?0:3)&&final.learned==(wing==0?0:1<<(wing-1)),"wrong settlement");
            Debug.Log("CV M6 PASS "+mode);
        }
    }
}
