using UnityEngine;

namespace FlorestaRV
{
    public class Mystery : MonoBehaviour
    {
        public Transform vulto;
        public float minInterval = 35f;
        public float maxInterval = 75f;
        public float minDistance = 18f;
        public float maxDistance = 28f;
        [Range(0f, 1f)] public float droneVolume = 0.2f;

        AudioSource drone, sfx;
        AudioClip[] whispers;
        float nextVulto, nextWhisper, showUntil, lookTimer;
        bool showing;

        void Start()
        {
            drone = gameObject.AddComponent<AudioSource>();
            drone.clip = ProceduralAudio.Drone(4f);
            drone.loop = true;
            drone.volume = droneVolume;
            drone.Play();

            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            whispers = new[] { ProceduralAudio.Whisper(1.8f, 1), ProceduralAudio.Whisper(2.4f, 2), ProceduralAudio.Whisper(1.4f, 3) };

            nextVulto = Time.time + Random.Range(25f, 45f);
            nextWhisper = Time.time + Random.Range(15f, 30f);
            if (vulto != null) vulto.gameObject.SetActive(false);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;
            var cam = Camera.main;
            if (cam == null) return;
            Transform c = cam.transform;

            drone.volume = droneVolume * (0.6f + 0.9f * gm.Progress01);

            if (Time.time > nextWhisper)
            {
                sfx.PlayOneShot(whispers[Random.Range(0, whispers.Length)], Random.Range(0.25f, 0.5f));
                nextWhisper = Time.time + Random.Range(25f, 55f);
            }

            if (vulto == null) return;
            bool scaring = JumpScare.Instance != null && JumpScare.Instance.IsPlaying;

            if (!showing)
            {
                if (Time.time > nextVulto && !scaring) TryShow(c);
                return;
            }

            Vector3 look = c.position - vulto.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) vulto.rotation = Quaternion.LookRotation(look);

            Vector3 toVulto = vulto.position + Vector3.up * 1.6f - c.position;
            if (Vector3.Angle(c.forward, toVulto) < 10f) lookTimer += Time.deltaTime;

            if (lookTimer > 0.4f)
            {
                Hide();
                sfx.PlayOneShot(whispers[0], 0.8f);
            }
            else if (Time.time > showUntil || toVulto.magnitude < 6f || scaring)
            {
                Hide();
            }
        }

        void TryShow(Transform c)
        {
            nextVulto = Time.time + 4f; // se não achar lugar, tenta de novo logo
            Vector3 f = c.forward;
            f.y = 0f;
            if (f.sqrMagnitude < 0.01f) return;
            f.Normalize();

            float side = Random.value < 0.5f ? -1f : 1f;
            Vector3 dir = Quaternion.Euler(0f, side * Random.Range(28f, 50f), 0f) * f;
            Vector3 p = c.position + dir * Random.Range(minDistance, maxDistance);
            if (Mathf.Abs(p.x) > 85f || Mathf.Abs(p.z) > 85f) return;

            RaycastHit hit;
            if (!Physics.Raycast(p + Vector3.up * 80f, Vector3.down, out hit, 200f, ~0, QueryTriggerInteraction.Ignore)) return;
            if (hit.point.y > c.position.y + 2f) return;

            vulto.position = hit.point;
            vulto.gameObject.SetActive(true);
            showing = true;
            lookTimer = 0f;
            showUntil = Time.time + 8f;
            nextVulto = Time.time + Random.Range(minInterval, maxInterval);
        }

        void Hide()
        {
            showing = false;
            vulto.gameObject.SetActive(false);
        }
    }
}
