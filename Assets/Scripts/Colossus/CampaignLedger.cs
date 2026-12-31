using System;
using System.IO;
using UnityEngine;

namespace CyberVeil.Colossus
{
    [Serializable]
    internal sealed class KnightData
    {
        public string id, cause = "";
        public int specialty, service;
        public bool dead, winded;
        public string Role => specialty switch { 0=>"Founder", 3=>"Warden", 2=>"Sentinel", _=>"Vanguard" };
        public static KnightData Create(int specialty) =>
            new KnightData { id=Guid.NewGuid().ToString("N"), specialty=specialty };
    }

    [Serializable]
    internal sealed class CampaignData
    {
        public string id;
        public int seed, stage, cash, purchased, owned, equipped, awakened, slots=2, corruption;
        public int powers, selected, wing, candidate;
        public int garden, ending;
        public bool keeperPending;
        public KnightData[] knights;
        public ShopData shop = new ShopData();
        public int Living {
            get {
                int count=0;
                foreach(var knight in knights)if(!knight.dead)count++;
                return count;
            }
        }
        public bool Extinct => Living==0;
        public bool Complete => stage==6;
        // The first wing remains locked through retries. A physical checkpoint
        // can serve more than one departure (the Spine starts at camp 3).
        public int NextZone => stage switch {
            0=>0, 1=>wing==0?1:wing, 2=>3-wing, 3=>3, 4=>4, 5=>5, _=>-1
        };

        public int Effective(int index)
        {
            var k=knights[index];
            int shift=k.specialty*2;
            int ranks=Math.Min(3,((purchased>>shift)&3)+(k.service>=2?2:1));
            return (purchased&~(3<<shift))|(ranks<<shift);
        }
    }

    internal sealed partial class ExpeditionStore
    {
        string previousPath;
        public bool ImportAvailable { get; private set; }

        public static ExpeditionStore OpenCampaign()
        {
            var old=OpenGuild();
            return CampaignSlot(old);
        }

        static ExpeditionStore CampaignSlot(ExpeditionStore old) =>
            new ExpeditionStore(Path.Combine(old.folder,"Order")) { previousPath=old.path };

        public static ExpeditionData NewOrder(int seed) => new ExpeditionData {
            campaign=new CampaignData {
                id=Guid.NewGuid().ToString("N"), seed=seed, candidate=(seed&1)==0?2:5,
                knights=new[]{KnightData.Create(0),KnightData.Create(3)}
            }
        };

        static void CopyArchive(ExpeditionData from, ExpeditionData to)
        {
            to.inducted=from.inducted;
            to.memories=from.memories;
            to.endings=from.endings;
            to.clears=from.clears;
            to.vowsWon=from.vowsWon;
            to.discoveries=from.discoveries;
            to.remembrances=from.remembrances;
            to.seenIntros=from.seenIntros;
        }

        public ExpeditionData LoadCampaign()
        {
            var data=Load(false);
            if(data.IsCampaign)return data;
            if(data.revision!=0 || data.run!=null)Block("Unexpected campaign file. Saving disabled.");
            ImportAvailable=!Blocked&&File.Exists(previousPath);
            if(!GuildTesting)return NewOrder(Guid.NewGuid().GetHashCode()&int.MaxValue);
            // Flip the low seed bit to exercise the complementary pressure
            // variant in all three optional fights on disposable QA profiles.
            return NewOrder(Array.IndexOf(Environment.GetCommandLineArgs(),"-cvAlternatePressure")>=0?5123:5122);
        }

        public bool StartCampaign(ref ExpeditionData data,bool import)
        {
            if(Blocked||data.revision!=0||!data.IsCampaign||File.Exists(path))return false;
            return Commit(ref data, next=>{
                if(import){
                    if(!ImportAvailable)return false;
                    var old=Read(previousPath,out int version);
                    if(old==null||version!=7){ Notice="Use a valid M5 archive or start fresh."; return false; }
                    Directory.CreateDirectory(folder);
                    string backup=path+".original-v7";
                    if(File.Exists(backup)&&File.ReadAllText(backup)!=File.ReadAllText(previousPath))
                        backup+="-"+Guid.NewGuid().ToString("N");
                    if(!File.Exists(backup))File.Copy(previousPath,backup);
                    if(File.ReadAllText(backup)!=File.ReadAllText(previousPath)||Read(backup)==null)return false;
                    CopyArchive(old,next);
                }
                return true;
            });
        }

        public bool RestartCampaign(ref ExpeditionData data)
        {
            if(Blocked||!AtHome(data))return false;
            var next=NewOrder(Guid.NewGuid().GetHashCode()&int.MaxValue);
            CopyArchive(data,next);
            next.revision=data.revision;
            if(!Commit(ref next,_=>true))return false;
            data=next;
            return true;
        }

