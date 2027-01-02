using UnityEngine;
using static UnityEngine.Vector3;
using static CyberVeil.Colossus.Masonry;

namespace CyberVeil.Colossus
{
    internal sealed partial class NaveDiorama
    {
        readonly Color timber=Ink("704344"), leather=Ink("442B3B");

        // Cloth is tensioned between the pole tips, with folds running into the eaves.
        void CampRoof(Masonry m,bool tent)
        {
            const int panels=12,rows=4;
            var canvas=tent?Ink("9992B4"):Ink("703994");
            var hem=tent?Ink("524D72"):Ink("A35BB0");
            Vector3 Cloth(int i,int j)
            {
                float u=2f*i/panels-1,v=(float)j/rows;
                float bow=4*v*(1-v),fold=(i%3==1?.048f:0)*(1-bow*.6f);
                if(tent){
                    float t=Mathf.Abs(u);
                    return new Vector3(-.39f+u*1.42f,2.03f-.73f*t-.59f*t*(1-t)-.085f*bow-fold,
                        -.78f+1.79f*v+.062f*Mathf.Sin(t*Mathf.PI*2));
                }
                return new Vector3(u*1.62f,1.99f-.45f*(1-u*u)+.12f*bow-fold,
                    -.24f+1.18f*v+.092f*(1-u*u));
            }
            for(int i=0;i<panels;i++){
                for(int j=0;j<rows;j++){
                    var a=Cloth(i,j); var b=Cloth(i,j+1);
                    m.Face(a,b,Cloth(i+1,j+1),Cloth(i+1,j),canvas*(i%3==0?.72f:1));
                    if(tent && i==panels/2)m.Beam(a,b,.045f,slate);
                    if(i==0 || i==panels-1){
                        int k=i==0?0:panels;
                        m.Beam(Cloth(k,j),Cloth(k,j+1),.043f,hem);
                    }
                }
                var l=Cloth(i,0);var r=Cloth(i+1,0);
                var edge=down*(tent?.133f:.068f);
                m.Face(l+edge,l,r,r+edge,hem);
                m.Beam(l+edge,r+edge,.023f,tent?steel:brass);
            }
        }

        void CampPole(Masonry m,Vector3 foot,float height)
        {
            var top=foot+up*height;
            m.Beam(foot,top,.08f,leather);
            m.Spire(foot,foot+up*.18f,.108f,.074f,slate);
            m.Spire(top,top+up*.088f,.07f,0,steel);
            m.Block(top,new Vector3(.135f,.044f,.135f),brass);
        }

        void CampRack(Masonry m,Vector3 foot,float height)
        {
            foreach(int s in new[]{-1,1}){
                var leg=foot+right*(s*.32f);
                m.Beam(leg+back*.135f,leg+up*.48f,.046f,timber);
                m.Beam(leg+forward*.14f,leg+up*.48f,.046f,timber);
            }
            m.Block(foot+up*.413f,new Vector3(.78f,.063f,.079f),brass);
            m.Block(foot+up*.05f,new Vector3(.74f,.08f,.18f),leather);
            for(int i=-1;i<=1;i++){
                var p=foot+right*(i*.227f)+up*.052f;
                var neck=p+up*(height-.31f-.08f*i*i)+right*(.038f*i)+back*.073f;
                m.Spire(p,neck,.019f,.016f,steel);
                m.Spire(neck,neck+up*.064f,.026f,.07f,steel,4);
                m.Spire(neck+up*.064f,neck+up*.263f,.07f,0,pearl,4);
                m.Block(neck,new Vector3(.091f,.031f,.052f),brass);
            }
        }

