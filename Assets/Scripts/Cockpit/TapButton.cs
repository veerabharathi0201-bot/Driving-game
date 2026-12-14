// TapButton.cs
// A press-and-hold button for the cockpit screen (ENGINE, P, indicators, HORN).

using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DrivingTrainer.Hud
{
    /// <summary>A button that reacts the moment a finger touches it (and when it lifts), for HORN and friends.</summary>
    public class TapButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public static readonly Color Idle = new Color(0.08f, 0.09f, 0.11f, 0.72f);

        public Image Background;
        public Text Caption;
        public event Action Down;
        public event Action Up;

        public bool Pressed { get; private set; }

        public void OnPointerDown(PointerEventData e)
        {
            Pressed = true;
            Down?.Invoke();
        }

        public void OnPointerUp(PointerEventData e)
        {
            Pressed = false;
            Up?.Invoke();
        }

        /// <summary>Show the button lit in a colour (on) or plain (off).</summary>
        public void SetLit(bool on, Color colour)
        {
            Background.color = on ? colour : (Pressed ? new Color(0.25f, 0.27f, 0.3f, 0.85f) : Idle);
        }
    }
}
