using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    // Silver ink, translucent washes and paired stones. Curves are authored
    // once as one half of a motif, then reflected around the central jewel.
    internal static class Argent
    {
        public static readonly Color White=new Color32(255,253,248,255),
            Muted=new Color32(201,207,223,255), Black=new Color32(7,9,17,255),
            Blue=new Color32(155,212,255,255), Violet=new Color32(205,181,255,255),
            Pink=new Color32(246,161,233,255), Red=new Color32(255,165,173,255),
            Green=new Color32(155,237,217,255);

        static Font heading,body;
        public static Font Heading => heading?heading:heading=Font.CreateDynamicFontFromOSFont(
            new[]{"Palatino Linotype","Georgia","Times New Roman","DejaVu Serif"},34);
        public static Font Body => body?body:body=Font.CreateDynamicFontFromOSFont(
            new[]{"Georgia","Cambria","Times New Roman","DejaVu Serif"},22);
        static readonly Dictionary<string,Texture2D> marks=new();
        static Texture2D wash,light,stroke,branch,corner,needle,setting;
        static Color Opacity(Color c,float a){c.a*=Clamp01(a);return c;}
        static Texture2D Image(int w,int h,Color32[] px,string label)
        {
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,true){
                name=label,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,
                hideFlags=HideFlags.HideAndDontSave
            };
            tex.SetPixels32(px);
            tex.Apply(true,true);
            return tex;
        }

        // Pen widths taper between the root, belly and hairline of a stroke.
        sealed class Pen
        {
            const int Scale=3;
            readonly int width,height;
            readonly Color32[] pixels;
            public Pen(int w,int h){
                width=w*Scale;height=h*Scale; pixels=new Color32[width*height];
            }
            public Texture2D Finish(string label)=>Image(width,height,pixels,label);
            public void Curve(float x,float y,float u,float v,float p,float q,float a,float b,
                              float root,float belly,float tip,float strength=1)
            {
                var from=new Vector2(x,y);var to=new Vector2(a,b);
                var c1=new Vector2(u,v);var c2=new Vector2(p,q);
                int n=CeilToInt((Vector2.Distance(from,c1)+Vector2.Distance(c1,c2)+Vector2.Distance(c2,to))*Scale);
                for(int i=0;i<=n;i++){
                    float t=i/(float)n,z=1-t;
                    var point=(z*z*z*from+3*z*z*t*c1+3*z*t*t*c2+t*t*t*to)*Scale;
                    float radius=Max(.4f,(Lerp(root,tip,t)+belly*Sin(PI*t))*Scale*.5f);
                    for(int j=Max(0,FloorToInt(point.y-radius));j<=Min(height-1,CeilToInt(point.y+radius));j++)
                    for(int k=Max(0,FloorToInt(point.x-radius));k<=Min(width-1,CeilToInt(point.x+radius));k++){
                        float d=Vector2.Distance(new Vector2(k,j),point);
                        float f=Clamp01(radius+.55f-d)*strength;
                        int index=(height-1-j)*width+k;
                        if(f*255<=pixels[index].a)continue;
                        float glint=Clamp01(.82f+(point.y-j)/radius*.45f);
                        var color=Color.Lerp(new Color32(134,147,187,255),White,glint);
                        color.a=f;
                        pixels[index]=color;
                    }
                }
            }
        }

        static void Prepare()
        {
            if(wash&&branch&&needle&&corner&&stroke&&light&&setting)return;
            const int n=192;
            var shade=new Color32[n*n];var glow=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=Abs((x+.5f)*2/n-1),v=Abs((y+.5f)*2/n-1);
                float d=Pow(u,4)+Pow(v,4);
                shade[y*n+x]=new Color(1,1,1,1-SmoothStep(0,1,d));
                glow[y*n+x]=new Color(1,1,1,Pow(Clamp01(1-u*u-v*v),3));
            }
            wash=Image(n,n,shade,"Veil");
            light=Image(n,n,glow,"Iris");
            var rule=new Color32[256*4];
            for(int x=0;x<256;x++)for(int y=0;y<4;y++)
                rule[x+y*256]=new Color(1,1,1,Pow(Sin((x+.5f)/256*PI),.47f)*(y<2?.54f:1));
            stroke=Image(256,4,rule,"Hairline");

            // A crescent and two open spirals cradle a spray of pointed leaves.
            var f=new Pen(212,58);
            f.Curve(1,32,40,58,66,8,116,26,2,1,.2f);
            f.Curve(4,35,49,56,63,13,113,25,.7f,0,.25f);
            f.Curve(14,37,45,40,35,4,57,8,2,.15f,.8f);
            f.Curve(57,8,72,13,56,28,51,19,.8f,.8f,1.2f);
            f.Curve(51,19,49,14,55,13,56,17,1.2f,.35f,.2f);
            f.Curve(8,34,30,35,23,12,42,7,1,2.8f,.1f);
            f.Curve(5,32,20,29,12,9,26,1,1,4.2f,.1f);
            f.Curve(2,34,28,71,88,24,93,38,1.3f,.3f,1.2f);
            f.Curve(93,38,94,45,82,43,88,38,1.2f,.45f,.1f);
            f.Curve(69,28,110,8,125,48,159,30,.4f,1.4f,.1f);
            f.Curve(105,28,131,21,161,35,211,21,1.6f,.15f,.1f);
            f.Curve(116,28,147,32,154,14,178,18,.2f,2.4f,0);
            f.Curve(103,26,131,25,122,7,141,10,1,.15f,.1f);
            f.Curve(63,33,93,22,100,22,116,36,.2f,2,0);
            f.Curve(24,46,39,60,50,44,68,44,.1f,2,0);
            branch=f.Finish("Moonvine");

            f=new Pen(80,80);
            f.Curve(6,77,19,62,-6,14,44,14,0,.65f,1.3f);
            f.Curve(44,14,56,14,50,31,41,25,1.3f,.1f,.9f);
            f.Curve(41,25,38,22,41,19,44,21,.9f,.3f,0);
            f.Curve(78,6,50,17,22,0,13,42,.1f,.85f,.3f);
            f.Curve(4,3,9,24,27,37,15,58,0,2,0);
            f.Curve(4,3,25,8,25,28,38,30,0,1.8f,.15f);
            f.Curve(7,36,4,25,10,21,3,5,.3f,2.6f,0);
            f.Curve(3,4,20,10,29,1,52,6,0,2.8f,0);
            corner=f.Finish("Briar");

            f=new Pen(88,38);
            f.Curve(1,19,25,20,32,15,85,19,2,.25f,0);
            f.Curve(5,19,28,18,19,2,43,5,2,.65f,0);
            f.Curve(7,19,26,22,30,29,44,27,1,1,0);
            f.Curve(2,19,26,23,25,37,54,32,1,0,.15f);
            f.Curve(26,17,45,4,47,20,68,12,.2f,1.8f,.1f);
            needle=f.Finish("Thorn");

            // A silver seedpod. The two halves leave the centre open for the
            // drawings on each relic, even when the slot is inactive.
            f=new Pen(38,96);
            f.Curve(22,1,42,40,-20,40,22,95,0,.96f,0);
            f.Curve(18,15,27,34,-2,44,14,63,.35f,1.7f,.15f);
            f.Curve(31,80,16,75,10,52,19,46,0,2.1f,.4f);
            f.Curve(19,46,25,41,26,51,21,50,.4f,.5f,.2f);
            f.Curve(22,20,38,6,27,58,10,31,.1f,1,0,.68f);
            setting=f.Finish("Seedpod");
        }

        static void Stamp(Texture2D tex,Rect r,Color color,bool mirror=false,bool invert=false)
        {
            Color old=GUI.color;
            GUI.color=old*color;
            GUI.DrawTextureWithTexCoords(r,tex,new Rect(mirror?1:0,invert?1:0,mirror?-1:1,invert?-1:1));
            GUI.color=old;
        }
        public static void Mist(Rect r,float opacity=.95f)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Prepare();
            Stamp(wash,r,Opacity(Black,opacity));
        }
        public static void Shine(float x,float y,float w,float h,Color color)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Prepare();
            Stamp(light,new Rect(x-w/2,y-h/2,w,h),color);
        }
        static void Silver(float x,float y,float w,float opacity)
        {
            if(w>1)Stamp(stroke,new Rect(x,y-1,w,2),Opacity(White,opacity));
        }
        public static void Crown(float x,float y,float span,Color color)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Prepare();
            float k=Min(1,span/436);
            Stamp(branch,new Rect(x-214*k,y-32*k,212*k,58*k),White,true);
            Stamp(branch,new Rect(x+2*k,y-32*k,212*k,58*k),White);
            Shine(x,y,142*k,84*k,Opacity(color,.46f));
            Jewel(x,y,38*k,color);
            Jewel(x,y+23*k,7*k,White);
            for(int i=-1;i<=1;i+=2){
                Jewel(x+i*104*k,y-5*k,11*k,i==1?Violet:Blue);
                Icon("star",new Rect(x+i*154*k-5,y-12*k,10,10),White);
            }
        }
        public static void Panel(Rect r,Color accent)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Prepare();
            var v=new Rect(r.x-r.width*.23f,r.y-r.height*.25f,r.width*1.46f,r.height*1.54f);
            Mist(v,.91f);Mist(v,.69f);
            Shine(r.center.x,r.y+24,r.width,.63f*r.height,Opacity(accent,.085f));
            float x=r.center.x, y=r.y+4, b=r.yMax-4;
            Crown(x,y,Min(412,r.width*.64f),accent);
            float gap=Min(125,r.width*.16f);
            Silver(r.x+5,y,r.width*.5f-gap,.66f);
            Silver(x+gap-5,y,r.width*.5f-gap,.66f);
            for(int i=0;i<2;i++){
                float left=i==0?r.x:r.xMax-70;
                Stamp(corner,new Rect(left,y-7,70,70),White,i==1);
                Stamp(corner,new Rect(left,b-55,63,63),Opacity(White,.79f),i==1,true);
            }
            Rule(r.x+27,b,r.width-54,accent);
        }
        public static void Tile(Rect r,Color accent,bool selected,bool hot=false)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Prepare();
            float x=r.center.x,y=r.center.y;
            bool lit=selected||hot;
            if(r.height>=68){
                Shine(x,y,r.width*1.29f,r.height*1.5f,Opacity(accent,lit?.21f:.055f));
                Silver(r.x+9,r.y,r.width-18,lit?.85f:.26f);
                Silver(r.x+9,r.yMax,r.width-18,lit?.85f:.23f);
            }else{
                Mist(new Rect(r.x-30,r.y-14,r.width+60,r.height+28),.86f);
                if(lit)Shine(x,y,r.width*1.35f,r.height*1.39f,Opacity(accent,.22f));
                Silver(r.x,r.yMax-1,r.width,lit?.88f:.32f);
            }
            if(!lit)return;
            Jewel(r.x+6,y,16,accent);
            Jewel(r.xMax-6,y,16,accent);
        }
        public static void Button(Rect r,Color accent,bool primary,bool hot,bool disabled=false)
        {
            if(Event.current.type!=EventType.Repaint||disabled)return;
            Prepare();
            float y=r.center.y,x=r.center.x;
            bool lit=primary||hot;
            if(lit){
                float pulse=.5f+.5f*Sin(Time.unscaledTime*3);
                Shine(x,y,r.width*1.41f,r.height*1.65f,Opacity(accent,(hot?.32f:.15f)+pulse*.06f));
                float w=Min(67,r.width*.23f);
                Stamp(needle,new Rect(r.x-4,r.yMax-15,w,26),White);
                Stamp(needle,new Rect(r.xMax+4-w,r.yMax-15,w,26),White,true);
                Jewel(r.x,y,19+2*pulse,accent);
                Jewel(r.xMax,y,19+2*pulse,accent);
            }
            Silver(r.x+5,r.yMax-2,r.width-10,lit?.93f:.34f);
        }
        public static void Rule(float x,float y,float width,Color accent)
        {
            if(width<=0||Event.current.type!=EventType.Repaint)return;
            Prepare();
            Silver(x,y,width,.61f);
            if(width<184)return;
            float mid=x+width*.5f;
            Stamp(needle,new Rect(mid-55,y-10,48,20),Muted,true);
            Stamp(needle,new Rect(mid+7,y-10,48,20),Muted);
            Jewel(mid,y,13,accent);
        }
        public static void Setting(float x,float y,float height,bool selected)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Prepare();
            float w=height*.40f;
            Color c=Opacity(White,selected?1:.48f);
            Stamp(setting,new Rect(x-height*.58f,y-height*.5f,w,height),c);
            Stamp(setting,new Rect(x+height*.58f-w,y-height*.5f,w,height),c,true);
            if(selected)Icon("spark",new Rect(x-height*.69f,y-height*.24f,.23f*height,.23f*height),White);
        }
        public static void Jewel(float x,float y,float size,Color color)
        {
            if(Event.current.type!=EventType.Repaint)return;
            // Distinguish empty silver sockets from active cabochons. A
            // silver backing catches the light along the blue and violet cuts.
            bool violet=color.b-color.g>.09f&&color.r>color.g;
            bool blue=color.b-color.r>.17f;
            if(color==Muted){
                Icon("socket",new Rect(x-size*.5f,y-size*.5f,size,size),color);
            }else if((violet||blue)&&size>=10){
                Shine(x,y,size*2.2f,size*2.2f,Opacity(color,.33f));
                Icon("gem",new Rect(x-size*.5f,y-size*.5f,size,size),Opacity(White,color.a));
                var hue=violet?new Color(.82f,.22f,1):new Color(.18f,.52f,1);
                float width=size*.72f;
                Icon("gem",new Rect(x-width*.5f,y-width*.5f,width,width),Opacity(hue,color.a));
                if(size>=21)Icon("spark",new Rect(x-size*.25f,y-size*.39f,size*.35f,size*.4f),Opacity(White,color.a));
            }else Icon("facet",new Rect(x-size*.5f,y-size*.5f,size,size),color);
        }
        public static void Icon(string id,Rect r,Color color)
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(!marks.TryGetValue(id,out var art)||!art)marks[id]=art=Carve(id);
            Color old=GUI.color;
            GUI.color=old*color;
            GUI.DrawTexture(r,art,ScaleMode.ScaleToFit);
            GUI.color=old;
        }

        // Reuse the game's seal engraver. The cut-outs stay transparent even
        // against the scene. All shapes use a 128-unit design grid.
        static Texture2D Carve(string name)
        {
            var p=new Pilgrimage.Engraving();
            Color32 b=p.bright,s=p.shade,m=p.bevel,cut=new(0,0,0,0);
            switch(name){
                // Wave evolutions have their own silhouettes, separate from
                // the relics they resonate with. Use these on both pages.
                case "Toll":
                    p.Line(-35,43,30,-42,11,s);
                    p.Line(-31,36,30,-42,6,b);
                    p.Face(b,-15,-46,5,-44,24,-32,38,-23,56,-31,52,-11,43,4,25,12,14,11,29,0,26,-12);
                    p.Face(m,-15,-46,26,-12,29,0,1,-36);
                    p.Face(s,15,11,37,-3,56,-31,52,-11,43,4,25,12);
                    p.Star(-36,43,14,b);
                    p.Star(-23,-19,14,m);
                    p.Star(-43,-7,8,b);
                    break;
                case "Arc":
                    p.Face(b,25,-58,-27,4,-7,4,-24,55,33,-12,9,-8);
                    p.Face(m,-24,55,3,-4,33,-12);
                    p.Face(m,25,-58,-27,4,3,-4);
                    p.Star(-33,-24,13,m);
                    p.Star(35,20,19,b);
                    p.Face(b,-10,-31,-34,0,-28,-19);
                    p.Face(s,16,33,39,-5,30,26);
                    break;
                case "Iron Moon":
                    p.Face(b,13,-53,-9,-28,-14,-3,-8,17,6,30,24,35,51,22,36,41,14,52,-9,52,-32,41,-48,19,-51,-6,-41,-31,-19,-48);
                    p.Face(m,13,-53,-25,-25,-34,0,-26,28,-9,52,-32,41,-48,19,-51,-6,-41,-31,-19,-48);
                    p.Face(s,13,-53,-23,-16,-22,11,-8,31,13,41,34,36,51,22,24,35,6,30,-8,17,-14,-3,-9,-28);
                    p.Star(18,-10,25,b);
                    p.Star(43,-36,10,m);
                    break;
                case "Backdraft":
                    p.Face(b,6,-58,9,-32,29,-11,34,3,46,-17,47,20,33,42,18,49,22,25,-2,-7,-6,13,-23,33,-13,52,-34,42,-49,17,-46,-12,-34,4,-26,-20,-13,-36);
                    p.Face(m,6,-58,-10,-16,-34,17,-46,-12,-34,4,-26,-20,-13,-36);
                    p.Face(s,6,-58,9,-32,29,-11,34,3,46,-17,39,12,30,22,17,-6,4,-21);
                    p.Face(m,4,15,13,35,1,56,-12,34);
                    p.Star(1,34,12,b);
                    break;
                case "Red Feast":
                    p.Face(b,1,-57,14,-17,34,13,29,34,14,50,0,54,-18,48,-33,28,-32,9,-14,-17);
                    p.Face(m,1,-57,0,54,-18,48,-33,28,-32,9,-14,-17);
                    p.Face(s,1,-57,14,-17,34,13,29,34,14,50,0,54,17,27,14,5);
                    p.Star(-12,17,13,b);
                    for(int a=-1;a<=1;a+=2)
                        p.Face(b,23*a,-13,54*a,-31,46*a,-9,39*a,1);
                    break;
                case "Glass Rain":
                    for(int a=-1;a<=1;a++){
                        float x=a*32,y=Abs(a)*-10;
                        p.Face(b,x-13,y-24,x+1,y-46,x+14,y-22,x,y+58);
                        p.Face(s,x-13,y-24,x+1,y-46,x,y+58);
                        p.Face(m,x+1,y-46,x+14,y-22,x,y-10);
                    }
                    p.Star(14,5,20,b);
                    break;
                case "spark":
                    p.Star(0,0,62,b);
                    break;
                case "gem":
                    p.Face(m,0,-64,43,-14,39,19,0,64,-39,19,-43,-14);
                    p.Face(b,0,-64,0,-21,-43,-14);
                    p.Face(s,0,-64,43,-14,0,-21);
                    p.Face(new Color32(102,111,161,255),-43,-14,0,64,-39,19);
                    p.Face(new Color32(62,70,123,255),43,-14,39,19,0,64);
                    p.Face(b,0,-25,21,-7,0,37,-21,-7);
                    p.Face(m,0,-25,0,37,21,-7);
                    p.Face(s,-21,-7,0,37,0,64);
                    break;
                case "socket":
                    p.Face(b,0,-63,48,0,0,63,-48,0);
                    p.Face(s,-48,0,0,30,48,0,0,63);
                    p.Face(cut,0,-37,27,0,0,37,-27,0);
                    break;
                case "facet":
                    p.Face(b,0,-63,59,0,0,63,-59,0);
                    p.Face(s,-53,0,0,56,53,0,0,-28);
                    p.Face(m,0,-56,53,0,0,-19,-53,0);
                    p.Face(b,0,-31,28,0,0,24,-28,0);
                    p.Face(m,0,24,28,0,0,-31);
                    break;
                case "knight":
                    p.Face(b,0,-57,42,-36,51,5,32,41,8,56,8,8,37,-12,0,0,-37,-12,-8,8,-8,56,-32,41,-51,5,-42,-36);
                    p.Face(s,0,-47,0,-9,32,-20,23,-33);
                    p.Face(m,-46,-2,-29,32,-18,38,-18,14);
                    p.Face(s,46,-2,29,32,18,38,18,14);
                    break;
                case "muster":
                    for(int a=-1;a<=1;a+=2){
                        p.Face(s,a*39,-32,a*56,-21,a*50,3,a*35,10,a*26,-12);
                        p.Face(m,a*33,13,a*58,23,a*60,40,a*42,40);
                    }
                    p.Face(b,0,-49,23,-36,18,-5,0,9,-18,-5,-23,-36);
                    p.Face(b,-36,46,-29,21,-12,11,0,21,12,11,29,21,36,46);
                    break;
                case "gate":
                    p.Face(b,-54,48,-44,-19,-23,-43,0,-57,23,-43,44,-19,54,48,26,48,29,-13,0,-38,-29,-13,-26,48);
                    p.Face(m,0,-19,19,8,0,46,-19,8);
                    p.Face(b,0,-19,0,46,-19,8);
                    break;
                case "death":
                    p.Face(b,0,-54,34,-43,53,-14,42,19,24,28,20,51,-20,51,-24,28,-42,19,-53,-14,-34,-43);
                    for(int a=-1;a<=1;a+=2){
                        p.Face(cut,6*a,0,38*a,-11,29*a,12,11*a,15);
                        p.Line(8*a,36,8*a,53,6,cut);
                    }
                    break;
                case "heart":
                    p.Face(b,0,54,-54,-4,-54,-29,-32,-47,-13,-41,0,-27,13,-41,32,-47,54,-29,54,-4);
                    p.Face(s,0,-27,54,-4,0,54,15,1);
                    p.Line(-40,-14,-28,-30,8,b);
                    break;
                case "armory":
                case "axe":
                    for(int a=name=="axe"?1:-1;a<=1;a+=2){
                        p.Line(-40*a,51,29*a,-39,13,m);
                        p.Face(b,-9*a,-42,43*a,-3,56*a,-40,33*a,-28,22*a,-38,26*a,-56);
                    }
                    break;
                case "shield":
                    p.Face(b,0,-54,49,-38,43,11,21,42,0,57,-21,42,-43,11,-49,-38);
                    p.Face(cut,0,-38,34,-26,28,9,0,39,-28,9,-34,-26);
                    p.Face(m,0,-38,34,-26,28,9,0,39);
                    break;
                case "shard":
                    p.Face(b,0,-60,40,-16,29,22,0,59,-29,22,-40,-16);
                    p.Face(s,0,-60,16,-12,0,59,-16,-12);
                    p.Face(m,-40,-16,-16,-12,0,59,-29,22);
                    p.Face(b,0,-60,0,24,-16,-12);
                    p.Face(s,40,-16,29,22,0,59,16,-12);
                    break;
                case "bolt":
                    p.Face(b,8,-56,43,-56,10,-9,39,-9,-28,60,-10,11,-44,11);
                    break;
                case "swap":
                case "reroll":
                    for(int a=-1;a<=1;a+=2)
                        p.Face(b,-53*a,7*a,-53*a,-19*a,-30*a,-41*a,14*a,-41*a,14*a,-56*a,
                            47*a,-29*a,14*a,-3*a,14*a,-20*a,-23*a,-20*a);
                    break;
                case "lock":
                    p.Face(b,-34,2,-34,-32,-14,-52,14,-52,34,-32,34,2,21,2,21,-24,10,-37,-10,-37,-21,-24,-21,2);
                    p.Face(b,-45,-7,45,-7,45,40,33,51,-33,51,-45,40);
                    p.Face(cut,0,3,10,16,5,35,-5,35,-10,16);
                    break;
                case "check":
                    p.Face(b,-56,0,-41,-14,-13,11,48,-46,57,-32,-13,46);
                    break;
                case "wave":
                    for(int a=-1;a<=1;a++)p.Face(b,-52,30*a-7,0,30*a-24,52,30*a-7,52,30*a+10,0,30*a-5,-52,30*a+10);
                    break;
                case "eye":
                    p.Face(b,-61,0,-31,-29,0,-39,31,-29,61,0,31,29,0,39,-31,29);
                    p.Face(cut,-42,0,-18,-18,0,-23,18,-18,42,0,18,18,0,23,-18,18);
                    p.Face(b,0,-20,16,0,0,20,-16,0);
                    break;
                default:
                    p.Star(0,0,61,b);
                    p.Star(-34,-32,22,m);
                    break;
            }
            var result=p.Seal("Argent / "+name);
            result.hideFlags=HideFlags.HideAndDontSave;
            return result;
        }
    }
}
