using UnityEngine;
using UnityEngine.InputSystem;

namespace Yanlama
{
    /// Klavye ve oyun kolu.
    public static class Keys
    {
        static float kThr, kBrk, kSt;
        public static bool lookBack;
        public static Vector2 look;
        public static float zoom;
        public static System.Action<CarPhysics, float> auto;
        public static void Read(Game g, float dt)
        {
            var k = Keyboard.current;
            var p = Gamepad.current;
            var m = Mouse.current;
            var c = g.phys;
            look = Vector2.zero;
            zoom = 0;
            lookBack = false;
            if (m != null)
            {
                if (m.rightButton.isPressed || (g.inGarage && m.leftButton.isPressed && !g.ui.PointerOver))
                    look += m.delta.ReadValue() * .14f;
                if (!g.ui.PointerOver)
                    zoom = Mathf.Clamp(m.scroll.ReadValue().y, -3, 3);
            }

            if (p != null)
            {
                look += p.rightStick.ReadValue() * dt * 130;
            }

            if (auto != null && !g.inGarage)
            {
                auto(c, dt);
                return;
            }

            bool D(Key q) => k != null && k[q].wasPressedThisFrame;
            bool H(Key q) => k != null && k[q].isPressed;
            bool P(UnityEngine.InputSystem.Controls.ButtonControl b) => b != null && b.wasPressedThisFrame;
            if (D(Key.Escape) || P(p?.startButton))
            {
                if (g.ui.HelpOpen)
                    g.ui.Help(false);
                else if (g.inGarage)
                {
                }
                else
                    g.Pause(!g.paused);
            }

            if (g.inGarage)
            {
                return;
            }

            if (D(Key.F1))
                g.ui.Help(!g.ui.HelpOpen);
            if (g.paused)
                return;
            float tT = H(Key.W) || H(Key.UpArrow) ? 1 : 0, tB = H(Key.S) || H(Key.DownArrow) ? 1 : 0, tS = (H(Key.D) || H(Key.RightArrow) ? 1 : 0) - (H(Key.A) || H(Key.LeftArrow) ? 1 : 0);
            kThr = Mathf.MoveTowards(kThr, tT, dt * (tT > 0 ? 5 : 9));
            kBrk = Mathf.MoveTowards(kBrk, tB, dt * (tB > 0 ? 4 : 10));
            float r = tS == 0 ? 4.6f : Mathf.Sign(tS) != Mathf.Sign(kSt) && kSt != 0 ? 7.5f : 2.9f;
            kSt = Mathf.MoveTowards(kSt, tS, dt * r);
            float th = kThr, br = kBrk, st = kSt, hb = H(Key.Space) ? 1 : 0, cl = H(Key.LeftShift) ? 1 : 0;
            if (p != null)
            {
                th = Mathf.Max(th, p.rightTrigger.ReadValue());
                br = Mathf.Max(br, p.leftTrigger.ReadValue());
                float x = p.leftStick.x.ReadValue();
                if (Mathf.Abs(x) > .06f)
                    st = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 1.35f);
                hb = Mathf.Max(hb, p.buttonSouth.isPressed ? 1 : 0);
                cl = Mathf.Max(cl, p.rightShoulder.isPressed ? 1 : 0);
                lookBack = p.leftShoulder.isPressed;
            }

            c.inThr = th;
            c.inBrk = br;
            c.inSteer = st;
            c.inHand = hb;
            c.inClutch = cl;
            lookBack |= H(Key.V);
            if (D(Key.E) || P(p?.buttonEast))
                c.Shift(1);
            if (D(Key.Q) || P(p?.buttonWest))
                c.Shift(-1);
            if (D(Key.C) || P(p?.buttonNorth))
                g.cams.Next();
            if (D(Key.R) || P(p?.selectButton))
                g.ResetCar();
            if (D(Key.I))
                c.StartEngine();
            if (D(Key.L) || P(p?.dpad.up))
                g.vis.lights = !g.vis.lights;
            if (D(Key.K) || P(p?.dpad.right))
                g.vis.highBeam = !g.vis.highBeam;
            if (D(Key.F) || P(p?.dpad.left))
                g.vis.hazard = !g.vis.hazard;
            if (D(Key.T) || P(p?.dpad.down))
            {
                g.SetTod((g.data.tod + 1) % 4);
                g.Say(g.env.presets[g.data.tod].title);
            }

            if (D(Key.Tab) || D(Key.G))
                g.ToGarage();
        }
    }
}
