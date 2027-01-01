using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static CyberVeil.Colossus.Masonry;

namespace CyberVeil.Colossus
{
    internal sealed partial class NaveDiorama
    {
        // All plants grow in the same static mesh as their surrounding stone.
        // Keep the saturation on the amethyst ridges and the tiny pollen tips.
        static readonly Color rootwood=Ink("331A52"), bark=Ink("6238A1"), thorn=Ink("9852F2"),
            foliage=Ink("52278C"), petal=Ink("8947CF"), pollen=Ink("C93D98",true),
            amethyst=Ink("7724D9"), indigo=Ink("461492"), lilac=Ink("BE79FC");

        void CrystalGrove(Masonry m,Vector3 pos,float size,int seed)
        {
            var rng=new System.Random(seed);
            float Roll()=> (float)rng.NextDouble();
            float flip=rng.Next(2)==0?-1:1;
            // Uneven hexagonal cuts catch separate planes of light around each crown.
            void Shard(float x,float z,float height,float lean,float depth,float width)
            {
                var foot=pos+new Vector3(x*flip,-.09f,z)*size;
                var axis=new Vector3(lean*flip,height+.09f,depth)*size;
                var twist=Quaternion.FromToRotation(up,axis)*Quaternion.Euler(0,60*Roll(),0);
                var tip=foot+axis+twist*right*(width*.31f*size);
                float phase=Roll()*PI;
                Vector3 Edge(int i)=>twist*new Vector3(Cos(i*PI/3),0,-Sin(i*PI/3))*(width*size);
                Vector3 Shoulder(int i,Vector3 edge)=>foot+axis*(.77f+.07f*Cos(phase+i*PI/3))+edge;
                var baseTint=Color.Lerp(indigo,amethyst,.23f+.68f*Roll());
                for(int i=0;i<6;i++){
                    var a=Edge(i);var b=Edge(i+1);
                    var p=Shoulder(i,a);var q=Shoulder(i+1,b);
                    float light=Clamp01(.45f+.5f*Dot((a+b).normalized,left));
                    m.Face(foot+a*.56f,foot+b*.56f,q,p,baseTint*(.41f+.69f*light));
                    m.Face(p,q,tip,tip,Color.Lerp(baseTint,lilac,light*light*.73f));
                }
            }
            Shard(-.14f,.04f,1.42f+.16f*Roll(),-.21f,.07f,.25f);
            Shard(.18f,.11f,1.02f+.24f*Roll(),.41f,.02f,.22f);
            Shard(-.38f,-.07f,.68f,-.49f,.03f,.17f);
            Shard(.34f,-.12f,.49f,.52f,-.12f,.12f);
            for(int i=0;i<5;i++)
                Shard((i-2)*.23f,-.31f,.26f+.47f*Roll(),(i-2)*.16f,-.16f,.09f+.047f*Roll());
            Flowers(m,pos+(back*.41f+right*.34f)*size,.89f*size,seed+1);
            Flowers(m,pos+(back*.34f+left*.59f)*size,.71f*size,seed+2);
        }

        void ThornTree(Masonry m,Vector3 pos,float size,int seed)
        {
            var rng=new System.Random(seed);
            var turn=Quaternion.Euler(0,rng.Next(-29,30),0);
            float mirror=rng.Next(2)==0?1:-1;
            Vector3 P(float x,float y,float z)=>pos+turn*new Vector3(x*mirror,y,z)*size;
            // Sweep a tapered, twisting pentagonal section around each elbow.
            void Bough(float radius,params Vector3[] path)
            {
                var prev=new Vector3[5];var next=new Vector3[5];
                for(int j=0;j<path.Length;j++){
                    var axis=path[Min(j+1,path.Length-1)]-path[Max(0,j-1)];
                    var frame=Quaternion.FromToRotation(up,axis)*Quaternion.Euler(0,j*23,0);
                    float t=j/(float)(path.Length-1);
                    float r=radius*size*(1-t)*(.87f+.13f*Cos(j*PI));
                    for(int k=0;k<5;k++)
                        next[k]=path[j]+frame*new Vector3(Cos(k*2*PI/5),0,-Sin(k*2*PI/5))*r;
                    if(j>0)for(int k=0;k<5;k++){
                        int h=(k+1)%5;
                        m.Face(prev[k],prev[h],next[h],next[k],Color.Lerp(rootwood,bark,t)*(k==0?1.47f:.82f));
                    }
                    if(j>0 && j<path.Length-1){
                        var barb=frame*new Vector3(j%2==0?1:-1,.64f,-.3f);
                        m.Spire(path[j],path[j]+barb*(r*1.4f+.115f*size),r*.6f,0,thorn,4);
                    }
                    (prev,next)=(next,prev);
                }
            }
            float bend=rng.Next(-19,24)*.01f;
            var fork=P(.18f,1.21f,-.14f);var crown=P(-.36f,2.22f,.05f);
            Bough(.26f,P(-.37f,-.12f,.11f),P(-.28f,.47f,-.05f),P(.07f,.83f,-.21f),fork,
                P(-.16f,1.62f,.19f),P(-.47f,1.87f,.23f),crown,P(.18f+bend,2.73f,-.16f),P(.14f+bend,3.12f,-.14f));
            Bough(.14f,fork,P(.78f,1.47f,.09f),P(1.05f,1.86f,.07f),P(.88f,2.28f,-.11f),P(1.26f,2.61f+bend,.04f));
            Bough(.085f,crown,P(-.96f,2.4f,-.08f),P(-1.23f,2.79f+bend,.12f));
            Bough(.12f,P(-.29f,.42f,-.03f),P(-.85f,.77f,.12f),P(-.93f,1.12f,.23f),P(-.71f,1.46f,.23f));
            Bough(.1f,P(-.33f,.24f,.04f),P(.4f,.08f,-.32f),P(.82f,.02f,-.16f));
        }

        void Flowers(Masonry m,Vector3 pos,float size,int seed)
        {
            var rng=new System.Random(seed);
            float Roll()=> (float)rng.NextDouble();
            float side=rng.Next(2)==0?1:-1;
            for(int i=0;i<16;i++){
                float a=i*2.4f;
                var reach=new Vector3(Cos(a),0,Sin(a));
                var start=pos+right*((i%3-1)*.24f*size);
                var stem=reach*((.3f+.29f*Roll())*size);
                var fold=start+stem*.47f+up*((.048f+.092f*Roll())*size);
                var wing=Cross(reach,up)*(.075f*size);
                var tip=start+stem+up*(.04f*size);
                var hue=Color.Lerp(foliage,petal,.66f*Roll());
                for(int s=-1;s<=1;s+=2){
                    var edge=fold+wing*s+down*(.055f*size);
                    var b=s>0?edge:fold;var c=s>0?fold:edge;
                    var tint=hue*(s>0?1:.43f);
                    m.Face(start,b,c,c,tint);
                    m.Face(tip,c,b,b,tint);
                }
            }
            for(int i=0;i<6;i++){
                var p=pos+new Vector3((.02f+i*.093f)*side,0,-.15f+.19f*Roll())*size;
                var stem=new Vector3(.13f*Roll()-.065f,.14f+.12f*Roll(),.04f*Roll())*size;
                m.Spire(p,p+stem*.72f,size*.012f,size*.015f,petal,4);
                m.Spire(p+stem*.72f,p+stem,size*.018f,size*.008f,pollen,4);
            }
        }
    }
}
