using UnityEngine;

namespace Yanlama
{
    /// Sürüş kameraları. Garaj kamerası GarajKamera.cs, ayna ve yansıma Yansima.cs içinde.
    public class Cams : MonoBehaviour
    {
        public Camera cam;
        public Transform garageSpot;
        public static readonly string[] Names = {"Takip", "Yakın takip", "Kaput", "Sürücü koltuğu", "Tampon"};
        public int mode;
        CarVisual vis;
        CarPhysics phys;
        bool garage;
        float yaw, pitch;
        float shake;
        Vector3 vel;
        float fov = 60, lat, lon, lookYaw, bakisHizi;
        /// Tampon kamerasının kaputa çıkma payı, 0-1.
        float kalkis;
        readonly KameraKolu kol = new();
        readonly GarajKamera garaj = new();
        readonly Yansima yansima = new();
        float dYaw;
        bool snap;
        float idle;
        /// Deneme betiği kamerayı kendisi yerleştirmek isterse (TestBetik).
        public System.Action<Camera> ozel;
        public bool Inside => !garage && mode == 3;
        public void Bind(CarVisual v, CarPhysics p)
        {
            vis = v;
            phys = p;
            mode = Game.I.data.cam;
            snap = true;
            yansima.Bind(transform, v);
        }

        public void Garage(bool on)
        {
            garage = on;
            snap = true;
            if (on)
                Focus(0);
            yansima.Restart();
        }

        public void Next()
        {
            mode = (mode + 1) % Names.Length;
            Game.I.data.cam = mode;
            snap = true;
            Game.I.Say(Names[mode]);
        }

        public void Shake(float a) => shake = Mathf.Min(.5f, Mathf.Max(shake, a));
        /// garajda bakılacak yer: 0 genel 1 ön 2 arka 3 teker 4 motor 5 iç
        public void Focus(int f) => garaj.Focus(f, vis);

        /// Sürücü başını dönüşe, yanlamada arabanın gerçekten gittiği yöne çevirir. Birkaç derecelik oynama
        /// ve düşük hız sayılmaz, çevirme de yumuşaktır: baş dönmesi yapmaz.
        float BakisYonu()
        {
            float kayma = Mathf.Abs(phys.driftAngle) < 90 ? phys.driftAngle : 0;
            kayma = Mathf.Sign(kayma) * Mathf.Max(0, Mathf.Abs(kayma) - 4);
            float direksiyon = Mathf.Abs(kayma) > 6 ? 0 : phys.steerDeg * .25f;
            float hizli = Mathf.InverseLerp(2, 6, phys.speed);
            return Mathf.Clamp(kayma * .75f * hizli + direksiyon, -36, 36);
        }

