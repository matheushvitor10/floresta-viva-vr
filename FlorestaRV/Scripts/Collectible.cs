using UnityEngine;

namespace FlorestaRV
{
    public class Collectible : MonoBehaviour, IGazeTarget
    {
        public float spinSpeed = 90f;
        public float bobHeight = 0.25f;
        public float bobSpeed = 2f;
        [Tooltip("Distância máxima para coletar olhando (modo VR)")]
        public float gazeRange = 6.5f;

        public bool Collected { get; private set; }

        Vector3 localStart;
        Vector3 baseScale;
        float offset;
        bool hovered;

        public float DwellTime { get { return 0.45f; } }

        void Start()
        {
            localStart = transform.localPosition;
            baseScale = transform.localScale;
            offset = Random.value * 10f;
        }

        void Update()
        {
            transform.Rotate(0f, spinSpeed * (hovered ? 4f : 1f) * Time.deltaTime, 0f, Space.World);
            transform.localPosition = localStart + Vector3.up * Mathf.Sin((Time.time + offset) * bobSpeed) * bobHeight;
            transform.localScale = Vector3.Lerp(transform.localScale, baseScale * (hovered ? 1.5f : 1f), Time.deltaTime * 10f);
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<CharacterController>() == null) return;
            Collect();
        }

        public void Collect()
        {
            if (Collected) return;
            Collected = true;
            if (GameManager.Instance != null) GameManager.Instance.OnCollect(this);
            gameObject.SetActive(false);
        }

        public bool CanGaze(Vector3 eyePosition)
        {
            return !Collected && Vector3.Distance(eyePosition, transform.position) <= gazeRange;
        }

        public void OnGazeEnter() { hovered = true; }
        public void OnGazeExit() { hovered = false; }
        public void OnGazeActivate() { Collect(); }
    }
}
