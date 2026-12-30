using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    // All sparks, sword arcs, air motes and attack telegraphs share one dynamic mesh.
    internal sealed class PulseField
    {
        struct Particle {
            public Vector3 start,velocity,axis;
            public float age,life,width,reach,angle;
            public Color color;
            public bool inward;
        }
        readonly List<Particle> sparks=new(500);
        readonly List<Vector3> pts=new(12000);
        readonly List<Color> colors=new(12000);
        readonly List<int> faces=new(18000);
        readonly Mesh mesh;
        readonly Camera camera;
        readonly Cathedral city;
        readonly Vector3[] lastEdge=new Vector3[2];
        struct Cut { public Vector3 a,b; public float age,width,life; public Color tint; }
        readonly List<Cut> cuts=new(96);
        readonly Vector3[] dust=new Vector3[180];
        readonly Color pollen=Masonry.Ink("D49668",true);
        static readonly Color orchid=new Color(.73f,.015f,1.24f,1);
        static readonly Color blue=new Color(.081f,.32f,1.58f,1);
        static readonly Color ice=new Color(.62f,1.1f,2.45f,1);
        // Limit the white contact flash to one target in a cluster.
        Vector3 glint,cutAim;
        float flashAge=1,flashSize,flashLife,flashAngle,hand;
        float sparkAge=1, sparkWeight;
        bool gilt;
        public void Contact(Vector3 origin,float weight,float side,Vector3 aim,bool guildAxe,bool lethal){
            glint=origin;flashAge=0;cutAim=aim;hand=side;
            flashAngle=side==0?.84f:side*.36f;
            flashSize=.53f+.59f*weight;
            flashLife=.068f+.055f*weight;
            sparkAge=guildAxe?0:1;
            sparkWeight=weight;
            gilt=lethal;
        }
        // One brief fan on the cutting side, two on a paired blow. Sample
        // through hitstop without spending the gameplay random stream.
        void AxeSparks(float dt,Vector3 right,Vector3 up){
            const float life=.175f;
            if(sparkAge>=life)return;
            float t=sparkAge/life;
            if(dt>0)sparkAge+=Time.unscaledDeltaTime;
            var center=glint-camera.transform.forward*.43f;
            var hot=gilt?new Color(3f,1.48f,.48f):ice;
            int count=4+RoundToInt(sparkWeight*8);
            for(int i=0;i<count;i++){
                float side=hand!=0?hand:(i%2==0?1:-1);
                float a=Repeat(i*.618f+.25f,1)*1.52f-.57f;
                var ray=right*(Cos(a)*side)+up*Sin(a);
                float speed=.59f+.41f*Repeat(i*.382f+.37f,1);
                float reach=(.26f+t*(1.9f-t))*(.96f+sparkWeight)*speed;
                var p=center+ray*reach-up*(t*t*.34f);
                var width=(right*Sin(a)-up*(Cos(a)*side))*(.033f*(1-t));
                var tail=ray*((.2f+.23f*sparkWeight)*speed*(1-t));
                Quad(p-tail,p+width,p+tail*.28f,p-width,Color.Lerp(hot,orchid,t*t));
            }
        }
        void Flash(float dt,Vector3 right,Vector3 up){
            AxeSparks(dt,right,up);
            if(flashAge>=flashLife)return;
            float f=1-flashAge/flashLife;
            flashAge+=dt;
            // The original slash opens gradually. Bridge its first few frames to
            // the actual contact with a tapered edge sweeping off the struck flank.
            if(cutAim!=Vector3.zero){
                if(hand>=0)CutEdge(1,f);
                if(hand<=0)CutEdge(-1,f);
            }
            var center=glint-camera.transform.forward*.41f;
            for(int i=0;i<3;i++){
                float a=flashAngle+i*PI/3;
                var axis=(Cos(a)*right+Sin(a)*up)*(f*flashSize*(i==0?1.48f:.69f));
                var cross=(Sin(a)*right-Cos(a)*up)*(.063f*flashSize*f);
                Quad(center-axis,center+cross,center+axis,center-cross,Color.Lerp(orchid,new Color(3,1.76f,3.6f,1),f*f));
            }
        }
        void CutEdge(float side,float f){
            bool paired=hand==0;
            var across=Vector3.Cross(Vector3.up,cutAim)*side;
            var tangent=paired?across*.65f+Vector3.up*.76f:across+Vector3.up*(.23f*side);
            var normal=Vector3.Cross(cutAim,tangent);
            var last=glint;
            float radius=paired?1.48f:1.83f;
            Vector3 edge=last;
            for(int i=0;i<=16;i++){
                float t=i/16f;
                float angle=(1-t)*1.22f-.5f*(1-f);
                var p=glint+radius*(Sin(angle)*tangent+(Cos(angle)-1)*cutAim);
                float width=Sin(PI*t)*f*(paired?.104f:.133f);
                var outer=p+normal*width;
                if(i>0)Quad(last,edge,outer,p,Color.Lerp(orchid,new Color(2.7f,.14f,2.37f,1),f*t));
                last=p;edge=outer;
            }
        }
        Vector3 launch;
        float blinkAge=1;
        public void Blink(Vector3 origin){ launch=origin;blinkAge=0; }

        // The thin blue toroids in Teleport wash out in bloom. Trace their highlights
        // with the existing HDR trail mesh and leave a few rising filaments behind.
        void BlinkHighlights(float dt,Vector3 right){
            if(blinkAge>.39f)return;
            blinkAge+=dt;
            float crest=Clamp01(1-Abs(blinkAge-.117f)/.1f);
            if(crest>0){
                var spark=new Color(2.8f,3.3f,5.2f,1);
                for(int j=0;j<5;j++){
                    float turn=j*2.4f+blinkAge*19;
                    var axis=new Vector3(Cos(turn),0,Sin(turn));
                    float height=.085f+j*.113f+blinkAge*1.6f;
                    float radius=(.4f+j*.114f)*(.66f+.34f*crest);
                    Ring(launch+Vector3.up*height,radius,.052f*crest,spark,axis,360,.064f);
                }
            }
            for(int i=0;i<18;i++){
                float t=(blinkAge-.087f-.014f*(i%7))/.21f;
                if(t<=0||t>=1)continue;
                float a=i*2.4f, f=Sin(t*PI);
                var p=launch+new Vector3(Cos(a),0,Sin(a))*(.48f+.1f*(i%5))+Vector3.up*(.13f+t*(.4f+.12f*(i%4)));
                var h=Vector3.up*(.22f*f);var w=right*(.022f*f);
                Quad(p-h,p+w,p+h,p-w,new Color(.06f,.21f,3,1));
            }
        }
        readonly Material sparksSurface;
        public void Dispose(){
            if(mesh)Object.Destroy(mesh);
            if(sparksSurface)Object.Destroy(sparksSurface);
        }
        public PulseField(Shader surface,Camera camera,Cathedral city){
            this.city=city;
            this.camera=camera;
            var o=new GameObject("Lifeblood",typeof(MeshFilter),typeof(MeshRenderer));
            mesh=new Mesh { name="Sparks", indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.MarkDynamic();o.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=o.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=sparksSurface=new Material(surface);
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            for(int i=0;i<dust.Length;i++)dust[i]=Random.insideUnitSphere*18;
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color col){
            int n=pts.Count;pts.Add(a);pts.Add(b);pts.Add(c);pts.Add(d);
            colors.Add(col);colors.Add(col);colors.Add(col);colors.Add(col);
            faces.Add(n);faces.Add(n+1);faces.Add(n+2);faces.Add(n+2);faces.Add(n+3);faces.Add(n);
        }
        public void Scuff(Vector3 p,Vector3 axis,float size,bool steel=false){
            var side=Vector3.Cross(Vector3.up,axis);
            int count=steel?7:size>1?6:3;
            for(int i=0;i<count;i++){
                float t=(i+.5f)/count;
                var dir=axis*(steel?3:-1.8f)+side*(t-.5f)*(steel?12:6);
                sparks.Add(new Particle{start=p+Vector3.up*.09f,velocity=dir*size+Vector3.up*(1.1f+Sin(i*4)*.77f)*(steel?3:1),
                    width=steel?.032f:.022f,life=.105f+.081f*t,
                    color=steel?new Color(2.1f,1.28f,.58f):new Color(.52f,.32f,.22f)});
            }
        }
        // Hairline breaks in the floor announce which seams will open.
        public void Crown(Vector3 p,Color dye,float remaining){
            var side=camera.transform.right;
            for(int i=-1;i<=1;i++){
                var at=p+side*(i*.15f);
                var tip=at+side*(i*.14f)+Vector3.up*((i==0?.52f:.32f)+.22f*(1-remaining));
                Quad(at,at+side*.077f+Vector3.up*.15f,tip,at-side*.077f+Vector3.up*.15f,dye);
            }
        }

        public void Fissure(Vector3 p,Color tint,float left){
            float v=Clamp01(1-left/.88f);
            Vector3 axis=Quaternion.Euler(0,p.x*37+p.z*14,0)*Vector3.forward;
            var normal=Vector3.Cross(Vector3.up,axis);
            var thickness=normal*(.011f+.023f*v);
            var a=p-axis*(.35f+.56f*v);
            for(int i=1;i<=4;i++){
                var b=p+axis*((.5f*i-1)*(.35f+.56f*v))+normal*(.13f*Sin(i*4));
                Quad(a-thickness,a+thickness,b+thickness,b-thickness,tint*(.28f+.72f*v));a=b;
            }
        }
        public void Spray(Vector3 p,Color color,int count=28,float speed=8){
            for(int j=0;j<count;j++)sparks.Add(new Particle{
                start=p,velocity=(Random.insideUnitSphere+Vector3.up*.55f)*speed,life=Random.Range(.16f,.54f),
                width=Random.Range(.014f,.069f),color=color});
        }
        public void Wave(Vector3 p,float radius,Color color,float life=.38f,float width=.15f,Vector3 axis=default,float arc=360,bool inward=false){
            sparks.Add(new Particle{start=p,reach=radius,width=width,life=life,color=color,axis=axis,angle=arc,inward=inward});
        }
        float draw,emberBudget;
        public void SurgeEmbers(Vector3 p,float dt){
            // Fixed rate at 30, 60 or 120 Hz. The original mantle and
            // transformation remain readable through a fast combo.
            emberBudget+=dt*34;
            if(emberBudget<1)return;
            int count=(int)emberBudget;
            emberBudget-=count;
            Spray(p,blue,count,2.7f);
        }
        public void Charge(float strength){draw=Clamp01(strength);}

        // The charge lives on the blades. Six short inward sparks converge at
        // each axe head and sharpen to blue-white tips at full draw.
        void Gather(Vector3 point,int hand){
            var side=camera.transform.right;
            var up=camera.transform.up;
            var tint=Color.Lerp(hand==0?orchid:blue,ice,SmoothStep(0,1,(draw-.76f)*4.17f));
            for(int j=0;j<6;j++){
                float t=Repeat(Time.time*2.8f+j*.37f,1);
                float angle=j*PI/3+(hand==0?1:-1)*Time.time*2.6f;
                var axis=Cos(angle)*side+Sin(angle)*up;
                var p=point+axis*(1-t)*(.23f+.37f*draw);
                float size=Sin(t*PI)*draw;
                var cross=Vector3.Cross(axis,camera.transform.forward)*(.023f*size);
                Quad(p-axis*(.09f*size),p+cross,p+axis*(.16f*size),p-cross,tint);
            }
        }

        public void Blades(Vector3 right,Vector3 left,float swing,int move,bool surge,float dt){
            for(int i=0;i<2;i++){
                var p=i==0?right:left;
                p.y-=city.Height(p.x,p.z);
                if(draw>0)Gather(p,i);
                if((move==i||move==2)&&swing>.22f&&swing<.74f&&(lastEdge[i]-p).sqrMagnitude<10)
                    cuts.Add(new Cut{a=lastEdge[i],b=p,tint=surge?ice:move==2?i==0?orchid:blue:orchid,
                        width=surge?.128f:move==2?.105f:.076f,life=surge?.167f:move==2?.145f:.108f});
                lastEdge[i]=p;
            }
            draw=0;
            for(int j=cuts.Count-1;j>=0;j--){
                var trail=cuts[j];trail.age+=dt;
                if(trail.age>trail.life){cuts.RemoveAt(j);continue;}
                cuts[j]=trail;
                float f=1-trail.age/trail.life;
                var normal=Vector3.Cross(trail.b-trail.a,camera.transform.forward).normalized*(trail.width*f);
                Quad(trail.a-normal,trail.a+normal,trail.b+normal,trail.b-normal,Color.Lerp(orchid,trail.tint,f));
            }
        }

        Vector3 entry,exit,well;
        float phaseAge=1,wellAge=1;
        public void Phantom(Vector3 start,Vector3 finish){
            entry=start;exit=finish;phaseAge=0;
        }
        public void Gravity(Vector3 center){
            well=center;wellAge=0;
        }

        // Two crossing axe strokes stitch the takeoff and landing flashes
        // together. The tails recede toward the actual (collision-limited) exit.
        void Phase(float dt){
            if(phaseAge>=.32f)return;
            float progress=phaseAge/.32f;
            phaseAge+=dt;
            var side=Vector3.Cross(Vector3.up,exit-entry).normalized;
            for(int j=-1;j<=1;j+=2){
                Vector3 previous=default,edge=default;
                for(int i=0;i<=18;i++){
                    float u=i/18f;
                    float t=Lerp(progress*progress,1,u);
                    var p=Vector3.Lerp(entry,exit,t)+Vector3.up*(.83f+j*(t-.5f)*.83f)
                        +side*(j*Sin(t*PI*2)*.45f);
                    float width=Sin(u*PI)*(.074f*(1-progress));
                    var n=(Vector3.up+side*j)*width;
                    if(i!=0)Quad(previous,edge,p+n,p-n,Color.Lerp(j<0?orchid:blue,ice,t*t));
                    previous=p-n;edge=p+n;
                }
            }
        }

        // Three low, contracting arcs reveal the direction of the pull. Leave
        // gaps for red attack telegraphs and keep the upper silhouettes clear.
        void Infall(float dt){
            if(wellAge>=.52f)return;
            float t=wellAge/.52f;
            wellAge+=dt;
            for(int j=0;j<3;j++){
                Vector3 previous=default,edge=default;
                for(int i=0;i<=28;i++){
                    float u=i/28f;
                    float angle=j*2*PI/3+u*2.29f+t*3.2f;
                    var axis=new Vector3(Cos(angle),0,Sin(angle));
                    float radius=(8.2f-5.9f*u)*(1-t)+.3f;
                    var p=well+axis*radius+Vector3.up*(.18f+.58f*u*u);
                    var n=(axis+Vector3.up*.5f)*(.084f*Sin(PI*u)*(1-t*t));
                    if(i!=0)Quad(previous,edge,p+n,p-n,Color.Lerp(orchid,blue,u));
                    previous=p-n;edge=p+n;
                }
            }
        }
        public void Strand(Vector3 start,Vector3 end,Color color,float time){
            Vector3 n=Vector3.Cross((end-start).normalized,camera.transform.forward)*.042f;
            var a=start;
            for(int i=1;i<=18;i++){
                float t=i/18f;
                var b=Vector3.Lerp(start,end,t)+Vector3.up*Sin(t*PI)*(1.32f+Sin(3*time+t*12)*.18f);
                Quad(a-n,a+n,b+n,b-n,color);a=b;
            }
        }
        public void Ring(Vector3 p,float r,float width,Color col,Vector3 axis=default,float angle=360,float slope=0){
            if(axis==default)axis=Vector3.forward;
            Vector3 lateral=Vector3.Cross(Vector3.up,axis)+Vector3.up*slope;
            int steps=Max(4,CeilToInt(angle/5));
            Vector3 last=default,edge=default;
            for(int j=0;j<=steps;j++){
                float t=j/(float)steps,a=(t-.5f)*angle*Deg2Rad;
                Vector3 d=Cos(a)*axis+Sin(a)*lateral;
                var next=p+d*r;
                var outer=next+width*(angle<360?Sin(PI*t):1)*d;
                if(j>0)Quad(last,edge,outer,next,col);
                last=next;edge=outer;
            }
        }
        public void ResetRun(){
            sparks.Clear();
            cuts.Clear();
            sparkAge=flashAge=blinkAge=phaseAge=wellAge=1;
            draw=emberBudget=0;
            lastEdge[0]=lastEdge[1]=Vector3.zero;
            Clear();
        }
        public void Clear(){pts.Clear();colors.Clear();faces.Clear();}
        public void Render(float dt,float time,Vector3 center){
            var right=camera.transform.right;var up=camera.transform.up;
            BlinkHighlights(dt,right);Flash(dt,right,up);
            Phase(dt);Infall(dt);
            for(int j=0;j<dust.Length;j++){
                var v=dust[j];
                var p=center+new Vector3(Mathf.Repeat(v.x-center.x+16,32)-16,Mathf.Repeat(v.y+time*.48f,12),Mathf.Repeat(v.z-center.z+16,32)-16);
                float s=.016f+.013f*Sin(time*2+j);
                Quad(p-right*s,p+up*s*1.8f,p+right*s,p-up*s*1.8f,pollen);
            }
            for(int j=sparks.Count-1;j>=0;j--){
                var b=sparks[j];
                b.age+=dt;
                if(b.age>=b.life){sparks.RemoveAt(j);continue;}
                sparks[j]=b;
                float t=b.age/b.life;
                if(b.reach>0){
                    float r=b.reach*(b.inward?1-t:1-.66f*(1-t)*(1-t));
                    Ring(b.start,r,b.width*(1-t),b.color,b.axis,b.angle,b.angle<360?.31f:0);
                    continue;
                }
                var p=b.start+b.velocity*b.age-Vector3.up*8*b.age*b.age;
                var d=(b.velocity-Vector3.up*16*b.age)*.032f*(1-t);
                var side=Vector3.Cross(camera.transform.forward,d).normalized*b.width*(1-t);
                Quad(p-d,p+side,p+d,p-side,b.color);
            }
            for(int i=0;i<pts.Count;i++)pts[i]=city.Surface(pts[i]);
            mesh.Clear();mesh.SetVertices(pts);mesh.SetColors(colors);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();
        }
    }
}
