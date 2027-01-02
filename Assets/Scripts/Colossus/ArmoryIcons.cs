using UnityEngine;

namespace CyberVeil.Colossus
{
    // Miniatures for the illuminated Armory cards. Keep the reading order of
    // the HUD seals, with larger silver planes and coloured inlays for the shop.
    internal static class ArmoryIcons
    {
        public static Texture2D Draw(int item)
        {
            var g=new Pilgrimage.Engraving();
            Color32 white=g.bright, pearl=new(247,246,255,255), silver=new(204,209,236,255),
                steel=new(147,151,191,255), shade=new(95,90,138,255), ink=new(42,34,77,255);
            bool relic=item>0;
            Color32 light=relic?new(255,224,255,255):new(212,249,255,255),
                glow=relic?new(232,140,255,255):new(80,199,255,255),
                gem=relic?new(188,54,251,255):new(20,123,251,255),
                deep=relic?new(119,31,207,255):new(46,55,208,255),
                night=relic?new(70,17,140,255):new(30,26,115,255);

            void Face(Color32 c,params float[] points)=>g.Face(c,points);
            void Star(float x,float y,float size)
            {
                g.Star(x,y,size+2,glow);
                g.Star(x,y,size,white);
            }
            // Long cut crystal, with an offset point for the side blades.
            void Jewel(float x,float y,float w,float h,float lean=0)
            {
                float a=x+lean,t=y-h,b=y+h,l=x-w,r=x+w,k=y-h*.14f;
                Face(night,a,t-2,l-2,k,x,b+3,r+2,k);
                Face(glow,a,t,l,k,x,b,r,k);
                Face(gem,a,t,r,k,x,b,x,k);
                Face(deep,l,k,x,b,x,k);
                Face(light,a,t,l,k,x,k);
                Face(glow,a,t,x,k,l+w*.43f,k-h*.23f);
                Face(white,a,t,l,k,l+w*.43f,k-h*.23f);
                Face(gem,x,k-h*.25f,l+w*.43f,k-h*.23f,x,b);
                Face(deep,a,t,r,k,x+w*.48f,k+h*.08f);
                Face(night,r,k,x,b,x+w*.48f,k+h*.08f);
                Face(glow,a,t,x,k,x+w*.48f,k+h*.08f);
                Face(deep,x,k,x+w*.48f,k+h*.08f,x,b);
                Face(light,l+w*.43f,k-h*.23f,x,k,l,k);
                Face(silver,l,k,x,b,l+w*.33f,y+h*.14f);
            }
            void Tiara(float y)
            {
                Face(ink,-57,y-12,0,y+1,57,y-12,46,y+4,0,y+17,-46,y+4);
                for(int s=-1;s<=1;s+=2){
                    Face(s<0?pearl:silver,s*55,y-10,0,y+3,0,y+14,s*44,y+2);
                    Face(white,s*55,y-10,0,y+3,0,y+7,s*44,y-5);
                    Face(steel,s*55,y-10,s*44,y+2,s*37,y+1);
                }
                Jewel(0,y+7,6,10);
            }

            switch(item)
            {
                case 1: // Split Bell. The violet current continues through the clapper.
                    Face(ink,-16,-29,-15,-45,0,-57,15,-45,16,-29,34,-13,39,10,
                        52,23,53,35,-53,35,-52,23,-39,10,-34,-13);
                    Face(silver,-12,-34,-12,-43,0,-53,12,-43,12,-34);
                    Face(ink,-6,-33,-6,-41,0,-46,6,-41,6,-33);
                    Face(deep,1,-41,14,-25,5,-10,17,3,5,15,14,35,-8,35,-15,18,-6,4,-17,-10);
                    Face(glow,1,-41,0,-26,-9,-10,6,3,-6,18,2,36,-13,19,-5,4,-15,-10);
                    Face(gem,0,-26,9,-24,0,-8,12,3,0,17,6,31,-5,18,6,3,-9,-10);
                    for(int s=-1;s<=1;s+=2){
                        Face(s<0?pearl:silver,3*s,-38,19*s,-31,31*s,-15,36*s,9,46*s,20,
                            14*s,20,9*s,13,19*s,3,8*s,-12,16*s,-25);
                        Face(steel,19*s,-31,31*s,-15,36*s,9,46*s,20,34*s,18,27*s,8,25*s,-13);
                        Face(white,16*s,-24,22*s,-23,10*s,-12,20*s,3,10*s,13,15*s,19,
                            6*s,13,16*s,2,5*s,-12);
                        Face(shade,46*s,20,29*s,14,14*s,20);
                        Face(silver,11*s,23,49*s,23,50*s,32,10*s,32);
                        Face(white,11*s,23,49*s,23,40*s,27,11*s,27);
                        Face(steel,49*s,23,50*s,32,39*s,32);
                    }
                    Jewel(0,38,13,19);
                    Star(-29,-15,10);
                    break;

                case -1: // Toll. The long haft and reflected blade are deliberately asymmetric.
                    g.Line(-48,52,27,-40,19,ink);
                    g.Line(-48,52,27,-40,13,steel);
                    g.Line(-52,48,23,-44,5,pearl);
                    g.Line(-39,41,0,-7,14,shade);
                    for(int i=0;i<5;i++){
                        float x=-42+8*i,y=26-10*i;
                        g.Line(x,y,x+15,y+7,3,silver);
                        g.Line(x,y,x+6,y+3,3,white);
                    }
                    Face(ink,-18,-54,10,-38,38,-52,54,-29,61,0,51,33,36,9,16,0,16,-11,-2,-18);
                    Face(pearl,-14,-47,10,-34,36,-49,51,-28,57,1,50,25,38,5,19,-3,19,-15,0,-20);
                    Face(steel,-14,-47,10,-34,13,-22,0,-20);
                    Face(silver,36,-49,51,-28,57,1,50,25,35,-13,15,-26);
                    Face(white,36,-49,51,-28,57,1,50,-18);
                    Face(steel,36,-49,35,-13,50,25,48,-15);
                    Face(shade,18,-14,35,-13,50,25,38,5,19,-3);
                    Face(white,10,-34,36,-49,15,-26);
                    Face(silver,-13,-4,-7,-11,10,2,4,10);
                    g.Line(-12,-5,5,9,3,white);
                    Jewel(11,-23,12,17,4);
                    Jewel(-46,45,10,13,3);
                    Star(35,-43,10);
                    Star(-29,-14,7);
                    break;

                case -4: // Backdraft. A crown of crystals bursting out of the ground.
                    for(int s=-1;s<=1;s+=2){
                        Jewel(s*29,-3,14,35,s*10);
                        Jewel(s*44,13,11,17,s*9);
                    }
                    Jewel(0,-10,23,45);
                    for(int s=-1;s<=1;s+=2)Jewel(s*24,19,15,21,s*6);
                    Jewel(0,17,18,24);
                    Tiara(39);
                    Star(-15,-22,12);
                    Star(42,6,6);
                    break;

                case 256: // Choir of Steel. Five pipes rise from the same jewelled cradle.
                    for(int i=-2;i<=2;i++){
                        int x=i*20,y=-55+Mathf.Abs(i)*17;
                        Face(ink,x-10,33,x-10,y+10,x,y-3,x+10,y+10,x+10,33);
                        Face(silver,x-8,31,x-8,y+11,x,y,x+8,y+11,x+8,31);
                        Face(white,x-8,31,x-8,y+11,x,y,x+2,32);
                        Face(steel,x,y,x+8,y+11,x+8,32,x+4,25);
                        Jewel(x,12-Mathf.Abs(i)*2,5,11);
                    }
                    Tiara(37);
                    Star(-5,-47,9);
                    break;

                case -2: // Arc
                    Face(night,34,-60,-18,-43,-45,9,-14,6,-34,61,48,-18,15,-13);
                    Face(silver,29,-55,-15,-40,-40,5,-10,2,-26,49,40,-14,9,-9);
                    Face(white,29,-55,-15,-40,-40,5,-15,-13);
                    Face(glow,29,-55,-15,-13,-40,5,0,-4);
                    Face(gem,29,-55,9,-9,40,-14,-26,49,4,-4,-14,-13);
                    Face(deep,40,-14,-26,49,14,-6);
                    Face(white,4,-4,-26,49,14,-6);
                    Jewel(0,-6,11,17,4);
                    Star(34,17,13);
                    Star(-41,-19,8);
                    break;

                case -3: // Iron Moon
                    Face(ink,18,-55,-3,-32,-9,-12,-5,6,12,22,31,26,55,15,43,36,24,48,
                        0,55,-25,48,-46,29,-55,5,-50,-20,-30,-43,-11,-52);
                    Face(silver,10,-51,-8,-31,-13,-12,-8,8,11,26,30,30,48,23,40,33,22,46,
                        0,51,-25,45,-44,27,-51,4,-46,-19,-29,-40);
                    Face(white,10,-51,-27,-28,-40,5,-25,45,-44,27,-51,4,-46,-19,-29,-40);
                    Face(steel,10,-51,-21,-17,-20,4,-7,24,16,36,30,30,11,26,-8,8,-13,-12,-8,-31);
                    Face(shade,-40,5,-7,34,22,46,0,51,-25,45);
                    Face(pearl,-40,5,-14,26,16,36,48,23,22,46,-7,34);
                    Jewel(19,-12,17,27);
                    Star(42,-34,9);
                    Star(-38,-11,12);
                    break;

                case 2: // Afterimage. Three slashes tipped with violet glass.
                    for(int i=0;i<3;i++){
                        int x=-52+i*25,y=13+i*12;
                        Face(ink,x,y+15,x+1,y-10,x+12,y-39,x+34,y-59,x+57,y-69,
                            x+31,y-37,x+24,y-12,x+29,y+2,x+42,y+10,x+18,y+15);
                        Face(i==1?white:silver,x+4,y+9,x+5,y-10,x+15,y-37,x+34,y-56,x+50,y-64,
                            x+28,y-37,x+20,y-12,x+27,y+4,x+35,y+9,x+17,y+12);
                        Face(i==1?silver:steel,x+50,y-64,x+28,y-37,x+20,y-12,x+27,y+4,
                            x+35,y+9,x+17,y+4,x+12,y-13,x+20,y-39);
                        Face(deep,x+5,y-10,x+14,y-10,x+18,y+7,x+4,y+9);
                        Face(glow,x+5,y-10,x+11,y-20,x+14,y-10,x+4,y+9);
                    }
                    Star(5,-26,9);
                    Star(-32,43,8);
                    break;

                case 4: // Lodestone. Inward hooks hold a suspended amethyst.
                    for(int s=-1;s<=1;s+=2){
                        Face(ink,s*12,-49,s*41,-37,s*56,-9,s*49,21,s*12,51,s*26,13,s*30,-7,s*22,-26);
                        Face(silver,s*16,-44,s*39,-34,s*52,-9,s*46,19,s*19,42,s*30,12,s*34,-7,s*25,-27);
                        Face(white,s*16,-44,s*39,-34,s*52,-9,s*45,-5,s*34,-27);
                        Face(steel,s*45,-5,s*52,-9,s*46,19,s*19,42,s*30,12,s*34,-7,s*38,14);
                        Face(deep,s*52,-9,s*34,-7,s*31,5,s*49,6);
                        Face(glow,s*45,-8,s*34,-7,s*31,5);
                    }
                    Jewel(0,-1,21,37);
                    Star(0,48,9);
                    Star(-9,-23,8);
                    break;

                case 8: // Glass Wake
                case -6: // Glass Rain
                    for(int i=-2;i<=2;i++){
                        int x=i*20,k=Mathf.Abs(i);
                        if(relic){
                            Jewel(x,-6+k*9,10,43-k*10,i*6);
                            Face(silver,x-8,9+k*4,x+9,3+k*4,x,33+k*2);
                            Face(steel,x,12+k*4,x+9,3+k*4,x,33+k*2);
                        }else{
                            int y=-54+9*k;
                            Face(ink,x-10,y+14,x,y-2,x+10,y+14,x,60-15*k);
                            Face(silver,x-8,y+15,x,y,x+8,y+15,x,48-13*k);
                            Face(white,x-8,y+15,x,y,x,48-13*k);
                            Face(steel,x+8,y+15,x,y+24,x,48-13*k);
                            Jewel(x,y+14,7,12);
                        }
                    }
                    if(relic)Tiara(38);
                    Star(-14,17,10);
                    Star(28,-41,7);
                    break;

                case 16: // Suture
                    Face(ink,0,-62,13,-42,5,37,0,60,-6,37,-13,-42);
                    Face(pearl,0,-58,10,-42,2,36,0,52,-3,36,-10,-42);
                    Face(steel,0,-58,10,-42,2,36,0,52);
                    Face(ink,0,-48,4,-40,0,-27,-4,-40);
                    for(int i=0;i<3;i++){
                        int y=-31+i*23;
                        Face(ink,-43,y+7,-29,y-4,-7,y+4,-7,y+15,-25,y+6,-34,y+14);
                        Face(silver,-40,y+7,-29,y-1,-7,y+6,-7,y+11,-26,y+4,-34,y+11);
                        Face(ink,-42,y+17,28,y-8,47,y+4,24,y+9,-26,y+28);
                        Face(deep,-36,y+17,27,y-6,41,y+4,24,y+6,-25,y+25);
                        Face(glow,-36,y+17,27,y-6,41,y+4,24,y,-25,y+20);
                        Face(light,-36,y+17,27,y-6,8,y+5,-25,y+20);
                    }
                    Star(28,-35,9);
                    Star(-27,36,10);
                    break;

                case 32: // Hollow Crown. An empty space between the outer horns.
                    for(int s=-1;s<=1;s+=2){
                        Face(ink,s*59,-49,s*30,-11,s*19,-38,0,8,0,41,s*40,29);
                        Face(silver,s*55,-40,s*30,-4,s*19,-29,0,15,0,39,s*37,25);
                        Face(white,s*55,-40,s*30,-4,s*19,-29,s*18,-6,s*30,8);
                        Face(steel,s*55,-40,s*37,25,s*26,14);
                        Face(deep,s*42,7,s*7,21,s*12,29,s*35,17);
                        Jewel(s*44,-18,6,12,s*4);
                    }
                    Tiara(30);
                    Jewel(0,-3,12,25);
                    Star(-53,-43,9);
                    Star(10,-4,7);
                    break;

                case 128: // Spare Spring. A double coil around a floating crystal.
                    Jewel(0,0,16,48);
                    for(int i=0;i<3;i++){
                        int y=-29+29*i;
                        Face(ink,-46,y+1,-34,y-16,39,y+7,46,y+21,28,y+26,-33,y+9);
                        Face(steel,-41,y-1,-34,y-11,35,y+9,39,y+22,-30,y+6);
                        Face(ink,-46,y+2,35,y-24,47,y-6,38,y+6,-38,y+24);
                        Face(silver,-41,y+5,33,y-18,42,y-5,36,y+2,-36,y+19);
                        Face(white,-41,y+5,33,y-18,39,y-10,-24,y+7);
                        Face(glow,-35,y+12,40,y-6,36,y,-32,y+15);
                    }
                    Star(-34,8,11);
                    Star(33,-47,8);
                    break;

                case 512: // Feathersteel
                    for(int s=-1;s<=1;s+=2){
                        Face(ink,0,-33,29*s,-38,41*s,-54,57*s,-22,51*s,7,37*s,23,25*s,1,0,-8);
                        Face(pearl,0,-31,30*s,-35,41*s,-48,54*s,-21,48*s,6,37*s,17,26*s,-2,0,-11);
                        Face(steel,41*s,-48,54*s,-21,48*s,6,37*s,17,44*s,-19);
                        Face(silver,41*s,-48,44*s,-19,37*s,17,26*s,-2,0,-11,0,-23,32*s,-18);
                        Face(shade,0,-11,0,-23,32*s,-18,26*s,-2);
                        Face(deep,15*s,-26,33*s,-29,38*s,-36,34*s,-14);
                        Face(glow,15*s,-26,33*s,-29,34*s,-14);
                    }
                    g.Line(0,-41,0,50,17,ink);
                    g.Line(0,-41,0,50,11,steel);
                    g.Line(-3,-41,-3,50,4,white);
                    for(int i=0;i<4;i++)g.Line(-7,8+i*8,7,3+i*8,4,shade);
                    Jewel(0,-25,13,24);
                    Jewel(0,47,10,12);
                    Star(-43,-33,10);
                    break;

                case 64: // Heartwire
                case -5: // Red Feast
                    for(int s=-1;s<=1;s+=2){
                        Face(ink,0,-29,16*s,-44,37*s,-41,55*s,-23,55*s,-2,44*s,17,0,56);
                        Face(s<0?light:glow,0,-25,17*s,-40,36*s,-37,51*s,-21,51*s,-3,41*s,15,0,51);
                        Face(s<0?glow:gem,0,-25,32*s,-25,41*s,15,0,51);
                        Face(s<0?gem:deep,0,15,32*s,-25,41*s,15,0,51);
                        Face(night,0,51,0,15,41*s,15);
                        Face(s<0?white:pearl,17*s,-40,36*s,-37,32*s,-25,0,-25);
                        Face(steel,32*s,-25,36*s,-37,51*s,-21,51*s,-3);
                    }
                    if(relic){
                        Face(ink,-58,-8,-23,-8,-10,-30,3,3,15,-21,26,-8,58,-8,51,6,20,6,17,2,1,29,-12,-2,-17,6,-51,6);
                        Face(white,-56,-5,-22,-5,-10,-23,3,10,15,-15,24,-5,56,-5,50,2,22,2,16,-4,1,22,-11,-9,-18,2,-50,2);
                        Jewel(0,42,9,12);
                    }else{
                        Face(silver,-36,2,-20,-13,-23,0,0,-47,25,4,24,-12,37,5,24,18,0,34,-23,19);
                        Face(white,-36,2,-20,-13,-23,0,0,-47,0,34,-23,19);
                        Face(shade,0,-47,25,4,24,-12,37,5,21,13);
                        Face(new Color32(126,24,98,255),0,-24,15,7,10,19,0,23,-10,19,-15,7);
                        Face(new Color32(254,59,120,255),0,-24,7,10,0,23,-10,19,-15,7);
                        Star(-8,7,6);
                    }
                    Star(-35,-32,11);
                    break;
            }
            return g.Seal("Armory "+item);
        }
    }
}
