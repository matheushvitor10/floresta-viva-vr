using UnityEngine;

namespace FlorestaRV
{
    public interface IGazeTarget
    {
        float DwellTime { get; }
        bool CanGaze(Vector3 eyePosition);
        void OnGazeEnter();
        void OnGazeExit();
        void OnGazeActivate();
    }

    [DefaultExecutionOrder(-20)]
    public class GazePointer : MonoBehaviour
    {
        public float maxDistance = 80f;
        public Transform reticle;
        public Renderer reticleDot;
        public LineRenderer progressRing;
        [Tooltip("Tamanho da mira (proporcional à distância)")]
        public float reticleSize = 0.014f;
        public Color idleColor = new Color(1f, 1f, 1f, 0.85f);
        public Color activeColor = new Color(0.3f, 1f, 1f, 1f);
        public Color blockedColor = new Color(1f, 0.35f, 0.35f, 0.9f);

        const int RingSegments = 40;

        IGazeTarget current;
        float timer;
        float cooldownUntil;
        Material dotMaterial;
        readonly RaycastHit[] hits = new RaycastHit[48];

        void Start()
        {
            if (reticleDot != null) dotMaterial = reticleDot.material;
            if (progressRing != null)
            {
                progressRing.useWorldSpace = false;
                progressRing.positionCount = 0;
            }
        }

        void Update()
        {
            bool allowed = GameManager.Instance == null || GameManager.Instance.GazeAllowed;

            IGazeTarget target = null;
            bool blocked = false;
            float dist = 4f;

            if (allowed)
            {
                Ray ray = new Ray(transform.position, transform.forward);
                int count = Physics.RaycastNonAlloc(ray, hits, maxDistance, ~0, QueryTriggerInteraction.Collide);

                IGazeTarget best = null;
                float bestDist = float.MaxValue;
                float blockDist = float.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    var h = hits[i];
                    var t = h.collider.GetComponentInParent<IGazeTarget>();
                    if (t != null)
                    {
                        if (h.distance < bestDist) { bestDist = h.distance; best = t; }
                    }
                    else if (!h.collider.isTrigger && h.distance < blockDist)
                    {
                        blockDist = h.distance;
                    }
                }

                if (best != null && bestDist <= blockDist)
                {
                    dist = bestDist;
                    if (best.CanGaze(transform.position)) target = best;
                    else blocked = true;
                }
                else if (blockDist < float.MaxValue)
                {
                    dist = blockDist;
                }
            }

            if (target != current)
            {
                if (current != null) current.OnGazeExit();
                current = target;
                if (current != null) current.OnGazeEnter();
                timer = 0f;
            }

            float progress = 0f;
            if (current != null && Time.time >= cooldownUntil)
            {
                timer += Time.deltaTime;
                progress = Mathf.Clamp01(timer / Mathf.Max(0.05f, current.DwellTime));
                if (timer >= current.DwellTime || InputBridge.TapPressed())
                {
                    var activated = current;
                    current.OnGazeExit();
                    current = null;
                    timer = 0f;
                    progress = 0f;
                    cooldownUntil = Time.time + 0.6f;
                    activated.OnGazeActivate();
                }
            }

            UpdateReticle(allowed, dist, progress, blocked, current != null);
        }

        void UpdateReticle(bool visible, float dist, float progress, bool blocked, bool hasTarget)
        {
            if (reticle == null) return;
            reticle.gameObject.SetActive(visible);
            if (!visible) return;

            float d = Mathf.Clamp(dist * 0.92f, 0.6f, 10f);
            reticle.localPosition = new Vector3(0f, 0f, d);
            float s = d * reticleSize;
            reticle.localScale = Vector3.one * s;

            Color c = blocked ? blockedColor : (hasTarget ? activeColor : idleColor);
            if (dotMaterial != null) dotMaterial.color = c;

            if (progressRing == null) return;
            progressRing.widthMultiplier = s * 0.35f;
            progressRing.startColor = activeColor;
            progressRing.endColor = activeColor;
            if (progress <= 0.001f)
            {
                progressRing.positionCount = 0;
                return;
            }
            int n = Mathf.Max(2, Mathf.CeilToInt(RingSegments * progress) + 1);
            progressRing.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                float a = (90f - 360f * progress * i / (n - 1)) * Mathf.Deg2Rad;
                progressRing.SetPosition(i, new Vector3(Mathf.Cos(a) * 1.6f, Mathf.Sin(a) * 1.6f, 0f));
            }
        }
    }
}
