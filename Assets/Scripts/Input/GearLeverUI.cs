// GearLeverUI.cs
// The H-pattern gear lever on screen (Maruti layout). Drag the knob through
// the gate. Pushing into a gear without the clutch down grinds: the lever is
// pushed back and refuses for a moment. Pulling back to neutral always works.
// When let go, the knob sits in its gear, or springs to the middle in neutral.

using DrivingTrainer.Vehicle;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DrivingTrainer.Controls
{
    public class GearLeverUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public CarController Car;
        /// <summary>The knob (a child of this rect).</summary>
        public RectTransform Knob;
        public Text KnobText;
        /// <summary>Distance from the centre to the slots, in this rect's units.</summary>
        public Vector2 HalfTravel = new Vector2(70f, 62f);
        public float BlockedSeconds = 0.7f;

        RectTransform rt;
        bool dragging;
        int pointerId = int.MinValue;
        float kx, ky;              // knob, gate units (-1..1)
        Vector2 grabOffset;        // finger minus knob when grabbed, gate units
        float blockedUntil;

        void Awake() => rt = (RectTransform)transform;

        public void OnPointerDown(PointerEventData e)
        {
            if (dragging || !ToGate(e, out Vector2 p)) return;
            dragging = true;
            pointerId = e.pointerId;
            // Start from the exact resting place, not from halfway through the spring animation.
            GearGate.SlotOf(Car.Drive.Gear, out kx, out ky);
            // Grabbing anywhere near the knob moves it without a jump.
            grabOffset = (p - new Vector2(kx, ky)).sqrMagnitude < 0.5f ? p - new Vector2(kx, ky) : Vector2.zero;
            MoveToward(p - grabOffset);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!dragging || e.pointerId != pointerId) return;
            if (ToGate(e, out Vector2 p)) MoveToward(p - grabOffset);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            dragging = false;
            pointerId = int.MinValue;
        }

        void OnDisable() => dragging = false;

        void MoveToward(Vector2 target)
        {
            GearGate.Step(kx, ky, target.x, target.y, out float nx, out float ny);

            int gear = GearGate.GearAt(nx, ny);
            int current = Car.Drive.Gear;

            if (gear == 0)
            {
                if (current != 0) Car.Shift(0);
            }
            else if (gear != GearGate.NoChange && gear != current)
            {
                bool refused = Time.time < blockedUntil;
                if (!refused)
                {
                    var result = Car.Shift(gear);
                    refused = result != ShiftResult.Ok;
                    if (refused) blockedUntil = Time.time + BlockedSeconds;
                }
                if (refused)
                {
                    // The gate pushes the lever back out of the gear.
                    ny = Mathf.Sign(ny) * (GearGate.NeutralY + 0.05f);
                }
            }

            kx = nx;
            ky = ny;
        }

        bool ToGate(PointerEventData e, out Vector2 gate)
        {
            gate = Vector2.zero;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out Vector2 local))
                return false;
            gate = new Vector2(local.x / HalfTravel.x, local.y / HalfTravel.y);
            return true;
        }

        void LateUpdate()
        {
            if (Car == null || Knob == null) return;
            int gear = Car.Drive.Gear;

            if (!dragging)
            {
                // Rest in the slot of the current gear (also follows keyboard shifts), or spring to the middle.
                GearGate.SlotOf(gear, out float sx, out float sy);
                float k = 1f - Mathf.Exp(-Time.deltaTime * 18f);
                kx = Mathf.Lerp(kx, sx, k);
                ky = Mathf.Lerp(ky, sy, k);
            }

            Knob.anchoredPosition = new Vector2(kx * HalfTravel.x, ky * HalfTravel.y);
            if (KnobText != null) KnobText.text = gear == -1 ? "R" : (gear == 0 ? "N" : gear.ToString());
        }
    }
}