        static bool AtHome(ExpeditionData data) => data.IsCampaign&&data.run==null&&
            (data.result.outcome==ExpeditionOutcome.None||data.result.acknowledged);

        public static int Variant(CampaignData c,int wing) => (c.seed^(c.seed>>8)^wing)&1;

        public bool SelectKnight(ref ExpeditionData data,int index) => Commit(ref data,d=>{
            var c=d.campaign;
            if(!AtHome(d)||c.Complete||(uint)index>=c.knights.Length||c.knights[index].dead||
               index!=0&&c.stage==0&&!d.inducted&&d.deaths==0)return false;
            c.selected=index;
            return true;
        });

        public bool Recruit(ref ExpeditionData data) => Commit(ref data,d=>{
            var c=d.campaign;
            if(!AtHome(d)||c.Extinct||c.Complete||c.keeperPending||c.stage==0||c.cash<5||c.knights.Length!=2)return false;
            Array.Resize(ref c.knights,3);
            c.knights[2]=KnightData.Create(c.candidate);
            c.cash-=5;
            return true;
        });

        public bool TryKeeper(ref ExpeditionData data,int choice) => Commit(ref data,d=>{
            var c=d.campaign;
            if(!AtHome(d)||!c.keeperPending||c.stage!=4||c.Extinct)return false;
            if(choice==2){
                if(c.shop.darkened||c.corruption>=4)return false;
                c.garden=2;
                c.shop.darkened=true;
                c.corruption++;
            }else if(choice!=0)return false;
            c.keeperPending=false;
            return true;
        });

        public bool Launch(ref ExpeditionData data,int zone) => Commit(ref data,d=>Depart(d,zone));

        static bool Depart(ExpeditionData d,int zone)
        {
            var c=d.campaign;
            if(!AtHome(d)||c.Extinct||c.Complete||c.keeperPending||c.knights[c.selected].dead)return false;
            if(c.stage==1&&c.wing==0){
                if(zone!=1&&zone!=2)return false;
                c.wing=zone;
            }else if(zone!=c.NextZone)return false;
            var knight=c.knights[c.selected];
            int seed=unchecked(c.seed+zone*2593)&int.MaxValue;
            d.run=new ExpeditionRun{
                campaign=true,knightId=knight.id,phase=ExpeditionPhase.Entry,depth=1,
                seed=seed,pack=seed%3,zone=zone,checkpoint=zone>=4?zone-1:zone,variant=Variant(c,zone),
                destination=zone==2?GuildDestination.Lung:GuildDestination.Orchard,
                startLearned=d.learned,startMemories=d.memories,initiation=zone==0&&!d.inducted,
                currents=c.powers,seals=zone>=4?15:c.powers,route=c.wing,
                lastWing=c.stage>=3?3-c.wing:c.powers,garden=c.garden,
                finalDraft=zone>=4,frontCleared=zone==5,waves=zone==5?16:0,
                growth=c.Effective(c.selected),relics=c.equipped,awakened=c.awakened&c.equipped,
                corruption=c.corruption,hp=knight.winded&&zone!=5?75:100
            };
            d.run.Plan();
            return true;
        }

        static int CampaignHaul(ExpeditionRun r) => r.cleared==0?0:r.cleared==1?5:r.zone==1?9:8;

        static bool ClearStage(ExpeditionRun r)
        {
            if((uint)r.zone>=5||(r.waves&(1<<r.zone))==0||r.phase!=ExpeditionPhase.Entry||r.hp<=0)return false;
            if(r.zone==1||r.zone==2){
                int bit=1<<(r.zone-1);
                if((r.currents&r.seals&bit)==0)return false;
            }
            if(r.zone==3&&r.depth==2&&(!r.conduitWon||r.fork!=2))return false;
            if(r.zone==4&&!r.frontCleared)return false;
            r.phase=ExpeditionPhase.Decision;
            r.cleared=r.depth;
            r.cargo=CampaignHaul(r);
            r.restRank=0;
            return true;
        }

        static bool RiskStage(ExpeditionRun r)
        {
            if(r.zone<1||r.zone>3)return false;
            if(r.zone==3)r.fork=2;
            r.depth=2;
            r.restRank=r.waves=r.courierCalls=r.repairs=0;
            r.fallen=Array.Empty<string>();
            r.phase=ExpeditionPhase.Entry;
            return true;
        }

