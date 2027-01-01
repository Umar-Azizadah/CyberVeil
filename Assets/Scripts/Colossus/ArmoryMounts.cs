using UnityEngine;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    // Signed distance from the nearest cut edge determines the bevel and inlay.
    // Cache the artwork across visits to the shop in this scene.
    internal sealed class ArmoryMounts
    {
        public enum Cut { Night, Ivory, Folio, Belt, Button, Inactive, Reroll }
        readonly Texture2D[] mounts = new Texture2D[7];
        readonly Texture2D[] stones = new Texture2D[2];
        static readonly Color shade = new Color32(66,62,96,255);
        static readonly Color silver = new Color32(211,206,232,255);
        static readonly Color pearl = new Color32(255,255,252,255);
        static readonly Color indigo = new Color32(18,17,39,255);
        static readonly Color paper = new Color32(251,247,235,255);

        static Texture2D Plate(Cut cut)
        {
            bool card=cut==Cut.Night || cut==Cut.Ivory;
            bool page=cut==Cut.Folio, belt=cut==Cut.Belt;
            bool enamel=!card && !page && !belt;
            bool light=page || cut==Cut.Ivory;
            int width=card?194:page?350:belt?794:cut==Cut.Reroll?188:278;
            int height=card?350:page?560:belt?106:60;
            float rim=enamel?3.6f:belt?4:card?6:7;
            int w=width*2,h=height*2;
            var pixels=new Color32[w*h];
            uint seed=47;
            for(int j=0;j<h;j++){
                float y=(j+.5f)*.5f;
                float t=y/height,dy=Min(y,height-y);
                for(int i=0;i<w;i++){
                    float x=(i+.5f)*.5f;
                    float dx=Min(x,width-x);
                    float a=Abs(x-width*.5f),u=a*2/width;
                    float edge=dy;
                    if(card||page)edge-=page?Min(13,a*.69f):6*u;
                    float bevel=card?26:page?35:belt?31:17;
                    float diagonal=(dx+dy-bevel)*.7071f;
                    float d=Min(Min(dx,edge),diagonal);
                    if(d<0)continue;
                    int index=(h-1-j)*w+i;
                    Color c;
                    if(d<rim+1){
                        float band=d/rim;
                        float glint=.5f+.5f*Sin(.047f*x+.069f*y);
                        float reflection=edge<dx? (t<.5f?.74f:.38f) : (x<width*.5f?.49f:.27f);
                        Color metal=Color.Lerp(shade,pearl,reflection+.42f*glint);
                        if(diagonal==d)metal=Color.Lerp(silver,pearl,1-glint);
                        c=band<.14f?shade:band<.32f?pearl:band<.67f?metal:
                          band<.86f?silver:band<1?pearl:shade;
                    }else{
                        seed=unchecked(1664525u*seed+1013904223u);
                        float noise=((seed>>24)-128f)*.00013f;
                        if(light){
                            float age=Clamp01(u*u*.1f+Abs(t-.5f)*.14f+12/(d+8));
                            c=Color.Lerp(paper,new Color32(215,206,198,255),age*.58f);
                            if(Abs(d-rim-5)<.52f)c=Color.Lerp(c,shade,.33f);
                        }else{
                            c=Color.Lerp(indigo,new Color32(46,42,76,255),1-u*u-Abs(t-.38f)*1.4f);
                            if(cut==Cut.Button)c=Color.Lerp(new Color32(64,118,235,255),new Color32(28,46,145,255),t);
                            if(cut==Cut.Inactive)c=Color.Lerp(shade,indigo,t);
                            if(Abs(d-rim-4)<.6f)c=Color.Lerp(c,silver,enamel?.45f:.24f);
                        }
                        c.r+=noise;c.g+=noise;c.b+=noise;
                    }
                    pixels[index]=c;
                }
            }
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,true){
                name="Armory "+cut, filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp
            };
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            return tex;
        }

        static Texture2D Stone(bool purple)
        {
            var pen=new Pilgrimage.Engraving();
            Color32 deep=purple?new(99,20,159,255):new(18,48,164,255);
            Color32 ink=purple?new(210,40,246,255):new(30,98,239,255);
            Color32 fire=purple?new(255,142,254,255):new(85,195,255,255);
            Color32 ice=purple?new(255,226,255,255):new(187,235,255,255);
            pen.Face(pen.shade,-62,-19,-11,-49,15,-49,62,-19,61,17,28,46,-28,46,-61,17);
            pen.Face(pen.bright,-62,-19,-11,-49,15,-49,62,-19,48,0,-58,7);
            pen.Face(deep,-55,-15,-10,-43,16,-43,55,-15,54,15,25,40,-23,40,-55,14);
            pen.Face(ink,-55,-15,-10,-43,16,-43,55,-15,26,31,-23,37);
            pen.Face(fire,-55,-15,-9,-43,-19,-20,-41,-6,-54,14);
            pen.Face(ice,-55,-15,-9,-43,-22,-29,-40,-16);
            pen.Face(fire,-9,-43,17,-43,38,-26,4,-19);
            pen.Face(ice,-22,-29,-8,-43,7,-23);
            pen.Face(deep,-32,-5,0,-28,25,-14,34,8,11,35,27,1,4,-20);
            pen.Face(fire,37,-26,55,-15,49,14,25,39,40,7);
            pen.Face(fire,-53,14,-22,38,7,39,-19,32);
            pen.Star(-27,-19,17,pen.bright);
            pen.Star(37,12,7,ice);
            return pen.Seal(purple?"Amethyst":"Sapphire");
        }

        public void Draw(Rect r,Cut shape)
        {
            int i=(int)shape;
            if(!mounts[i])mounts[i]=Plate(shape);
            GUI.DrawTexture(r,mounts[i]);
        }

        public void Jewel(float x,float y,float size,bool purple)
        {
            int i=purple?1:0;
            if(!stones[i])stones[i]=Stone(purple);
            Argent.Shine(x,y,size*2.4f,size*1.8f,purple?new Color(.87f,.28f,1,.36f):new Color(.24f,.5f,1,.44f));
            GUI.DrawTexture(new Rect(x-size*.5f,y-size*.5f,size,size),stones[i]);
        }

        public void Release()
        {
            foreach(var t in mounts)if(t)Object.Destroy(t);
            foreach(var t in stones)if(t)Object.Destroy(t);
        }
    }
}
