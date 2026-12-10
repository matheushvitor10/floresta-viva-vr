using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlorestaRV.EditorTools
{
    public static class ForestSceneBuilder
    {
        const string Root = "Assets/FlorestaRV";
        const string MatFolder = Root + "/Materiais";
        const string SceneFolder = Root + "/Cenas";
        const string ScareFolder = Root + "/Sustos";

        const float WorldHalf = 90f;
        const float TeleportRange = 12f;
        const float SeedGazeRange = 6.5f;
        static readonly Vector3 SpawnPoint = new Vector3(0f, 0f, -74f);
        static readonly Color FogColor = new Color(0.62f, 0.76f, 0.74f);

        enum Col { None, Default, Mesh, Trigger }

        class Circle { public Vector2 c; public float r; public Circle(Vector2 c, float r) { this.c = c; this.r = r; } }
        class Segment { public Vector2 a, b; public Segment(Vector2 a, Vector2 b) { this.a = a; this.b = b; } }

        static bool vr;
        static Dictionary<string, Material> mats;
        static System.Random rng;
        static List<Circle> clearCircles;
        static List<Rect> clearRects;
        static List<Segment> paths;
        static List<Segment> hiddenPaths;
        static List<Vector3> anchorPositions;
        static List<Vector3> seedPositions;
        static Transform anchorsRoot;
        static Transform scaresRoot;
        static Font font;

        // menu

        [MenuItem("Floresta RV/Gerar Cena VR (Celular)", false, 0)]
        public static void GenerateVR() { Generate(true); }

        [MenuItem("Floresta RV/Gerar Cena PC (Teclado e Mouse)", false, 1)]
        public static void GeneratePC() { Generate(false); }

        static void Generate(bool vrMode)
        {
            string scenePath = SceneFolder + (vrMode ? "/Floresta_VR.unity" : "/Floresta.unity");
            if (!EditorUtility.DisplayDialog("Floresta RV",
                    "Isso vai criar (ou recriar) a cena:\n" + scenePath + "\n\nContinuar?",
                    "Gerar", "Cancelar"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(Root);
            EnsureFolder(MatFolder);
            EnsureFolder(SceneFolder);
            EnsureFolder(ScareFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            vr = vrMode;
            rng = new System.Random(2026);
            mats = new Dictionary<string, Material>();
            clearCircles = new List<Circle>();
            clearRects = new List<Rect>();
            paths = new List<Segment>();
            hiddenPaths = new List<Segment>();
            anchorPositions = new List<Vector3>();
            seedPositions = new List<Vector3>();
            font = GetFont();

            try
            {
                EditorUtility.DisplayProgressBar("Floresta RV", "Criando materiais...", 0.1f);
                CreateMaterials();

                EditorUtility.DisplayProgressBar("Floresta RV", "Luz e chão...", 0.2f);
                SetupLighting();
                Transform world = new GameObject("Mundo").transform;
                BuildGround(world);

                EditorUtility.DisplayProgressBar("Floresta RV", "Jogador e sustos...", 0.3f);
                anchorsRoot = new GameObject("Ancoras").transform;
                scaresRoot = new GameObject("Sustos").transform;
                var gm = new GameObject("GameManager").AddComponent<GameManager>();
                if (vr)
                {
                    gm.vrRig = BuildVRRig();
                    Anchor(SpawnPoint);
                    PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
                }
                else
                {
                    gm.player = BuildPlayer();
                }

                EditorUtility.DisplayProgressBar("Floresta RV", "Áreas da floresta...", 0.4f);
                Transform areasRoot = new GameObject("Areas").transform;
                Transform seedsRoot = new GameObject("Sementes").transform;
                BuildEntrance(areasRoot, seedsRoot);
                BuildClearing(areasRoot, seedsRoot);
                BuildLake(areasRoot, seedsRoot);
                BuildMushrooms(areasRoot, seedsRoot);
                BuildAncientTree(areasRoot, seedsRoot);
                BuildSwamp(areasRoot, seedsRoot);
                BuildWaterfall(areasRoot, seedsRoot);
                BuildCabin(areasRoot, seedsRoot);
                BuildMystery();

                EditorUtility.DisplayProgressBar("Floresta RV", "Trilhas...", 0.6f);
                BuildPaths(world);

                EditorUtility.DisplayProgressBar("Floresta RV", "Plantando árvores...", 0.75f);
                BuildVegetation(world);

                if (vr) ValidateAnchors();

                EditorUtility.DisplayProgressBar("Floresta RV", "Salvando...", 0.95f);
                EditorSceneManager.SaveScene(scene, scenePath);
                AddSceneToBuild(scenePath);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            EditorUtility.DisplayDialog("Floresta RV",
                "Cena gerada e salva em:\n" + scenePath + "\n\n" +
                (vr ? "No PC: clique na tela Game, olhe com o mouse e mire nos círculos azuis (ou clique). Tecla V mostra a tela dividida do óculos."
                    : "Aperte o botão Play para jogar!"),
                "Bora!");
        }

        // materiais

        static void CreateMaterials()
        {
            Mat("Grama", new Color(0.33f, 0.56f, 0.24f));
            Mat("GramaEscura", new Color(0.22f, 0.38f, 0.18f));
            Mat("Terra", new Color(0.50f, 0.37f, 0.23f));
            Mat("Tronco", new Color(0.40f, 0.27f, 0.16f));
            Mat("TroncoEscuro", new Color(0.24f, 0.18f, 0.13f));
            Mat("Folha1", new Color(0.18f, 0.50f, 0.20f));
            Mat("Folha2", new Color(0.30f, 0.62f, 0.22f));
            Mat("Folha3", new Color(0.12f, 0.40f, 0.18f));
            Mat("Pinheiro", new Color(0.09f, 0.32f, 0.20f));
            Mat("Arbusto", new Color(0.20f, 0.46f, 0.18f));
            Mat("Pedra", new Color(0.52f, 0.52f, 0.54f));
            Mat("PedraEscura", new Color(0.38f, 0.37f, 0.38f));
            Mat("Agua", new Color(0.18f, 0.50f, 0.78f), 0.9f);
            Mat("AguaPantano", new Color(0.20f, 0.27f, 0.14f), 0.85f);
            Mat("Madeira", new Color(0.62f, 0.44f, 0.26f));
            Mat("MadeiraVelha", new Color(0.27f, 0.20f, 0.14f));
            Mat("Cogumelo", new Color(0.86f, 0.16f, 0.12f), 0.3f);
            Mat("CogumeloSaltador", new Color(0.92f, 0.35f, 0.78f), 0.3f, new Color(0.35f, 0.08f, 0.3f));
            Mat("Haste", new Color(0.93f, 0.89f, 0.78f));
            Mat("Pinta", new Color(0.98f, 0.97f, 0.92f));
            Mat("VitoriaRegia", new Color(0.30f, 0.66f, 0.26f));
            Mat("Cristal", new Color(1f, 0.85f, 0.25f), 0.8f, new Color(1f, 0.65f, 0.1f) * 1.6f);
            Mat("CristalDescoberto", new Color(0.35f, 1f, 0.45f), 0.8f, new Color(0.2f, 1f, 0.35f) * 1.6f);
            Mat("CristalMisterio", new Color(0.55f, 0.2f, 0.85f), 0.8f, new Color(0.45f, 0.1f, 0.8f) * 1.4f);
            Mat("Semente", new Color(1f, 0.82f, 0.2f), 0.7f, new Color(0.9f, 0.6f, 0.05f) * 1.3f);
            Mat("Cachoeira", new Color(0.75f, 0.9f, 1f), 0.9f, new Color(0.25f, 0.4f, 0.5f));
            Mat("FlorRosa", new Color(0.92f, 0.35f, 0.55f));
            Mat("FlorAmarela", new Color(0.97f, 0.86f, 0.3f));
            Mat("FlorLilas", new Color(0.62f, 0.42f, 0.92f));
            Mat("Ancora", new Color(0.3f, 0.9f, 1f), 0.8f, new Color(0.1f, 0.7f, 1f) * 1.5f);
            Mat("AncoraLonge", new Color(0.25f, 0.35f, 0.45f), 0.5f, new Color(0.03f, 0.08f, 0.12f));
            Mat("Sombra", new Color(0.02f, 0.02f, 0.025f), 0f);
            Mat("OlhoVermelho", new Color(1f, 0.1f, 0.05f), 0.5f, new Color(1f, 0.05f, 0.02f) * 3f);
            Mat("Vela", new Color(0.95f, 0.92f, 0.8f), 0.2f, new Color(1f, 0.55f, 0.2f) * 0.8f);

            // Material sem luz (partículas, mira, tela preta do teleporte)
            mats["Particula"] = UnlitMat("Particula", null);
        }

        static Material UnlitMat(string name, Texture texture)
        {
            string path = MatFolder + "/" + name + ".mat";
            var shader = Shader.Find("Sprites/Default");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (shader != null) m.shader = shader;
            m.mainTexture = texture;
            m.color = Color.white;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Mat(string name, Color color, float smoothness = 0.1f, Color emission = default(Color))
        {
            string path = MatFolder + "/" + name + ".mat";
            Shader shader = LitShader();
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = shader;
            }

            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);

            if (emission.maxColorComponent > 0.001f)
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            EditorUtility.SetDirty(m);
            mats[name] = m;
            return m;
        }

        static Shader LitShader()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp != null)
            {
                Shader s = null;
                if (rp.GetType().Name.Contains("HD")) s = Shader.Find("HDRP/Lit");
                if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
                if (s == null) s = Shader.Find("HDRP/Lit");
                if (s != null) return s;
            }
            return Shader.Find("Standard");
        }

        static Material M(string name) { return mats[name]; }

        static Font GetFont()
        {
#if UNITY_2022_2_OR_NEWER
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
        }

        static Material[] ScareMaterials()
        {
            var list = new List<Material>();
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ScareFolder });
            var pathsFound = new List<string>();
            foreach (var g in guids) pathsFound.Add(AssetDatabase.GUIDToAssetPath(g));
            pathsFound.Sort();
            foreach (var p in pathsFound)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                if (tex == null) continue;
                string name = "Susto_" + System.IO.Path.GetFileNameWithoutExtension(p);
                list.Add(UnlitMat(name, tex));
            }
            if (list.Count == 0)
                Debug.LogWarning("[Floresta RV] Nenhuma foto encontrada em " + ScareFolder + ". O susto vai aparecer sem foto.");
            return list.ToArray();
        }

        // luz, chão

        static void SetupLighting()
        {
            var sunGO = new GameObject("Sol");
            var sun = sunGO.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.color = new Color(1f, 0.95f, 0.84f);
            sun.shadows = LightShadows.Soft;
            sunGO.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.52f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.24f, 0.16f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.011f;
            RenderSettings.fogColor = FogColor;
        }

        static void BuildGround(Transform world)
        {
            var ground = Prim(PrimitiveType.Plane, "Chao", world, Vector3.zero,
                new Vector3(WorldHalf * 2f / 10f, 1f, WorldHalf * 2f / 10f), "Grama");
            ground.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var walls = new GameObject("Limites").transform;
            walls.SetParent(world, false);
            float h = 40f, t = 2f, L = WorldHalf * 2f + 4f;
            Wall(walls, new Vector3(0, h / 2f, WorldHalf + t / 2f), new Vector3(L, h, t));
            Wall(walls, new Vector3(0, h / 2f, -WorldHalf - t / 2f), new Vector3(L, h, t));
            Wall(walls, new Vector3(WorldHalf + t / 2f, h / 2f, 0), new Vector3(t, h, L));
            Wall(walls, new Vector3(-WorldHalf - t / 2f, h / 2f, 0), new Vector3(t, h, L));
        }

        static void Wall(Transform parent, Vector3 pos, Vector3 size)
        {
            var go = new GameObject("Parede");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.AddComponent<BoxCollider>().size = size;
        }

        // jogadores

        static Camera NewCamera(string name, Transform parent, Vector3 localPos, bool mainTag)
        {
            var go = new GameObject(name);
            if (mainTag) go.tag = "MainCamera";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 300f;
            cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FogColor;
            return cam;
        }

        static CharacterController AddBody(GameObject go)
        {
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.4f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.06f;
            return cc;
        }

        static PlayerController BuildPlayer()
        {
            var go = new GameObject("Jogador");
            go.tag = "Player";
            go.transform.position = SpawnPoint + new Vector3(0, 0.1f, 0);
            AddBody(go);

            var cam = NewCamera("Camera", go.transform, new Vector3(0f, 1.6f, 0f), true);
            cam.gameObject.AddComponent<AudioListener>();

            var pc = go.AddComponent<PlayerController>();
            pc.cameraPivot = cam.transform;

            BuildJumpScare(cam.transform);
            clearCircles.Add(new Circle(new Vector2(SpawnPoint.x, SpawnPoint.z), 7f));
            return pc;
        }

        static VRRig BuildVRRig()
        {
            var go = new GameObject("JogadorVR");
            go.tag = "Player";
            go.transform.position = SpawnPoint;
            AddBody(go);

            var head = new GameObject("Cabeca").transform;
            head.SetParent(go.transform, false);
            head.localPosition = new Vector3(0f, 1.6f, 0f);
            head.gameObject.AddComponent<AudioListener>();

            var mono = NewCamera("CameraPC", head, Vector3.zero, true);
            var left = NewCamera("OlhoEsquerdo", head, new Vector3(-0.032f, 0f, 0f), true);
            var right = NewCamera("OlhoDireito", head, new Vector3(0.032f, 0f, 0f), false);
            left.rect = new Rect(0f, 0f, 0.5f, 1f);
            right.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            left.enabled = false;
            right.enabled = false;

            // Mira (ponto + anel que enche)
            var reticle = new GameObject("Mira").transform;
            reticle.SetParent(head, false);
            reticle.localPosition = new Vector3(0f, 0f, 2f);
            var dot = Prim(PrimitiveType.Sphere, "Ponto", reticle, reticle.position, Vector3.one, "Particula", Col.None, null, false);
            dot.transform.localPosition = Vector3.zero;
            dot.transform.localScale = Vector3.one;
            NoShadows(dot);
            var ringGO = new GameObject("Anel");
            ringGO.transform.SetParent(reticle, false);
            var ring = ringGO.AddComponent<LineRenderer>();
            ring.sharedMaterial = M("Particula");
            ring.useWorldSpace = false;
            ring.positionCount = 0;
            ring.widthMultiplier = 0.01f;
            ring.numCapVertices = 2;
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.receiveShadows = false;

            var gaze = head.gameObject.AddComponent<GazePointer>();
            gaze.reticle = reticle;
            gaze.reticleDot = dot.GetComponent<Renderer>();
            gaze.progressRing = ring;

            // Tela preta do teleporte
            var fade = Prim(PrimitiveType.Quad, "TelaPreta", head, head.position, Vector3.one, "Particula", Col.None, null, false);
            fade.transform.localPosition = new Vector3(0f, 0f, 0.12f);
            fade.transform.localRotation = Quaternion.identity;
            fade.transform.localScale = new Vector3(0.8f, 0.6f, 1f);
            NoShadows(fade);

            // Textos flutuantes
            var toast = HeadText(head, "Aviso", new Vector3(0f, 0.12f, 1.2f), 0.0055f, new Color(1f, 0.95f, 0.6f));
            var status = HeadText(head, "Status", new Vector3(0f, -0.24f, 1.2f), 0.004f, new Color(0.8f, 0.9f, 0.85f, 0.8f));

            // Botão "Jogar de novo"
            var button = new GameObject("BotaoJogarDeNovo");
            Prim(PrimitiveType.Cube, "Placa", button.transform, Vector3.zero, new Vector3(1.6f, 0.45f, 0.08f), "Madeira", Col.Default, null, false);
            var bt = Text3D(button.transform, "Texto", new Vector3(0f, 0f, -0.06f), "Jogar de novo", 0.022f, Color.white);
            bt.transform.localRotation = Quaternion.identity;
            button.AddComponent<GazeButton>();
            button.SetActive(false);
            fade.GetComponent<Renderer>().enabled = false;

            var rig = go.AddComponent<VRRig>();
            rig.head = head;
            rig.monoCamera = mono;
            rig.leftEye = left;
            rig.rightEye = right;
            rig.fadeRenderer = fade.GetComponent<Renderer>();
            rig.toastText = toast;
            rig.statusText = status;
            rig.restartButton = button;
            rig.teleportRange = TeleportRange;

            BuildJumpScare(head);
            clearCircles.Add(new Circle(new Vector2(SpawnPoint.x, SpawnPoint.z), 7f));
            return rig;
        }

        static TextMesh HeadText(Transform head, string name, Vector3 localPos, float size, Color color)
        {
            var tm = Text3D(head, name, localPos, "", size, color);
            tm.transform.localRotation = Quaternion.identity;
            return tm;
        }

        static TextMesh Text3D(Transform parent, string name, Vector3 localPos, string text, float characterSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = characterSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr == null) mr = go.AddComponent<MeshRenderer>();
            if (font != null) mr.sharedMaterial = font.material;
            return tm;
        }

        static void BuildJumpScare(Transform cameraParent)
        {
            var faces = ScareMaterials();
            var quad = Prim(PrimitiveType.Quad, "FotoDoSusto", cameraParent, cameraParent.position, Vector3.one,
                "Particula", Col.None, null, false);
            quad.transform.localPosition = new Vector3(0f, 0f, 0.45f);
            quad.transform.localRotation = Quaternion.identity;
            quad.transform.localScale = new Vector3(0.7f, 0.85f, 1f);
            if (faces.Length > 0) quad.GetComponent<Renderer>().sharedMaterial = faces[0];
            NoShadows(quad);

            var js = new GameObject("SustoControle").AddComponent<JumpScare>();
            js.transform.SetParent(scaresRoot, false);
            js.face = quad.transform;
            js.faceRenderer = quad.GetComponent<Renderer>();
            js.faces = faces;
            quad.SetActive(false);
        }

        static void NoShadows(GameObject go)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // âncoras (vr)

        static TeleportAnchor Anchor(Vector3 pos, Transform parent = null)
        {
            if (!vr) return null;
            var root = new GameObject("Ancora");
            root.transform.SetParent(parent != null ? parent : anchorsRoot, false);
            root.transform.position = pos;

            var disc = Prim(PrimitiveType.Cylinder, "Disco", root.transform, pos + new Vector3(0, 0.03f, 0),
                new Vector3(1.2f, 0.02f, 1.2f), "AncoraLonge", Col.None, null, false);
            NoShadows(disc);
            var gem = Prim(PrimitiveType.Cube, "Gema", root.transform, pos + new Vector3(0, 1.0f, 0),
                Vector3.one * 0.35f, "AncoraLonge", Col.None, Quaternion.Euler(45f, 0f, 45f), false);
            NoShadows(gem);

            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.4f, 2f, 1.4f);
            box.center = new Vector3(0f, 1f, 0f);

            var a = root.AddComponent<TeleportAnchor>();
            a.glowRenderers = new Renderer[] { disc.GetComponent<Renderer>(), gem.GetComponent<Renderer>() };
            a.inRangeMaterial = M("Ancora");
            a.outOfRangeMaterial = M("AncoraLonge");
            a.gem = gem.transform;

            anchorPositions.Add(pos);
            clearCircles.Add(new Circle(new Vector2(pos.x, pos.z), 1.8f));
            return a;
        }

        static void Chain(Vector3 a, Vector3 b, int segments, bool includeEnd)
        {
            if (!vr) return;
            int last = includeEnd ? segments : segments - 1;
            for (int k = 1; k <= last; k++) Anchor(Vector3.Lerp(a, b, (float)k / segments));
        }

        static void ValidateAnchors()
        {
            int n = anchorPositions.Count;
            int start = 0;
            for (int i = 0; i < n; i++)
                if (Vector3.Distance(anchorPositions[i], SpawnPoint) < Vector3.Distance(anchorPositions[start], SpawnPoint)) start = i;

            var seen = new bool[n];
            var queue = new Queue<int>();
            queue.Enqueue(start);
            seen[start] = true;
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                for (int j = 0; j < n; j++)
                {
                    if (seen[j] || Vector3.Distance(anchorPositions[i], anchorPositions[j]) > TeleportRange) continue;
                    seen[j] = true;
                    queue.Enqueue(j);
                }
            }
            int bad = 0;
            for (int i = 0; i < n; i++)
                if (!seen[i]) { bad++; Debug.LogWarning("[Floresta RV] Âncora inalcançável em " + anchorPositions[i]); }

            foreach (var s in seedPositions)
            {
                bool ok = false;
                foreach (var a in anchorPositions)
                    if (Vector3.Distance(a + Vector3.up * 1.6f, s) <= SeedGazeRange) { ok = true; break; }
                if (!ok) { bad++; Debug.LogWarning("[Floresta RV] Semente longe de qualquer âncora em " + s); }
            }
            Debug.Log("[Floresta RV] " + n + " âncoras e " + seedPositions.Count + " sementes criadas. Problemas: " + bad);
        }

        // áreas

        static DiscoveryArea Area(Transform parent, int order, string name, string description,
            Vector3 basePos, float triggerRadius, Vector3 respawnOffset, float respawnYaw, bool mystery = false)
        {
            var root = new GameObject("Area " + order + " - " + name);
            root.transform.SetParent(parent, false);
            root.transform.position = basePos;

            float crystalH = mystery ? 1.3f : 2.0f;
            float labelH = mystery ? 2.2f : 3.5f;
            string crystalMat = mystery ? "CristalMisterio" : "Cristal";

            Prim(PrimitiveType.Cylinder, "Pedestal", root.transform, basePos + new Vector3(0, 0.15f, 0),
                new Vector3(1.6f, 0.15f, 1.6f), "PedraEscura", Col.Mesh);

            var pivot = new GameObject("Cristal").transform;
            pivot.SetParent(root.transform, false);
            pivot.position = basePos + new Vector3(0, crystalH, 0);
            var crystal = Prim(PrimitiveType.Cube, "Gema", pivot, pivot.position, Vector3.one * (mystery ? 0.45f : 0.7f), crystalMat,
                Col.None, Quaternion.Euler(45f, 0f, 45f), false);

            var indicators = new List<Renderer> { crystal.GetComponent<Renderer>() };
            if (!mystery)
            {
                var beam = Prim(PrimitiveType.Cylinder, "FeixeDeLuz", root.transform, basePos + new Vector3(0, 22f, 0),
                    new Vector3(0.22f, 20f, 0.22f), "Cristal", Col.None, null, false);
                NoShadows(beam);
                indicators.Add(beam.GetComponent<Renderer>());
            }

            var lightGO = new GameObject("Luz");
            lightGO.transform.SetParent(root.transform, false);
            lightGO.transform.position = basePos + new Vector3(0, crystalH + 0.6f, 0);
            var light = lightGO.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = mystery ? 4f : 9f;
            light.intensity = mystery ? 1.2f : 2f;
            light.color = mystery ? new Color(0.6f, 0.3f, 1f) : new Color(1f, 0.8f, 0.35f);

            var label = Text3D(root.transform, "Placa", Vector3.zero, "?", 0.06f, Color.white);
            label.fontSize = 100;
            label.transform.position = basePos + new Vector3(0, labelH, 0);
            label.gameObject.AddComponent<Billboard>();

            var respawn = new GameObject("PontoDeRetorno").transform;
            respawn.SetParent(root.transform, false);
            respawn.position = basePos + respawnOffset + new Vector3(0, 0.3f, 0);
            respawn.rotation = Quaternion.Euler(0f, respawnYaw, 0f);

            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = triggerRadius;
            trigger.center = new Vector3(0, 1f, 0);

            var area = root.AddComponent<DiscoveryArea>();
            area.areaName = name;
            area.description = description;
            area.order = order;
            area.indicators = indicators.ToArray();
            area.discoveredMaterial = M("CristalDescoberto");
            area.beaconLight = light;
            area.label = label;
            area.crystal = pivot;
            area.respawnPoint = respawn;

            // No VR, cada área tem uma âncora no ponto de retorno
            Anchor(basePos + respawnOffset);
            return area;
        }

        static void Seed(Transform parent, Vector3 pos)
        {
            var go = Prim(PrimitiveType.Sphere, "SementeDourada", parent, pos, new Vector3(0.35f, 0.5f, 0.35f),
                "Semente", Col.Trigger, null, false);
            go.GetComponent<SphereCollider>().radius = 1.6f;
            NoShadows(go);
            go.AddComponent<Collectible>().gazeRange = SeedGazeRange;
            clearCircles.Add(new Circle(new Vector2(pos.x, pos.z), 1.5f));
            seedPositions.Add(pos);
        }

        static void Scare(Vector3 pos, int index, float delay, float radius)
        {
            var go = new GameObject("Susto " + (index + 1));
            go.transform.SetParent(scaresRoot, false);
            go.transform.position = pos;
            var sc = go.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = radius;
            var z = go.AddComponent<ScareZone>();
            z.scareIndex = index;
            z.delay = delay;
            z.radius = radius;
        }

        // entrada
        static void BuildEntrance(Transform areas, Transform seeds)
        {
            Vector3 c = new Vector3(0f, 0f, -64f);
            Area(areas, 1, "Entrada da Floresta",
                "O começo da trilha. Os cristais de luz marcam cada lugar especial da floresta.",
                c, 4f, new Vector3(0, 0, -2f), 0f);

            var arch = new GameObject("Portal").transform;
            arch.SetParent(areas, false);
            Prim(PrimitiveType.Cube, "Poste", arch, new Vector3(-3.2f, 2.5f, -58f), new Vector3(0.6f, 5f, 0.6f), "Madeira");
            Prim(PrimitiveType.Cube, "Poste", arch, new Vector3(3.2f, 2.5f, -58f), new Vector3(0.6f, 5f, 0.6f), "Madeira");
            Prim(PrimitiveType.Cube, "Viga", arch, new Vector3(0f, 5.2f, -58f), new Vector3(8f, 0.6f, 0.7f), "Madeira");

            Seed(seeds, new Vector3(2.2f, 1f, -45f));
            clearCircles.Add(new Circle(new Vector2(c.x, c.z), 7f));
            paths.Add(new Segment(new Vector2(0, -78), new Vector2(0, -15)));

            // Trilha de âncoras até a clareira
            Chain(new Vector3(0, 0, -66f), new Vector3(0, 0, -17.5f), 6, false);
        }

        // clareira
        static void BuildClearing(Transform areas, Transform seeds)
        {
            Vector3 c = new Vector3(0f, 0f, -15f);
            Area(areas, 2, "Clareira dos Vagalumes",
                "Um campo aberto no coração da floresta. À noite, milhares de vagalumes dançam aqui.",
                c, 5f, new Vector3(0, 0, -2.5f), 0f);

            var root = new GameObject("Clareira").transform;
            root.SetParent(areas, false);

            // Tocos e pedra para escalar
            Prim(PrimitiveType.Cylinder, "Toco", root, new Vector3(5.5f, 0.45f, -17.3f), new Vector3(1.4f, 0.45f, 1.4f), "Tronco", Col.Mesh);
            Prim(PrimitiveType.Cylinder, "Toco", root, new Vector3(8.3f, 0.95f, -18.5f), new Vector3(1.4f, 0.95f, 1.4f), "Tronco", Col.Mesh);
            Prim(PrimitiveType.Cube, "Rocha", root, new Vector3(11f, 1.5f, -19.7f), new Vector3(3f, 3f, 3f), "Pedra", Col.Default, Quaternion.Euler(0, 20, 0));
            Seed(seeds, new Vector3(11f, 4f, -19.7f));
            Anchor(new Vector3(8.3f, 1.9f, -18.5f));
            Anchor(new Vector3(11f, 3f, -19.7f));

            // Troncos caídos
            Prim(PrimitiveType.Cube, "TroncoCaido", root, new Vector3(-7f, 0.3f, -9f), new Vector3(4f, 0.6f, 0.7f), "Tronco", Col.Default, Quaternion.Euler(0, 30, 0));
            Prim(PrimitiveType.Cube, "TroncoCaido", root, new Vector3(-8f, 0.3f, -20f), new Vector3(3.5f, 0.6f, 0.7f), "Tronco", Col.Default, Quaternion.Euler(0, -40, 0));

            for (int i = 0; i < 5; i++)
            {
                float a = (i * 72f + 18f) * Mathf.Deg2Rad;
                Seed(seeds, c + new Vector3(Mathf.Cos(a) * 6.5f, 1f, Mathf.Sin(a) * 6.5f));
            }

            for (int i = 0; i < 60; i++)
            {
                float a = R(0f, Mathf.PI * 2f);
                float d = R(3f, 13f);
                Flower(root, new Vector3(c.x + Mathf.Cos(a) * d, 0f, c.z + Mathf.Sin(a) * d));
            }

            Particles(root, "Vagalumes", c + new Vector3(0, 1.8f, 0), new Vector3(26f, 3f, 26f),
                new Color(1f, 0.95f, 0.4f), 20f, 0.06f, 0.13f, 0.25f, 0.6f);

            clearCircles.Add(new Circle(new Vector2(c.x, c.z), 15f));
        }

        // lago
        static void BuildLake(Transform areas, Transform seeds)
        {
            var root = new GameObject("Lago").transform;
            root.SetParent(areas, false);

            Vector2 lc = new Vector2(-50f, -5f);
            var water = Prim(PrimitiveType.Cube, "Agua", root, new Vector3(lc.x, 0.05f, lc.y), new Vector3(36f, 0.3f, 30f), "Agua", Col.Trigger);
            NoShadows(water);
            water.AddComponent<KillZone>().message = "Splash! Você caiu no lago.";

            Prim(PrimitiveType.Cylinder, "Ilha", root, new Vector3(lc.x, 0.35f, lc.y), new Vector3(10f, 0.35f, 10f), "Grama", Col.Mesh);
            MakeTree(root, new Vector3(lc.x - 2.8f, 0.7f, lc.y - 2.5f), 0);

            float[] xs = { -34.6f, -37.4f, -40.2f, -43.0f };
            for (int i = 0; i < xs.Length; i++)
            {
                float z = lc.y + (i % 2 == 0 ? 1.2f : -1.2f);
                Prim(PrimitiveType.Cylinder, "PedraDoLago", root, new Vector3(xs[i], 0.3f, z), new Vector3(1.8f, 0.3f, 1.8f), "Pedra", Col.Mesh);
                Anchor(new Vector3(xs[i], 0.6f, z));
            }
            Seed(seeds, new Vector3(-40.2f, 1.6f, lc.y + 1.2f));

            Prim(PrimitiveType.Cylinder, "PedraDoLago", root, new Vector3(lc.x, 0.3f, 2.8f), new Vector3(1.8f, 0.3f, 1.8f), "Pedra", Col.Mesh);
            Prim(PrimitiveType.Cylinder, "PedraDoLago", root, new Vector3(lc.x, 0.3f, 5.6f), new Vector3(1.8f, 0.3f, 1.8f), "Pedra", Col.Mesh);
            Anchor(new Vector3(lc.x, 0.6f, 2.8f));
            Anchor(new Vector3(lc.x, 0.6f, 5.6f));
            Seed(seeds, new Vector3(lc.x, 1.6f, 5.6f));
            Scare(new Vector3(lc.x, 1.6f, 5.6f), 2, 0.8f, 1.3f); // susto 3: na pedra mais afastada

            for (int i = 0; i < 18; i++)
            {
                Vector3 p = new Vector3(R(lc.x - 16f, lc.x + 16f), 0.21f, R(lc.y - 13f, lc.y + 13f));
                if (Vector2.Distance(new Vector2(p.x, p.z), lc) < 6.5f) continue;
                float s = R(0.8f, 1.6f);
                Prim(PrimitiveType.Cylinder, "VitoriaRegia", root, p, new Vector3(s, 0.01f, s), "VitoriaRegia", Col.None);
            }

            Area(areas, 3, "Lago Cristalino",
                "Águas tão limpas que dá para ver o fundo. Os animais da floresta vêm beber aqui.",
                new Vector3(lc.x, 0.7f, lc.y), 3.5f, new Vector3(-2f, 0, 0), 90f);

            clearRects.Add(Rect.MinMaxRect(-71f, -23f, -29f, 13f));
            paths.Add(new Segment(new Vector2(0, -15), new Vector2(-30f, -5f)));
            Chain(new Vector3(0, 0, -17.5f), new Vector3(-30f, 0, -5f), 4, true);
        }

        // cogumelos
        static void BuildMushrooms(Transform areas, Transform seeds)
        {
            var root = new GameObject("Bosque dos Cogumelos").transform;
            root.SetParent(areas, false);

            Vector3 pad = new Vector3(42f, 0f, -12f);
            Prim(PrimitiveType.Cylinder, "HasteSaltador", root, pad + new Vector3(0, 0.3f, 0), new Vector3(0.6f, 0.3f, 0.6f), "Haste", Col.Default, null, false);
            var padCap = Prim(PrimitiveType.Cylinder, "ChapeuSaltador", root, pad + new Vector3(0, 0.7f, 0), new Vector3(2.4f, 0.2f, 2.4f), "CogumeloSaltador", Col.Mesh, null, false);
            var jumpGO = new GameObject("Impulso");
            jumpGO.transform.SetParent(root, false);
            jumpGO.transform.position = pad + new Vector3(0, 1.4f, 0);
            var box = jumpGO.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(3f, 1.2f, 3f);
            var jp = jumpGO.AddComponent<JumpPad>();
            jp.launchSpeed = 17f;
            jp.visual = padCap.transform;

            Vector4[] caps =
            {
                new Vector4(48f, -12f, 5.0f, 2.2f),
                new Vector4(52f, -8f, 6.2f, 2.2f),
                new Vector4(55.5f, -3.5f, 7.4f, 2.2f),
                new Vector4(54f, 1.5f, 8.6f, 2.2f),
                new Vector4(49.5f, 4.5f, 9.8f, 3.0f),
            };
            for (int i = 0; i < caps.Length; i++)
            {
                var cp = caps[i];
                GiantMushroom(root, new Vector3(cp.x, 0f, cp.y), cp.z, cp.w);
                if (i < caps.Length - 1) Anchor(new Vector3(cp.x, cp.z, cp.y));
            }

            Seed(seeds, new Vector3(52f, 7.2f, -8f));
            Seed(seeds, new Vector3(54f, 9.6f, 1.5f));
            Seed(seeds, new Vector3(40f, 1f, -15f));

            for (int i = 0; i < 60; i++)
            {
                Vector3 p = new Vector3(R(36f, 66f), 0f, R(-20f, 12f));
                bool blocked = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(pad.x, pad.z)) < 2.5f
                               || Vector2.Distance(new Vector2(p.x, p.z), new Vector2(38f, -12f)) < 2f;
                foreach (var cp in caps)
                    if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(cp.x, cp.y)) < cp.w + 0.8f) blocked = true;
                if (blocked) continue;
                float h = R(0.3f, 1.2f);
                float r = h * R(0.8f, 1.4f);
                Prim(PrimitiveType.Cylinder, "HastePequena", root, p + new Vector3(0, h / 2f, 0), new Vector3(r * 0.3f, h / 2f, r * 0.3f), "Haste", Col.None);
                Prim(PrimitiveType.Sphere, "ChapeuPequeno", root, p + new Vector3(0, h, 0), new Vector3(r, r * 0.45f, r), i % 3 == 0 ? "CogumeloSaltador" : "Cogumelo", Col.None);
            }

            Area(areas, 4, "Bosque dos Cogumelos",
                "Cogumelos gigantes do tamanho de casas! Lá de cima dá para ver o pântano.",
                new Vector3(49.5f, 9.8f, 4.5f), 3f, new Vector3(0, 0, 2f), 180f);

            clearCircles.Add(new Circle(new Vector2(51f, -4f), 17f));
            paths.Add(new Segment(new Vector2(0, -15), new Vector2(38f, -12f)));
            Chain(new Vector3(0, 0, -17.5f), new Vector3(38f, 0, -12f), 5, true);
        }

        static void GiantMushroom(Transform parent, Vector3 basePos, float top, float radius)
        {
            float capT = 0.8f;
            float stemH = top - capT;
            Prim(PrimitiveType.Cylinder, "Haste", parent, basePos + new Vector3(0, stemH / 2f, 0),
                new Vector3(radius * 0.4f, stemH / 2f, radius * 0.4f), "Haste");
            Prim(PrimitiveType.Cylinder, "Chapeu", parent, basePos + new Vector3(0, top - capT / 2f, 0),
                new Vector3(radius * 2f, capT / 2f, radius * 2f), "Cogumelo", Col.Mesh);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad + 0.3f;
                Vector3 p = basePos + new Vector3(Mathf.Cos(a) * radius * 0.92f, top - capT / 2f, Mathf.Sin(a) * radius * 0.92f);
                Prim(PrimitiveType.Sphere, "Pinta", parent, p, Vector3.one * 0.45f, "Pinta", Col.None);
            }
        }

        // árvore anciã
        static void BuildAncientTree(Transform areas, Transform seeds)
        {
            var root = new GameObject("Arvore Ancia").transform;
            root.SetParent(areas, false);
            Vector3 c = new Vector3(0f, 0f, 45f);

            Prim(PrimitiveType.Cylinder, "TroncoGigante", root, c + new Vector3(0, 15f, 0), new Vector3(7f, 15f, 7f), "Tronco");
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f;
                Vector3 dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Prim(PrimitiveType.Cube, "Raiz", root, c + dir * 4f + Vector3.up * 0.3f, new Vector3(1.2f, 1.2f, 4f), "Tronco", Col.None,
                    Quaternion.Euler(-15f, a, 0));
            }
            Prim(PrimitiveType.Sphere, "Copa", root, c + new Vector3(0, 34f, 0), new Vector3(20f, 12f, 20f), "Folha3", Col.None);
            Prim(PrimitiveType.Sphere, "Copa", root, c + new Vector3(6f, 31f, 3f), new Vector3(12f, 9f, 12f), "Folha1", Col.None);
            Prim(PrimitiveType.Sphere, "Copa", root, c + new Vector3(-6f, 32f, -3f), new Vector3(13f, 9f, 13f), "Folha1", Col.None);
            Prim(PrimitiveType.Sphere, "Copa", root, c + new Vector3(0f, 38f, 0f), new Vector3(12f, 8f, 12f), "Folha2", Col.None);

            // Plataformas em espiral (no VR tem âncora em uma sim, outra não)
            int count = 18;
            float spiralRadius = 7f;
            for (int i = 0; i < count; i++)
            {
                float ang = (-90f + 35f * i) * Mathf.Deg2Rad;
                float topY = 1.0f + 1.1f * i;
                Vector3 top = c + new Vector3(Mathf.Cos(ang) * spiralRadius, topY, Mathf.Sin(ang) * spiralRadius);
                Prim(PrimitiveType.Cube, "Plataforma " + (i + 1), root, top - new Vector3(0, 0.2f, 0), new Vector3(2.5f, 0.4f, 2.5f), "Madeira", Col.Default,
                    Quaternion.Euler(0, -ang * Mathf.Rad2Deg, 0));
                if (i % 2 == 0) Anchor(top);
                if (i == 5 || i == 11 || i == 16) Seed(seeds, top + new Vector3(0, 1f, 0));
            }

            Prim(PrimitiveType.Cylinder, "Mirante", root, c + new Vector3(0, 20.75f, 0), new Vector3(10.6f, 0.25f, 10.6f), "Madeira", Col.Mesh);
            Seed(seeds, c + new Vector3(0, 22f, 4.4f));

            // Placa misteriosa no caminho
            Sign(new Vector3(4.5f, 0f, 30.5f), new Vector3(0f, 0f, 25f), "NÃO SIGA\nPARA O LESTE");

            Vector3 beacon = c + new Vector3(Mathf.Cos(110f * Mathf.Deg2Rad) * 4.4f, 21f, Mathf.Sin(110f * Mathf.Deg2Rad) * 4.4f);
            Vector3 deck = c + new Vector3(Mathf.Cos(150f * Mathf.Deg2Rad) * 4.4f, 21f, Mathf.Sin(150f * Mathf.Deg2Rad) * 4.4f);
            Area(areas, 5, "Árvore Anciã",
                "A árvore mais velha da floresta. Lá de cima dá para ver todos os cantos do mapa!",
                beacon, 3.5f, deck - beacon, 270f);

            clearCircles.Add(new Circle(new Vector2(c.x, c.z), 14f));
            paths.Add(new Segment(new Vector2(0, -15), new Vector2(0, 36f)));
            Chain(new Vector3(0, 0, -17.5f), new Vector3(0, 0, 34f), 6, true);
        }

        static void Sign(Vector3 pos, Vector3 readFrom, string text)
        {
            var root = new GameObject("Placa Misteriosa").transform;
            Vector3 dir = pos - readFrom;
            dir.y = 0f;
            dir.Normalize();
            Quaternion rot = Quaternion.LookRotation(dir);
            Prim(PrimitiveType.Cube, "Poste", root, pos + new Vector3(0, 0.8f, 0), new Vector3(0.15f, 1.6f, 0.15f), "MadeiraVelha");
            Prim(PrimitiveType.Cube, "Tabua", root, pos + new Vector3(0, 1.55f, 0), new Vector3(1.5f, 0.7f, 0.06f), "MadeiraVelha", Col.Default, rot);
            var tm = Text3D(root, "Texto", Vector3.zero, text, 0.02f, new Color(0.85f, 0.15f, 0.1f));
            tm.transform.position = pos + new Vector3(0, 1.55f, 0) - dir * 0.05f;
            tm.transform.rotation = rot;
        }

        // pântano
        static void BuildSwamp(Transform areas, Transform seeds)
        {
            var root = new GameObject("Pantano").transform;
            root.SetParent(areas, false);

            var water = Prim(PrimitiveType.Cube, "AguaPantano", root, new Vector3(47f, 0.05f, -50f), new Vector3(34f, 0.3f, 24f), "AguaPantano", Col.Trigger);
            NoShadows(water);
            water.AddComponent<KillZone>().message = "Eca! Você caiu no pântano.";

            Pad(root, new Vector3(33.5f, 0f, -50f));
            Pad(root, new Vector3(36.6f, 0f, -48.6f));
            Seed(seeds, new Vector3(36.6f, 1.5f, -48.6f));

            // Plataforma móvel (com âncora que se move junto)
            var mpRoot = new GameObject("TroncoFlutuante");
            mpRoot.transform.SetParent(root, false);
            mpRoot.transform.position = new Vector3(40.2f, 0.3f, -48.6f);
            Prim(PrimitiveType.Cube, "Tabua", mpRoot.transform, mpRoot.transform.position, new Vector3(2.4f, 0.4f, 2.4f), "Madeira", Col.Default, null, false);
            var mov = mpRoot.AddComponent<MovingPlatform>();
            mov.offset = new Vector3(6f, 0f, 0f);
            mov.cycleDuration = 6f;
            Anchor(new Vector3(40.2f, 0.5f, -48.6f), mpRoot.transform);

            Pad(root, new Vector3(49f, 0f, -48.6f));
            Pad(root, new Vector3(51.8f, 0f, -51.4f));
            Seed(seeds, new Vector3(51.8f, 1.5f, -51.4f));

            Prim(PrimitiveType.Cylinder, "IlhaPantano", root, new Vector3(58.5f, 0.35f, -51.4f), new Vector3(7f, 0.35f, 7f), "GramaEscura", Col.Mesh);

            for (int i = 0; i < 14; i++)
            {
                Vector3 p;
                int side = i % 4;
                if (side == 0) p = new Vector3(R(30f, 64f), 0f, -36f + R(-1f, 1f));
                else if (side == 1) p = new Vector3(R(30f, 64f), 0f, -64f + R(-1f, 1f));
                else if (side == 2) p = new Vector3(66f + R(-1f, 1f), 0f, R(-62f, -38f));
                else p = new Vector3(R(32f, 54f), 0f, rng.Next(2) == 0 ? R(-60f, -56f) : R(-43f, -40f));
                DeadTree(root, p, side == 3);
            }

            Area(areas, 6, "Pântano Sombrio",
                "Um lugar úmido e silencioso demais. Alguém esteve aqui antes de você...",
                new Vector3(58.5f, 0.7f, -51.4f), 2.8f, new Vector3(1.8f, 0, 0), 270f);
            Scare(new Vector3(59.4f, 1.7f, -51.4f), 0, 1.8f, 3f); // susto 1: na ilha do pântano

            clearRects.Add(Rect.MinMaxRect(27f, -65f, 67f, -35f));
            paths.Add(new Segment(new Vector2(0, -15), new Vector2(29f, -50f)));
            Chain(new Vector3(0, 0, -17.5f), new Vector3(29.5f, 0, -50f), 5, true);
        }

        static void Pad(Transform parent, Vector3 p)
        {
            Prim(PrimitiveType.Cylinder, "FolhaFlutuante", parent, p + new Vector3(0, 0.25f, 0), new Vector3(2.4f, 0.25f, 2.4f), "VitoriaRegia", Col.Mesh);
            Anchor(p + new Vector3(0, 0.5f, 0));
        }

        static void DeadTree(Transform parent, Vector3 p, bool inWater)
        {
            float h = R(3f, 7f);
            Prim(PrimitiveType.Cylinder, "TroncoSeco", parent, p + new Vector3(0, h / 2f, 0), new Vector3(0.5f, h / 2f, 0.5f), "TroncoEscuro",
                inWater ? Col.None : Col.Default);
            for (int b = 0; b < 2; b++)
            {
                float y = h * R(0.5f, 0.85f);
                Prim(PrimitiveType.Cube, "Galho", parent, p + new Vector3(0, y, 0), new Vector3(0.2f, 0.2f, R(1.5f, 2.5f)), "TroncoEscuro", Col.None,
                    Quaternion.Euler(R(-40f, -20f), R(0f, 360f), 0f));
            }
        }

        // cachoeira
        static void BuildWaterfall(Transform areas, Transform seeds)
        {
            var root = new GameObject("Cachoeira").transform;
            root.SetParent(areas, false);

            Prim(PrimitiveType.Cube, "Penhasco", root, new Vector3(-55f, 5f, -62f), new Vector3(16f, 10f, 10f), "Pedra");
            Prim(PrimitiveType.Cube, "RochaTopo", root, new Vector3(-60f, 10.6f, -65f), new Vector3(3f, 1.2f, 2.5f), "PedraEscura", Col.Default, Quaternion.Euler(0, 25, 0));
            MakeTree(root, new Vector3(-58.5f, 10f, -59f), 1);
            MakeTree(root, new Vector3(-51f, 10f, -65f), 2);

            for (int i = 0; i < 8; i++)
            {
                float top = 1.2f * (i + 1);
                float x = -41f - 3f * i;
                Prim(PrimitiveType.Cube, "Degrau " + (i + 1), root, new Vector3(x, top / 2f, -55f), new Vector3(2.2f, top, 2.2f), "PedraEscura");
                if (i % 2 == 1) Anchor(new Vector3(x, top, -55f));
                if (i == 3) Seed(seeds, new Vector3(x, top + 1f, -55f));
            }

            var fall = Prim(PrimitiveType.Cube, "QuedaDagua", root, new Vector3(-46.9f, 5f, -62f), new Vector3(0.2f, 10f, 4f), "Cachoeira", Col.None);
            NoShadows(fall);
            Prim(PrimitiveType.Cylinder, "Poco", root, new Vector3(-44f, 0.03f, -62f), new Vector3(6f, 0.03f, 6f), "Agua", Col.None);
            Particles(root, "Nevoa", new Vector3(-45.5f, 0.5f, -62f), new Vector3(2f, 0.5f, 4f),
                new Color(0.9f, 0.95f, 1f, 0.6f), 25f, 0.15f, 0.35f, 1.2f, 0.4f);

            Seed(seeds, new Vector3(-40f, 1f, -57f));
            Seed(seeds, new Vector3(-61.5f, 12f, -65.5f));
            Anchor(new Vector3(-57.5f, 10f, -64f));

            Area(areas, 7, "Cachoeira Escondida",
                "Do alto do penhasco nasce uma cachoeira. O barulho da água esconde outros barulhos...",
                new Vector3(-55f, 10f, -62f), 3.5f, new Vector3(0, 0, 2f), 90f);

            clearCircles.Add(new Circle(new Vector2(-52f, -59f), 15f));
            paths.Add(new Segment(new Vector2(0, -15), new Vector2(-37f, -53f)));
            Chain(new Vector3(0, 0, -17.5f), new Vector3(-37f, 0, -53f), 6, true);
        }

        // cabana abandonada (área secreta)
        static void BuildCabin(Transform areas, Transform seeds)
        {
            var root = new GameObject("Cabana Abandonada").transform;
            root.SetParent(areas, false);

            Prim(PrimitiveType.Cube, "Piso", root, new Vector3(62f, 0.1f, 58f), new Vector3(6.2f, 0.2f, 5.2f), "MadeiraVelha");
            Prim(PrimitiveType.Cube, "ParedeFundo", root, new Vector3(64.95f, 1.7f, 58f), new Vector3(0.3f, 3.2f, 5.2f), "MadeiraVelha");
            Prim(PrimitiveType.Cube, "ParedeFrente", root, new Vector3(59.05f, 1.7f, 56.35f), new Vector3(0.3f, 3.2f, 1.9f), "MadeiraVelha");
            Prim(PrimitiveType.Cube, "ParedeFrente", root, new Vector3(59.05f, 1.7f, 59.65f), new Vector3(0.3f, 3.2f, 1.9f), "MadeiraVelha");
            Prim(PrimitiveType.Cube, "Verga", root, new Vector3(59.05f, 2.85f, 58f), new Vector3(0.3f, 0.9f, 1.4f), "MadeiraVelha");
            Prim(PrimitiveType.Cube, "ParedeNorte", root, new Vector3(62f, 1.7f, 60.45f), new Vector3(6.2f, 3.2f, 0.3f), "MadeiraVelha");
            Prim(PrimitiveType.Cube, "ParedeSul", root, new Vector3(62f, 1.7f, 55.55f), new Vector3(6.2f, 3.2f, 0.3f), "MadeiraVelha");
            Prim(PrimitiveType.Cube, "Telhado", root, new Vector3(62f, 3.45f, 58f), new Vector3(7f, 0.3f, 6.2f), "TroncoEscuro", Col.Default, Quaternion.Euler(0, 0, 4f));
            Prim(PrimitiveType.Cube, "PortaCaida", root, new Vector3(58.4f, 0.6f, 55.8f), new Vector3(0.08f, 2.2f, 1.2f), "MadeiraVelha", Col.None, Quaternion.Euler(10f, 25f, 65f));

            Prim(PrimitiveType.Cube, "Mesa", root, new Vector3(63.9f, 0.575f, 59.4f), new Vector3(1.2f, 0.75f, 0.8f), "Madeira");
            Prim(PrimitiveType.Cube, "CadeiraCaida", root, new Vector3(62.9f, 0.45f, 59.9f), new Vector3(0.5f, 0.5f, 0.5f), "Madeira", Col.None, Quaternion.Euler(0, 30, 80));
            Prim(PrimitiveType.Cylinder, "Vela", root, new Vector3(63.6f, 1.07f, 59.3f), new Vector3(0.08f, 0.12f, 0.08f), "Vela", Col.None);

            var candleLight = new GameObject("LuzDaVela");
            candleLight.transform.SetParent(root, false);
            candleLight.transform.position = new Vector3(63.6f, 1.45f, 59.3f);
            var cl = candleLight.AddComponent<Light>();
            cl.type = LightType.Point;
            cl.color = new Color(1f, 0.55f, 0.2f);
            cl.range = 6f;
            cl.intensity = 1.6f;
            candleLight.AddComponent<FlickerLight>();

            var note = Text3D(root, "Bilhete", Vector3.zero, "DIA 7\nEles estão nas árvores.\nNão olhe para trás.", 0.012f, new Color(0.9f, 0.85f, 0.7f));
            note.transform.position = new Vector3(63.7f, 1.55f, 59.2f);
            note.gameObject.AddComponent<Billboard>();

            Seed(seeds, new Vector3(64.2f, 1.2f, 56.6f));

            Area(areas, 8, "Cabana Abandonada",
                "Ninguém mora aqui há anos... mas a vela ainda está acesa.",
                new Vector3(61.2f, 0.2f, 59.3f), 2.8f, new Vector3(1.3f, 0f, -1.3f), 270f, true);
            Scare(new Vector3(62.5f, 1.2f, 58f), 1, 3f, 1.6f); // susto 2: dentro da cabana

            // Trilha escondida (sem caminho de terra) da Árvore Anciã até a cabana
            Vector3[] trail =
            {
                new Vector3(0f, 0f, 34f), new Vector3(8f, 0f, 37f), new Vector3(16f, 0f, 40f), new Vector3(24f, 0f, 43f),
                new Vector3(32f, 0f, 46f), new Vector3(40f, 0f, 49f), new Vector3(48f, 0f, 52f), new Vector3(54f, 0f, 58f),
            };
            for (int i = 1; i < trail.Length; i++)
            {
                Anchor(trail[i]);
                hiddenPaths.Add(new Segment(new Vector2(trail[i - 1].x, trail[i - 1].z), new Vector2(trail[i].x, trail[i].z)));
            }
            hiddenPaths.Add(new Segment(new Vector2(54f, 58f), new Vector2(62f, 58f)));
            Seed(seeds, new Vector3(32f, 1f, 47.5f));
            Sign(new Vector3(28f, 0f, 46.5f), new Vector3(24f, 0f, 43f), "VOLTE.");

            clearCircles.Add(new Circle(new Vector2(62f, 58f), 8f));
        }

        // vulto
        static void BuildMystery()
        {
            var go = new GameObject("Misterio");
            var mystery = go.AddComponent<Mystery>();

            var vulto = new GameObject("Vulto").transform;
            vulto.SetParent(go.transform, false);
            Prim(PrimitiveType.Capsule, "Corpo", vulto, new Vector3(0f, 1.1f, 0f), new Vector3(0.6f, 1.1f, 0.45f), "Sombra", Col.None, null, false);
            Prim(PrimitiveType.Sphere, "Cabeca", vulto, new Vector3(0f, 2.3f, 0f), new Vector3(0.5f, 0.55f, 0.5f), "Sombra", Col.None, null, false);
            Prim(PrimitiveType.Sphere, "Olho", vulto, new Vector3(-0.1f, 2.35f, 0.22f), Vector3.one * 0.08f, "OlhoVermelho", Col.None, null, false);
            Prim(PrimitiveType.Sphere, "Olho", vulto, new Vector3(0.1f, 2.35f, 0.22f), Vector3.one * 0.08f, "OlhoVermelho", Col.None, null, false);
            var eyeLight = new GameObject("BrilhoDosOlhos");
            eyeLight.transform.SetParent(vulto, false);
            eyeLight.transform.localPosition = new Vector3(0f, 2.35f, 0.4f);
            var l = eyeLight.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.1f, 0.05f);
            l.range = 2.5f;
            l.intensity = 2f;

            mystery.vulto = vulto;
            vulto.gameObject.SetActive(false);
        }

        // trilhas e vegetação

        static void BuildPaths(Transform world)
        {
            var root = new GameObject("Trilhas").transform;
            root.SetParent(world, false);
            foreach (var s in paths)
            {
                Vector3 a = new Vector3(s.a.x, 0f, s.a.y);
                Vector3 b = new Vector3(s.b.x, 0f, s.b.y);
                Vector3 mid = (a + b) / 2f + new Vector3(0, 0.025f, 0);
                float len = Vector3.Distance(a, b) + 3f;
                var go = Prim(PrimitiveType.Cube, "Trilha", root, mid, new Vector3(3.2f, 0.05f, len), "Terra", Col.None,
                    Quaternion.LookRotation(b - a));
                NoShadows(go);
            }
        }

        static void BuildVegetation(Transform world)
        {
            var trees = new GameObject("Arvores").transform;
            trees.SetParent(world, false);
            var bushes = new GameObject("Arbustos e Pedras").transform;
            bushes.SetParent(world, false);

            var placed = new List<Vector2>();
            int target = vr ? 200 : 260, attempts = 0;
            while (placed.Count < target && attempts < 6000)
            {
                attempts++;
                Vector2 p = new Vector2(R(-WorldHalf + 3f, WorldHalf - 3f), R(-WorldHalf + 3f, WorldHalf - 3f));
                if (!IsFree(p, 2.5f)) continue;
                bool tooClose = false;
                foreach (var q in placed) if ((q - p).sqrMagnitude < 3.6f * 3.6f) { tooClose = true; break; }
                if (tooClose) continue;
                placed.Add(p);
                MakeTree(trees, new Vector3(p.x, 0f, p.y), rng.Next(3));
            }

            for (int i = 0; i < 140; i++)
            {
                Vector2 p = new Vector2(R(-WorldHalf + 2f, WorldHalf - 2f), R(-WorldHalf + 2f, WorldHalf - 2f));
                if (!IsFree(p, 1.5f)) continue;
                float s = R(1.2f, 2.4f);
                Prim(PrimitiveType.Sphere, "Arbusto", bushes, new Vector3(p.x, s * 0.25f, p.y), new Vector3(s, s * 0.7f, s), "Arbusto", Col.None);
            }

            for (int i = 0; i < 45; i++)
            {
                Vector2 p = new Vector2(R(-WorldHalf + 2f, WorldHalf - 2f), R(-WorldHalf + 2f, WorldHalf - 2f));
                if (!IsFree(p, 2f)) continue;
                float s = R(0.6f, 1.8f);
                Prim(PrimitiveType.Cube, "Pedra", bushes, new Vector3(p.x, s * 0.3f, p.y), new Vector3(s, s * 0.8f, s * R(0.8f, 1.3f)),
                    rng.Next(2) == 0 ? "Pedra" : "PedraEscura", Col.Default, Quaternion.Euler(R(-15f, 15f), R(0f, 360f), R(-15f, 15f)));
            }

            for (int i = 0; i < 120; i++)
            {
                Vector2 p = new Vector2(R(-WorldHalf + 2f, WorldHalf - 2f), R(-WorldHalf + 2f, WorldHalf - 2f));
                if (!IsFree(p, 0.5f)) continue;
                Flower(bushes, new Vector3(p.x, 0f, p.y));
            }
        }

        static void MakeTree(Transform parent, Vector3 basePos, int type)
        {
            var root = new GameObject("Arvore").transform;
            root.SetParent(parent, false);
            root.position = basePos;

            float h = R(4f, 7f);
            float r = R(0.35f, 0.55f);
            Prim(PrimitiveType.Cylinder, "Tronco", root, basePos + new Vector3(0, h / 2f, 0), new Vector3(r * 2f, h / 2f, r * 2f), "Tronco");

            string[] leaves = { "Folha1", "Folha2", "Folha3" };
            string leaf = leaves[rng.Next(leaves.Length)];

            if (type == 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    float s = R(2.8f, 4.2f);
                    Vector3 off = new Vector3(R(-1.1f, 1.1f), h + R(-0.3f, 1.2f), R(-1.1f, 1.1f));
                    Prim(PrimitiveType.Sphere, "Folhas", root, basePos + off, Vector3.one * s, leaf, Col.None);
                }
            }
            else if (type == 1)
            {
                Prim(PrimitiveType.Sphere, "Folhas", root, basePos + new Vector3(0, h - 0.6f, 0), new Vector3(4.2f, 1.7f, 4.2f), "Pinheiro", Col.None);
                Prim(PrimitiveType.Sphere, "Folhas", root, basePos + new Vector3(0, h + 0.8f, 0), new Vector3(3.1f, 1.6f, 3.1f), "Pinheiro", Col.None);
                Prim(PrimitiveType.Sphere, "Folhas", root, basePos + new Vector3(0, h + 2.1f, 0), new Vector3(1.9f, 1.6f, 1.9f), "Pinheiro", Col.None);
            }
            else
            {
                Prim(PrimitiveType.Sphere, "Folhas", root, basePos + new Vector3(0, h + 1.5f, 0), new Vector3(3.4f, 6f, 3.4f), leaf, Col.None);
            }
        }

        static void Flower(Transform parent, Vector3 p)
        {
            string[] colors = { "FlorRosa", "FlorAmarela", "FlorLilas" };
            Prim(PrimitiveType.Sphere, "Flor", parent, p + new Vector3(0, 0.18f, 0), Vector3.one * R(0.18f, 0.3f), colors[rng.Next(colors.Length)], Col.None);
        }

        static void Particles(Transform parent, string name, Vector3 pos, Vector3 box, Color color,
            float rate, float minSize, float maxSize, float speed, float noise)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 6f);
            main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = color;
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;

            var n = ps.noise;
            n.enabled = true;
            n.strength = noise;
            n.frequency = 0.4f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = M("Particula");
            pr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // utilidades

        static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        static bool IsFree(Vector2 p, float margin)
        {
            foreach (var c in clearCircles)
                if (Vector2.Distance(p, c.c) < c.r + margin) return false;
            foreach (var r in clearRects)
            {
                Rect big = Rect.MinMaxRect(r.xMin - margin, r.yMin - margin, r.xMax + margin, r.yMax + margin);
                if (big.Contains(p)) return false;
            }
            foreach (var s in paths)
                if (DistToSegment(p, s.a, s.b) < 2.2f + margin) return false;
            foreach (var s in hiddenPaths)
                if (DistToSegment(p, s.a, s.b) < 1.8f + margin) return false;
            return true;
        }

        static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, string mat,
            Col col = Col.Default, Quaternion? rot = null, bool isStatic = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = M(mat);

            var c = go.GetComponent<Collider>();
            switch (col)
            {
                case Col.None:
                    Object.DestroyImmediate(c);
                    break;
                case Col.Mesh:
                    Object.DestroyImmediate(c);
                    var mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                    break;
                case Col.Trigger:
                    c.isTrigger = true;
                    break;
            }

            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            string name = path.Substring(slash + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        static void AddSceneToBuild(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == path);
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
