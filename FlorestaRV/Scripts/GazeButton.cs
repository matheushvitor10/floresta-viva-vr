using UnityEngine;

namespace FlorestaRV
{
    public class GazeButton : MonoBehaviour, IGazeTarget
    {
        public float dwellTime = 1.5f;
        bool hovered;
        Vector3 baseScale;

        public float DwellTime { get { return dwellTime; } }
        public bool CanGaze(Vector3 eyePosition) { return true; }

        void Awake() { baseScale = transform.localScale; }

        void Update()
        {
            float k = hovered ? 1.08f : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, baseScale * k, Time.deltaTime * 10f);
        }

        public void OnGazeEnter() { hovered = true; }
        public void OnGazeExit() { hovered = false; }

        public void OnGazeActivate()
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartGame();
        }
    }
}
