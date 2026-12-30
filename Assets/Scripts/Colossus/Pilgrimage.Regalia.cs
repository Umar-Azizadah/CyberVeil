using UnityEngine;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static CyberVeil.Colossus.Masonry;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // The brass comb follows the original helmet joint. Two split pennants
        // stream from the gorget and trail the knight's real movement.
        Transform gorget;
        Material livery;
        Mesh comb, silk;
        const int Links=12, Weave=4;
        readonly Vector3[] cloth=new Vector3[2*Links], lastCloth=new Vector3[2*Links];
        readonly Vector3[] folds=new Vector3[2*Links*Weave];
        readonly Color[] dyes=new Color[2*Links*Weave];
        int coatLevel=-1;

        void Tailor()
        {
            Transform helm=null;
            foreach(var t in knight.GetComponentsInChildren<Transform>()){
                if(t.name=="Helmet")helm=t;
                if(t.name=="Chest")gorget=t;
            }
            if(!helm||!gorget)return;
            livery=new Material(surface){name="Dusk enamel"};
            livery.SetTexture("_BaseMap",Resources.Load<Texture2D>("Rock"));
            var m=new Masonry(livery,helm);
            var brass=Ink("E8A55B");
            var night=Ink("351942");
            var star=Ink("FFD478",true);
            // Gild the swept ridges and inset a split sun at the nape.
            for(int s=-1;s<=1;s+=2){
                var a=new Vector3(s*.51f,.53f,.11f);
                var b=new Vector3(s*.69f,.77f,.031f);
                var c=new Vector3(s*.81f,1.06f,-.21f);
                m.Spire(a,b,.068f,.116f,night);
                m.Spire(b,c,.117f,.002f,brass);
                m.Beam(b+forward*.11f,c,.017f,star);
                m.Beam(a+forward*.06f,b+forward*.11f,.026f,brass);
                var j=new Vector3(0,.3f,-.475f);
                var k=new Vector3(s*.33f,.57f,-.48f);
                m.Beam(j,k,.058f,brass);
                m.Beam(k,k+new Vector3(s*.16f,.17f,.169f),.036f,brass);
                m.Beam(j+up*.11f,k+up*.11f,.02f,star);
            }
            m.Block(new Vector3(0,.4f,-.51f),one*.142f,night,Quaternion.Euler(0,0,45));
            m.Block(new Vector3(0,.4f,-.587f),one*.08f,star,Quaternion.Euler(0,0,45));
            comb=m.Finish("Daybreak comb").GetComponent<MeshFilter>().sharedMesh;

            silk=new Mesh{name="Pilgrim's streamers"};
            silk.MarkDynamic();
            var train=new GameObject("Twinned silk",typeof(MeshFilter),typeof(MeshRenderer));
            train.transform.SetParent(knight.transform,false);
            train.GetComponent<MeshFilter>().sharedMesh=silk;
            train.GetComponent<MeshRenderer>().sharedMaterial=livery;
            var idx=new int[2*(Links-1)*(Weave-1)*6];
            int f=0;
            for(int i=0;i<cloth.Length;i++){
                if(i%Links==0)continue;
                for(int j=1;j<Weave;j++){
                    int n=i*Weave+j;
                    idx[f++]=n-Weave-1;idx[f++]=n-1;idx[f++]=n;
                    idx[f++]=n;idx[f++]=n-Weave;idx[f++]=n-Weave-1;
                }
            }
            silk.vertices=folds;silk.triangles=idx;
        }

        void Streamers(float dt)
        {
            if(!silk)return;
            var body=knight.transform;
            int level=run?.corruption??0;
            if(coatLevel!=level){
                coatLevel=level;
                var clothTint=Color.Lerp(Ink("BE193E"),Ink("700BCA"),level/4f);
                var piping=Color.Lerp(Ink("FFC461"),Ink("F229F2",true),level/4f);
                for(int i=0;i<cloth.Length;i++){
                    dyes[i*4]=dyes[i*4+3]=piping;
                    dyes[i*4+1]=dyes[i*4+2]=clothTint;
                }
                silk.colors=dyes;
            }
            if(dt<=0||body.localScale.x<.2f)return;
            for(int sheet=0;sheet<2;sheet++){
                float side=sheet*2-1;
                int start=sheet*Links;
                var anchor=gorget.position-body.forward*.169f+body.right*side*.081f+up*.06f;
                bool jump=(anchor-cloth[start]).sqrMagnitude>1.7f;
                cloth[start]=lastCloth[start]=anchor;
                int steps=Max(1,CeilToInt(dt*80));
                float h=dt/steps;
                for(int k=0;k<steps;k++){
                    for(int i=start+1;i<start+Links;i++){
                        var p=cloth[i];
                        float wave=Sin(clock*5-i*.58f);
                        var breeze=-body.forward*12+body.right*(wave*6+side*4)+up*(page==Page.Title?1.4f+wave*3:-6+wave*4);
                        var v=ClampMagnitude(p-lastCloth[i],.054f);
                        lastCloth[i]=p;
                        cloth[i]=jump&&k==0?cloth[i-1]-body.forward*.073f:p+v*Exp(-h*9)+breeze*h*h;
                        if(jump&&k==0)lastCloth[i]=cloth[i];
                    }
                    for(int pass=0;pass<5;pass++)
                        for(int i=start+1;i<start+Links;i++){
                            var offset=cloth[i]-cloth[i-1];
                            var error=offset-offset.normalized*(sheet==0?.082f:.066f);
                            if(i>start+1){error*=.5f;cloth[i-1]+=error;}
                            cloth[i]-=error;
                            cloth[i].y=Max(body.position.y+.045f,cloth[i].y);
                        }
                }
                for(int n=0;n<Links;n++){
                    float t=n/(Links-1f);
                    var across=(right*side*.62f+up*(1+Sin(clock*4-t*5+sheet)*.28f))*(.061f*(1-t*t)+.007f);
                    int i=start+n;
                    var p=body.InverseTransformPoint(cloth[i]);
                    folds[i*4]=p-across;
                    folds[i*4+1]=p-across*.78f;
                    folds[i*4+2]=p+across*.78f;
                    folds[i*4+3]=p+across;
                }
            }
            silk.vertices=folds;silk.RecalculateNormals();silk.RecalculateBounds();
        }

        void Disrobe()
        {
            if(comb)Destroy(comb);
            if(silk)Destroy(silk);
            if(livery)Destroy(livery);
        }
    }
}
