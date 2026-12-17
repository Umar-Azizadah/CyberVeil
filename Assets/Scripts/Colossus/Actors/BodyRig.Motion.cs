using UnityEngine;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class BodyRig
    {
        // The hit window centres at .46, regardless of attack duration. Everything
        // interpolates from the same recovery pose so chaining has no snap.
        public void Pose(float speed,float swing,int move,float blink,float hit,float death,bool surge)
        {
            if(knight){knight.Pose(speed,swing,move,blink,hit,death,surge);return;}
            if(creature){creature.Pose(speed,swing,move,blink,hit,death,surge);return;}
            if(!frame)return;
            float dt=Time.deltaTime;
            speed=Clamp01(speed);
            clock+=dt*(kind==1?20f:king?6.4f:hero?12f:8f)*Max(.25f,speed);
            float breath=Sin(offset+Time.time*3.2f);
            float stride=Sin(clock)*speed;
            float bounce=Abs(stride)*.074f+breath*.014f;
            death=Clamp01(death);
            hit=Clamp01(hit);
            blink=Clamp01(blink);
            float collapse=SmoothStep(0,1,death);
            bool active=swing>=0;
            float t=Clamp01(swing);
            float weight=active?Min(Ease(t/.20f),Ease((1f-t)/.31f)):0;
            bool heavy=move==2;
            float direction=move==1?-1:1;
            float arc=Ease((t-.285f)/.35f);
            float sweep=direction*(1-arc*2);
            float impact=weight*Pow(Max(0,1-Abs(t-.46f)*5),2);
            float anticipation=weight*(1-arc);

            float scale=king?2.63f:kind==2?1.29f:1;
            frame.localScale=Vector3.one*(scale*Max(.002f,1-Ease((collapse-.48f)*1.92f)));
            frame.localRotation=Q(-71*collapse-hit*12,0,death*22-hit*6);
            frame.localPosition=P(0,collapse*.24f,-.34f*collapse);
            var tint=Color.Lerp(Color.white,new Color(.3f,1.8f,2.4f),blink);
            enamel.SetColor(BaseColor,Color.Lerp(tint,new Color(4.5f,2.1f,1.25f),hit));
            var signal=surge?(hero?new Color(2.45f,.23f,2.75f):new Color(2.25f,.39f,.08f)):radiance;
            light.SetColor(BaseColor,signal*(1+.14f*breath+anticipation*.56f+blink+hit*.42f));

            if(kind==1)
            {
                chest.localPosition=P(0,.562f+bounce-anticipation*.19f+impact*.18f,.421f*impact);
                chest.localScale=P(1+anticipation*.22f,1-.29f*anticipation+.11f*impact,1+.16f*impact);
                chest.localRotation=Q(28*impact-12*anticipation,0,stride*8);
                for(int j=0;j<6;j++)
                {
                    float phase=clock+PI*((j+j/2)%2);
                    gait[j].localPosition=P(0,.54f+.145f*speed*Max(0,Sin(phase)),.236f*(j/2-1));
                    gait[j].localRotation=Q(0,((j%2==0)?1:-1)*(25*(j/2-1)+Cos(phase)*19*speed),0);
                }
                return;
            }
            float yaw=Lerp(stride*9,heavy?9:sweep*53,weight);
            float pitch=speed*8+blink*25+(heavy?weight*(arc*38-12):10*weight)+impact*7;
            chest.localPosition=P(0,1.038f+bounce*(1-weight)-.16f*blink-.095f*weight-.052f*impact,.09f*speed+.15f*impact);
            chest.localRotation=Q(pitch,yaw,2.5f*stride-weight*sweep*6);
            helm.localRotation=Q(-pitch*.69f+breath*1.9f,-yaw*.76f,stride*-3);
            cloak.localPosition=P(0,.099f,-.235f);
            cloak.localRotation=Q(13+speed*36+blink*25+breath*4+impact*23,0,Sin(Time.time*6)*4+stride*6-yaw*.36f);

            // The angle is relative to the turning rib cage. The weapon follows
            // through, while the planted foot remains under the player's pivot.
            var rest=Q(-21f+stride*9,9,hero?-37:-24);
            var chop=Q(Lerp(-46,104,arc),0,-18f+arc*11);
            var cut=Q(83f+direction*(arc-.5f)*54f,sweep*57f,0);
            var point=Quaternion.Slerp(rest,heavy?chop:cut,weight);
            Vector3 shoulder=P(.32f,.029f);
            Vector3 looseHand=P(.526f,-.398f,.118f-.153f*stride);
            var grip=shoulder+point*Vector3.up*.433f+P(-.06f,.04f,.057f);
            weapon.localPosition=Vector3.Lerp(looseHand,grip,weight);
            weapon.localRotation=point*Q(0,heavy?18*weight:direction*67*weight,0);
            for(int i=0;i<2;i++)
            {
                int s=Sides[i];
                float lift=Max(0,Cos(clock)*s)*speed*(1-weight);
                float step=stride*s*(1-weight)*.331f+weight*s*direction*.172f;
                gait[i].localPosition=P(s*(.167f+.072f*weight),.144f*lift,step);
                gait[i].localRotation=Q(-step*74,s*(10-6*speed),s*6);

                var anchor=P(s*.32f,.026f);
                Vector3 wrist=i==1?weapon.localPosition:P(-.45f-.18f*weight,-.475f+.23f*weight,.076f+.284f*stride-.29f*weight);
                if(i==0&&heavy)
                    wrist=Vector3.Lerp(wrist,weapon.localPosition-point*Vector3.up*.16f,weight);
                var axis=wrist-anchor;
                var arm=arms[i];
                arm.localPosition=anchor;
                arm.localRotation=Quaternion.FromToRotation(Vector3.up,axis);
                arm.localScale=P(1,axis.magnitude/.54f,1);
                fists[i].localPosition=anchor+P(s*.008f,.055f);
                fists[i].localRotation=Q(0,0,s*5+weight*s*12);
            }
            if(king)
            {
                halo.localRotation=Q(0,0,Time.time*(surge?25f:9f)+impact*7f);
                for(int i=0;i<2;i++)
                {
                    int s=Sides[i];
                    wings[i].localRotation=Q(0,s*(15+8*breath-18*anticipation+33*impact),s*(breath*5+20*anticipation-impact*18-43*death));
                }
            }
        }
        static float Ease(float f)=>SmoothStep(0,1,f);
    }
}
