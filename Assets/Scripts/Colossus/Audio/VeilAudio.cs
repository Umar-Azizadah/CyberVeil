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
            "slam", "phantom", "gravity", "surge", "interact", "reveal", "secret", "death", "win", "ui"
        };
        //                  Air   Bells   Voices  Rhythm   Bass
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
            public float next;
        }

        private readonly Dictionary<string, Effect> effects = new Dictionary<string, Effect>();
        private readonly AudioSource[] music = new AudioSource[Stems.Length];
        private readonly AudioSource[] voices = new AudioSource[14];
        private readonly float[] gains = new float[Stems.Length];
        private readonly System.Random variation = new System.Random(797);
        // Leave headroom for slam + hurt and a lingering magic cue on a musical downbeat.
        private const float EffectGain = .49f;
        private const float ScoreGain = .4f;
        private bool ready;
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

        public void Init()
        {
            if (ready) return;
            for (int i = 0; i < voices.Length; i++) voices[i] = Source(i < 3 ? 25 : 95);
            foreach (var id in Effects) effects.Add(id, new Effect { clip = Load(id) });
            for (int i = 0; i < music.Length; i++)
            {
                var source = music[i] = Source(50);
                source.clip = Load(Stems[i]);
                source.loop = true;
                source.volume = 0;
            }
            double start = AudioSettings.dspTime + .15;
            foreach (var source in music)
                if (source.clip) source.PlayScheduled(start);
            ready = true;
        }

        public void Mix(int region, bool combat, float health, float volume)
        {
            if (!ready) return;
            level = Mathf.Clamp01(volume);
            region = Mathf.Clamp(region, 0, Score.GetLength(0) - 1);
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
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
                if (i >= 3) target = Mathf.Max(target, tension * (i == 3 ? .78f : .62f));
                else if (i == 1) target *= 1f - .72f * tension;
                gains[i] = Mathf.MoveTowards(gains[i], target, dt * (i == 3 ? 1f : .56f));
                music[i].volume = gains[i] * level * ScoreGain * (1f - duck) * (1f - dip);
            }
            foreach (var source in voices) source.volume = level * EffectGain;
        }

        public void Cue(string id)
        {
            if (!ready || level <= .0001f || id == null || !effects.TryGetValue(id, out var fx) ||
                !fx.clip || Time.unscaledTime < fx.next) return;
            fx.next = Time.unscaledTime + (id == "step" ? .13f : id == "windup" ? .18f : .055f);
            bool varied = id == "step" || id == "hit" || id == "swing" || id == "kill";
            int lane;
            // Reserve dedicated voices so a flurry of impacts can't mask a boss warning or story cue.
            if (id == "windup") lane = 0;
            else if (id == "win" || id == "death" || id == "reveal") lane = 1;
            else if (id == "step") lane = 2;
            else
            {
                lane = 3 + cursor;
                cursor = (cursor + 1) % (voices.Length - 3);
            }
            var voice = voices[lane];
            voice.clip = fx.clip;
            voice.pitch = varied ? .91f + .18f * (float)variation.NextDouble() : 1f;
            voice.panStereo = varied ? -.14f + .28f * (float)variation.NextDouble() : 0f;
            voice.volume = level * EffectGain;
            voice.Play();
            if (lane < 2 || id == "surge" || id == "slam" || id == "hurt")
                duck = Mathf.Max(duck, lane == 1 ? .68f : .42f);
        }
    }
}
