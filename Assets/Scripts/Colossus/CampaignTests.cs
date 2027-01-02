using System;
using System.IO;

namespace CyberVeil.Colossus
{
    internal sealed partial class ExpeditionStore
    {
        internal static void CampaignSelfTest()
        {
            void Check(bool ok,string label)
            {
                if(!ok)throw new InvalidOperationException("Campaign QA: "+label);
            }
            string root=Path.Combine(Path.GetTempPath(),"CyberVeil-Campaign-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                // Import from four real v7 states without touching the old wallet, run or receipt.
                for(int i=0;i<4;i++){
                    var old=new ExpeditionStore(Path.Combine(root,"M5"+i));
                    var source=new ExpeditionData{memories=4,learned=1,secured=14};
                    Check(old.TryDeploy(ref source,5122,0),"legacy deployment");
                    if(i==1){
                        source.run.pending=true;source.run.offers=new[]{1,2,4};
                        source.run.phase=ExpeditionPhase.Reward;
                        old.Save(source);
                    }
                    if(i==2)Check(old.TryResolve(ref source,source.run.id,ExpeditionOutcome.Death),"legacy loss");
                    if(i==3){
                        source.run.waves=1;
                        Check(old.TryClear(ref source,source.run.id,1)&&
                            old.TryResolve(ref source,source.run.id,ExpeditionOutcome.Extract),"legacy receipt");
                    }
                    var json=File.ReadAllText(old.path);
                    var slot=CampaignSlot(old);
                    var d=slot.LoadCampaign();
                    Check(slot.ImportAvailable&&slot.StartCampaign(ref d,true),"archive");
                    d=slot.LoadCampaign();
                    Check(d.learned==0&&d.memories==4&&d.campaign.cash==0&&d.campaign.Living==2&&
                          d.run==null&&File.ReadAllText(old.path)==json&&
                          File.ReadAllText(slot.path+".original-v7")==json,"isolated archive");
                }
                foreach(int wing in new[]{1,2}){
                    var slot=new ExpeditionStore(Path.Combine(root,"Order"+wing));
                    var d=NewOrder(5122);
                    Check(slot.StartCampaign(ref d,false)&&!slot.Recruit(ref d,2)&&
                        slot.Launch(ref d,0)&&d.run.role==0&&d.run.support==1&&
                        d.run.growth==0&&!slot.SelectSupport(ref d,0),"Nave");
                    var id=d.run.id;
                    Check(!slot.TryClear(ref d,id,1),"premature clear");
                    d.run.waves=1;
                    Check(slot.TryClear(ref d,id,1)&&!slot.TryClear(ref d,id,1)&&!slot.TryContinue(ref d,id),"once");
                    d=slot.LoadCampaign();
                    slot.writeProbe=after=>{if(!after)throw new IOException("interrupted");};
                    Check(!slot.TryResolve(ref d,id,ExpeditionOutcome.Extract)&&d.campaign.cash==0&&
                        slot.LoadCampaign().run.id==id,"pre-commit failure");
                    slot.writeProbe=after=>{if(after)throw new IOException("lost acknowledgement");};
                    Check(slot.TryResolve(ref d,id,ExpeditionOutcome.Extract),"installed receipt");
                    slot.writeProbe=null;
                    d=slot.LoadCampaign();
                    Check(!slot.TryResolve(ref d,id,ExpeditionOutcome.Extract)&&d.campaign.cash==5&&
                        slot.TryAcknowledge(ref d,id)&&!slot.Launch(ref d,0)&&slot.Launch(ref d,wing)&&
                        d.run.hp==100&&d.run.role==0&&d.run.support==1,"locked frontier");
                    id=d.run.id;
                    void Bonus(){
                        d.run.waves=1<<wing;
                        d.run.currents=d.run.seals=1<<(wing-1);
                        Check(slot.TryClear(ref d,id,1)&&slot.TryContinue(ref d,id),"press on");
                        d=slot.LoadCampaign();
                        Check(d.run.depth==2&&d.run.cargo==5&&!slot.TryClear(ref d,id,2),"fresh room");
                    }
                    Bonus();
                    Check(slot.TryResolve(ref d,id,ExpeditionOutcome.Death,"Glass charge")&&
                        slot.TryAcknowledge(ref d,id)&&d.campaign.Living==1&&d.campaign.cash==5&&
                        d.learned==0&&!slot.SelectKnight(ref d,0)&&!slot.Launch(ref d,3-wing)&&
                        slot.Launch(ref d,wing)&&d.run.growth==0&&d.run.role==1&&d.run.support==-1,"solo retry");
                    id=d.run.id;
                    Bonus();
                    d.run.waves=1<<wing;
                    Check(slot.TryClear(ref d,id,2)&&slot.TryResolve(ref d,id,ExpeditionOutcome.Extract)&&
                        slot.TryAcknowledge(ref d,id)&&!slot.Launch(ref d,wing)&&d.campaign.NextZone==3-wing&&
                        d.campaign.cash==(wing==1?14:13)&&d.learned==1<<(wing-1),"next wing locked");
                    // Exercise either hire first and use each as lead with a non-default supporter.
                    int recruit=wing+1;
                    Check(slot.Recruit(ref d,recruit)&&!slot.Recruit(ref d,recruit)&&
                        slot.Recruit(ref d,5-recruit)&&!slot.Recruit(ref d,5-recruit),"unique hires");
                    d=slot.LoadCampaign();
                    Check(d.campaign.Living==3&&d.campaign.knights.Length==4&&
                        d.campaign.knights[0].dead&&d.campaign.knights[2].specialty==recruit&&
                        d.campaign.knights[3].specialty==5-recruit,"hire order");
                    Check(!slot.SelectSupport(ref d,0)&&!slot.SelectSupport(ref d,1)&&
                        slot.SelectKnight(ref d,2)&&slot.SelectSupport(ref d,3),"choose support");
                    d=slot.LoadCampaign();
                    Check(slot.Launch(ref d,3-wing)&&d.run.role==recruit&&d.run.support==5-recruit&&
                        !slot.SelectSupport(ref d,1)&&!slot.SelectKnight(ref d,1),"lock roles");
                    id=d.run.id;
                    Check(slot.TryResolve(ref d,id,ExpeditionOutcome.Abandon)&&slot.TryAcknowledge(ref d,id)&&
                        d.campaign.support==3&&d.campaign.selected==1,"surviving supporter");
                    var previous=d.campaign.id;
                    Check(slot.RestartCampaign(ref d)&&d.campaign.id!=previous&&d.campaign.cash==0&&d.learned==0,"restart");
                    for(int k=0;k<2;k++){
                        Check(slot.Launch(ref d,0),"retry before income");
                        id=d.run.id;
                        Check(slot.TryResolve(ref d,id,ExpeditionOutcome.Abandon)&&slot.TryAcknowledge(ref d,id),"forfeit");
                    }
                    Check(slot.LoadCampaign().campaign.Extinct&&!slot.Launch(ref d,0)&&!slot.Recruit(ref d,2),"extinction");
                }
            }
            finally { Directory.Delete(root,true); }
        }
    }
}