        void LateUpdate()
        {
            if (!vis || !phys)
                return;
            if (ozel != null)
            {
                ozel(cam);
                yansima.Tick(vis, false);
                return;
            }

            float dt = Time.deltaTime, udt = Time.unscaledDeltaTime;
            var t = vis.transform;
            var look = Keys.look;
            bool interior = false;
            garaj.Hood(vis, garage, udt);
            if (garage)
            {
                fov = garaj.Tick(cam, vis, look, udt, snap);
                snap = false;
                interior = garaj.Interior;
            }
            else
            {
                if (look.sqrMagnitude > .0001f)
                {
                    idle = 0;
                    yaw += look.x;
                    pitch = Mathf.Clamp(pitch - look.y, -30, 40);
                }
                else if ((idle += dt) > 1.2f)
                {
                    yaw = Mathf.LerpAngle(yaw, 0, 1 - Mathf.Exp(-dt * 3));
                    pitch = Mathf.Lerp(pitch, 0, 1 - Mathf.Exp(-dt * 3));
                }

                float sp = Mathf.Abs(phys.speed);
                lat = Mathf.Lerp(lat, phys.latG, 1 - Mathf.Exp(-dt * 6));
                lon = Mathf.Lerp(lon, phys.longG, 1 - Mathf.Exp(-dt * 6));
                float back = Keys.lookBack ? 180 : 0;
                shake = Mathf.MoveTowards(shake, 0, dt * 1.4f);
                var sh = shake * shake * 1.6f * new Vector3(Mathf.PerlinNoise(Time.time * 27, 0) - .5f, Mathf.PerlinNoise(0, Time.time * 31) - .5f, Mathf.PerlinNoise(Time.time * 23, 9) - .5f);
                float rumble = Mathf.Min(1, sp / 45) * .0025f;
                if (mode <= 1)
                {
                    float d = mode == 0 ? 5.3f : 4.1f, h = mode == 0 ? 1.62f : 1.28f;
                    var fwd = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
                    float target = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg + Mathf.Clamp(phys.driftAngle, -70, 70) * .62f;
                    if (phys.gear < 0 && phys.speed < -2)
                        target += 0;
                    dYaw = snap ? target : Mathf.LerpAngle(dYaw, target, 1 - Mathf.Exp(-dt * 5.2f));
                    var q = Quaternion.Euler(7 + pitch, dYaw + yaw + back, 0);
                    var piv = t.position + Vector3.up * h * .78f;
                    d += Mathf.Clamp(lon * .45f, -.35f, .6f) + sp * .008f;
                    var pos = kol.Yer(piv + Vector3.up * .35f, q, d, dt, snap);
                    cam.transform.SetPositionAndRotation(pos + sh, Quaternion.LookRotation(piv + q * Vector3.forward * 3 - pos) * Quaternion.Euler(0, 0, -lat * 1.2f));
                    fov = Mathf.Lerp(fov, 54 + Mathf.Min(22, sp * .55f), 1 - Mathf.Exp(-dt * 4));
                    snap = false;
                }
                else if (mode == 3)
                {
                    interior = true;
                    lookYaw = snap ? 0 : Mathf.SmoothDampAngle(lookYaw, BakisYonu(), ref bakisHizi, .28f, 110, Mathf.Max(dt, .0001f));
                    snap = false;
                    var off = new Vector3(-lat * .022f, -Mathf.Abs(lon) * .004f + (Mathf.PerlinNoise(Time.time * 19, 3) - .5f) * rumble, -lon * .028f);
                    cam.transform.SetPositionAndRotation(t.TransformPoint(vis.Eye + off) + sh * .4f, t.rotation * Quaternion.Euler(5.5f + pitch, lookYaw + yaw * 1.4f + back * .92f, -lat * .9f));
                    fov = Mathf.Lerp(fov, 70 + Mathf.Min(6, sp * .1f), 1 - Mathf.Exp(-dt * 5));
                }
                else
                {
                    Vector3 kaput = new(0, vis.roof - .19f, .62f), p = kaput;
                    if (mode == 4)
                    {
                        // burun duvara yaklaşınca tampon kamerası kaputa çıkar, yoksa duvarın içinde kalır
                        float burun = vis.length * .5f + .05f, uzak = .9f + sp * .12f;
                        float bos = KameraKolu.OnBosluk(t.TransformPoint(new Vector3(0, .6f, 0)), t.forward, burun, uzak);
                        float cik = Mathf.InverseLerp(uzak, .35f, bos);
                        kalkis = snap ? cik : Mathf.Lerp(kalkis, cik, 1 - Mathf.Exp(-dt * (cik > kalkis ? 14 : 3)));
                        p = Vector3.Lerp(new Vector3(0, .52f, burun), kaput, Mathf.SmoothStep(0, 1, kalkis));
                    }

                    snap = false;
                    if (back > 0)
                        p = new Vector3(0, vis.roof + .1f, -vis.length * .5f - .3f);
                    cam.transform.SetPositionAndRotation(t.TransformPoint(p) + sh * .6f + Vector3.up * (Mathf.PerlinNoise(Time.time * 21, 5) - .5f) * rumble * 2, t.rotation * Quaternion.Euler(3 + pitch, yaw + back, 0));
                    fov = Mathf.Lerp(fov, 66 + Mathf.Min(12, sp * .2f), 1 - Mathf.Exp(-dt * 4));
                }
            }

            cam.fieldOfView = fov;
            cam.nearClipPlane = interior ? .035f : .12f;
            yansima.Tick(vis, Inside);
        }
    }
}
