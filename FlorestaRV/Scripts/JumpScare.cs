using System.Collections;
using UnityEngine;

namespace FlorestaRV
{
    public class JumpScare : MonoBehaviour
    {
        public static JumpScare Instance { get; private set; }

        [Tooltip("Quad na frente da câmera onde a foto aparece")]
        public Transform face;
        public Renderer faceRenderer;
        public Material[] faces;
        public float duration = 1.5f;
        [Tooltip("Altura da foto (metros, a ~0,45 m do olho)")]
        public float faceHeight = 0.85f;
        [Range(0f, 1f)] public float volume = 1f;

        public bool IsPlaying { get; private set; }

        AudioSource source;
        AudioClip scream, heartbeat;
        Vector3 baseLocal;
        MaterialPropertyBlock block;

        void Awake()
        {
            Instance = this;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            scream = ProceduralAudio.Scream(duration);
            heartbeat = ProceduralAudio.Heartbeat();
            block = new MaterialPropertyBlock();
            if (face != null)
            {
                baseLocal = face.localPosition;
                face.gameObject.SetActive(false);
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void PlayHeartbeat()
        {
            source.PlayOneShot(heartbeat, 0.9f * volume);
        }

        public void Play(int index)
        {
            if (IsPlaying || face == null || faceRenderer == null) return;
            StartCoroutine(Routine(index));
        }

        IEnumerator Routine(int index)
        {
            IsPlaying = true;

            Material m = null;
            if (faces != null && faces.Length > 0) m = faces[Mathf.Abs(index) % faces.Length];
            if (m != null) faceRenderer.sharedMaterial = m;

            float aspect = 1f;
            if (m != null && m.mainTexture != null && m.mainTexture.height > 0)
                aspect = (float)m.mainTexture.width / m.mainTexture.height;
            Vector3 full = new Vector3(faceHeight * aspect, faceHeight, 1f);

            face.gameObject.SetActive(true);
            source.PlayOneShot(scream, volume);
#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float pop = Mathf.Clamp01(t / 0.07f);
                float k = Mathf.Lerp(0.3f, 1f, pop) * (1f + 0.05f * Mathf.Sin(t * 55f));
                face.localScale = full * k;
                Vector2 shake = Random.insideUnitCircle * 0.018f;
                face.localPosition = baseLocal + new Vector3(shake.x, shake.y, 0f);

                bool red = Mathf.Repeat(t * 9f, 1f) < 0.35f;
                block.SetColor("_Color", red ? new Color(1f, 0.35f, 0.35f, 1f) : Color.white);
                faceRenderer.SetPropertyBlock(block);
                yield return null;
            }

            face.gameObject.SetActive(false);
            face.localPosition = baseLocal;
            IsPlaying = false;
        }
    }
}
