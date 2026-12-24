using UnityEngine;
using UnityEngine.UIElements;

namespace Yanlama
{
    /// Devir saati (vektör çizim).
    public class Gauge : VisualElement
    {
        public float rpm, red = 6500, max = 8000, boost, bmax;
        public bool shift;
        public Gauge()
        {
            generateVisualContent += Draw;
            style.width = 330;
            style.height = 330;
            pickingMode = PickingMode.Ignore;
        }

        static Vector2 P(Vector2 c, float r, float a) => c + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * r;
        void Draw(MeshGenerationContext g)
        {
            var p = g.painter2D;
            var c = new Vector2(165, 165);
            const float A0 = 135, SW = 236;
            float F(float v) => A0 + SW * Mathf.Clamp01(v / max);
            p.fillColor = new Color(.04f, .045f, .05f, .62f);
            p.BeginPath();
            p.Arc(c, 158, 0, 360);
            p.Fill();
            void Arc(float r, float w, Color col, float a, float b)
            {
                if (b - a < .2f)
                    return;
                p.strokeColor = col;
                p.lineWidth = w;
                p.lineCap = LineCap.Butt;
                p.BeginPath();
                p.Arc(c, r, a, b);
                p.Stroke();
            }

            Arc(143, 10, new Color(1, 1, 1, .13f), A0, F(red));
            Arc(143, 10, new Color(.95f, .12f, .08f, .55f), F(red), A0 + SW);
            var hot = rpm > red * .93f;
            Arc(143, 10, hot ? new Color(1, .16f, .1f) : new Color(1, .42f, .17f), A0, F(Mathf.Min(rpm, max)));
            p.lineCap = LineCap.Butt;
            for (int k = 0; k <= max / 1000; k++)
            {
                float a = F(k * 1000);
                p.strokeColor = k * 1000 >= red ? new Color(1, .3f, .25f) : new Color(1, 1, 1, .85f);
                p.lineWidth = 3;
                p.BeginPath();
                p.MoveTo(P(c, 133, a));
                p.LineTo(P(c, 120, a));
                p.Stroke();
                g.DrawText(k.ToString(), P(c, 104, a) - new Vector2(5, 13), 20, new Color(1, 1, 1, .8f));
                if (k < max / 1000)
                {
                    a = F(k * 1000 + 500);
                    p.lineWidth = 1.5f;
                    p.strokeColor = new Color(1, 1, 1, .4f);
                    p.BeginPath();
                    p.MoveTo(P(c, 133, a));
                    p.LineTo(P(c, 126, a));
                    p.Stroke();
                }
            }

            float n = F(Mathf.Min(rpm, max));
            p.strokeColor = new Color(1, .95f, .9f);
            p.lineWidth = 4;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(P(c, 74, n));
            p.LineTo(P(c, 136, n));
            p.Stroke();
            if (bmax > 0)
            {
                Arc(66, 5, new Color(1, 1, 1, .14f), 150, 390);
                Arc(66, 5, new Color(.35f, .78f, 1f), 150, 150 + 240 * Mathf.Clamp01(boost / bmax));
            }
        }
    }

    /// Güç ve tork eğrisi. Karşılaştırma verilirse eski hâl ince ve soluk çizilir.
    public class PowerGraph : VisualElement
    {
        const float Alt = 28;
        static readonly Color Guc = new(1, .42f, .17f), Tork = new(.62f, .66f, .72f);
        Live simdi, once;

        public PowerGraph()
        {
            generateVisualContent += Draw;
            style.height = 150;
            style.marginTop = 10;
        }

        public void Set(Live v, Live eski = null)
        {
            simdi = v;
            once = eski;
            MarkDirtyRepaint();
        }

        static float Tepe(Live l)
        {
            var pk = l.Peak();
            return Mathf.Max(pk.hp, pk.nm);
        }

        void Draw(MeshGenerationContext g)
        {
            if (simdi == null)
                return;
            var p = g.painter2D;
            float w = contentRect.width, h = contentRect.height - Alt;
            float tepe = Tepe(simdi), son = simdi.redline;
            if (once != null)
            {
                tepe = Mathf.Max(tepe, Tepe(once));
                son = Mathf.Max(son, once.redline);
            }

            tepe *= 1.08f;
            p.lineWidth = 1;
            p.strokeColor = new Color(1, 1, 1, .10f);
            for (int i = 0; i <= 4; i++)
            {
                float y = h * i / 4;
                p.BeginPath();
                p.MoveTo(new Vector2(0, y));
                p.LineTo(new Vector2(w, y));
                p.Stroke();
            }

            for (int k = 1000; k <= son; k += 1000)
                g.DrawText((k / 1000).ToString(), new Vector2((k - 800f) / (son - 800f) * w - 4, h + 2), 16, new Color(1, 1, 1, .55f));

            if (once != null)
            {
                Egri(p, once, false, w, h, tepe, son, 2, .35f);
                Egri(p, once, true, w, h, tepe, son, 2, .35f);
            }

            Egri(p, simdi, false, w, h, tepe, son, 3, 1);
            Egri(p, simdi, true, w, h, tepe, son, 3, 1);
        }

        static void Egri(Painter2D p, Live l, bool guc, float w, float h, float tepe, float son, float kalin, float opak)
        {
            var renk = guc ? Guc : Tork;
            renk.a = opak;
            p.strokeColor = renk;
            p.lineWidth = kalin;
            p.BeginPath();
            for (int i = 0; i <= 60; i++)
            {
                float r = Mathf.Lerp(800, l.redline, i / 60f);
                float t = l.Torque(r) * (1 + l.BoostAt(r) * .8f);
                float v = guc ? t * r / 7022f : t;
                var q = new Vector2((r - 800) / (son - 800) * w, h - v / tepe * h);
                if (i == 0)
                    p.MoveTo(q);
                else
                    p.LineTo(q);
            }

            p.Stroke();
        }
    }
}
