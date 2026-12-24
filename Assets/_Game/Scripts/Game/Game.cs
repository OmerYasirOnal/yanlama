using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Yanlama
{
    [Serializable]
    public class SaveData
    {
        public int money = Ekonomi.IlkPara;
        public string car = "atmaca";
        public List<CarSave> cars = new();
        public List<string> own = new();
        public Realism real = Realism.Preset(1);
        public int tod = 1, quality = 1;
        public float volume = .8f;
        public int cam;
        public bool mirror = true, kmh = true;
        public int best;
        public float totalKm;
        public int totalDrift;
        public bool seenHelp;
    }

    /// Oyunun akışı: garaj, sürüş, para, yanlama puanı, kayıt.
    public class Game : MonoBehaviour
    {
        public static Game I;
        public SaveData data;
        public Env env;
        public Transform spawn, lot, garageSpot;
        public GameObject garage;
        public CarPhysics phys;
        public CarVisual vis;
        public CarDamage dmg;
        public CarFx fx;
        public CarAudio aud;
        public Cams cams;
        public Hud ui;
        public bool inGarage = true, paused;
        Transform holder;
        public CarSave Car => data.cars.Find(c => c.id == data.car);
        public float drift, combo = 1, comboT, lastBank, bankT;
        public readonly Zincir zincir = new();
        public int lastMoney;
        public string toast;
        public float toastT;
        float distAcc, saveT;
        static string PathS => Path.Combine(Application.persistentDataPath, "kayit.json");
        public static bool Test;
        Vector3 lastPos;
        void Awake()
        {
            I = this;
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 1;
            Time.fixedDeltaTime = .005f;
            Time.maximumDeltaTime = .05f;
            Physics.defaultSolverIterations = 8;
            Physics.IgnoreLayerCollision(9, 9, true);
            Load();
            Quality(data.quality);
        }

        void Start()
        {
            AudioListener.volume = Test ? 0 : 1;
            Spawn();
            ToGarage();
        }

        void Load()
        {
            try
            {
                if (!Test && File.Exists(PathS))
                    data = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathS));
            }
            catch (Exception e)
            {
                Debug.LogWarning("kayıt okunamadı: " + e.Message);
            }

            data ??= new SaveData();
            foreach (var s in CarSpec.All)
            {
                var c = data.cars.Find(q => q.id == s.id);
                if (c == null)
                    data.cars.Add(CarSave.New(s));
                else
                {
                    if (c.tune == null || c.tune.Length != Tn.N)
                        c.tune = CarSave.New(s).tune;
                    if (c.up.Length != Up.N)
                        Array.Resize(ref c.up, Up.N);
                    if (c.dmg == null || c.dmg.Length != 4)
                        c.dmg = new float[4];
                    c.hits ??= new();
                }
            }
        }

        public void Save()
        {
            if (Test)
                return;
            try
            {
                File.WriteAllText(PathS + ".yeni", JsonUtility.ToJson(data));
                if (File.Exists(PathS))
                    File.Replace(PathS + ".yeni", PathS, null);
                else
                    File.Move(PathS + ".yeni", PathS);
            }
            catch (Exception e)
            {
                Debug.LogWarning("kayıt yazılamadı: " + e.Message);
            }
        }

        void OnApplicationQuit() => Save();
        void OnApplicationFocus(bool f)
        {
            if (!f && data != null)
                Save();
        }

        public void Quality(int q)
        {
            data.quality = q;
            QualitySettings.SetQualityLevel(Mathf.Clamp(2 - q, 0, 2), true);
            QualitySettings.vSyncCount = 1;
            Render.Apply(q);
        }

        public void Spawn()
        {
            if (holder)
                Destroy(holder.gameObject);
            holder = new GameObject("Oyuncu").transform;
            var c = Car;
            var s = CarSpec.Get(c.id);
            var g = Instantiate(Resources.Load<GameObject>("Cars/" + s.id), holder);
            g.name = s.id;
            vis = g.GetComponent<CarVisual>();
            phys = g.GetComponent<CarPhysics>();
            vis.Apply(s, c);
            phys.Setup(s, c, data.real, vis.meta.axF, vis.meta.axR, vis.meta.tyreR, vis.meta.track);
            dmg = g.AddComponent<CarDamage>();
            dmg.Bind(vis, phys, c);
            fx = g.AddComponent<CarFx>();
            fx.Init(phys, vis);
            var ag = new GameObject("ses");
            ag.transform.SetParent(g.transform, false);
            ag.AddComponent<AudioSource>();
            aud = ag.AddComponent<CarAudio>();
            aud.volume = data.volume;
            aud.Init(phys);
            dmg.onImpact += fx.Impact;
            dmg.onImpact += aud.Impact;
            dmg.onImpact += (p, n, dv) =>
            {
                cams.Shake(dv * .05f);
                if (dv > 2.2f && drift > 0)
                {
                    drift = 0;
                    combo = 1;
                    comboT = 0;
                    zincir.Bitir();
                    Say("Çarptın, yanlama yandı");
                }
            };
            dmg.onGlass += fx.Glass;
            phys.onStall += () => Say("Motor stop etti: I ile çalıştır");
            cams.Bind(vis, phys);
            PlaceInGarage();
        }

        public void Refresh()
        {
            vis.Apply(CarSpec.Get(Car.id), Car);
            phys.Setup(CarSpec.Get(Car.id), Car, data.real, vis.meta.axF, vis.meta.axR, vis.meta.tyreR, vis.meta.track);
            Save();
        }

        void PlaceInGarage()
        {
            if (!inGarage)
                return;
            phys.rb.isKinematic = false;
            phys.Teleport(garageSpot.position + Vector3.up * .02f, garageSpot.rotation);
            phys.inThr = phys.inBrk = phys.inSteer = 0;
            phys.inHand = 1;
        }

        public void ToGarage()
        {
            Bank();
            inGarage = true;
            paused = false;
            Time.timeScale = 1;
            garage.SetActive(true);
            env.city.SetActive(false);
            env.Garage(true);
            PlaceInGarage();
            phys.engineOn = false;
            phys.we = 0;
            vis.lights = false;
            cams.Garage(true);
            fx.Clear();
            ui.Mode();
            Save();
        }

        public void ToCity(bool pist = false)
        {
            inGarage = false;
            env.city.SetActive(true);
            garage.SetActive(false);
            env.Garage(false);
            env.Set(data.tod);
            vis.lights = env.Night || data.tod == 2;
            phys.engineOn = true;
            Place(pist ? lot : spawn);
            phys.inHand = 0;
            cams.Garage(false);
            foreach (var p in FindObjectsByType<Prop>(FindObjectsSortMode.None))
                p.ResetProp();
            ui.Mode();
            if (!data.seenHelp)
            {
                data.seenHelp = true;
                ui.Help(true);
            }
        }

        void Place(Transform t)
        {
            phys.Teleport(t.position + Vector3.up * .15f, t.rotation);
            lastPos = t.position;
        }

        public void SetTod(int k)
        {
            data.tod = k;
            if (!inGarage)
            {
                env.Set(k);
                vis.lights = env.Night || k == 2;
            }
        }

        public void Pause(bool p)
        {
            paused = p;
            Time.timeScale = p ? 0 : 1;
            AudioListener.pause = p || Test;
            ui.Mode();
        }

        public void Say(string s)
        {
            toast = s;
            toastT = 3;
        }

        public bool Buy(int cost, string what)
        {
            if (data.money < cost)
            {
                Say($"{what} için {(cost - data.money).ToString("N0", new System.Globalization.CultureInfo("tr-TR"))} ₺ daha lazım");
                return false;
            }

            data.money -= cost;
            return true;
        }

        public bool Owns(string k) => data.own.Contains(Car.id + ":" + k);
        public void Own(string k) => data.own.Add(Car.id + ":" + k);
        void Bank()
        {
            if (drift < 1)
            {
                drift = 0;
                combo = 1;
                zincir.Bitir();
                return;
            }

            int s = Mathf.RoundToInt(drift * combo);
            int m = Ekonomi.Para(s);
            data.money += m;
            data.totalDrift += s;
            if (s > Car.bestDrift)
            {
                Car.bestDrift = s;
                if (s > data.best)
                    data.best = s;
            }

            lastBank = s;
            lastMoney = m;
            bankT = 2.6f;
            drift = 0;
            combo = 1;
            zincir.Bitir();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            toastT -= Time.unscaledDeltaTime;
            bankT -= dt;
            Keys.Read(this, dt);
            vis.Tick(dt);
            aud.inside = cams.Inside;
            if (inGarage || paused)
                return;
            // sp gövdenin gerçek hızı: derin yanlamada ileri hız küçülür, puan bu yüzden düşmesin
            float sp = phys.rb.linearVelocity.magnitude, a = Mathf.Abs(phys.driftAngle);
            var pos = phys.transform.position;
            float d = Vector3.Distance(pos, lastPos);
            lastPos = pos;
            if (d < 5)
            {
                Car.odo += d;
                data.totalKm += d / 1000;
                distAcc += d;
                if (distAcc > 100)
                {
                    distAcc -= 100;
                    data.money += Ekonomi.YuzMetre;
                }
            }

            bool on = Ekonomi.Yanliyor(a, sp) && phys.Grounded >= 3 && phys.gear > 0;
            if (on)
            {
                drift += zincir.Kay(dt, phys.driftAngle, sp);
                combo = zincir.carpan;
                comboT = Ekonomi.ZincirSuresi;
            }
            else
            {
                zincir.Dinlen(dt);
                if (drift > 0 && (comboT -= dt) < 0)
                    Bank();
            }

            if (pos.y < -40 || (phys.transform.up.y < .2f && sp < .6f && (flip += dt) > 2.5f))
            {
                flip = 0;
                ResetCar();
            }
            else if (phys.transform.up.y > .2f)
                flip = 0;
            if ((saveT += dt) > 20)
            {
                saveT = 0;
                Save();
            }
        }

        float flip;
        public void ResetCar()
        {
            var p = phys.transform.position;
            var f = Vector3.ProjectOnPlane(phys.transform.forward, Vector3.up).normalized;
            if (f == Vector3.zero)
                f = Vector3.forward;
            if (p.y < -40)
            {
                Place(spawn);
                return;
            }

            if (Physics.Raycast(p + Vector3.up * 6, Vector3.down, out var h, 30, 1))
                p = h.point;
            phys.Teleport(p + Vector3.up * .35f, Quaternion.LookRotation(f));
        }
    }
}