        void Muster()
        {
            var m=new Masonry(plate,musterSite);
            CampRoof(m,true);
            // An open front flap frames the recruiting station.
            m.Block(new Vector3(-.39f,.67f,.92f),new Vector3(2.74f,1.34f,.049f),dark);
            for(int s=-1;s<=1;s+=2){
                float x=-.39f+s*1.35f;
                CampPole(m,new Vector3(x,0,-.7f),1.34f);
                m.Block(new Vector3(x,.63f,.14f),new Vector3(.04f,1.26f,1.67f),iron);
                var p=new Vector3(x,0,-.66f);
                var edge=p+right*(s*.035f);
                var knot=p+up*1.77f+left*(s*.9f);
                var fold=p+left*(s*.41f);
                if(s<0)m.Face(edge,edge+up*1.24f,knot,fold,Ink("332948"));
                else m.Face(fold,knot,edge+up*1.24f,edge,Ink("332948"));
                m.Beam(fold,knot,.04f,slate);
            }
            Banner(m,new Vector3(-.39f,1.97f,-.87f),.46f,.96f);
            // Laid-out rolls and travelling cases break up the unlit interior.
            for(int j=0;j<3;j++){
                var p=new Vector3(-.82f+j*.53f,.18f,.36f);
                m.Block(p,new Vector3(.49f,.33f,.48f),j==1?timber:leather);
                for(int s=-1;s<=1;s+=2)
                    m.Block(p+right*(s*.17f),new Vector3(.033f,.35f,.5f),slate);
            }
            m.Spire(new Vector3(-.88f,.43f,.36f),new Vector3(-.28f,.43f,.36f),.106f,.106f,slate,9);
            CampRack(m,new Vector3(1.29f,0,-.74f),1.04f);

            // A practice buckler with concentric painted bands.
            var aim=new Vector3(1.96f,.68f,-.11f);
            for(int s=-1;s<=1;s+=2)
                m.Beam(aim+right*(.245f*s)+down*.68f,aim+up*.395f+right*(.09f*s),.073f,timber);
            m.Block(aim,new Vector3(.635f,.642f,.099f),timber);
            for(int j=0;j<4;j++){
                var p=aim+back*(.056f+j*.007f);
                m.Spire(p,p+back*.004f,.18f-j*.04f,0,j%2==0?steel:timber,16);
            }
            var chest=new Vector3(-1.96f,.262f,-.75f);
            m.Block(chest,new Vector3(.67f,.46f,.52f),leather);
            m.Block(chest+up*.222f,new Vector3(.694f,.117f,.54f),timber);
            for(int s=-1;s<=1;s+=2){
                m.Block(chest+right*(s*.247f),new Vector3(.045f,.56f,.56f),iron);
                m.Block(chest+up*(s*.16f),new Vector3(.71f,.035f,.55f),brass);
            }
            m.Block(chest+up*.127f+back*.286f,new Vector3(.095f,.13f,.039f),steel);

            // One votive lamp per living knight. Empty pedestals mark their absence.
            for(int j=0;j<vows.Length;j++){
                var foot=j==0?new Vector3(-1.41f,0,-.92f):
                    j==1?new Vector3(.99f,0,.03f):
                    j==2?new Vector3(-.96f,0,-1.12f):new Vector3(.51f,0,-1.07f);
                float h=j==2?.23f:j==1?.86f:j==3?.42f:.55f;
                m.Block(foot+up*(h*.5f),new Vector3(.28f,h,.28f),iron);
                m.Block(foot+up*h,new Vector3(.36f,.054f,.36f),steel);
                var watch=Node("Oath "+(j+1),musterSite,foot+up*(h+.027f));
                Part("Forge/Lamp",watch,zero,.32f,0,"Cool");
                Glow(watch,up*.63f+back*.18f,1.45f,blue*.32f);
                vows[j]=watch.gameObject;
            }
            Bake(m,"Muster  /  pavilion and testing ground");
            LightAt(musterSite,new Vector3(-1,1.19f,-1.14f),blue,3,3.2f);
            Target(2,musterSite,up*1.04f,new Vector3(4.49f,2.08f,2.27f),2.12f,.025f,blue);
        }

