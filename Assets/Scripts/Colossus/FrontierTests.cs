using System;
using System.IO;
using UnityEngine;

namespace CyberVeil.Colossus
{
    internal sealed partial class ExpeditionStore
    {
        // Run explicitly from the Editor. Vary progression through the same
        // ledger operations the game uses. Only simulate the combat proofs.
        internal static void FrontierSelfTest()
        {
            int seed=0, first=1, policy=0, stage=0;
            void Check(bool ok,string label)
            {
                if(!ok)throw new InvalidOperationException(
                    $"Frontier QA {label}, seed {seed}, first {first}, policy {policy}, stage {stage}");
            }

            void Prove(ExpeditionRun r)
            {
                r.waves |= 1<<r.zone;
                if(r.zone==1||r.zone==2){
                    r.currents |= 1<<(r.zone-1);
                    r.seals |= 1<<(r.zone-1);
                }
                if(r.zone==3 && r.depth==2)r.conduitWon=true;
                if(r.zone==4)r.frontCleared=true;
            }

            bool SameRoute(ExpeditionRun a,ExpeditionRun b) =>
                a.zone==b.zone && a.seed==b.seed && a.variant==b.variant && a.pack==b.pack &&
                a.lungPack==b.lungPack && a.crossingPack==b.crossingPack &&
                a.spinePack==b.spinePack && a.frontSide==b.frontSide;

            // Safe spends nothing. The other policies buy different stock and
            // reroll. No prerequisite purchase may gate a required departure.
            for(first=1;first<=2;first++)
            for(seed=0;seed<1000;seed++)
            {
                var baseline=new ExpeditionRun[6];
                for(policy=0;policy<3;policy++){
                    var d=NewOrder(seed);
                    var c=d.campaign;
                    int gross=0,spent=0;
                    // Policy 2 cycles through the six genuinely mixed routes.
                    int risks=policy==0?0:policy==1?7:1+seed%6;
                    for(stage=0;stage<=5;stage++){
                        int zone=stage==1?first:stage==2?3-first:stage;
                        Check(!Depart(d,stage==5?0:5),"shortcut");
                        Check(Depart(d,zone)&&Valid(d),"departure");
                        var r=d.run;
                        if(policy==0)baseline[stage]=r;
                        else Check(SameRoute(r,baseline[stage]),"stock changed route");
                        Check(!Resolve(d,r.id,ExpeditionOutcome.Extract,"") &&
                              !Clear(r,r.id,1) && !ApplyTrade(d,Trade.Reroll,0),"early payout or trade");
                        if(zone==5){
                            Check(r.lastWing==3-first && r.checkpoint==4 && r.hp==100 && r.cargo==0 &&
                                c.powers==3 && r.frontCleared && (r.waves&16)!=0,"Heart gate");
                            break;
                        }
                        Prove(r);
                        Check(Clear(r,r.id,1)&&!Clear(r,r.id,1)&&Valid(d),"first proof");
                        bool risk=zone>=1 && zone<=3 && (risks&(1<<(zone-1)))!=0;
                        if(risk){
                            Check(Continue(r,r.id)&&r.cargo==5&&!Continue(r,r.id)&&Valid(d),"one bonus only");
                            Check(!Clear(r,r.id,2),"fresh bonus defenders");
                            Prove(r);
                            Check(Clear(r,r.id,2)&&Valid(d),"bonus proof");
                        }else if(zone==0||zone==4)Check(!Continue(r,r.id),"unexpected bonus");
                        int pay=risk?(zone==1?9:8):5;
                        Check(Resolve(d,r.id,ExpeditionOutcome.Extract,"") &&
                              !Resolve(d,r.id,ExpeditionOutcome.Extract,"") && !Depart(d,zone),"one receipt");
                        gross+=pay;
                        Check(c.stage==stage+1 && c.shop.visit==c.stage && c.knights[0].service==c.stage &&
                              c.cash==gross-spent && d.result.banked==pay && Valid(d),"settlement");
                        d.result.acknowledged=true;
                        Check(!Depart(d,zone),"repeat farming");
                        var s=c.shop;
                        Check(s.voucher==(zone==3 && risk),"voucher eligibility");
                        if(policy!=0){
                            int fee=s.voucher?0:1;
                            Check(s.Fee==fee && ApplyTrade(d,Trade.Reroll,0) &&
                                !s.voucher && s.rolls==1 && s.Fee==2,"reroll price");
                            spent+=fee;
                            int item=s.stock[policy==1?0:3];
                            Check(item!=0 && Price(item)>0 && ApplyTrade(d,Trade.Buy,item) &&
                                  !ApplyTrade(d,Trade.Buy,item),"duplicate purchase");
                            spent+=Price(item);
                            Check(!ApplyTrade(d,Trade.Buy,0) && c.cash==gross-spent && Valid(d),"treasury");
                        }
                    }
                    int expected=25+((risks&1)!=0?4:0)+((risks&2)!=0?3:0)+((risks&4)!=0?3:0);
                    Check(gross==expected && gross>=25 && gross<=35 && c.cash+spent==gross,"gross income");
                }
            }

            // Fixtures stop just before a given departure. No scene or normal
            // user save is opened. Populate the preceding stages by extraction.
            ExpeditionData Fixture(int count)
            {
                var d=NewOrder(seed);
                for(int i=0;i<count;i++){
                    Check(Depart(d,i==1?first:d.campaign.NextZone),"fixture launch");
                    var r=d.run;
                    Prove(r);
                    Check(Clear(r,r.id,1)&&Resolve(d,r.id,ExpeditionOutcome.Extract,""),"fixture proof");
                    d.result.acknowledged=true;
                }
                return d;
            }

            // Fail before every proof and during every bonus, including both
            // holders of the final pulse. The same stage must remain retryable.
            policy=3;
            for(first=1;first<=2;first++)
            for(seed=0;seed<2;seed++)
            for(stage=0;stage<=5;stage++)
            for(int depth=1;depth<=(stage>=1 && stage<=3?2:1);depth++){
                var d=Fixture(stage);
                var c=d.campaign;
                int zone=stage==1?first:c.NextZone;
                string before=JsonUtility.ToJson(c.shop);
                int powers=c.powers;
                Check(Depart(d,zone),"loss launch");
                var r=d.run;
                if(zone==3)r.garden=2;
                if(depth==2){
                    Prove(r);
                    Check(Clear(r,r.id,1)&&Continue(r,r.id),"loss stake");
                }
                Check(Resolve(d,r.id,ExpeditionOutcome.Death,"QA") && Valid(d) &&
                    c.stage==stage && c.NextZone==zone && c.cash==5*stage &&
                    d.result.lost==(depth-1)*5 && c.Living==1 && c.powers==powers &&
                    !c.keeperPending && c.garden==0 && before==JsonUtility.ToJson(c.shop),"loss rollback");
                d.result.acknowledged=true;
                Check(Depart(d,zone) && SameRoute(r,d.run) && r.knightId!=d.run.knightId &&
                    d.run.cargo==0 && d.run.depth==1,"successor");
                Check(Resolve(d,d.run.id,ExpeditionOutcome.Death,"QA") && c.Extinct && Valid(d),"last death");
                d.result.acknowledged=true;
                Check(!Depart(d,zone)&&!ApplyTrade(d,Trade.Reroll,0),"extinction");
            }

            string root=Path.Combine(Path.GetTempPath(),"CyberVeil-Frontier-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                seed=5122;
                for(first=1;first<=2;first++){
                    // Recreate v8 envelopes with no separate zone field, both
                    // during the first wing's bonus and at the M6 shop cap.
                    for(stage=1;stage<=2;stage++){
                        var slot=new ExpeditionStore(Path.Combine(root,$"v8-{first}-{stage}"));
                        var d=Fixture(stage);
                        if(stage==1){
                            Check(Depart(d,first),"old launch");
                            Prove(d.run);
                            Check(Clear(d.run,d.run.id,1)&&Continue(d.run,d.run.id),"old bonus");
                        }
                        d.revision=17;
                        var file=new Envelope {schema=8,active=d.run!=null,
                            payload=JsonUtility.ToJson(d).Replace("\"zone\":"+first+",","")};
                        file.checksum=Checksum(file);
                        string raw=JsonUtility.ToJson(file);
                        Directory.CreateDirectory(slot.folder);
                        File.WriteAllText(slot.path,raw);
                        string shop=JsonUtility.ToJson(d.campaign.shop);
                        d=slot.LoadCampaign();
                        Check(!slot.Blocked && d.revision==17 && d.campaign.stage==stage &&
                            d.campaign.wing==first && shop==JsonUtility.ToJson(d.campaign.shop) &&
                            (stage==1 ? d.run?.zone==first && d.run.cargo==5 && d.run.depth==2 :
                                d.run==null && d.campaign.NextZone==3-first),"v8 read");
                        slot.Save(d);
                        Check(Read(slot.path,out int schema)!=null && schema==9 &&
                            File.ReadAllText(slot.PreMigration(8))==raw,"v8 preserved");
                        if(stage==2)Check(slot.Launch(ref d,3-first),"v8 second wing");
                    }

                    stage=3;
                    var order=new ExpeditionStore(Path.Combine(root,"Final"+first));
                    var data=Fixture(3);
                    data.memories=7;
                    Check(order.StartCampaign(ref data,false) && order.Launch(ref data,3),"Crossing");
                    string id=data.run.id;
                    data.run.garden=first;
                    Prove(data.run);
                    Check(order.TryClear(ref data,id,1)&&order.TryContinue(ref data,id),"surge");
                    data=order.LoadCampaign();
                    data.run.waves=8;
                    Check(data.run.cargo==5 && data.run.fork==2 &&
                        !order.TryClear(ref data,id,2),"conduit required");
                    Prove(data.run);
                    Check(order.TryClear(ref data,id,2) && order.TryResolve(ref data,id,ExpeditionOutcome.Extract) &&
                        !order.TryKeeper(ref data,2) && order.TryAcknowledge(ref data,id),"Keeper receipt");
                    data=order.LoadCampaign();
                    if(first==2){
                        Check(data.campaign.keeperPending && !order.Launch(ref data,4) &&
                            !order.TryTrade(ref data,data.revision,Trade.Reroll) &&
                            order.TryKeeper(ref data,2) && !order.TryKeeper(ref data,2) &&
                            !order.TryTrade(ref data,data.revision,Trade.Socket),"Keeper circuit");
                    }
                    data=order.LoadCampaign();
                    Check(data.campaign.garden==first && data.campaign.corruption==first-1 &&
                        data.campaign.shop.Fee==0 && order.TryTrade(ref data,data.revision,Trade.Reroll) &&
                        data.campaign.cash==23 && data.campaign.shop.Fee==2,"voucher spent once");

                    stage=4;
                    Check(order.Launch(ref data,4) && data.run.garden==first && data.run.checkpoint==3,"Spine");
                    id=data.run.id;
                    data.run.waves=16;
                    Check(!order.TryClear(ref data,id,1),"Spine front required");
                    Prove(data.run);
                    Check(order.TryClear(ref data,id,1),"Spine clear "+order.Notice);
                    Check(order.TryResolve(ref data,id,ExpeditionOutcome.Extract),"Spine bank "+order.Notice);
                    Check(order.TryAcknowledge(ref data,id),"final shop");
                    data=order.LoadCampaign();
                    stage=5;
                    Check(data.campaign.shop.visit==5 && data.campaign.cash==28 &&
                        !order.TryTrade(ref data,data.revision,Trade.Reserve,data.campaign.shop.stock[0]) &&
                        order.Launch(ref data,5),"Heart");
                    id=data.run.id;
                    if(first==2){
                        Check(order.TryResolve(ref data,id,ExpeditionOutcome.Death) &&
                            order.TryAcknowledge(ref data,id) && order.Launch(ref data,5) &&
                            data.run.id!=id && data.campaign.Living==1,"Heart succession");
                        id=data.run.id;
                    }
                    bool saveGod=first==1;
                    Check(!order.TryFinish(ref data,id,saveGod) && data.run.hp==100 &&
                        data.run.garden==first && data.run.lastWing==3-first,"boss entry");
                    data.run.checkpoint=5;
                    order.Save(data);
                    data=order.LoadCampaign();
                    Check(!order.TryResolve(ref data,id,ExpeditionOutcome.Abandon) &&
                        !order.TryFinish(ref data,"other",saveGod) && !order.RestartCampaign(ref data),"altar guard");
                    order.writeProbe=after=>{if(!after)throw new IOException("interrupted");};
                    Check(!order.TryFinish(ref data,id,saveGod) && order.LoadCampaign().run.checkpoint==5,
                        "altar retry");
                    order.writeProbe=after=>{if(after)throw new IOException("lost acknowledgement");};
                    Check(order.TryFinish(ref data,id,saveGod),"ending installed");
                    order.writeProbe=null;
                    data=order.LoadCampaign();
                    Check(!order.TryFinish(ref data,id,!saveGod) && data.run==null && data.campaign.Complete &&
                        data.campaign.ending==first && data.endings==first && data.clears==1 &&
                        data.result.outcome==ExpeditionOutcome.Victory && data.result.banked==0 &&
                        data.campaign.cash==28 && data.campaign.shop.visit==5 &&
                        order.TryAcknowledge(ref data,id) && !order.Launch(ref data,5) &&
                        !order.TryTrade(ref data,data.revision,Trade.Reroll),"terminal receipt");
                    string completed=data.campaign.id;
                    Check(order.RestartCampaign(ref data),"fresh order");
                    data=order.LoadCampaign();
                    var fresh=data.campaign;
                    Check(fresh.id!=completed && fresh.stage==0 && fresh.Living==2 && fresh.cash==0 &&
                        fresh.corruption==0 && fresh.garden==0 && fresh.powers==0 && fresh.shop.visit==0 &&
                        data.memories==7 && data.endings==first && data.clears==1 && data.deaths==0 &&
                        data.inducted && order.Launch(ref data,0),"archive only");
                }
            }
            finally { Directory.Delete(root,true); }
        }
    }
}
