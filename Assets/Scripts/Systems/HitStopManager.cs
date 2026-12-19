using UnityEngine;

namespace CyberVeil.Systems
{
    [DefaultExecutionOrder(-100)]
    public class HitstopManager : MonoBehaviour
    {
        public static HitstopManager Instance { get; private set; }

        [SerializeField] private float minTimeScale = 0.01f; //safety

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this.gameObject);
            }
            else
            {
                Instance = this;
            }
        }

        // Separate deadlines let a perfect dodge outlast a sharper axe stop
        // without inheriting its much slower time scale for the whole dodge.
        readonly System.Collections.Generic.List<(double end,float scale)> holds = new(3);
        float restoreScale, appliedScale;
        public bool Holding => holds.Count > 0;

        public void DoHitstop(float duration, float timeScale = 0f)
        {
            if (!isActiveAndEnabled || duration <= 0 || Time.timeScale <= 0) return;
            if (Time.timeScale != appliedScale) holds.Clear();
            if (!Holding) restoreScale = Time.timeScale;
            float scale = Mathf.Max(timeScale, minTimeScale);
            double end = Time.unscaledTimeAsDouble + duration;
            for (int i = 0; i < holds.Count; i++)
            {
                if (holds[i].scale != scale) continue;
                holds[i] = (System.Math.Max(holds[i].end, end), scale);
                return;
            }
            holds.Add((end, scale));
            Time.timeScale = appliedScale = Mathf.Min(Time.timeScale, scale);
        }

        private void Update()
        {
            if (!Holding) return;
            if (Time.timeScale != appliedScale)
            {
                holds.Clear();
                return;
            }
            // Round to the nearest frame so a 34 ms cut at 30 Hz lasts one
            // frame. Update runs before the next input and impact checks.
            double now = Time.unscaledTimeAsDouble + .5 * Mathf.Min(Time.unscaledDeltaTime, 1f/30);
            float scale = restoreScale;
            for (int i = holds.Count - 1; i >= 0; i--)
            {
                if (holds[i].end <= now) holds.RemoveAt(i);
                else scale = Mathf.Min(scale, holds[i].scale);
            }
            if (scale != appliedScale) Time.timeScale = appliedScale = scale;
        }

        public void Release()
        {
            if (Holding && Time.timeScale == appliedScale) Time.timeScale = restoreScale;
            holds.Clear();
        }

        private void OnDisable() => Release();
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