        void Armory()
        {
            var m=new Masonry(plate,armorySite);
            CampRoof(m,false);
            for(int s=-1;s<=1;s+=2){
                CampPole(m,new Vector3(s*1.62f,0,-.24f),2);
                CampPole(m,new Vector3(s*1.62f,0,.936f),2);
                CampPole(m,new Vector3(s*2.17f,0,.08f),1.67f);
                var crate=new Vector3(s*1.77f,.31f,-.34f);
                m.Block(crate,new Vector3(.35f,.62f,.44f),timber);
                for(int j=-1;j<=1;j+=2){
                    m.Block(crate+up*j*.28f,new Vector3(.39f,.06f,.48f),brass);
                    m.Beam(crate+back*.23f+new Vector3(.16f*j,-.24f,0),
                        crate+back*.23f+new Vector3(-.16f*j,.24f,0),.042f,leather);
                }
                Banner(m,new Vector3(s*2.17f,1.61f,0),.438f,.893f);
                m.Beam(new Vector3(s*1.62f,2,-.24f),new Vector3(s*2.17f,1.63f,.08f),.014f,brass);
                m.Block(new Vector3(s*1.06f,.33f,.34f),new Vector3(1.02f,.66f,.74f),leather);
                m.Block(new Vector3(s*1.06f,.693f,.34f),new Vector3(1.1f,.088f,.81f),steel);
                m.Block(new Vector3(s*.52f,.29f,-.407f),new Vector3(.12f,.58f,.46f),timber);
            }
            // Stocks, quenching oils and shaft blanks flank the open worktable.
            for(int i=0;i<4;i++){
                var p=new Vector3(-1.13f+.143f*i,.737f,.34f);
                var c=i%2==0?steel:brass;
                m.Spire(p,p+up*.116f,.072f,.048f,c);
                m.Spire(p+up*.116f,p+up*(.167f+.052f*(i%3)),.026f,.028f,c);
            }
            Part("Forge/Lamp",armorySite,new Vector3(-1.324f,.74f,.087f),.21f,0,"Light");
            Glow(armorySite,new Vector3(-1.324f,1.15f,-.055f),1.7f,amber*.4f);
            CampRack(m,new Vector3(1.057f,.735f,.32f),.879f);
            m.Block(new Vector3(1.06f,.355f,-.051f),new Vector3(.93f,.49f,.059f),iron);
            for(int j=-2;j<=2;j++)
                m.Block(new Vector3(1.06f+j*.149f,.355f,-.09f),new Vector3(.082f,.244f,.034f),amber);
            m.Block(new Vector3(0,.587f,-.407f),new Vector3(1.35f,.113f,.602f),brass);
            m.Block(new Vector3(0,.655f,-.407f),new Vector3(1.374f,.033f,.648f),timber);
            Part("Forge/Reliquary",armorySite,new Vector3(.085f,.673f,-.417f),.192f,0,"Light");
            for(int s=-1;s<=1;s+=2){
                var grip=new Vector3(.085f+s*.227f,.731f,-.457f);
                var head=grip+new Vector3(.223f*s,.208f,.079f);
                m.Beam(grip,head,.028f,leather);
                m.Block(head,new Vector3(.087f,.204f,.096f),steel,Quaternion.Euler(0,0,s*35));
            }
            var anvil=new Vector3(-.383f,0,-.951f);
            m.Spire(anvil,anvil+up*.252f,.194f,.115f,leather);
            m.Spire(anvil+up*.252f,anvil+up*.369f,.092f,.177f,iron);
            m.Block(anvil+up*.389f,new Vector3(.393f,.075f,.22f),steel);
            m.Spire(anvil+up*.376f+left*.18f,anvil+up*.412f+left*.35f,.076f,0,steel);
            Bake(m,"Armory  /  forge under silk");
            // The repaired forge gains a riveted flue behind the awning.
            var chimney=Node("Repaired furnace",armorySite,new Vector3(.99f,0,1.39f));
            var flue=new Masonry(plate,chimney);
            flue.Spire(zero,up*2.49f,.51f,.29f,iron,8);
            for(int ring=0;ring<4;ring++){
                var collar=up*(1.54f+ring*.3f);
                flue.Spire(collar,collar+up*.07f,.44f-.03f*ring,.44f-.03f*ring,brass,8);
            }
            flue.Spire(up*2.48f,up*2.54f,.264f,.262f,amber,8);
            for(int j=-1;j<=1;j++)
                flue.Block(new Vector3(.13f*j,2.31f,-.29f),new Vector3(.064f,.18f,.04f),amber);
            Bake(flue,"Bronze chimney");
            Glow(chimney,up*2.41f+back*.17f,1.75f,amber*.4f);
            forgeRepair=chimney.gameObject;
            // The salvage contractor's chest rests just beyond the bench.
            var cache=Node("Salvage contract",armorySite,new Vector3(-1.59f,0,-1.13f),-12);
            var coffer=new Masonry(plate,cache);
            coffer.Block(up*.22f,new Vector3(.83f,.44f,.53f),timber);
            coffer.Block(up*.46f,new Vector3(.87f,.12f,.56f),brass);
            for(int j=-1;j<=1;j+=2)
                coffer.Block(right*j*.27f+up*.27f,new Vector3(.064f,.55f,.58f),steel);
            coffer.Block(up*.38f+back*.28f,new Vector3(.11f,.13f,.03f),gold);
            Bake(coffer,"Copper-bound chest");
            salvageChest=cache.gameObject;
            fire=LightAt(armorySite,new Vector3(.29f,.999f,-.83f),amber,5,3.66f);
            Glow(armorySite,new Vector3(.988f,.38f,-.223f),1.83f,amber*.37f);
            Target(3,armorySite,up*1.01f,new Vector3(4.82f,2.02f,2.16f),2.34f,.025f,gold);
        }
    }
}
