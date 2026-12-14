// TouchSteeringWheel.cs
// On-screen steering wheel. Drag a finger around it in a circle; the wheel
// follows, up to ±450° (1.25 turns each way). DriverInput self-centres it
// when no finger is on it.

using UnityEngine;
using UnityEngine.EventSystems;

namespace DrivingTrainer.Controls
{
    public class TouchSteeringWheel : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public float MaxDegrees = 450f;
        /// <summary>The picture that turns. It is a child, so the touch area itself never rotates.</summary>
        public RectTransform Visual;

        /// <summary>Wheel angle in degrees, + = turned right (clockwise).</summary>
        public float Angle;
        public bool Held { get; private set; }

        RectTransform rt;
        int pointerId = int.MinValue;
        float lastPointerAngle;

        void Awake() => rt = (RectTransform)transform;

        public void OnPointerDown(PointerEventData e)
        {
            if (Held) return;
            if (!PointerAngle(e, out lastPointerAngle)) return;
            Held = true;
            pointerId = e.pointerId;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!Held || e.pointerId != pointerId) return;
            if (!PointerAngle(e, out float a)) return;
            float delta = Mathf.DeltaAngle(lastPointerAngle, a);   // + = counter-clockwise
            lastPointerAngle = a;
            Angle = Mathf.Clamp(Angle - delta, -MaxDegrees, MaxDegrees);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            Held = false;
            pointerId = int.MinValue;
        }

        void OnDisable() => Held = false;

        bool PointerAngle(PointerEventData e, out float degrees)
        {
            degrees = 0f;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out Vector2 p))
                return false;
            if (p.sqrMagnitude < 100f) return false;   // too close to the centre to read an angle
            degrees = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
            return true;
        }

        void LateUpdate()
        {
            if (Visual != null) Visual.localEulerAngles = new Vector3(0f, 0f, -Angle);
        }
    }
}
