using UnityEngine;
using UnityEngine.UIElements;

namespace Yanlama
{
    /// Hazır kayıtları Unity'nin kendi ses kaynaklarıyla çalar. Dosya adları SesListesi, motor hesabı MotorKarisimi içinde.
    [RequireComponent(typeof(AudioSource))]
    public class CarAudio : MonoBehaviour
    {
        public CarPhysics phys;
        public float volume = .8f;
        public bool inside;

        SesListesi.Katman[] katman;
        AudioSource[] motor;
        float[] perde, guc;
        AudioLowPassFilter motorSuzgec, yerSuzgec;
        AudioSource lastik, yol, ruzgar, sokak, arayuz;
        readonly AudioSource[] tek = new AudioSource[4];
        AudioClip gunduz, gece, tik, onay, mars;
        AudioClip[] bosaltma, patlama, hafif, sert, cam;
        VisualElement ekran;

        int siradaki;
        float calisma, yuk, kayma, sonCarpma, sonCam;
        bool calisiyordu;
        int para;

        public void Init(CarPhysics p)
        {
            phys = p;
            katman = SesListesi.Motor(p.live.s.id);
            motor = new AudioSource[katman.Length];
            perde = new float[katman.Length];
            guc = new float[katman.Length];

            var m = Cocuk("motor");
            for (int i = 0; i < katman.Length; i++)
                motor[i] = Dongu(m, SesListesi.Yukle(katman[i].dosya));
            motorSuzgec = m.AddComponent<AudioLowPassFilter>();

            var y = Cocuk("yer");
            lastik = Dongu(y, SesListesi.Yukle(SesListesi.Lastik));
            yol = Dongu(y, SesListesi.Yukle(SesListesi.Yol));
            yerSuzgec = y.AddComponent<AudioLowPassFilter>();

            var h = Cocuk("hava");
            ruzgar = Dongu(h, SesListesi.Yukle(SesListesi.Ruzgar));
            gunduz = SesListesi.Yukle(SesListesi.SokakGunduz);
            gece = SesListesi.Yukle(SesListesi.SokakGece);
            sokak = Dongu(h, gunduz);

            tek[0] = GetComponent<AudioSource>();
            for (int i = 1; i < tek.Length; i++)
                tek[i] = gameObject.AddComponent<AudioSource>();
            foreach (var t in tek)
                Kur(t);

            mars = SesListesi.Yukle(SesListesi.Mars);
            tik = SesListesi.Yukle(SesListesi.Tik);
            onay = SesListesi.Yukle(SesListesi.Onay);
            bosaltma = Takim(SesListesi.Bosaltma);
            patlama = Takim(SesListesi.Patlama);
            hafif = Takim(SesListesi.CarpmaHafif);
            sert = Takim(SesListesi.CarpmaSert);
            cam = Takim(SesListesi.Cam);

            p.onBlowOff += () => Cal(bosaltma, Disardan(Mathf.Lerp(.25f, .6f, p.boost)));
            p.onBackfire += () => Cal(patlama, Disardan(.3f + .15f * p.live.exhaust));
            var hasar = GetComponentInParent<CarDamage>();
            if (hasar)
                hasar.onGlass += _ => Cam();

            ArayuzKur();
        }

        void OnDestroy() => ekran?.UnregisterCallback<ClickEvent>(Tikla, TrickleDown.TrickleDown);

        public void Impact(Vector3 p, Vector3 n, float dv)
        {
            if (hafif == null || dv < .4f || Time.time - sonCarpma < .12f)
                return;
            sonCarpma = Time.time;
            if (dv > 3)
                Cal(sert, Mathf.Clamp(dv * .11f, .4f, 1));
            else
                Cal(hafif, Mathf.Clamp(dv * .25f, .15f, .7f));
        }

        void Cam()
        {
            if (Time.time - sonCam < .15f)
                return;
            sonCam = Time.time;
            Cal(cam, .6f);
        }

        void Update()
        {
            if (phys == null || phys.live == null || motor == null)
                return;
            float dt = Time.deltaTime;
            var g = Game.I;
            Motor(dt, g && g.inGarage);
            Yer(dt);
            Hava(dt, g);
            if (g)
            {
                if (g.inGarage && g.data.money < para)
                    arayuz.PlayOneShot(onay, .5f * volume);
                para = g.data.money;
            }
        }

