using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        float ambushDelay;
        bool ForkCombat=>run!=null&&run.fork==2&&!run.conduitWon;

        void PopulateFork()
        {
            for(int i=1;i<=2;i++){
                var p=At(i==1?-6:6,42);
                var e=new Foe{id="conduit."+i,room=7,kind=i,home=p,life=i==1?64:210,rig=Actor(i,p)};
                e.Reset();
                e.hp=0;
                e.rig.gameObject.SetActive(false);
                foes.Add(e);
            }
        }

        void ResetFork()
        {
            ambushDelay=ForkCombat?1.25f:0;
            foreach(var e in foes)if(e.room==7){
                e.home=At((e.kind==1?-6:6)*(run.route==2?-1:1),42);
                e.rig.gameObject.SetActive(false);
                e.hp=0;
            }
        }

        void ChooseFork(int choice)
        {
            if(page!=Page.Fork||run.fork!=0||choice<1||choice>2)return;
            SetPage(Page.Run);
            run.fork=choice;
            if(choice==1){
                if((run.vow&2)==0)hp=Min(MaxHealth,hp+20);
                fx.Wave(pos+up*.15f,4,aquaGlow,.58f,.12f,inward:true);
                OpenShortcut();
            }else{
                ambushDelay=1.25f;
                music.Cue("windup");
                Say("Break the ambush to claim a new relic offer.",3);
                Camp(3);
            }
            if(testing)Debug.Log($"QA conduit {choice} hp={hp}");
        }

        void OpenShortcut()
        {
            Unseal(2);
            Camp(3);
            Say(run.conduitWon?"Reroll earned. A red mender slips through the west wall below.":
                "The nave opens below. A red mender slips through its west wall.",5);
        }

        bool TickFork(float dt)
        {
            if(ForkCombat){
                if(ambushDelay>0){
                    ambushDelay-=dt;
                    foreach(var e in foes)if(e.room==7){
                        fx.Ring(e.home+up*.15f,1.7f,.11f,fire);
                        fx.Ring(e.home+up*.15f,Max(.1f,ambushDelay*1.35f),.09f,amber);
                        if(ambushDelay>0)continue;
                        e.Reset();
                        e.stagger=.55f;
                        e.rig.gameObject.SetActive(true);
                        fx.Spray(e.home,fire,30,6);
                    }
                    if(ambushDelay<=0)music.Cue("slam");
                }else if(RoomCleared(7)&&WaveWon(3)){
                    run.conduitWon=true;
                    run.rerolls++;
                    OpenShortcut();
                    if(testing)Debug.Log("QA conduit cleared");
                }
                return false;
            }
            if(run.fork!=0||!city.Closed(2)||pos.z<35||Abs(pos.x)>6)return false;
            if(!RoomCleared(3)||engaged){
                hint="Clear the crossing to open the conduit";
                return false;
            }
            charge=heavyBuffer=buffer=dodgeBuffer=0;
            SetPage(Page.Fork);
            if(testing)Snap("52_Conduit");
            return true;
        }
    }
}
