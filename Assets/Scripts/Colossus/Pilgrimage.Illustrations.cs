using UnityEngine;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Tiny, hand-drawn woodcuts. Scan convert the facets once, in top-down
        // design space, then share the mipmapped silhouettes across the UI.
        internal sealed class Engraving
        {
            const int Side=256;
            readonly Color32[] pixels=new Color32[Side*Side];
            public readonly Color32 bright=new(255,255,255,255),shade=new(153,152,181,255),
                bevel=new(208,215,234,255),cut=new(23,17,36,255);

            public void Line(float ax,float ay,float bx,float by,float w,Color32 ink)
            {
                var n=new Vector2(by-ay,ax-bx).normalized*(w*.5f);
                Face(ink,ax+n.x,ay+n.y,bx+n.x,by+n.y,bx-n.x,by-n.y,ax-n.x,ay-n.y);
            }
            public void Star(float x,float y,float size,Color32 ink)
            {
                Face(ink,x,y-size,x+size*.18f,y-size*.24f,x+size*.77f,y,x+size*.18f,y+size*.24f,
                    x,y+size,x-size*.18f,y+size*.24f,x-size*.77f,y,x-size*.18f,y-size*.24f);
            }
            public void Face(Color32 tint, params float[] coords)
            {
                var xs=new float[coords.Length/2];
                for(int j=0;j<Side;j++){
                    float y=(j+.5f)/2-64;
                    int intersections=0;
                    for(int a=0,b=coords.Length-2;a<coords.Length;b=a,a+=2){
                        float ya=coords[a+1],yb=coords[b+1];
                        if((ya>y)==(yb>y))continue;
                        float x=coords[a]+(y-ya)/(yb-ya)*(coords[b]-coords[a]);
                        int k=intersections++;
                        while(k>0&&xs[k-1]>x){xs[k]=xs[k-1];k--;}
                        xs[k]=x;
                    }
                    for(int k=1;k<intersections;k+=2){
                        int start=Max(0,RoundToInt((xs[k-1]+64)*2));
                        int end=Min(Side,RoundToInt((xs[k]+64)*2));
                        for(int i=start;i<end;i++)pixels[(Side-1-j)*Side+i]=tint;
                    }
                }
            }
            public Texture2D Seal(string name)
            {
                var t=new Texture2D(Side,Side,TextureFormat.RGBA32,true){
                    name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
                };
                t.SetPixels32(pixels);t.Apply(true,true);
                return t;
            }
        }

        internal static Texture2D Etch(int id)
        {
            var g=new Engraving();
            var white=g.bright;var silver=g.bevel;var grey=g.shade;var dark=g.cut;
            if(id==1){ // bell split by lightning
                g.Face(silver,-14,-32,-14,-43,0,-54,14,-43,14,-32,7,-32,7,-41,0,-46,-7,-41,-7,-32);
                g.Face(white,-6,-33,-17,-31,-28,-19,-31,8,-44,21,-44,26,-12,26,1,3,-13,6,1,-34);
                g.Face(grey,-19,-27,-23,8,-32,21,-17,12,-13,-29);
                g.Face(silver,7,-33,19,-31,30,-18,33,8,45,21,45,26,-6,26,15,-5,-2,-2);
                g.Face(white,12,-29,17,-11,21,7,36,17,30,9,27,-17);
                g.Face(white,-45,30,-13,30,-19,37,-43,37);
                g.Face(white,-6,30,45,30,43,37,-11,37);
                g.Face(silver,-9,41,9,41,0,52);
                for(int s=-1;s<=1;s+=2){
                    g.Line(s*37,-21,s*42,-6,3,silver);
                    g.Line(s*44,-24,s*50,-8,2,grey);
                }
            }else if(id==2){ // layered crescent slashes
                for(int i=0;i<3;i++){
                    float x=-44+17*i,y=26+9*i;
                    var ink=i==1?white:grey;
                    g.Face(ink,x,y,x+1,y-19,x+9,y-38,x+28,y-57,x+53,y-69,
                        x+39,y-57,x+22,y-34,x+18,y-16,x+20,y-3,x+32,y+2,x+13,y+1);
                }
                g.Star(28,-20,14,white);
                g.Star(-37,-16,8,white);
            }else if(id==4){ // suspended weight between the jaws of a magnet
                g.Face(white,0,-35,17,-5,0,29,-17,-5);
                g.Face(grey,0,-33,17,-5,0,-8,-16,-5);
                g.Face(silver,0,-8,17,-5,0,29);
                for(int s=-1;s<=1;s+=2){
                    g.Face(white,s*11,-39,s*29,-33,s*45,-12,s*39,11,s*11,37,s*24,8,s*28,-11);
                    g.Face(grey,s*11,-39,s*29,-33,s*45,-12,s*28,-11);
                    g.Face(silver,s*52,-9,s*46,17,s*20,38,s*43,11);
                }
                g.Star(0,42,12,white);
            }else if(id==8){ // receding shards in a cut
                for(int s=-1;s<=1;s+=2){
                    g.Face(white,s*3,-29,s*17,-49,s*13,20,s*3,45);
                    g.Face(grey,s*3,-29,s*17,-49,s*4,17);
                    g.Face(silver,s*21,-15,s*36,-33,s*28,5,s*16,27);
                    g.Face(white,s*37,-12,s*52,-16,s*33,6);
                    g.Face(silver,s*20,36,s*48,21,s*18,46);
                }
                g.Star(0,-47,10,white);
            }else if(id==16){ // spiral around a silver needle
                g.Face(white,0,-55,8,-38,3,29,0,55,-4,29,-8,-38);
                g.Face(dark,0,-46,3,-38,0,-27,-3,-38);
                for(int i=0;i<3;i++){
                    float y=-28+i*21;
                    g.Face(grey,-39,y+5,-27,y-4,-9,y+5,-8,y+10,-25,y+4,-36,y+14);
                    g.Face(dark,-13,y+12,12,y+4,12,y+18,-12,y+26);
                    g.Face(white,-35,y+20,27,y-4,39,y+7,27,y+5,-23,y+25);
                    g.Star(-36,y+20,6,silver);
                }
            }else if(id==32){ // pipes and pressure rings
                for(int i=-2;i<=2;i++){
                    float x=i*15,y=-49+Abs(i)*13;
                    g.Face(i%2==0?white:silver,x-5,y+6,x+5,y,x+5,12-Abs(i)*5,x,17-Abs(i)*5,x-5,12-Abs(i)*5);
                    g.Line(x-5,y+15,x+5,y+10,4,dark);
                }
                for(int i=0;i<2;i++){
                    int y=i*14;
                    g.Face(i==0?silver:white,-49,4+y,-24,17+y,0,24+y,24,17+y,49,4+y,28,24+y,0,34+y,-28,24+y);
                }
            }else if(id==64){ // twin axe blades and offset haft
                for(int s=-1;s<=1;s+=2){
                    g.Face(s<0?white:silver,s*5,-25,s*27,-32,s*34,-46,s*46,-30,s*49,-11,s*43,5,s*32,18,s*26,3,s*5,-6);
                    g.Face(grey,s*34,-35,s*42,-19,s*42,-8,s*34,7,s*36,-11);
                }
                g.Face(white,0,-52,7,-39,0,-32,-7,-39);
                g.Line(0,-28,0,46,8,silver);
                for(int i=0;i<3;i++)g.Line(-7,15+8*i,7,10+8*i,3,white);
                g.Star(0,45,10,white);
            }else if(id==128){ // wired heart
                g.Face(silver,-48,-7,-44,-27,-26,-38,-13,-36,0,-26,16,-38,33,-35,45,-24,48,-8,38,10,0,49,-36,10);
                g.Face(white,0,-26,0,49,-36,10,-48,-7,-44,-27,-26,-38,-13,-36);
                g.Face(grey,-32,7,0,20,27,7,0,47);
                g.Face(dark,-48,-5,-18,-5,-8,-24,2,7,12,-14,20,-5,48,-5,44,3,17,3,14,-2,0,25,-10,-5,-14,2,-44,2);
                g.Star(0,-43,12,white);
            }else{ // wings returning to the cradle
                for(int s=-1;s<=1;s+=2){
                    g.Face(white,4*s,27,11*s,-12,53*s,-48,44*s,-20,25*s,-8,38*s,-11,29*s,4,17*s,9,26*s,9);
                    g.Face(grey,4*s,27,11*s,-12,53*s,-48,18*s,-8);
                    g.Face(silver,3*s,38,20*s,21,40*s,13,24*s,32);
                }
                g.Star(0,-25,20,white);g.Star(0,46,10,white);
            }
            return g.Seal(id==0?"Cradle":SigilName(id));
        }

        // Astrolabe inlaid at the edge of the active relic. Rotate the plate
        // independently of its silhouette so the icon is always readable.
        Texture2D MakeDial()
        {
            var g=new Engraving();
            for(int j=0;j<96;j++){
                float a=j*PI/48;
                float x=Sin(a),y=Cos(a);
                float len=j%24==0?10:j%6==0?5:1.5f;
                g.Line(x*(57-len),y*(57-len),x*57,y*57,j%6==0?1.5f:.85f,g.bright);
                if(j%24==0)g.Star(x*57,y*57,5,g.bright);
                float b=a+PI/48;
                for(int ring=0;ring<2;ring++){
                    if(ring==0&&j%24>15)continue;
                    float r=ring==1?52:60;
                    g.Line(x*r,y*r,Sin(b)*r,Cos(b)*r,ring==0?1:.6f,g.bevel);
                }
            }
            return g.Seal("Reliquary ring");
        }
        readonly Texture2D[] sealsArt=new Texture2D[513];
        Texture2D faceplate,halo;
        void InitIllustrations()
        {
            for(int id=1;id<=512;id*=2)sealsArt[id]=GuildRun?ArmoryIcons.Draw(id):Etch(id);
            sealsArt[0]=Etch(0);
            faceplate=MakeDial();
            halo=new Texture2D(128,128,TextureFormat.RGBA32,false){name="Halo",wrapMode=TextureWrapMode.Clamp};
            for(int j=0;j<128;j++)for(int i=0;i<128;i++){
                float r=new Vector2(i-63.5f,j-63.5f).magnitude/64;
                halo.SetPixel(i,j,new Color(1,1,1,Pow(Max(0,1-r*r),3)));
            }
            halo.Apply(false,true);
        }
        void DisposeIllustrations()
        {
            foreach(var icon in sealsArt)if(icon)Destroy(icon);
            if(faceplate)Destroy(faceplate);
            if(halo)Destroy(halo);
        }
        static void Stamp(Texture2D tex,float x,float y,float side,Color tint)
        {
            GUI.color=tint;
            GUI.DrawTexture(new Rect(x-side*.5f,y-side*.5f,side,side),tex);
            GUI.color=Color.white;
        }
        void Sigil(float x,float y,int id,float size,Color c)
        {
            Stamp(sealsArt[id],x,y,size*47,c);
        }
        void Medal(float x,float y,int id,float side,Color tint,float intensity)
        {
            float time=Time.unscaledTime;
            Stamp(halo,x,y,side*1.63f,Fade(tint,.12f+intensity*.16f));
            var old=GUI.matrix;
            float angle=10+Sin(time*.4f+id)*8+time*1.2f;
            GUI.matrix=old*Matrix4x4.TRS(new Vector3(x,y),Quaternion.Euler(0,0,angle),Vector3.one);
            Stamp(faceplate,0,0,side,Fade(tint,.4f+intensity*.55f));
            GUI.matrix=old;
            Stamp(sealsArt[id],x,y+side*.025f,side*.68f,Fade(ink,.8f));
            Stamp(sealsArt[id],x,y,side*.68f,Color.Lerp(tint,paper,.11f*intensity));
        }
    }
}
