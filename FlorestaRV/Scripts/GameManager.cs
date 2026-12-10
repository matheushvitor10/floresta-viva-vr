using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FlorestaRV
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        enum State { Intro, Playing, Won }

        [Header("Jogo")]
        public string gameTitle = "Floresta Viva";
        [TextArea] public string lore = "Há 10 anos, três exploradores entraram nesta floresta... e nunca mais voltaram.";
        public string objective = "Descubra todas as áreas da floresta — se tiver coragem.";
        public PlayerController player;
        public VRRig vrRig;
        [Tooltip("Abaixo dessa altura o jogador volta ao checkpoint")]
        public float fallLimitY = -15f;

        [Header("Clima")]
        [Tooltip("A floresta fica mais escura e com mais neblina a cada área descoberta")]
        public bool darkenWithProgress = true;
        public Color darkFogColor = new Color(0.10f, 0.13f, 0.14f);

        [Header("Som")]
        [Range(0f, 1f)] public float volume = 0.6f;
        public bool ambientBirds = true;

        State state = State.Intro;
        readonly List<DiscoveryArea> areas = new List<DiscoveryArea>();
        readonly List<Collectible> seeds = new List<Collectible>();
        readonly List<ScareZone> scareZones = new List<ScareZone>();
        Camera[] cameras;
        int seedsCollected;
        int areasDiscovered;
        bool alreadyWon;
        float playTime;

        Vector3 respawnPosition;
        float respawnYaw;

        string toastTitle;
        string toastBody;
        float toastUntil;

        // clima
        Color baseFog, baseSky, baseEquator, baseGround;
        float baseFogDensity, baseSun;
        float atmosphere;

        AudioSource audioSource;
        AudioClip clipDiscover, clipSeed, clipJump, clipBounce, clipSplash, clipWin;
        AudioClip[] clipBirds;

        Texture2D panelTex;
        Texture2D whiteTex;
        GUIStyle titleStyle, textStyle, smallStyle, panelStyle, centerStyle, buttonStyle;

        public bool IsPlaying { get { return state == State.Playing; } }
        public bool IsVR { get { return vrRig != null; } }
        public float Progress01 { get { return areas.Count == 0 ? 0f : (float)areasDiscovered / areas.Count; } }
        public float ExplorationPercent { get { return Progress01 * 100f; } }

        bool Scaring { get { return JumpScare.Instance != null && JumpScare.Instance.IsPlaying; } }

        public bool GazeAllowed
        {
            get { return state != State.Intro && !Scaring && (vrRig == null || !vrRig.IsTeleporting); }
        }

        void Awake()
        {
            Instance = this;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            BuildSounds();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (vrRig == null) vrRig = FindAny<VRRig>();
            if (vrRig != null && !vrRig.gameObject.activeInHierarchy) vrRig = null;
            if (player == null) player = FindAny<PlayerController>();
            if (player != null && !player.gameObject.activeInHierarchy) player = null;

            areas.AddRange(FindAll<DiscoveryArea>());
            areas.Sort((a, b) => a.order.CompareTo(b.order));
            seeds.AddRange(FindAll<Collectible>());
            scareZones.AddRange(FindAll<ScareZone>());
            cameras = FindAll<Camera>();

            Transform pt = PlayerTransform();
            if (pt != null)
            {
                respawnPosition = pt.position;
                respawnYaw = pt.eulerAngles.y;
            }

            baseFog = RenderSettings.fogColor;
            baseFogDensity = RenderSettings.fogDensity;
            baseSky = RenderSettings.ambientSkyColor;
            baseEquator = RenderSettings.ambientEquatorColor;
            baseGround = RenderSettings.ambientGroundColor;
            baseSun = RenderSettings.sun != null ? RenderSettings.sun.intensity : 1f;

            if (IsVR)
            {
                // No VR não tem tela de clique: começa direto com a história
                state = State.Playing;
                StartCoroutine(VRIntro());
                UpdateStatus();
            }
            else
            {
                SetPlayerInput(false);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (ambientBirds) StartCoroutine(BirdsRoutine());
        }

        IEnumerator VRIntro()
        {
            yield return new WaitForSeconds(1f);
            ShowToast(gameTitle, lore, 7f);
            yield return new WaitForSeconds(7.5f);
            ShowToast("Como jogar", "Olhe para um círculo azul para se teletransportar. Olhe para as sementes douradas para pegá-las. " + objective, 9f);
        }

        void Update()
        {
            UpdateAtmosphere();

            switch (state)
            {
                case State.Intro:
                    if (InputBridge.ClickPressed()) StartPlaying();
                    break;

                case State.Playing:
                    playTime += Time.deltaTime;
                    if (IsVR) break;

                    if (InputBridge.EscapePressed())
                    {
                        Cursor.lockState = CursorLockMode.None;
                        Cursor.visible = true;
                    }
                    else if (Cursor.lockState != CursorLockMode.Locked && InputBridge.ClickPressed())
                    {
                        LockCursor();
                    }

                    if (InputBridge.RespawnPressed()) RespawnPlayer("De volta ao último checkpoint.");

                    Transform pt = PlayerTransform();
                    if (pt != null && pt.position.y < fallLimitY) RespawnPlayer("Você caiu! Voltando ao checkpoint.");
                    break;
            }
        }

        // fluxo

        void StartPlaying()
        {
            state = State.Playing;
            SetPlayerInput(true);
            LockCursor();
            ShowToast("Bem-vindo à " + gameTitle + "!", "Siga os cristais de luz para encontrar as áreas da floresta.");
        }

        void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void SetPlayerInput(bool enabled)
        {
            if (player != null) player.inputEnabled = enabled;
        }

        public void OnEnterArea(DiscoveryArea area)
        {
            respawnPosition = area.RespawnPosition;
            respawnYaw = area.RespawnYaw;

            if (area.Discovered) return;

            area.MarkDiscovered();
            areasDiscovered++;
            Play(clipDiscover, 1f);
            ShowToast("Área descoberta: " + area.areaName, area.description);
            UpdateStatus();

            if (!alreadyWon && areasDiscovered >= areas.Count && areas.Count > 0)
                StartCoroutine(WinAfterDelay());
        }

        public void OnCollect(Collectible c)
        {
            seedsCollected++;
            Play(clipSeed, 0.8f);
            UpdateStatus();
            if (seedsCollected == seeds.Count)
                ShowToast("Todas as sementes douradas!", "Você encontrou cada semente escondida na floresta.");
            else if (IsVR)
                ShowToast("Semente dourada " + seedsCollected + "/" + seeds.Count, "", 1.8f);
        }

        public void OnPlayerTeleported(Vector3 feet)
        {
            Vector3 p = feet + Vector3.up;
            foreach (var a in areas)
            {
                var sc = a.GetComponent<SphereCollider>();
                if (sc == null) continue;
                Vector3 center = a.transform.TransformPoint(sc.center);
                if (Vector3.Distance(p, center) <= sc.radius) OnEnterArea(a);
            }
            foreach (var z in scareZones)
            {
                if (z != null && Vector3.Distance(p, z.transform.position) <= z.radius + 0.5f) z.Fire();
            }
        }

        IEnumerator WinAfterDelay()
        {
            alreadyWon = true;
            yield return new WaitForSeconds(4f);
            while (Scaring) yield return null;
            Play(clipWin, 1f);

            if (IsVR)
            {
                ShowToast("Você conheceu a floresta por completo!",
                    "Sementes: " + seedsCollected + "/" + seeds.Count + " · Tempo: " + FormatTime(playTime) +
                    ". Mas os três exploradores... nunca foram encontrados.", 20f);
                vrRig.ShowRestartButton();
                yield break;
            }

            state = State.Won;
            SetPlayerInput(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void ContinueExploring()
        {
            state = State.Playing;
            SetPlayerInput(true);
            LockCursor();
        }

        public void RestartGame()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }

        public void RespawnPlayer(string message)
        {
            if (vrRig != null)
            {
                vrRig.TeleportToPosition(respawnPosition);
            }
            else if (player != null)
            {
                player.Teleport(respawnPosition, respawnYaw);
            }
            else
            {
                Transform pt = PlayerTransform();
                if (pt == null) return;
                var cc = pt.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                pt.position = respawnPosition;
                if (cc != null) cc.enabled = true;
            }
            Play(clipSplash, 0.7f);
            if (!string.IsNullOrEmpty(message)) ShowToast(message, "");
        }

        Transform PlayerTransform()
        {
            if (vrRig != null) return vrRig.transform;
            if (player != null) return player.transform;
            var tagged = GameObject.FindGameObjectWithTag("Player");
            return tagged != null ? tagged.transform : null;
        }

        void ShowToast(string title, string body, float seconds = 4.5f)
        {
            toastTitle = title;
            toastBody = body;
            toastUntil = Time.time + seconds;
            if (vrRig != null) vrRig.ShowToast(title, body, seconds);
        }

        void UpdateStatus()
        {
            if (vrRig != null)
                vrRig.SetStatus("Áreas " + areasDiscovered + "/" + areas.Count + "     Sementes " + seedsCollected + "/" + seeds.Count);
        }

        // clima

        void UpdateAtmosphere()
        {
            if (!darkenWithProgress) return;
            float target = Progress01 * 0.85f;
            atmosphere = Mathf.MoveTowards(atmosphere, target, Time.deltaTime * 0.05f);

            RenderSettings.fogColor = Color.Lerp(baseFog, darkFogColor, atmosphere);
            RenderSettings.fogDensity = Mathf.Lerp(baseFogDensity, baseFogDensity * 1.8f, atmosphere);
            float lum = Mathf.Lerp(1f, 0.35f, atmosphere);
            RenderSettings.ambientSkyColor = baseSky * lum;
            RenderSettings.ambientEquatorColor = baseEquator * lum;
            RenderSettings.ambientGroundColor = baseGround * lum;
            if (RenderSettings.sun != null) RenderSettings.sun.intensity = baseSun * lum;

            if (cameras != null)
                foreach (var cam in cameras)
                    if (cam != null) cam.backgroundColor = RenderSettings.fogColor;
        }

        // utilidades

        static T FindAny<T>() where T : Object
        {
#if UNITY_2022_2_OR_NEWER
            return Object.FindAnyObjectByType<T>();
#else
            return Object.FindObjectOfType<T>();
#endif
        }

        static T[] FindAll<T>() where T : Object
        {
#if UNITY_2022_2_OR_NEWER
            return Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<T>();
#endif
        }

        static string FormatTime(float t)
        {
            int m = Mathf.FloorToInt(t / 60f);
            int s = Mathf.FloorToInt(t % 60f);
            return m.ToString("00") + ":" + s.ToString("00");
        }

        // sons

        public void PlayJumpSound() { Play(clipJump, 0.35f); }
        public void PlayBounceSound() { Play(clipBounce, 0.8f); }

        void Play(AudioClip clip, float vol)
        {
            if (clip != null && audioSource != null) audioSource.PlayOneShot(clip, vol * volume);
        }

        void BuildSounds()
        {
            clipJump = ProceduralAudio.Sweep("pulo", 300f, 520f, 0.12f, 0.25f);
            clipBounce = ProceduralAudio.Sweep("boing", 180f, 760f, 0.35f, 0.4f);
            clipSeed = ProceduralAudio.Notes("semente", new[] { 988f, 1319f }, 0.09f, 0.3f);
            clipDiscover = ProceduralAudio.Notes("descoberta", new[] { 523f, 659f, 784f, 1047f }, 0.13f, 0.3f);
            clipWin = ProceduralAudio.Notes("vitoria", new[] { 523f, 659f, 784f, 1047f, 784f, 1047f, 1319f }, 0.16f, 0.3f);
            clipSplash = ProceduralAudio.Noise("splash", 0.4f, 0.25f);
            clipBirds = new[]
            {
                ProceduralAudio.Notes("passaro1", new[] { 2600f, 3200f, 2600f }, 0.06f, 0.08f),
                ProceduralAudio.Sweep("passaro2", 2200f, 3600f, 0.18f, 0.07f),
                ProceduralAudio.Notes("passaro3", new[] { 3000f, 3000f, 3400f }, 0.05f, 0.07f),
            };
        }

        IEnumerator BirdsRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(3f, 9f));
                // Os pássaros vão sumindo conforme a floresta escurece...
                if (clipBirds == null || clipBirds.Length == 0 || Random.value < atmosphere) continue;
                Play(clipBirds[Random.Range(0, clipBirds.Length)], Random.Range(0.3f, 0.7f));
            }
        }

        // hud (pc)

        void SetupStyles()
        {
            if (titleStyle != null) return;

            panelTex = new Texture2D(1, 1);
            panelTex.SetPixel(0, 0, new Color(0.05f, 0.12f, 0.08f, 0.72f));
            panelTex.Apply();
            whiteTex = Texture2D.whiteTexture;

            panelStyle = new GUIStyle();
            panelStyle.normal.background = panelTex;

            titleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            titleStyle.normal.textColor = new Color(0.85f, 1f, 0.7f);
            textStyle = new GUIStyle(GUI.skin.label) { wordWrap = true };
            textStyle.normal.textColor = Color.white;
            smallStyle = new GUIStyle(GUI.skin.label) { wordWrap = true };
            smallStyle.normal.textColor = new Color(0.85f, 0.9f, 0.85f);
            centerStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            centerStyle.normal.textColor = Color.white;
            buttonStyle = new GUIStyle(GUI.skin.button);
        }

        void OnGUI()
        {
            if (IsVR || Scaring) return; // no VR as mensagens aparecem em 3D na frente dos olhos

            SetupStyles();
            float s = Screen.height / 1080f;
            titleStyle.fontSize = Mathf.RoundToInt(64 * s);
            textStyle.fontSize = Mathf.RoundToInt(28 * s);
            smallStyle.fontSize = Mathf.RoundToInt(22 * s);
            centerStyle.fontSize = Mathf.RoundToInt(28 * s);
            buttonStyle.fontSize = Mathf.RoundToInt(28 * s);

            switch (state)
            {
                case State.Intro: DrawIntro(s); break;
                case State.Playing: DrawHud(s); break;
                case State.Won: DrawWin(s); break;
            }
        }

        void DrawIntro(float s)
        {
            GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none, panelStyle);
            float w = 1100 * s;
            float x = (Screen.width - w) / 2f;
            float y = Screen.height * 0.12f;

            GUI.Label(new Rect(x, y, w, 100 * s), gameTitle, titleStyle);
            y += 115 * s;
            GUI.Label(new Rect(x, y, w, 80 * s), lore, centerStyle);
            y += 90 * s;
            GUI.Label(new Rect(x, y, w, 60 * s), objective, centerStyle);
            y += 90 * s;

            string controls =
                "W A S D  –  andar\n" +
                "Mouse  –  olhar\n" +
                "Espaço  –  pular\n" +
                "Shift  –  correr\n" +
                "R  –  voltar ao checkpoint\n" +
                "Esc  –  soltar o mouse";
            GUI.Label(new Rect(x, y, w, 260 * s), controls, centerStyle);
            y += 290 * s;

            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 3f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 0.6f, pulse);
            GUI.Label(new Rect(x, y, w, 60 * s), "Clique para começar", centerStyle);
            GUI.color = old;
        }

        void DrawHud(float s)
        {
            float pad = 20 * s;

            Rect left = new Rect(pad, pad, 430 * s, 190 * s);
            GUI.Box(left, GUIContent.none, panelStyle);
            float lx = left.x + 18 * s;
            float ly = left.y + 12 * s;
            GUI.Label(new Rect(lx, ly, left.width, 40 * s), "Floresta explorada: " + Mathf.RoundToInt(ExplorationPercent) + "%", textStyle);
            ly += 44 * s;

            Rect bar = new Rect(lx, ly, left.width - 36 * s, 16 * s);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.2f);
            GUI.DrawTexture(bar, whiteTex);
            GUI.color = new Color(0.45f, 0.95f, 0.45f, 0.95f);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * ExplorationPercent / 100f, bar.height), whiteTex);
            GUI.color = old;
            ly += 30 * s;

            GUI.Label(new Rect(lx, ly, left.width, 34 * s), "Áreas: " + areasDiscovered + " / " + areas.Count, smallStyle);
            ly += 32 * s;
            GUI.Label(new Rect(lx, ly, left.width, 34 * s), "Sementes douradas: " + seedsCollected + " / " + seeds.Count, smallStyle);
            ly += 32 * s;
            GUI.Label(new Rect(lx, ly, left.width, 34 * s), "Tempo: " + FormatTime(playTime), smallStyle);

            float rowH = 32 * s;
            Rect right = new Rect(Screen.width - pad - 380 * s, pad, 380 * s, 56 * s + rowH * areas.Count);
            GUI.Box(right, GUIContent.none, panelStyle);
            float rx = right.x + 18 * s;
            float ry = right.y + 12 * s;
            GUI.Label(new Rect(rx, ry, right.width, 36 * s), "Diário da floresta", textStyle);
            ry += 40 * s;
            foreach (var a in areas)
            {
                string line = a.Discovered ? "[x]  " + a.areaName : "[  ]  ???";
                var st = new GUIStyle(smallStyle);
                st.normal.textColor = a.Discovered ? new Color(0.6f, 1f, 0.6f) : new Color(0.75f, 0.75f, 0.75f);
                GUI.Label(new Rect(rx, ry, right.width, rowH), line, st);
                ry += rowH;
            }

            float c = 6 * s;
            GUI.color = new Color(1f, 1f, 1f, 0.8f);
            GUI.DrawTexture(new Rect(Screen.width / 2f - c / 2f, Screen.height / 2f - c / 2f, c, c), whiteTex);
            GUI.color = old;

            if (Time.time < toastUntil && !string.IsNullOrEmpty(toastTitle))
            {
                float a = Mathf.Clamp01(toastUntil - Time.time);
                GUI.color = new Color(1f, 1f, 1f, a);
                float w = 900 * s;
                bool hasBody = !string.IsNullOrEmpty(toastBody);
                Rect box = new Rect((Screen.width - w) / 2f, Screen.height * 0.16f, w, (hasBody ? 130 : 70) * s);
                GUI.Box(box, GUIContent.none, panelStyle);
                var t = new GUIStyle(centerStyle) { fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(32 * s) };
                t.normal.textColor = new Color(1f, 0.95f, 0.55f);
                GUI.Label(new Rect(box.x + 10 * s, box.y + 8 * s, box.width - 20 * s, 50 * s), toastTitle, t);
                if (hasBody)
                    GUI.Label(new Rect(box.x + 20 * s, box.y + 58 * s, box.width - 40 * s, 66 * s), toastBody, centerStyle);
                GUI.color = old;
            }

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                GUI.Label(new Rect(0, Screen.height * 0.75f, Screen.width, 60 * s), "Clique na tela para continuar", centerStyle);
            }
        }

        void DrawWin(float s)
        {
            GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none, panelStyle);
            float w = 1100 * s;
            float x = (Screen.width - w) / 2f;
            float y = Screen.height * 0.2f;

            GUI.Label(new Rect(x, y, w, 100 * s), "Parabéns!", titleStyle);
            y += 110 * s;
            GUI.Label(new Rect(x, y, w, 60 * s), "Você conheceu a floresta por completo!", centerStyle);
            y += 70 * s;
            GUI.Label(new Rect(x, y, w, 60 * s), "...mas os três exploradores nunca foram encontrados.", centerStyle);
            y += 80 * s;

            string stats =
                "Áreas descobertas: " + areasDiscovered + " / " + areas.Count + "\n" +
                "Sementes douradas: " + seedsCollected + " / " + seeds.Count + "\n" +
                "Tempo: " + FormatTime(playTime);
            if (seedsCollected < seeds.Count)
                stats += "\n\nAinda há sementes escondidas... consegue achar todas?";
            else
                stats += "\n\nExploração 100% perfeita!";
            GUI.Label(new Rect(x, y, w, 240 * s), stats, centerStyle);
            y += 260 * s;

            float bw = 380 * s, bh = 70 * s, gap = 30 * s;
            float bx = (Screen.width - (bw * 2 + gap)) / 2f;
            if (GUI.Button(new Rect(bx, y, bw, bh), "Continuar explorando", buttonStyle)) ContinueExploring();
            if (GUI.Button(new Rect(bx + bw + gap, y, bw, bh), "Jogar de novo", buttonStyle)) RestartGame();
        }
    }
}
