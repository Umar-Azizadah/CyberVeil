using System.Collections.Generic;
using UnityEngine;

namespace CyberVeil.Colossus
{
    /// <summary>One shared musical clock. Movement through the god re-orchestrates the same phrase.</summary>
    public sealed class VeilAudio : MonoBehaviour
    {
        private static readonly string[] Stems = { "Vault", "Glass", "Choir", "March", "Furnace" };
        private static readonly string[] Effects = {
            "step", "swing", "heavy", "charge", "blink", "hit", "hurt", "kill", "windup",
            "heartbeat", "press", "slam", "phantom", "gravity", "surge", "interact", "reveal", "secret", "death", "win", "ui"
        };
        //                  Air   Reeds   Voices  Rhythm   Bass
        private static readonly float[,] Score = {
            { .65f, .72f, .60f, .00f, .08f }, // title
            { .85f, .40f, .19f, .00f, .20f }, // cathedral
            { .52f, .91f, .24f, .00f, .00f }, // garden
            { .66f, .32f, .96f, .00f, .00f }, // exterior
            { .35f, .10f, .52f, .82f, .81f }, // heart
            { .28f, .76f, .85f, .00f, .00f }  // coda
        };
        private sealed class Effect
        {
            public AudioClip clip;
            public float next, gain = .49f;
            public bool original;
        }

        private readonly Dictionary<string, Effect> effects = new Dictionary<string, Effect>();
        private readonly AudioSource[] music = new AudioSource[Stems.Length];
        // Keep dedicated lanes for cues that should survive multi-target attacks.
        private const int Warning = 0, Story = 1, Feet = 2, Charge = 3, SurgeStart = 4, SurgeBed = 5;
        private const int Press = 6, Heart = 7, Blade = 8, FirstPooled = 9, VoiceCount = 24;
        private readonly AudioSource[] voices = new AudioSource[VoiceCount];
        private readonly float[] trims = new float[VoiceCount];
        private readonly Effect[] impacts = new Effect[3];
        private Effect edge, active, mushroom, air;
        private int previousImpact = -1;
        private float chargeGain, surgeGain;
        private bool charging, surged;
        private double surgeUntil;
        private readonly float[] gains = new float[Stems.Length];
        private readonly System.Random variation = new System.Random(797);
        // Leave headroom for slam + hurt and a lingering magic cue on a musical downbeat.
        private const float ScoreGain = .4f;
        private bool ready;
        private float infection;
        private float tension, duck, danger, pulse, level = 1f;
        private int cursor;

        private AudioSource Source(int priority)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.priority = priority;
            source.dopplerLevel = 0f;
            return source;
        }

        private static AudioClip Load(string id)
        {
            var clip = Resources.Load<AudioClip>("Sound/" + id);
            if (!clip) Debug.LogError("Missing Colossus audio clip " + id);
            return clip;
        }

        // Only the local owner build has the recovered WAVs. The generated
        // score and synthesized campaign cues remain playable without that bank.
        private int originals;
        private Effect Original(string name, string backup, float gain)
        {
            var clip = Resources.Load<AudioClip>("OriginalAudio/" + name);
            if (!clip) return effects[backup];
            originals++;
            return new Effect { clip = clip, gain = gain, original = true };
        }

        private void BindOriginals()
        {
            edge = Original("sword-slash-02-266315", "swing", .31f);
            active = Original("veilSurgeActive", "surge", .21f);
            mushroom = Original("mushroomWhoosh", "swing", .24f);
            air = Original("whoosh", "swing", .22f);
            impacts[0] = Original("495117__nebulasnails__wet-splat-2", "hit", .38f);
            impacts[1] = Original("495118__nebulasnails__wet-splat-1", "hit", .35f);
            impacts[2] = Original("wet-squelchy-impact-352302 (1)", "hit", .34f);
            effects["swing"] = Original("transitional-swipe-211688 (1)", "swing", .4f);
            effects["step"] = Original("hero_run_footsteps_stone (1)", "step", .61f);
            effects["blink"] = Original("dashNoise", "blink", .4f);
            effects["hurt"] = Original("damage2", "hurt", .4f);
            effects["kill"] = Original("enemyDeath", "kill", .16f);
            effects["charge"] = Original("veymarchargeuo", "charge", .19f);
            effects["windup"] = Original("chargeUp2", "windup", .26f);
            effects["slam"] = Original("groundSlam22", "slam", .34f);
            effects["surge"] = Original("veilSurgeActivation", "surge", .28f);
            effects["mushroom"] = mushroom;
            if (originals < 16)
                Debug.LogWarning($"Found {originals}/16 original combat clips. Missing roles use campaign cues.");
            else
                Debug.Log("CyberVeil audio loaded 16/16 original combat clips.");
        }