        static bool SettleStage(ExpeditionData d,ExpeditionOutcome outcome,string cause)
        {
            var c=d.campaign;
            var r=d.run;
            var k=c.knights[c.selected];
            var receipt=new ExpeditionResult {runId=r.id,knightId=k.id,outcome=outcome,
                memories=d.memories&~r.startMemories};
            if(outcome==ExpeditionOutcome.Extract){
                if(r.phase!=ExpeditionPhase.Decision||r.hp<=0||r.zone!=c.NextZone||r.zone>=5)return false;
                c.cash+=receipt.banked=r.cargo;
                if(r.zone==1||r.zone==2){
                    receipt.learned=1<<(r.zone-1);
                    c.powers|=receipt.learned;
                }
                if(r.zone==3){
                    c.garden=r.garden==1?1:0;
                    c.keeperPending=r.garden==2;
                }
                d.learned=c.powers;
                d.inducted=true;
                c.stage++;
                k.service++;
                foreach(var member in c.knights)member.winded=member==k;
                Restock(d);
                if(r.zone==3&&r.depth==2)c.shop.voucher=true;
            }else if(outcome==ExpeditionOutcome.Death||outcome==ExpeditionOutcome.Abandon){
                if(r.checkpoint==5||outcome==ExpeditionOutcome.Death&&r.phase==ExpeditionPhase.Decision)return false;
                k.dead=true;
                d.deaths++;
                k.cause=d.lastDeath=receipt.cause=outcome==ExpeditionOutcome.Abandon?"Forfeit":
                    string.IsNullOrEmpty(cause)?"Veymar":cause;
                receipt.lost=r.cargo;
                int next=Array.FindIndex(c.knights,n=>!n.dead);
                if(next>=0)c.selected=next;
            }else return false;
            d.result=receipt;
            d.run=null;
            return true;
        }

        // Camp 5 is the durable altar after the kill. Only the narrative
        // choice can close it, and it never pays a bounty or creates stock.
        public bool TryFinish(ref ExpeditionData data,string runId,bool saveGod) => Commit(ref data,d=>{
            var c=d.campaign;
            var r=d.run;
            if(r==null||r.id!=runId||!ValidCampaign(d)||c.stage!=5||r.zone!=5||r.checkpoint!=5)return false;
            c.stage=6;
            c.ending=saveGod?1:2;
            d.endings|=c.ending;
            d.clears++;
            d.lastBuild=r.relics;
            d.lastSeed=r.seed;
            d.result=new ExpeditionResult{runId=runId,knightId=r.knightId,outcome=ExpeditionOutcome.Victory};
            d.run=null;
            return true;
        });

        static bool ValidCampaign(ExpeditionData d)
        {
            var c=d.campaign;
            if(c.knights==null||c.knights.Length<2||c.knights.Length>3||(uint)c.selected>=c.knights.Length||
               (uint)c.stage>6||(uint)c.wing>2||c.cash<0||c.powers!=d.learned||
               c.stage==0&&c.wing!=0||c.stage>=2&&c.wing==0||
               c.powers!=(c.stage<2?0:c.stage==2?c.wing:3)||
               (uint)c.garden>2||c.garden!=0&&c.stage<4||c.keeperPending&&(c.stage!=4||c.garden!=0)||
               (uint)c.ending>2||c.Complete!=(c.ending!=0)||(d.endings&c.ending)!=c.ending||
               c.Complete!=(d.result.outcome==ExpeditionOutcome.Victory)||
               (uint)c.corruption>4||c.slots<2||c.slots>3||(uint)c.purchased>4095||
               (uint)c.owned>255||(c.equipped&~c.owned)!=0||(c.awakened&~c.owned)!=0)return false;
            for(int i=0;i<c.knights.Length;i++){
                var k=c.knights[i];
                if(k==null||string.IsNullOrEmpty(k.id)||(uint)k.specialty>=6||k.service<0)return false;
                for(int j=0;j<i;j++)if(c.knights[j].id==k.id)return false;
            }
            if(!ValidShop(c)||!c.Extinct&&c.knights[c.selected].dead)return false;
            if(d.result.outcome!=ExpeditionOutcome.None&&
               (string.IsNullOrEmpty(d.result.runId)||!Array.Exists(c.knights,k=>k.id==d.result.knightId)))return false;
            var r=d.run;
            if(r==null)return true;
            return r.campaign&&!c.Complete&&!c.Extinct&&r.knightId==c.knights[c.selected].id&&
                !c.keeperPending&&r.zone==c.NextZone&&(c.stage!=1||c.wing!=0)&&
                (r.zone==5?r.checkpoint==4||r.checkpoint==5:r.checkpoint==Math.Min(3,r.zone))&&
                (r.zone!=5||r.phase==ExpeditionPhase.Entry&&r.frontCleared&&(r.waves&16)!=0)&&
                r.depth>=1&&r.depth<=(r.zone>=1&&r.zone<=3?2:1)&&
                (r.phase==ExpeditionPhase.Entry||r.phase==ExpeditionPhase.Decision)&&
                r.cleared==(r.phase==ExpeditionPhase.Decision?r.depth:r.depth-1)&&r.cargo==CampaignHaul(r)&&
                r.growth==c.Effective(c.selected)&&r.relics==c.equipped&&r.awakened==(c.equipped&c.awakened)&&
                !r.pending&&!r.evolving&&r.corruption==c.corruption&&(uint)r.restRank<=(r.zone==4?3u:2u);
        }
    }
}