        void Motor(float dt, bool garajda)
        {
            bool calisir = phys.engineOn && !garajda;
            if (calisir && !calisiyordu)
                Cal(mars, Disardan(.5f));
            calisiyordu = calisir;
            calisma = Mathf.MoveTowards(calisma, calisir ? 1 : 0, dt / (calisir ? .7f : .25f));
            yuk = Mathf.MoveTowards(yuk, phys.load, dt * 9);

            var l = phys.live;
            float oran = phys.rpm / l.redline;
            float s = calisma * volume * MotorKarisimi.Seviye(oran, yuk, l.exhaust, phys.limiterCut, inside);
            MotorKarisimi.Katmanlar(katman, phys.rpm, perde, guc);
            for (int i = 0; i < motor.Length; i++)
            {
                motor[i].pitch = perde[i];
                motor[i].volume = guc[i] * s;
            }

            motorSuzgec.cutoffFrequency = MotorKarisimi.Suzgec(oran, yuk, l.exhaust, inside);
        }

        void Yer(float dt)
        {
            float k = 0, v = 0, bozuk = 0;
            foreach (var w in phys.W)
            {
                if (w == null || !w.ground)
                    continue;
                bozuk = Mathf.Max(bozuk, w.rough);
                if (w.rough >= .5f)
                    continue;
                k = Mathf.Max(k, Mathf.InverseLerp(4500, 32000, w.slipPower));
                v = Mathf.Max(v, Mathf.Sqrt(w.spin * w.spin + w.vy * w.vy));
            }

            kayma = Mathf.MoveTowards(kayma, k, dt * 6);
            float hiz = Mathf.Abs(phys.speed);
            float ic = inside ? .56f : 1;
            lastik.volume = .42f * Mathf.Sqrt(kayma) * ic * volume;
            lastik.pitch = Mathf.Lerp(.85f, 1.2f, Mathf.InverseLerp(2, 18, v));
            yol.volume = .3f * Mathf.Clamp01(hiz / 35) * (1 + bozuk) * ic * volume;
            yol.pitch = Mathf.Lerp(.75f, 1.25f, hiz / 40);
            yerSuzgec.cutoffFrequency = inside ? 1500 : 9000;
        }

        void Hava(float dt, Game g)
        {
            float hiz = Mathf.Abs(phys.speed);
            ruzgar.volume = .4f * Mathf.Clamp01(hiz * hiz / 2500) * (inside ? .6f : 1) * volume;
            ruzgar.pitch = Mathf.Lerp(.8f, 1.3f, hiz / 50);

            bool sehirde = g && !g.inGarage;
            var istenen = g && g.data.tod == 3 ? gece : gunduz;
            float hedef = sehirde && sokak.clip == istenen ? .09f * (inside ? .4f : 1) * volume : 0;
            sokak.volume = Mathf.MoveTowards(sokak.volume, hedef, dt * .15f);
            if (sokak.clip != istenen && sokak.volume <= 0)
            {
                sokak.clip = istenen;
                sokak.Play();
            }
        }

        float Disardan(float s) => inside ? s * .5f : s;

        void Cal(AudioClip[] takim, float s) => Cal(takim[Random.Range(0, takim.Length)], s);

        void Cal(AudioClip c, float s)
        {
            if (!c)
                return;
            var k = tek[siradaki];
            siradaki = (siradaki + 1) % tek.Length;
            k.pitch = Random.Range(.92f, 1.08f);
            k.PlayOneShot(c, s * volume);
        }

        /// Arayüz sesi mola menüsünde de duyulsun diye duraklamadan etkilenmez. Denemede ses düzeyi zaten sıfırdır.
        void ArayuzKur()
        {
            arayuz = Cocuk("arayuz").AddComponent<AudioSource>();
            Kur(arayuz);
            arayuz.ignoreListenerPause = !Game.Test;
            var g = Game.I;
            if (!g || !g.ui)
                return;
            para = g.data.money;
            var belge = g.ui.GetComponent<UIDocument>();
            ekran = belge ? belge.rootVisualElement : null;
            ekran?.RegisterCallback<ClickEvent>(Tikla, TrickleDown.TrickleDown);
        }

        void Tikla(ClickEvent e)
        {
            if (e.target is VisualElement v && (v is Button || v.GetFirstAncestorOfType<Button>() != null))
                arayuz.PlayOneShot(tik, .5f * volume);
        }

        static AudioClip[] Takim(string[] adlar) => System.Array.ConvertAll(adlar, SesListesi.Yukle);

        GameObject Cocuk(string ad)
        {
            var c = new GameObject("ses_" + ad);
            c.transform.SetParent(transform, false);
            return c;
        }

        static void Kur(AudioSource a)
        {
            a.playOnAwake = false;
            a.spatialBlend = 0;
            a.dopplerLevel = 0;
        }

        static AudioSource Dongu(GameObject g, AudioClip c)
        {
            var a = g.AddComponent<AudioSource>();
            Kur(a);
            a.clip = c;
            a.loop = true;
            a.volume = 0;
            a.Play();
            return a;
        }
    }
}
