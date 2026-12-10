using UnityEngine;

namespace FlorestaRV
{
    public class DiscoveryArea : MonoBehaviour
    {
        [Header("Informações")]
        public string areaName = "Nova Área";
        [TextArea] public string description = "";
        public int order = 0;

        [Header("Visual")]
        public Renderer[] indicators;
        public Material discoveredMaterial;
        public Light beaconLight;
        public Color discoveredLightColor = new Color(0.4f, 1f, 0.5f);
        public TextMesh label;
        public Transform crystal;

        [Header("Checkpoint")]
        public Transform respawnPoint;

        public bool Discovered { get; private set; }

        void Start()
        {
            if (label != null) label.text = "?";
        }

        void Update()
        {
            if (crystal != null) crystal.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<CharacterController>() == null) return;
            if (GameManager.Instance != null) GameManager.Instance.OnEnterArea(this);
        }

        public void MarkDiscovered()
        {
            if (Discovered) return;
            Discovered = true;
            if (discoveredMaterial != null && indicators != null)
            {
                foreach (var r in indicators)
                    if (r != null) r.sharedMaterial = discoveredMaterial;
            }
            if (beaconLight != null) beaconLight.color = discoveredLightColor;
            if (label != null) label.text = areaName;
        }

        public Vector3 RespawnPosition
        {
            get { return respawnPoint != null ? respawnPoint.position : transform.position + Vector3.up; }
        }

        public float RespawnYaw
        {
            get { return respawnPoint != null ? respawnPoint.eulerAngles.y : 0f; }
        }
    }
}
