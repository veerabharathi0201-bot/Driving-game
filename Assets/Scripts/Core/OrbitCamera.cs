// OrbitCamera.cs
// Phase 1 demo camera: circles slowly around a target so the phone has
// something moving to render while we check the frame rate.
// Replaced by CockpitCamera in Phase 2.

using UnityEngine;

namespace DrivingTrainer.Core
{
    public class OrbitCamera : MonoBehaviour
    {
        public Transform Target;
        public float Distance = 8f;
        public float Height = 3f;
        public float DegreesPerSecond = 12f;
        public float LookHeight = 0.8f;

        float angle = 200f;

        void LateUpdate()
        {
            if (Target == null) return;
            angle += DegreesPerSecond * Time.deltaTime;
            Quaternion rot = Quaternion.Euler(0f, angle, 0f);
            Vector3 focus = Target.position + Vector3.up * LookHeight;
            transform.position = focus + rot * new Vector3(0f, Height, -Distance);
            transform.LookAt(focus);
        }
    }
}
