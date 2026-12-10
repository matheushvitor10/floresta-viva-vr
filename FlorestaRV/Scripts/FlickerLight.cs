using UnityEngine;

namespace FlorestaRV
{
    [RequireComponent(typeof(Light))]
    public class FlickerLight : MonoBehaviour
    {
        public float baseIntensity = 1.6f;
        public float amount = 0.7f;
        public float speed = 10f;

        Light lightComp;
        float seed;

        void Awake()
        {
            lightComp = GetComponent<Light>();
            seed = Random.value * 100f;
        }

        void Update()
        {
            float n = Mathf.PerlinNoise(seed, Time.time * speed);
            lightComp.intensity = Mathf.Max(0f, baseIntensity + (n - 0.5f) * 2f * amount);
        }
    }
}
