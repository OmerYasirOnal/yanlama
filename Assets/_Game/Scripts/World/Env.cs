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
            public Cubemap sky;
            public float skyLux, sunLux, sunEl, sunAz, skyAz, evMin, evMax, evComp, fogDist, night;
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
                s.hdriSky.Override(p.sky);
                s.skyIntensityMode.Override(SkyIntensityMode.Lux);
                s.desiredLuxValue.Override(p.skyLux);
                s.rotation.Override(p.skyAz);
            }

            if (v.TryGet(out Exposure e))
            {
                e.limitMin.Override(p.evMin);
                e.limitMax.Override(p.evMax);
                e.compensation.Override(p.evComp);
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
            foreach (var l in lamps)
                if (l)
                    l.enabled = p.night > 0;
            Glow(lampGlass, new Color(1, .80f, .55f), p.night * 9000);
            Glow(windows, Color.white, p.night * 130);
            Glow(shops, Color.white, p.night * 420);
            Glow(signs, Color.white, p.night * 170);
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

        void Update()
        { // uzaktaki lambaları kapat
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
