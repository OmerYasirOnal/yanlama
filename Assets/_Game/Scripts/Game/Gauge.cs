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

    /// Güç ve tork eğrisi.
    public class PowerGraph : VisualElement
    {
        Live l;
        public PowerGraph()
        {
            generateVisualContent += Draw;
            style.height = 150;
            style.marginTop = 6;
        }

        public void Set(Live v)
        {
            l = v;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext g)
        {
            if (l == null)
                return;
            var p = g.painter2D;
            float w = contentRect.width, h = contentRect.height - 20;
            var pk = l.Peak();
            float top = Mathf.Max(pk.hp, pk.nm) * 1.08f;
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

            for (int k = 1000; k <= l.redline; k += 1000)
                g.DrawText((k / 1000).ToString(), new Vector2((k - 800f) / (l.redline - 800f) * w - 4, h + 2), 15, new Color(1, 1, 1, .5f));
            for (int s = 0; s < 2; s++)
            {
                p.strokeColor = s == 0 ? new Color(.62f, .66f, .72f) : new Color(1, .42f, .17f);
                p.lineWidth = 3;
                p.BeginPath();
                for (int i = 0; i <= 60; i++)
                {
                    float r = Mathf.Lerp(800, l.redline, i / 60f), t = l.Torque(r) * (1 + l.BoostAt(r) * .8f), v = s == 0 ? t : t * r / 7022f;
                    var q = new Vector2(i / 60f * w, h - v / top * h);
                    if (i == 0)
                        p.MoveTo(q);
                    else
                        p.LineTo(q);
                }

                p.Stroke();
            }
        }
    }
}
