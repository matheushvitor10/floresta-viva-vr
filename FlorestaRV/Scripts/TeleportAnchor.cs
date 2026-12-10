using UnityEngine;

namespace FlorestaRV
{
    public class TeleportAnchor : MonoBehaviour, IGazeTarget
    {
        public float dwellTime = 1.0f;
        public Renderer[] glowRenderers;
        public Material inRangeMaterial;
        public Material outOfRangeMaterial;
        public Transform gem;

        bool hovered;
        int visualState = -1;
        Vector3 gemBaseLocal;
        float seed;

        public float DwellTime { get { return dwellTime; } }

        void Start()
        {
            if (gem != null) gemBaseLocal = gem.localPosition;
            seed = Random.value * 10f;
        }

        bool IsCurrent
        {
            get { return VRRig.Instance != null && VRRig.Instance.CurrentAnchor == this; }
        }

        public bool InRange
        {
            get
            {
                var rig = VRRig.Instance;
                if (rig == null || IsCurrent) return false;
                return Vector3.Distance(rig.FeetPosition, transform.position) <= rig.teleportRange;
            }
        }

        public bool CanGaze(Vector3 eyePosition) { return InRange; }

        void Update()
        {
            bool current = IsCurrent;
            int state = current ? 2 : (InRange ? 1 : 0);
            if (state != visualState)
            {
                visualState = state;
                Material m = state == 1 ? inRangeMaterial : outOfRangeMaterial;
                if (glowRenderers != null)
                    foreach (var r in glowRenderers)
                        if (r != null && m != null) r.sharedMaterial = m;
                if (gem != null) gem.gameObject.SetActive(!current);
            }

            if (gem != null && gem.gameObject.activeSelf)
            {
                gem.localPosition = gemBaseLocal + Vector3.up * Mathf.Sin((Time.time + seed) * 2f) * 0.12f;
                gem.Rotate(0f, 80f * Time.deltaTime, 0f, Space.World);
                float target = hovered ? 1.6f : 1f;
                gem.localScale = Vector3.Lerp(gem.localScale, Vector3.one * 0.35f * target, Time.deltaTime * 10f);
            }
        }

        public void OnGazeEnter() { hovered = true; }
        public void OnGazeExit() { hovered = false; }

        public void OnGazeActivate()
        {
            if (VRRig.Instance != null) VRRig.Instance.TeleportTo(this);
        }
    }
}
