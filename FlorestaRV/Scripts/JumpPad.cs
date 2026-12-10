using UnityEngine;

namespace FlorestaRV
{
    public class JumpPad : MonoBehaviour
    {
        public float launchSpeed = 17f;
        [Tooltip("Objeto que 'amassa' quando o jogador pula (opcional)")]
        public Transform visual;

        Vector3 visualBaseScale;
        float squashTimer;

        void Start()
        {
            if (visual != null) visualBaseScale = visual.localScale;
        }

        void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;
            player.Launch(launchSpeed);
            squashTimer = 0.35f;
            if (GameManager.Instance != null) GameManager.Instance.PlayBounceSound();
        }

        void Update()
        {
            if (visual == null || squashTimer <= 0f) return;
            squashTimer -= Time.deltaTime;
            float k = Mathf.Sin(Mathf.Clamp01(squashTimer / 0.35f) * Mathf.PI) * 0.35f;
            visual.localScale = new Vector3(
                visualBaseScale.x * (1f + k),
                visualBaseScale.y * (1f - k),
                visualBaseScale.z * (1f + k));
            if (squashTimer <= 0f) visual.localScale = visualBaseScale;
        }
    }
}