        public void Init()
        {
            if (ready) return;
            for (int i = 0; i < voices.Length; i++) voices[i] = Source(i < FirstPooled ? 25 : 95);
            foreach (var id in Effects) effects.Add(id, new Effect { clip = Load(id) });
            for (int i = 0; i < music.Length; i++)
            {
                var source = music[i] = Source(50);
                source.clip = Load(Stems[i]);
                source.loop = true;
                source.volume = 0;
            }
            BindOriginals();
            ForgeCalls();
            double start = AudioSettings.dspTime + .15;
            foreach (var source in music)
                if (source.clip) source.PlayScheduled(start);
            ready = true;
        }

        public void Mix(int region, bool combat, float health, float volume, int corruption)
        {
            if (!ready) return;
            level = Mathf.Clamp01(volume);
            region = Mathf.Clamp(region, 0, Score.GetLength(0) - 1);
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
            infection=Mathf.MoveTowards(infection,region==0||region==5?0:corruption*.25f,dt*.55f);
            tension = Mathf.MoveTowards(tension, combat ? 1f : 0f, dt * (combat ? 1.4f : .32f));
            duck = Mathf.MoveTowards(duck, 0, .65f * dt);
            danger = Mathf.MoveTowards(danger, region > 0 && region < 5 && health > 0 ?
                Mathf.Clamp01(1f - health * 3f) : 0, dt * 2);
            pulse += dt * 1.35f;
            if (pulse > 1f) pulse -= 1f;
            float dip = .32f * danger * (1f - pulse);
            for (int i = 0; i < music.Length; i++)
            {
                float target = Score[region, i];
                // Each extinguished circuit thins the reeds and brings the furnace closer.
                if(i==1)target*=1-.66f*infection;
                if(i==4)target=Mathf.Max(target, infection*.56f);
                if(i==2)target=Mathf.Lerp(target,target*.65f,infection);
                if (i >= 3) target = Mathf.Max(target, tension * (i == 3 ? .78f : .62f));
                else if (i == 1) target *= 1f - .72f * tension;
                gains[i] = Mathf.MoveTowards(gains[i], target, dt * (i == 3 ? 1f : .56f));
                music[i].volume = gains[i] * level * ScoreGain * (1f - duck) * (1f - dip);
            }
            if (AudioSettings.dspTime >= surgeUntil || health <= 0) surged = false;
            chargeGain = Mathf.MoveTowards(chargeGain, charging ? 1 : 0, dt * 18);
            surgeGain = Mathf.MoveTowards(surgeGain, surged ? 1 : 0, dt * 5);
            for (int i = 0; i < voices.Length; i++)
            {
                float envelope = i == Charge ? chargeGain : i == SurgeBed || i == SurgeStart ? surgeGain : 1;
                voices[i].volume = level * trims[i] * envelope;
            }
        }

        public void Beat(float strength)
        {
            if (ready && level > 0 && strength > 0) Play(effects["heartbeat"], gain:strength, lane:Heart);
        }

        public void StopPress()
        {
            if (ready) voices[Press].Stop();
        }

        public void SyncPress(bool running)
        {
            if (ready) voices[Press].pitch = running ? Time.timeScale : 0;
        }

