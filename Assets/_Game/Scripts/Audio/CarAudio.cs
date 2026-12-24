using UnityEngine;

namespace Yanlama
{
    [RequireComponent(typeof(AudioSource))]
    public class CarAudio : MonoBehaviour
    {
        public CarPhysics phys;
        EngineSynth syn;
        public float volume = .8f;
        public bool inside;
        float lastShift;
        public void Init(CarPhysics p)
        {
            phys = p;
            syn = new EngineSynth(AudioSettings.outputSampleRate)
            {cyl = p.live.s.id == "lodos" ? 6 : 4};
            var a = GetComponent<AudioSource>();
            a.spatialBlend = 0;
            a.loop = true;
            a.playOnAwake = true;
            a.clip = AudioClip.Create("bos", 512, 1, AudioSettings.outputSampleRate, false);
            a.Play();
            p.onBlowOff += () => syn.Bov(Mathf.Clamp01(.35f + p.boost));
            p.onBackfire += () =>
            {
                syn.Pop();
            };
        }

        public void Impact(Vector3 p, Vector3 n, float dv) => syn?.Thud(Mathf.Clamp01(dv * .13f));
        void Update()
        {
            if (phys == null || phys.live == null || syn == null)
                return;
            var l = phys.live;
            syn.on = phys.engineOn;
            syn.rpm = phys.rpm;
            syn.load = phys.load;
            syn.cut = phys.limiterCut;
            syn.boost = phys.boost;
            syn.turbo = l.turbo;
            syn.exhaust = l.exhaust / 3f;
            syn.turboSize = Mathf.Clamp01(l.boostMax / 1.9f);
            syn.inside = inside ? .85f : 0;
            float s = 0, v = 0;
            foreach (var w in phys.W)
                if (w != null && w.ground && w.rough < .5f)
                {
                    s = Mathf.Max(s, Mathf.InverseLerp(4500, 32000, w.slipPower));
                    v = Mathf.Max(v, Mathf.Sqrt(w.spin * w.spin + w.vy * w.vy));
                }

            syn.squeal = s;
            syn.squealPitch = Mathf.Lerp(.85f, 1.25f, Mathf.InverseLerp(2, 18, v));
            float sp = Mathf.Abs(phys.speed);
            syn.wind = Mathf.Clamp01(sp * sp / 3000);
            syn.road = Mathf.Clamp01(sp / 40) * (1 + (phys.W[0]?.rough ?? 0) * 2);
            syn.whine = phys.gear < 0 || (phys.save != null && phys.save.up[Up.Gearbox] == 3) ? 1 : .12f;
        }

        void OnAudioFilterRead(float[] d, int ch)
        {
            if (syn == null || volume <= 0)
                return;
            syn.Render(d, ch);
            for (int i = 0; i < d.Length; i++)
                d[i] *= volume;
        }
    }
}
