using UnityEngine;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class BodyRig
    {
        void BuildKnight()
        {
            Paint main=hero?W:king?I:S;
            Paint trim=hero?G:king?G:E;
            Paint sash=hero?T:C;
            chest=Part(frame,"Gorget",m=>{
                m.Shell(I,P(0,0),P(.18f,-.41f,.15f),P(.23f,-.35f,.16f),P(.18f,-.16f,.16f),P(.26f,.1f,.18f));
                m.Shell(main,P(0,0),P(.18f,-.16f,.15f),P(.32f,.025f,.22f),P(.285f,.14f,.19f));
                m.Shell(trim,P(0,0),P(.185f,-.17f,.155f),P(.197f,-.14f,.168f));
                m.Shell(sash,P(0,0),P(.245f,.065f,.215f),P(.34f,.16f,.24f),P(.24f,.21f,.2f));
                m.Shell(B,P(0,0),P(.239f,-.293f,.194f),P(.212f,-.223f,.185f));
                foreach(int side in Sides)
                {
                    m.Plate(main,0,.30f,P(side*.16f,-.235f),P(side*.266f,-.254f),P(side*.343f,-.44f),P(side*.19f,-.4f));
                    m.Plate(trim,.191f,.026f,P(side*.23f,-.01f),P(side*.096f,-.18f),P(0,-.15f));
                    for(int i=0;i<3;i++)m.Plate(king?W:main,.213f,.012f,P(side*.11f,-.024f*i),P(side*.27f,-.005f-.04f*i),P(side*.11f,-.05f-.04f*i));
                }
                m.Plate(sash,.162f,.035f,P(-.124f,-.28f),P(.124f,-.28f),P(.084f,-.55f),P(0,-.605f),P(-.085f,-.55f));
                m.Rune(trim,0,-.417f,.196f,.041f,.10f);
                m.Rune(D,0,-.03f,.226f,.123f,.145f,.05f);
                m.Rune(trim,0,-.03f,.263f,.094f,.107f);
                m.Rune(H,0,-.03f,.274f,.062f,.08f);
                m.Rune(trim,0,-.26f,.211f,.073f,.054f);
            });
            helm=Part(chest,"The unbroken crown",m=>{
                m.Shell(D,P(0,0),P(.184f,-.225f,.19f),P(.303f,-.095f,.301f),P(.302f,.129f,.297f));
                // Crested kettle helm. Three bands emphasize brow, stepped dome and apex.
                m.Shell(main,P(0,0,-.035f),P(.243f,-.224f,.191f),P(.322f,-.13f,.253f),P(.326f,.109f,.304f));
                m.Shell(trim,P(0,0,-.035f),P(.297f,-.175f,.231f),P(.327f,-.138f,.263f));
                m.Shell(trim,P(0,0),P(.36f,.054f,.355f),P(.386f,.084f,.386f));
                m.Shell(main,P(0,0),P(.394f,.084f,.393f),P(.326f,.164f,.327f),P(.269f,.249f,.261f),P(.113f,.315f,.138f));
                m.Shell(trim,P(0,0),P(.135f,.302f,.154f),P(.095f,.335f,.106f));
                foreach(int s in Sides)
                {
                    float x=s*.312f;
                    m.Rod(B,P(x,0),P(x*1.15f,0),.102f,.104f);
                    m.Rod(H,P(x*1.15f,0),P(x*1.17f,0),.055f,.055f);
                    m.Plate(main,.214f,.111f,P(.294f*s,.07f),P(.185f*s,-.172f),P(.056f*s,-.246f),P(.142f*s,-.059f));
                    m.Plate(H,.30f,.016f,P(.202f*s,.025f),P(.053f*s,-.048f),P(.033f*s,.002f));
                    m.Plate(trim,.303f,.025f,P(0,.16f),P(.277f*s,.082f),P(0,.045f));
                    // Swept ears on the knight, upwards curving thorns on foes.
                    m.Plate(trim,-.05f,.09f,P(s*.268f,.018f),P(s*.354f,.027f),P(s*.527f,.255f),P(s*.365f,.162f));
                    m.Plate(hero?L:C,-.10f,.092f,P(s*.285f,.03f),P(s*.49f,.306f),P(s*.311f,.173f));
                    m.Plate(main,-.17f,.08f,P(s*.203f,.031f),P(s*.448f,.177f),P(s*.285f,.035f));
                    if(!hero)
                    {
                        float ex=king?.75f:.52f;
                        m.Rod(B,P(x,.044f,-.06f),P(ex*s,.25f,-.1f),.13f,.079f,6);
                        m.Rod(trim,P(ex*s,.25f,-.1f),P((ex-.059f)*s,king?.56f:.39f,-.055f),.079f,.004f,6);
                    }
                    m.Plate(trim,-.323f,.024f,P(.045f*s,.092f),P(.245f*s,.116f),P(.056f*s,.164f));
                }
                m.Rune(trim,0,-.05f,.308f,.062f,.183f,.048f);
                m.Rune(H,0,.123f,.369f,.039f,.082f);
                m.Rune(B,0,.08f,-.365f,.105f,.178f,.038f);
                m.Rune(D,0,.083f,-.392f,.081f,.128f);
                m.Rune(H,0,.084f,-.404f,.034f,.093f);
                if(hero)
                {
                    m.Rod(F,P(0,.308f,0),P(0,.472f,-.135f),.06f,.085f);
                    m.Rod(V,P(0,.471f,-.13f),P(0,.413f,-.31f),.084f,.067f);
                    m.Rod(F,P(0,.414f,-.31f),P(0,.156f,-.49f),.067f,.008f);
                    m.Rod(H,P(0,.403f,-.352f),P(0,.168f,-.51f),.019f,.004f);
                }
                if(king)m.Rune(H,0,.36f,.004f,.051f,.155f);
            });
            helm.localPosition=P(0,.38f,.022f);
            cloak=Part(chest,"Votive mantle",m=>{
                foreach(int s in Sides)
                {
                    m.Plate(sash,-.007f,.051f,P(0,0),P(.226f*s,0),P(.397f*s,-.74f),P(.079f*s,-.935f),P(0,-.217f));
                    m.Plate(hero?V:R,-.036f,.018f,P(.19f*s,-.021f),P(.226f*s,0),P(.397f*s,-.74f),P(.348f*s,-.753f));
                    m.Plate(trim,-.058f,.012f,P(.054f*s,-.65f),P(.346f*s,-.475f),P(.062f*s,-.711f));
                    m.Plate(hero?F:R,.036f,.029f,P(.13f*s,0),P(.198f*s,0),P(.19f*s,-.4f),P(.086f*s,-.57f));
                }
                m.Rune(trim,0,-.209f,-.067f,.166f,.211f);
                m.Rune(D,0,-.21f,-.082f,.122f,.164f);
                m.Rune(H,0,-.214f,-.096f,.05f,.118f);
            });
            for(int i=0;i<2;i++)
            {
                int s=Sides[i];
                gait[i]=Part(frame,"Sabatons "+i,m=>{
                    m.Shell(I,P(0,0),P(.112f,.11f,.112f),P(.106f,.45f,.119f),P(.137f,.587f,.108f));
                    m.Shell(main,P(0,0),P(.106f,.1f,.124f),P(.13f,.34f,.142f),P(.106f,.4f,.106f));
                    m.Shell(trim,P(0,0),P(.134f,.312f,.142f),P(.134f,.343f,.147f));
                    m.Shell(D,P(0,0,.059f),P(.131f,0,.19f),P(.152f,.074f,.211f),P(.102f,.174f,.119f));
                    m.Shell(main,P(0,0,.106f),P(.141f,.066f,.179f),P(.126f,.131f,.154f),P(.099f,.158f,.063f));
                    m.Rune(B,0,.29f,.12f,.084f,.105f,.042f);
                    m.Rune(H,0,.20f,-.137f,.024f,.06f);
                });
                arms[i]=Part(chest,"Vambrace "+i,m=>{
                    m.Shell(I,P(0,0),P(.09f,-.03f,.09f),P(.076f,.27f,.076f),P(.08f,.5f,.079f));
                    m.Shell(main,P(0,0),P(.113f,.262f,.115f),P(.139f,.297f,.139f),P(.102f,.47f,.091f));
                    m.Shell(trim,P(0,0),P(.109f,.439f,.105f),P(.108f,.47f,.104f));
                    m.Shell(D,P(0,0),P(.106f,.477f,.104f),P(.104f,.581f,.106f));
                });
                fists[i]=Part(chest,"Pauldron "+i,m=>{
                    m.Shell(trim,P(0,0),P(.19f,-.104f,.17f),P(.21f,-.068f,.193f));
                    m.Shell(main,P(0,0),P(.217f,-.066f,.196f),P(.17f,.082f,.169f),P(.101f,.13f,.103f));
                    if(!hero)m.Rod(king?W:B,P(.08f*s,.045f),P(.245f*s,.235f),.064f,.005f,6);
                    m.Disk(B,s*.03f,.001f,.166f,.055f);
                    m.Disk(H,s*.03f,.001f,.184f,.03f);
                });
            }
            reach=hero?1.08f:1.27f;
            weapon=Part(chest,"Relic",m=>{
                m.Rod(D,P(0,-.37f),P(0,.84f),.048f,.042f);
                for(int i=-2;i<6;i++)
                    m.Rod(i==4?H:G,P(0,i*.145f-.047f),P(0,i*.145f-.021f),.057f,.057f);
                m.Rod(G,P(0,-.433f),P(0,-.338f),.008f,.078f);
                m.Rod(E,P(0,.48f),P(0,.826f),.042f,.118f);
                m.Rod(G,P(0,.871f),P(0,reach),.08f,.007f);
                foreach(int s in Sides)
                {
                    float x=s*(hero?.376f:.431f);
                    m.Plate(B,0,.073f,P(0,.859f),P(x,.987f),P(.84f*x,.634f),P(0,.71f));
                    m.Plate(I,0,.112f,P(0,.837f),P(.82f*x,.923f),P(.71f*x,.678f),P(0,.744f));
                    m.Plate(main,0,.072f,P(.73f*x,.72f),P(.822f*x,.918f),P(x,reach),P(x*1.19f,.77f),P(x*.67f,.398f));
                    m.Plate(H,0,.076f,P(x*1.11f,.774f),P(x,reach),P(x*1.24f,.77f),P(x*.67f,.398f));
                    m.Rune(H,x*.46f,.79f,0,.02f,.071f,.106f);
                }
                m.Disk(G,0,.795f,0,.155f,.165f);
                m.Disk(D,0,.795f,0,.111f,.184f);
                m.Rune(H,0,.795f,0,.056f,.102f,.158f);
            });
            if(king) Regalia();
        }

        void Regalia()
        {
            halo=Part(chest,"Eclipse",m=>{
                for(int i=0;i<24;i++)
                {
                    float a=i*PI/12,b=a+PI/12;
                    var v=P(Sin(a),Cos(a)); var w=P(Sin(b),Cos(b));
                    m.Rod(G,v*.755f,w*.755f,.029f,.029f,5);
                    m.Rod(H,v*.825f,w*.825f,.013f,.013f,5);
                    if(i%2==0)
                    {
                        m.Rod(B,v*.713f,v*.922f,.055f,.032f,5);
                        m.Rod(H,v*.926f,v*(i%6==0?1.13f:1f),.039f,.003f,5);
                    }
                }
            });
            halo.localPosition=P(0,.49f,-.435f);
            for(int i=0;i<2;i++)
            {
                int s=Sides[i];
                wings[i]=Part(chest,"Canticle "+i,m=>{
                    m.Rod(B,P(0,0),P(.94f*s,.37f),.113f,.068f,6);
                    for(int j=0;j<7;j++)
                    {
                        float a=(62-j*15)*Deg2Rad;
                        Vector3 d=P(s*Cos(a),Sin(a)), n=P(-s*Sin(a),Cos(a));
                        var root=P(s*(.427f+.088f*j),.273f-.072f*j);
                        var tip=root+d*(1.10f-.063f*j);
                        float z=-j*.022f;
                        m.Plate(j%2==0?W:G,z,.071f,root-n*.078f,root+n*.083f,tip);
                        m.Plate(C,z+.052f,.041f,root-n*.042f,root+n*.051f,tip);
                        m.Plate(H,z+.084f,.014f,root,root+d*.079f+n*.024f,tip);
                    }
                });
                wings[i].localPosition=P(.21f*s,.032f,-.235f);
            }
        }

        void BuildMite()
        {
            chest=Part(frame,"Red seed",m=>{
                m.Shell(C,P(0,0),P(.241f,-.38f,.254f),P(.504f,-.213f,.43f),P(.486f,.099f,.415f),P(.23f,.354f,.2f));
                m.Shell(R,P(0,0,-.045f),P(.504f,-.096f,.45f),P(.514f,.068f,.479f),P(.399f,.296f,.332f),P(.18f,.398f,.168f));
                m.Shell(B,P(0,0,-.045f),P(.517f,.008f,.472f),P(.534f,.051f,.49f));
                m.Disk(D,0,-.065f,.389f,.294f,.133f);
                m.Disk(B,0,-.064f,.47f,.193f,.067f);
                m.Disk(H,0,-.064f,.511f,.14f,.036f);
                m.Rune(D,0,-.064f,.542f,.05f,.129f);
                m.Rod(G,P(0,.34f),P(0,.479f,-.088f),.105f,.054f);
                m.Rune(H,0,.568f,-.105f,.096f,.139f,.11f);
                foreach(int s in Sides)
                    m.Rod(E,P(.191f*s,-.23f,.383f),P(.077f*s,-.412f,.586f),.07f,.008f,5);
            });
            for(int j=0;j<6;j++)
            {
                int s=j%2==0?-1:1;
                gait[j]=Part(frame,"Needle "+j,m=>{
                    m.Rod(I,P(.21f*s,0),P(.496f*s,.056f),.055f,.084f,6);
                    m.Plate(R,0,.094f,P(.421f*s,.058f),P(.52f*s,.134f),P(.689f*s,-.54f),P(.501f*s,-.221f));
                    m.Rod(G,P(.58f*s,-.236f),P(.689f*s,-.54f),.04f,.005f,5);
                });
            }
        }
    }
}