        public void SetSurge(bool enabled)
        {
            if (!enabled) surged = false;
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)variation.NextDouble());

        private void Play(Effect fx, float pitch = 1, float gain = 1, float pan = 0,
            float offset = 0, float delay = 0, int lane = -1)
        {
            if (!fx.clip) return;
            if (lane < 0)
            {
                lane = FirstPooled + cursor;
                cursor = (cursor + 1) % (VoiceCount - FirstPooled);
            }
            var voice = voices[lane];
            voice.Stop();
            voice.clip = fx.clip;
            voice.pitch = pitch;
            voice.panStereo = pan;
            trims[lane] = fx.gain * gain;
            voice.volume = level * trims[lane];
            // Only trim the original recordings' measured pre-roll. Keep their tails intact.
            if (fx.original && offset > 0)
                voice.timeSamples = Mathf.Min(fx.clip.samples - 1, Mathf.RoundToInt(offset * fx.clip.frequency));
            if (delay > .005f) voice.PlayScheduled(AudioSettings.dspTime + delay);
            else voice.Play();
        }

        public void Attack(int move, float charge, float contactSeconds)
        {
            if (!ready) return;
            charging = false;
            float strength = Mathf.Clamp01(charge);
            float cutWeight = Mathf.Max(move == 2 ? .4f : 0, strength);
            if (level <= .0001f) return;
            float pitch = Range(.96f, 1.07f) - .23f * cutWeight;
            float pan = move == 0 ? .13f : move == 1 ? -.13f : 0f;
            var swipe = effects["swing"];
            if (!swipe.original && move == 2) swipe = effects["heavy"];
            Play(swipe, pitch, 1, pan, .012f);
            // In the original the slash peaks at 110 ms. Time that transient to
            // the actual cut, including the faster attack clock during Surge.
            if (edge.original)
                Play(edge, pitch, 1 + .24f * cutWeight, -pan, delay: Mathf.Max(0, contactSeconds - .11f / pitch), lane:Blade);
        }

        // Only a confirmed contact can play the wet hit or the low slam.
        // Weight comes from that contact even if a power cut a windup short.
        public void Impact(float weight, float pan)
        {
            if (!ready || level <= .0001f) return;
            int index = variation.Next(impacts.Length - 1);
            if (index >= previousImpact && previousImpact >= 0) index++;
            previousImpact = index;
            // Original wet impacts peak at 40, 90 and 140 ms respectively.
            float skip = index == 0 ? .023f : index == 1 ? .072f : .108f;
            float mass = Mathf.InverseLerp(.18f,1f,weight);
            Play(impacts[index], Range(.96f, 1.06f) - .15f * mass, 1.03f + .17f * mass, pan, skip);
            Play(effects["slam"], 1.16f - .38f * mass, .085f + .53f * mass, offset:.08f);
            duck = Mathf.Max(duck, .10f + .26f * mass);
        }

        // Short, non-musical creature sounds. Pressure excites a reed in
        // the throat or a few inharmonic modes of the bronze shield.
        readonly Effect[] calls=new Effect[7];
        void ForgeCalls()
        {
            const int rate=24000;
            var noise=new System.Random(83);
            foreach(int kind in new[]{1,2,4,5,6}){
                float seconds=kind==2?.59f:kind==6?.34f:.39f;
                var data=new float[(int)(seconds*rate)];
                float phase=0,air=0;
                for(int i=0;i<data.Length;i++){
                    float t=i/(float)rate,u=t/seconds;
                    float hiss=(float)noise.NextDouble()*2-1;
                    air+=.29f*(hiss-air);
                    float pitch=kind switch{
                        4=>1350+530*Mathf.Sin(4.8f*u)-360*u,
                        5=>245+96*Mathf.Sin(17*u)-155*u,
                        2=>75+23*u+8*Mathf.Sin(32*u),
                        _=>239-125*u+44*Mathf.Sin(8*u)
                    };
                    phase+=pitch*(1+.11f*air)*6.283185f/rate;
                    float throat=Mathf.Sin(phase+.72f*Mathf.Sin(phase*2.01f))*.53f+
                                 .17f*Mathf.Sin(3.04f*phase)+.35f*air;
                    float envelope=Mathf.Clamp01(t*42)*Mathf.Pow(1-u,1.6f);
                    if(kind==6){
                        throat=.48f*Mathf.Sin(2120*t)+.19f*Mathf.Sin(5373*t)+
                            .22f*Mathf.Sin(9200*t)+hiss*Mathf.Exp(-t*72)*.53f;
                        envelope=Mathf.Clamp01(t*520)*Mathf.Exp(-13*t)*(1-u);
                    }
                    data[i]=throat*envelope;
                }
                var clip=AudioClip.Create("Brood call "+kind,data.Length,1,rate,false);
                clip.SetData(data,0);
                calls[kind]=new Effect{clip=clip,gain=kind==4?.105f:kind==2?.33f:.21f};
            }
        }
        void OnDestroy()
        {
            foreach(var call in calls)if(call!=null&&call.clip)Destroy(call.clip);
        }
        internal void Rouse(int kind,float pan,bool reply)
        {
            if(!ready||level<=0||calls[kind]==null)return;
            Play(calls[kind],Range(.95f,1.06f)*(reply?.76f:1),1,pan);
            if(kind==2||kind==6)Play(effects["windup"],kind==2?.69f:1.29f,.46f,pan);
            duck=Mathf.Max(duck,.23f);
        }
        internal void Release(int kind,float pan)
        {
            if(!ready||level<=0)return;
            Play(air,kind==2?.71f:kind==4?1.62f:1.15f,.51f,pan,.071f);
        }
        internal void Clash(float pan)
        {
            if(ready&&level>0)Play(calls[6],1.53f,1.52f,pan);
        }

        public void Cue(string id)
        {
            if (!ready || id == null || !effects.TryGetValue(id, out var fx)) return;
            if (id == "hurt" || id == "blink" || id == "phantom" || id == "death" || id == "win")
            {
                charging = false;
                if (id != "win") voices[Blade].Stop();
            }
            if (id == "death" || id == "win") surged = false;
            if (level <= .0001f || Time.unscaledTime < fx.next) return;
            float cooldown = id == "step" ? (fx.original ? .41f : .13f) :
                id == "windup" ? .25f : id == "mushroom" ? .14f : .055f;
            fx.next = Time.unscaledTime + cooldown;
            switch (id)
            {
                case "hit": Impact(.21f, 0); break;
                case "kill": Play(fx, Range(.85f, 1.08f), pan:Range(-.11f,.11f)); break;
                case "step": Play(fx, Range(.94f, 1.08f), lane:Feet); break;
                case "charge":
                    charging = true;
                    chargeGain = 1;
                    Play(fx, 1.04f, lane:Charge);
                    break;
                case "surge":
                    surged = true;
                    surgeGain = 1;
                    surgeUntil = AudioSettings.dspTime + 7.1;
                    Play(fx, 1, lane:SurgeStart);
                    if (active.original) Play(active, 1, delay:1.5f, lane:SurgeBed);
                    duck = Mathf.Max(duck, .48f);
                    break;
                case "swing": Attack(0, 0, .156f); break;
                case "heavy": Attack(2, 1, .258f); break;
                case "blink": Play(fx, Range(.97f, 1.05f), offset:.09f); break;
                case "hurt": Play(fx, Range(.89f, 1.02f), offset:.064f); break;
                case "press": Play(fx, gain:1.18f, lane:Press); break;
                case "windup": Play(fx, .98f, lane:Warning); break;
                case "secret":
                    Play(fx, 1.02f-.13f*infection, .84f, -.19f);
                    Play(fx, 1.24f, .29f, .43f, delay:.096f);
                    break;
                case "slam": Play(fx, .91f, offset:.073f); break;
                case "mushroom": Play(fx, Range(.94f,1.08f), offset:.33f); break;
                case "gravity":
                    Play(fx);
                    if (air.original) Play(air, .75f, .8f, offset:.07f);
                    break;
                case "phantom":
                    Play(fx);
                    if (edge.original) Play(edge, 1.1f, .9f, delay:.07f);
                    break;
                case "win": case "death": case "reveal":
                    Play(fx, lane:Story);
                    duck = Mathf.Max(duck, .68f);
                    break;
                default: Play(fx); break;
            }
            if (id == "windup" || id == "slam" || id == "hurt")
                duck = Mathf.Max(duck, .42f);
        }
    }
}
