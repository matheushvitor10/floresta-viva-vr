using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FlorestaRV
{
    [DefaultExecutionOrder(-40)]
    public class VRRig : MonoBehaviour
    {
        public static VRRig Instance { get; private set; }

        [Header("Referências")]
        public Transform head;
        public Camera monoCamera;
        public Camera leftEye;
        public Camera rightEye;
        public Renderer fadeRenderer;
        public TextMesh toastText;
        public TextMesh statusText;
        public GameObject restartButton;

        [Header("VR")]
        public bool stereoOnPhone = true;
        public bool stereoInEditor = false;
        [Tooltip("Distância entre os olhos (metros)")]
        public float eyeSeparation = 0.064f;
        public float fieldOfView = 85f;
        [Tooltip("Se a imagem ficar torta/deitada no celular, troque para 90, 180 ou 270")]
        public float rollCorrection = 0f;
        public float startYaw = 0f;

        [Header("Teleporte")]
        [Tooltip("Distância máxima até a próxima âncora")]
        public float teleportRange = 12f;
        public float fadeTime = 0.18f;

        [Header("Teste no PC")]
        public float mouseSensitivity = 2f;

        public bool Stereo { get; private set; }
        public bool UsingGyro { get; private set; }
        public TeleportAnchor CurrentAnchor { get; private set; }
        public bool IsTeleporting { get; private set; }
        public Vector3 FeetPosition { get { return transform.position; } }

        Quaternion yawOffset = Quaternion.identity;
        bool gyroCalibrated;
        float yaw, pitch;
        Material fadeMaterial;
        float fadeAlpha;
        float toastUntil;
        AudioSource audioSource;
        AudioClip teleportClip;

        void Awake()
        {
            Instance = this;
            yaw = startYaw;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            teleportClip = ProceduralAudio.Teleport();

            if (fadeRenderer != null)
            {
                fadeMaterial = fadeRenderer.material;
                SetFade(0f);
            }
            if (restartButton != null) restartButton.SetActive(false);
            if (toastText != null) toastText.text = "";

            if (Application.isMobilePlatform)
            {
                Screen.orientation = ScreenOrientation.LandscapeLeft;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
            SetStereo(Application.isMobilePlatform ? stereoOnPhone : stereoInEditor);
            EnableGyro();
        }

        void Start()
        {
            // Começa "em cima" da âncora mais próxima (se houver uma no ponto inicial)
#if UNITY_2022_2_OR_NEWER
            var anchors = Object.FindObjectsByType<TeleportAnchor>(FindObjectsSortMode.None);
#else
            var anchors = Object.FindObjectsOfType<TeleportAnchor>();
#endif
            foreach (var a in anchors)
                if (Vector3.Distance(a.transform.position, transform.position) < 0.6f) CurrentAnchor = a;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetStereo(bool on)
        {
            Stereo = on;
            if (monoCamera != null) monoCamera.enabled = !on;
            if (leftEye != null)
            {
                leftEye.enabled = on;
                leftEye.rect = new Rect(0f, 0f, 0.5f, 1f);
                leftEye.fieldOfView = fieldOfView;
                leftEye.transform.localPosition = new Vector3(-eyeSeparation / 2f, 0f, 0f);
            }
            if (rightEye != null)
            {
                rightEye.enabled = on;
                rightEye.rect = new Rect(0.5f, 0f, 0.5f, 1f);
                rightEye.fieldOfView = fieldOfView;
                rightEye.transform.localPosition = new Vector3(eyeSeparation / 2f, 0f, 0f);
            }
        }

        void Update()
        {
            if (InputBridge.StereoTogglePressed()) SetStereo(!Stereo);
            UpdateHead();

            if (toastText != null && toastText.text.Length > 0 && Time.time > toastUntil)
                toastText.text = "";
        }

        void LateUpdate()
        {
            // Acompanha âncoras que se movem (plataforma do pântano)
            if (CurrentAnchor != null && !IsTeleporting)
                transform.position = CurrentAnchor.transform.position;
        }

        // cabeça

        void UpdateHead()
        {
            if (head == null) return;

            Quaternion g;
            if (TryReadGyro(out g))
            {
                UsingGyro = true;
                Quaternion rot = Quaternion.Euler(90f, 0f, 0f) * new Quaternion(g.x, g.y, -g.z, -g.w)
                                 * Quaternion.Euler(0f, 0f, rollCorrection);
                if (!gyroCalibrated)
                {
                    Recenter(rot);
                    gyroCalibrated = true;
                }
                if (InputBridge.TouchCount() >= 2) Recenter(rot); // dois dedos = recentralizar
                head.localRotation = yawOffset * rot;
                return;
            }

            // Sem giroscópio: no celular arrasta o dedo, no PC usa o mouse
            UsingGyro = false;
            if (Application.isMobilePlatform)
            {
                Vector2 td = InputBridge.TouchDelta() * 0.15f;
                yaw += td.x;
                pitch = Mathf.Clamp(pitch - td.y, -85f, 85f);
            }
            else
            {
                if (Cursor.lockState != CursorLockMode.Locked && InputBridge.ClickPressed())
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                if (InputBridge.EscapePressed())
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Vector2 look = InputBridge.Look() * mouseSensitivity;
                    yaw += look.x;
                    pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
                }
            }
            head.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        void Recenter(Quaternion rot)
        {
            Vector3 f = rot * Vector3.forward;
            float currentYaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            yawOffset = Quaternion.Euler(0f, startYaw - currentYaw, 0f);
        }

        void EnableGyro()
        {
#if UNITY_EDITOR
            return;
#elif ENABLE_INPUT_SYSTEM
            if (AttitudeSensor.current != null) InputSystem.EnableDevice(AttitudeSensor.current);
#else
            if (SystemInfo.supportsGyroscope) Input.gyro.enabled = true;
#endif
        }

        bool TryReadGyro(out Quaternion q)
        {
            q = Quaternion.identity;
#if UNITY_EDITOR
            return false;
#else
#if ENABLE_INPUT_SYSTEM
            var sensor = AttitudeSensor.current;
            if (sensor == null) return false;
            if (!sensor.enabled) InputSystem.EnableDevice(sensor);
            q = sensor.attitude.ReadValue();
            if (!InputSystem.settings.compensateForScreenOrientation) q = q * ScreenCompensation();
#else
            if (!SystemInfo.supportsGyroscope) return false;
            if (!Input.gyro.enabled) Input.gyro.enabled = true;
            q = Input.gyro.attitude * ScreenCompensation();
#endif
            return (q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w) > 0.5f;
#endif
        }

        static Quaternion ScreenCompensation()
        {
            const float h = 0.70710678f;
            switch (Screen.orientation)
            {
                case ScreenOrientation.PortraitUpsideDown: return new Quaternion(0f, 0f, 1f, 0f);
                case ScreenOrientation.LandscapeLeft: return new Quaternion(0f, 0f, h, -h);
                case ScreenOrientation.LandscapeRight: return new Quaternion(0f, 0f, -h, -h);
                default: return Quaternion.identity;
            }
        }

        // teleporte

        public void TeleportTo(TeleportAnchor anchor)
        {
            if (IsTeleporting || anchor == null) return;
            StartCoroutine(TeleportRoutine(anchor, anchor.transform.position));
        }

        public void TeleportToPosition(Vector3 position)
        {
            if (IsTeleporting) return;
            StartCoroutine(TeleportRoutine(null, position));
        }

        IEnumerator TeleportRoutine(TeleportAnchor anchor, Vector3 position)
        {
            IsTeleporting = true;
            audioSource.PlayOneShot(teleportClip, 0.6f);
            yield return FadeTo(1f);

            // Procura uma âncora no ponto de destino (ex.: checkpoint)
            if (anchor == null)
            {
#if UNITY_2022_2_OR_NEWER
                var anchors = Object.FindObjectsByType<TeleportAnchor>(FindObjectsSortMode.None);
#else
                var anchors = Object.FindObjectsOfType<TeleportAnchor>();
#endif
                foreach (var a in anchors)
                    if (Vector3.Distance(a.transform.position, position) < 0.8f) anchor = a;
            }

            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            CurrentAnchor = anchor;
            transform.position = anchor != null ? anchor.transform.position : position;
            if (cc != null) cc.enabled = true;

            yield return null;
            if (GameManager.Instance != null) GameManager.Instance.OnPlayerTeleported(transform.position);

            yield return FadeTo(0f);
            IsTeleporting = false;
        }

        IEnumerator FadeTo(float target)
        {
            float start = fadeAlpha;
            float t = 0f;
            while (t < fadeTime)
            {
                t += Time.deltaTime;
                SetFade(Mathf.Lerp(start, target, t / fadeTime));
                yield return null;
            }
            SetFade(target);
        }

        void SetFade(float a)
        {
            fadeAlpha = a;
            if (fadeMaterial != null) fadeMaterial.color = new Color(0f, 0f, 0f, a);
            if (fadeRenderer != null) fadeRenderer.enabled = a > 0.001f;
        }

        // hud

        public void ShowToast(string title, string body, float seconds)
        {
            if (toastText == null) return;
            toastText.text = string.IsNullOrEmpty(body) ? Wrap(title, 34) : Wrap(title, 34) + "\n\n" + Wrap(body, 40);
            toastUntil = Time.time + seconds;
        }

        public void SetStatus(string text)
        {
            if (statusText != null) statusText.text = text;
        }

        public void ShowRestartButton()
        {
            if (restartButton == null || head == null) return;
            Vector3 f = head.forward;
            f.y = 0f;
            if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
            f.Normalize();
            restartButton.transform.position = head.position + f * 2.5f - Vector3.up * 0.3f;
            restartButton.transform.rotation = Quaternion.LookRotation(f);
            restartButton.SetActive(true);
        }

        static string Wrap(string text, int maxChars)
        {
            var words = text.Split(' ');
            var sb = new System.Text.StringBuilder();
            int lineLen = 0;
            foreach (var w in words)
            {
                if (lineLen > 0 && lineLen + 1 + w.Length > maxChars)
                {
                    sb.Append('\n');
                    lineLen = 0;
                }
                else if (lineLen > 0)
                {
                    sb.Append(' ');
                    lineLen++;
                }
                sb.Append(w);
                lineLen += w.Length;
            }
            return sb.ToString();
        }
    }
}
