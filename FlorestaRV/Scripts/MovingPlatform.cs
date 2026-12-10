using UnityEngine;

namespace FlorestaRV
{
    [DefaultExecutionOrder(-50)]
    public class MovingPlatform : MonoBehaviour
    {
        public Vector3 offset = new Vector3(6f, 0f, 0f);
        [Tooltip("Segundos para ir e voltar")]
        public float cycleDuration = 6f;
        [Range(0f, 1f)] public float phase = 0f;

        public Vector3 LastDelta { get; private set; }

        Vector3 startPosition;

        void Start()
        {
            startPosition = transform.position;
        }

        void Update()
        {
            float t = (Time.time / Mathf.Max(0.1f, cycleDuration) + phase) * Mathf.PI * 2f;
            float k = (1f - Mathf.Cos(t)) * 0.5f; // 0..1 suave
            Vector3 target = startPosition + offset * k;
            LastDelta = target - transform.position;
            transform.position = target;
        }

        void OnDrawGizmos()
        {
            Vector3 a = Application.isPlaying ? startPosition : transform.position;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(a, a + offset);
            Gizmos.DrawWireCube(a + offset, transform.lossyScale);
        }
    }
}
