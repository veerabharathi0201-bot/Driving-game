// CockpitUI.cs
// Builds the whole touch screen from code when the game starts:
//   top centre   speedometer, tachometer, gear and warning lights
//   top right    ENGINE, P (handbrake), indicators, HORN
//   bottom left  steering wheel
//   bottom right gear lever (H-pattern) and the CLUTCH, BRAKE, GAS pedals
//   messages     short instructor tips and warnings (stall, grind ...)

using DrivingTrainer.Controls;
using DrivingTrainer.Vehicle;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DrivingTrainer.Hud
{
    [RequireComponent(typeof(CarController))]
    public class CockpitUI : MonoBehaviour
    {
        static readonly Color Panel = new Color(0.06f, 0.07f, 0.09f, 0.70f);
        static readonly Color Green = new Color(0.18f, 0.80f, 0.44f, 0.95f);
        static readonly Color Red = new Color(0.90f, 0.22f, 0.18f, 0.95f);
        static readonly Color Amber = new Color(1.00f, 0.62f, 0.10f, 0.95f);
        static readonly Color Dim = new Color(1f, 1f, 1f, 0.18f);
        static readonly Color Paper = new Color(0.95f, 0.96f, 0.97f, 1f);

        CarController car;
        DriverInput input;

        RectTransform speedNeedle, rpmNeedle;
        Text gearText, speedText, rpmText, tipText, toastText;
        Image engLamp, parkLamp, leftLamp, rightLamp, toastBg;
        TapButton engineBtn, parkBtn, leftBtn, rightBtn, hornBtn;
        float toastUntil;
        int stalls, grinds;
        Text statsText;

        void Awake()
        {
            car = GetComponent<CarController>();
            input = GetComponent<DriverInput>();
            BuildScreen();
        }

        void Start()
        {
            car.Stalled += () => { stalls++; Toast("Stalled! Press the clutch fully down, then tap ENGINE.", Red, 3.5f); };
            car.GearGrind += g => { grinds++; Toast("Grrr! Press the clutch all the way down before changing gear.", Red, 3f); };
            car.Message += m => Toast(m, Amber, 3f);
        }

        // ==================================================================

        void BuildScreen()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            var canvasGo = new GameObject("CockpitCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 740f);
            scaler.matchWidthOrHeight = 1f;   // size by screen height: same control size on any phone width
            var root = canvasGo.transform;

            BuildDashboard(root);
            BuildButtons(root);
            BuildWheel(root);
            BuildPedals(root);
            BuildGearLever(root);
            BuildMessages(root);
        }

        // ---- Dashboard (top centre) ----
        void BuildDashboard(Transform root)
        {
            var top = new Vector2(0.5f, 1f);
            var panel = UiKit.Img("Dashboard", root, top, new Vector2(0f, -92f), new Vector2(470f, 170f), UiKit.Rounded, Panel);
            var p = panel.transform;
            var c = new Vector2(0.5f, 0.5f);

            rpmNeedle = Dial(p, new Vector2(-150f, 0f), 72f, 7, i => i.ToString(), 6, "x1000 rpm");
            speedNeedle = Dial(p, new Vector2(150f, 0f), 72f, 8, i => (i * 20).ToString(), 99, "km/h");

            gearText = UiKit.Label("Gear", p, c, new Vector2(0f, 12f), new Vector2(110f, 70f), "N", 60, Paper);
            speedText = UiKit.Label("Speed", p, c, new Vector2(150f, -38f), new Vector2(90f, 30f), "0", 24, Paper);
            rpmText = UiKit.Label("Rpm", p, c, new Vector2(-150f, -38f), new Vector2(90f, 30f), "0", 20, Paper);

            engLamp = Lamp(p, "ENG", new Vector2(-38f, -52f));
            parkLamp = Lamp(p, "(P)", new Vector2(38f, -52f));
            leftLamp = Lamp(p, "◄", new Vector2(-38f, 64f));
            rightLamp = Lamp(p, "►", new Vector2(38f, 64f));

            statsText = UiKit.Label("Stats", root, top, new Vector2(0f, -190f), new Vector2(470f, 24f), "", 18,
                                    new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter, FontStyle.Normal);
        }

        RectTransform Dial(Transform parent, Vector2 pos, float radius, int steps, System.Func<int, string> label, int redFrom, string unit)
        {
            var c = new Vector2(0.5f, 0.5f);
            var face = UiKit.Img("Dial", parent, c, pos, new Vector2(radius * 2f, radius * 2f), UiKit.Circle, new Color(0.02f, 0.02f, 0.03f, 0.9f));
            UiKit.Img("Rim", face.transform, c, Vector2.zero, new Vector2(radius * 2f, radius * 2f), UiKit.Ring, new Color(1f, 1f, 1f, 0.25f));
            for (int i = 0; i <= steps * 2; i++)
            {
                float f = i / (steps * 2f);
                float a = (135f - 270f * f) * Mathf.Deg2Rad;
                var dir = new Vector2(-Mathf.Sin(a), Mathf.Cos(a));
                bool major = i % 2 == 0;
                bool red = i / 2f >= redFrom;
                var tick = UiKit.Img("Tick", face.transform, c, dir * (radius - (major ? 9f : 7f)),
                                     new Vector2(major ? 3f : 2f, major ? 12f : 7f), UiKit.White, red ? Red : Paper);
                tick.rectTransform.localEulerAngles = new Vector3(0f, 0f, a * Mathf.Rad2Deg);
                if (major)
                    UiKit.Label("N", face.transform, c, dir * (radius - 27f), new Vector2(40f, 20f), label(i / 2), 15, Paper);
            }
            UiKit.Label("Unit", face.transform, c, new Vector2(0f, 22f), new Vector2(110f, 18f), unit, 12, new Color(1f, 1f, 1f, 0.6f),
                        TextAnchor.MiddleCenter, FontStyle.Normal);

            var needle = UiKit.Rect("Needle", face.transform, c, Vector2.zero, new Vector2(4f, radius - 10f));
            needle.pivot = new Vector2(0.5f, 0f);
            needle.anchoredPosition = Vector2.zero;
            var ni = needle.gameObject.AddComponent<Image>();
            ni.sprite = UiKit.White;
            ni.color = new Color(1f, 0.42f, 0.16f, 1f);
            ni.raycastTarget = false;
            UiKit.Img("Hub", face.transform, c, Vector2.zero, new Vector2(14f, 14f), UiKit.Circle, new Color(0.2f, 0.22f, 0.25f, 1f));
            return needle;
        }

        Image Lamp(Transform parent, string text, Vector2 pos)
        {
            var img = UiKit.Img("Lamp " + text, parent, new Vector2(0.5f, 0.5f), pos, new Vector2(62f, 30f), UiKit.Rounded, Dim);
            UiKit.Label("Text", img.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(62f, 30f), text, 18, Color.white);
            return img;
        }

        // ---- Buttons (top right) ----
        void BuildButtons(Transform root)
        {
            var tr = new Vector2(1f, 1f);
            engineBtn = UiKit.Button("Engine", root, tr, new Vector2(-370f, -50f), new Vector2(140f, 70f), "ENGINE", 26);
            parkBtn = UiKit.Button("Handbrake", root, tr, new Vector2(-240f, -50f), new Vector2(100f, 70f), "P", 32);
            leftBtn = UiKit.Button("Left", root, tr, new Vector2(-135f, -50f), new Vector2(90f, 70f), "◄", 32);
            rightBtn = UiKit.Button("Right", root, tr, new Vector2(-45f, -50f), new Vector2(90f, 70f), "►", 32);
            hornBtn = UiKit.Button("Horn", root, tr, new Vector2(-90f, -130f), new Vector2(180f, 66f), "HORN", 24);

            engineBtn.Down += car.PressEngine;
            parkBtn.Down += car.ToggleHandbrake;
            leftBtn.Down += () => car.Indicate(-1);
            rightBtn.Down += () => car.Indicate(1);
            hornBtn.Down += () => car.SetHorn(true);
            hornBtn.Up += () => car.SetHorn(false);
        }

        // ---- Steering wheel (bottom left) ----
        void BuildWheel(Transform root)
        {
            const float size = 300f;
            var area = UiKit.Img("SteeringWheel", root, Vector2.zero, new Vector2(30f + size / 2f, 24f + size / 2f),
                                 new Vector2(size, size), UiKit.Circle, new Color(0f, 0f, 0f, 0.001f), raycast: true);
            var visual = UiKit.Rect("Visual", area.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            var c = new Vector2(0.5f, 0.5f);
            UiKit.Img("Rim", visual, c, Vector2.zero, new Vector2(size, size), UiKit.Ring, new Color(0.09f, 0.09f, 0.10f, 0.92f));
            UiKit.Img("Hub", visual, c, Vector2.zero, new Vector2(92f, 92f), UiKit.Circle, new Color(0.13f, 0.13f, 0.15f, 0.92f));
            foreach (float a in new[] { 0f, 180f, 270f })   // right, left and bottom spokes
            {
                var spoke = UiKit.Img("Spoke", visual, c, Vector2.zero, new Vector2(size * 0.42f, 22f), UiKit.White, new Color(0.13f, 0.13f, 0.15f, 0.92f));
                spoke.rectTransform.pivot = new Vector2(0f, 0.5f);
                spoke.rectTransform.anchoredPosition = Vector2.zero;
                spoke.rectTransform.localEulerAngles = new Vector3(0f, 0f, a);
            }
            UiKit.Img("TopMark", visual, c, new Vector2(0f, size / 2f - 15f), new Vector2(16f, 28f), UiKit.White, new Color(1f, 0.42f, 0.16f, 1f));

            var wheel = area.gameObject.AddComponent<TouchSteeringWheel>();
            wheel.Visual = visual;
            input.Wheel = wheel;
        }

        // ---- Pedals (bottom right): CLUTCH, BRAKE, GAS in real order ----
        void BuildPedals(Transform root)
        {
            var br = new Vector2(1f, 0f);
            input.ClutchPedal = Pedal(root, "CLUTCH", new Vector2(-330f, 190f), new Color(0.35f, 0.6f, 1f, 0.85f), bite: car.Settings.BitePoint);
            input.BrakePedal = Pedal(root, "BRAKE", new Vector2(-205f, 190f), new Color(1f, 0.32f, 0.28f, 0.85f), bite: -1f);
            input.GasPedal = Pedal(root, "GAS", new Vector2(-80f, 190f), new Color(0.25f, 0.85f, 0.45f, 0.85f), bite: -1f);

            TouchPedal Pedal(Transform parent, string name, Vector2 pos, Color colour, float bite)
            {
                var size = new Vector2(108f, 330f);
                var bg = UiKit.Img(name, parent, br, pos, size, UiKit.Rounded, Panel, raycast: true);
                var fill = UiKit.Img("Fill", bg.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), size - new Vector2(16f, 32f), UiKit.White, colour);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Vertical;
                fill.fillOrigin = (int)Image.OriginVertical.Top;
                fill.fillAmount = 0f;
                UiKit.Label("Name", bg.transform, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(size.x, 24f), name, 18, Paper);
                if (bite >= 0f)
                {
                    // Dashed line where the clutch starts to bite.
                    float h = size.y - 32f;
                    float y = 8f + h / 2f - bite * h;
                    for (int i = 0; i < 5; i++)
                        UiKit.Img("Bite", bg.transform, new Vector2(0.5f, 0.5f), new Vector2(-36f + i * 18f, y), new Vector2(10f, 3f), UiKit.White, Amber);
                    UiKit.Label("BiteText", bg.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, y + 12f), new Vector2(size.x, 16f), "bite", 12, Amber,
                                TextAnchor.MiddleCenter, FontStyle.Normal);
                }
                var pedal = bg.gameObject.AddComponent<TouchPedal>();
                pedal.Fill = fill;
                return pedal;
            }
        }

        // ---- Gear lever (left of the pedals) ----
        void BuildGearLever(Transform root)
        {
            var br = new Vector2(1f, 0f);
            var gate = UiKit.Img("GearGate", root, br, new Vector2(-530f, 130f), new Vector2(210f, 210f), UiKit.Rounded, Panel, raycast: true);
            var g = gate.transform;
            var c = new Vector2(0.5f, 0.5f);
            var slot = new Color(0f, 0f, 0f, 0.65f);
            const float hx = 66f, hy = 62f;
            foreach (float x in new[] { -hx, 0f, hx })
                UiKit.Img("Slot", g, c, new Vector2(x, 0f), new Vector2(12f, hy * 2f + 12f), UiKit.Rounded, slot);
            UiKit.Img("Lane", g, c, Vector2.zero, new Vector2(hx * 2f + 12f, 12f), UiKit.Rounded, slot);
            string[] names = { "1", "3", "5", "2", "4", "R" };
            for (int i = 0; i < 6; i++)
            {
                float x = (i % 3 - 1) * hx, y = i < 3 ? hy + 22f : -hy - 22f;
                UiKit.Label("Slot " + names[i], g, c, new Vector2(x + 18f, y), new Vector2(30f, 24f), names[i], 18, new Color(1f, 1f, 1f, 0.8f));
            }

            var knob = UiKit.Img("Knob", g, c, Vector2.zero, new Vector2(58f, 58f), UiKit.Circle, new Color(0.88f, 0.89f, 0.9f, 1f));
            var knobText = UiKit.Label("Text", knob.transform, c, Vector2.zero, new Vector2(58f, 58f), "N", 26, new Color(0.1f, 0.1f, 0.12f, 1f));

            var lever = gate.gameObject.AddComponent<GearLeverUI>();
            lever.Car = car;
            lever.Knob = knob.rectTransform;
            lever.KnobText = knobText;
            lever.HalfTravel = new Vector2(hx, hy);
        }

        // ---- Messages ----
        void BuildMessages(Transform root)
        {
            var top = new Vector2(0.5f, 1f);
            toastBg = UiKit.Img("Toast", root, top, new Vector2(0f, -232f), new Vector2(760f, 50f), UiKit.Rounded, Red);
            toastText = UiKit.Label("Text", toastBg.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740f, 46f), "", 22, Color.white);
            toastBg.gameObject.SetActive(false);

            var tipBg = UiKit.Img("Tip", root, top, new Vector2(0f, -232f), new Vector2(760f, 44f), UiKit.Rounded, new Color(0.05f, 0.06f, 0.08f, 0.6f));
            tipText = UiKit.Label("Text", tipBg.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740f, 40f), "", 20, Paper,
                                  TextAnchor.MiddleCenter, FontStyle.Normal);
            tipBg.transform.SetAsFirstSibling();
        }

        public void Toast(string message, Color colour, float seconds)
        {
            toastText.text = message;
            toastBg.color = colour;
            toastBg.gameObject.SetActive(true);
            toastUntil = Time.time + seconds;
        }

        // ==================================================================

        void Update()
        {
            var d = car.Drive;
            float kmh = Mathf.Abs(d.SpeedKmh);
            float rpm = d.Rpm;

            speedNeedle.localEulerAngles = new Vector3(0f, 0f, 135f - 270f * Mathf.Clamp01(kmh / 160f));
            rpmNeedle.localEulerAngles = new Vector3(0f, 0f, 135f - 270f * Mathf.Clamp01(rpm / 7000f));
            speedText.text = Mathf.RoundToInt(kmh).ToString();
            rpmText.text = Mathf.RoundToInt(rpm / 10f) * 10 + "";
            gearText.text = d.Gear == -1 ? "R" : (d.Gear == 0 ? "N" : d.Gear.ToString());

            engLamp.color = d.EngineOn ? Dim : Red;
            parkLamp.color = car.HandbrakeOn ? Red : Dim;
            bool lamp = car.IndicatorLampOn;
            leftLamp.color = lamp && car.Indicators.State < 0 ? Green : Dim;
            rightLamp.color = lamp && car.Indicators.State > 0 ? Green : Dim;

            engineBtn.SetLit(d.EngineOn, Green);
            parkBtn.SetLit(car.HandbrakeOn, Red);
            leftBtn.SetLit(lamp && car.Indicators.State < 0, Green);
            rightBtn.SetLit(lamp && car.Indicators.State > 0, Green);
            hornBtn.SetLit(car.HornOn, Amber);

            statsText.text = $"Stalls {stalls}  ·  Grinds {grinds}";

            if (toastBg.gameObject.activeSelf && Time.time > toastUntil) toastBg.gameObject.SetActive(false);
            tipText.text = Tip(d);
        }

        /// <summary>What the learner should do next, step by step.</summary>
        string Tip(Drivetrain d)
        {
            float clutch = input.Clutch;
            if (!d.EngineOn)
                return clutch < 0.85f && d.Gear != 0
                    ? "Press the CLUTCH fully down (slide your finger to the bottom)."
                    : "Tap ENGINE to start.";
            if (d.Gear == 0)
            {
                if (Mathf.Abs(d.Speed) < 0.3f)
                    return clutch < 0.85f ? "Press the CLUTCH fully down, then drag the lever to 1." : "Drag the gear lever up-left into 1st.";
                return "Coasting in neutral. Clutch down and pick a gear that suits your speed.";
            }
            if (Mathf.Abs(d.Speed) < 0.3f)
            {
                if (car.HandbrakeOn) return "Release the handbrake: tap P.";
                if (clutch > 0.85f) return "Give a little GAS, then slowly lift the CLUTCH to the bite line.";
                if (clutch > 0.25f) return "Hold the clutch near the bite line until the car creeps, then lift it.";
                return "Press the clutch before you stop, or the engine will stall.";
            }
            float rpm = d.Rpm;
            if (rpm > 3000f && d.Gear < 5 && d.Gear > 0) return $"Engine is working hard. Clutch down and shift to {d.Gear + 1}.";
            if (rpm < 1100f && d.Gear > 1) return "Engine is labouring. Clutch down and shift down a gear.";
            if (car.Indicators.State == 0 && Mathf.Abs(input.SteerDeg) > 200f) return "Turning? Use the indicator (◄ ►) before you turn.";
            return "Keep left. Smooth gas, smooth clutch.";
        }
    }
}
