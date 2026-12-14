// TouchPedal.cs
// One tall analog pedal. Put a finger on it and slide down: the further down,
// the harder the pedal is pressed. Lifting the finger releases the pedal at once.
// Several pedals can be pressed at the same time with different fingers.

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DrivingTrainer.Controls
{
    public class TouchPedal : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>Filled image that shows how far the pedal is pressed (set up by CockpitUI).</summary>
        public Image Fill;

        /// <summary>Finger value 0..1 while held.</summary>
        public float Value { get; private set; }
        public bool Held { get; private set; }

        /// <summary>Value actually used by the car (touch or keyboard), shown by the fill.</summary>
        public float Display { get; set; }

        RectTransform rt;
        int pointerId = int.MinValue;

        void Awake() => rt = (RectTransform)transform;

        public void OnPointerDown(PointerEventData e)
        {
            if (Held) return;
            Held = true;
            pointerId = e.pointerId;
            SetFrom(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (Held && e.pointerId == pointerId) SetFrom(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            Held = false;
            Value = 0f;
            pointerId = int.MinValue;
        }

        void OnDisable()
        {
            Held = false;
            Value = 0f;
        }

        void SetFrom(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out Vector2 local))
                return;
            Rect r = rt.rect;
            float margin = r.height * 0.06f;
            // Top of the pedal = released, bottom = fully pressed.
            Value = Mathf.Clamp01(Mathf.InverseLerp(r.yMax - margin, r.yMin + margin, local.y));
        }

        void LateUpdate()
        {
            if (Fill != null) Fill.fillAmount = Display;
        }
    }
}
