using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Yanlama
{
    /// Günün saati: güneş, gökyüzü, sis, pozlama, sokak lambaları, pencere ışıkları.
    public class Env : MonoBehaviour
    {
        [Serializable]
        public class Preset
        {
            public string title;
            /// Gökyüzü resminin adı (Resources/Gok)
            public string sky;
            public float skyLux, sunLux, sunEl, sunAz, skyAz, evMin, evMax, evComp, evStart, fogDist, night;
            /// Renk sıcaklığı ve yeşil/mor dengesi (beyaz dengesi, -100..100)
            public float warm, tint;
            public Color sun, fog;
        }

        public Preset[] presets;
        public Light sun;
        public Volume volume;
        public Light[] lamps;
        public Material lampGlass, windows, shops, signs;
        public Volume garage;
        public GameObject city;
        public static Env I;
        public int Current { get; private set; } = -1;
        public bool Night => Current >= 0 && presets[Current].night > .5f;
        Transform cam;
        float tick;
        void Awake()
        {
            I = this;
        }

        public void Set(int k)
        {
            k = Mathf.Clamp(k, 0, presets.Length - 1);
            Current = k;
            var p = presets[k];
            var v = Application.isPlaying ? volume.profile : volume.sharedProfile;
            if (v.TryGet(out HDRISky s))
            {
                var g = Resources.Load<Gok>("Gok/" + p.sky);
                if (gok && gok != g)
                    eskiGok = gok;
                gok = g;
                s.hdriSky.Override(g.kup);
                s.skyIntensityMode.Override(SkyIntensityMode.Lux);
                s.desiredLuxValue.Override(p.skyLux);
                s.rotation.Override(p.skyAz);
            }

            if (v.TryGet(out Exposure e))
            {
                e.limitMin.Override(p.evMin);
                e.limitMax.Override(p.evMax);
                e.compensation.Override(p.evComp);
                if (Application.isPlaying)
                { // göz yeni ışığa yavaşça alışmasın: ilk kareler sabit pozlama, sonra ölçülen değere anında geçiş
                    // gökyüzünün ortam ışığı birkaç kare geriden gelir: o sürede eski ile yeninin koyu olanı kullanılır
                    e.fixedExposure.Override(Mathf.Max(p.evStart, evOld));
                    evOld = p.evStart;
                    e.mode.Override(ExposureMode.Fixed);
                    e.adaptationMode.Override(AdaptationMode.Fixed);
                    settle = 16;
                }
            }

            if (v.TryGet(out WhiteBalance w))
            {
                w.temperature.Override(p.warm);
                w.tint.Override(p.tint);
            }

            if (v.TryGet(out Fog f))
            {
                f.meanFreePath.Override(p.fogDist);
                f.tint.Override(p.fog);
            }

            sun.transform.rotation = Quaternion.Euler(p.sunEl, p.sunAz, 0);
            sun.color = p.sun;
            sun.useColorTemperature = false;
            sun.intensity = p.sunLux;
            sun.enabled = p.sunLux > 0;
            // Ay ışığının gölgesi seçilmiyor ama gece 2 ms'den fazla tutuyordu
            sun.shadows = p.night > .5f ? LightShadows.None : LightShadows.Soft;
            foreach (var l in lamps)
                if (l)
                    l.enabled = p.night > 0;
            Glow(lampGlass, new Color(1, .80f, .55f), p.night * 9000);
            Glow(windows, Color.white, p.night * 130);
            Glow(shops, Color.white, p.night * 42);
            Render.Sis(this);
            Glow(signs, Color.white, p.night * 75);
        }

        public void Garage(bool on)
        {
            inGarage = on;
            if (garage)
                garage.gameObject.SetActive(on);
            if (on)
            {
                sun.enabled = false;
                foreach (var l in lamps)
                    if (l)
                        l.enabled = false;
                Current = -1;
            }
        }

        bool inGarage;
        static void Glow(Material m, Color c, float nits)
        {
            if (m)
                m.SetColor("_EmissiveColor", c.linear * nits);
        }

        int settle;
        float evOld;
        Gok gok, eskiGok;

        /// Önceki saatin gökyüzünü bellekten atar
        void GokBirak()
        {
            if (!eskiGok || eskiGok == gok)
                return;
            Resources.UnloadAsset(eskiGok.kup);
            Resources.UnloadAsset(eskiGok);
            eskiGok = null;
        }

        void Settle()
        {
            if (settle <= 0 || !volume.profile.TryGet(out Exposure e))
                return;
            settle--;
            if (settle == 11)
                e.fixedExposure.Override(evOld);
            if (settle == 9)
                e.mode.Override(ExposureMode.AutomaticHistogram);
            if (settle == 0)
            {
                e.adaptationMode.Override(AdaptationMode.Progressive);
                GokBirak();
            }
        }

        void Update()
        {
            Settle();
            // uzaktaki lambaları kapat
            if (inGarage || (tick -= Time.deltaTime) > 0 || Current < 0 || presets[Current].night <= 0)
                return;
            tick = .3f;
            if (!cam)
            {
                if (!Camera.main)
                    return;
                cam = Camera.main.transform;
            }

            foreach (var l in lamps)
                l.enabled = (l.transform.position - cam.position).sqrMagnitude < 130 * 130;
        }
    }
}
