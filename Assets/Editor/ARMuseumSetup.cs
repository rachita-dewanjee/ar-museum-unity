using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using TMPro;

// One-click builder for the AR Museum scene.
// Menu: AR Museum -> Setup Scene
// Needs in the open scene: XR Origin -> Camera Offset -> Main Camera -> HoldPoint -> Artefacts
public static class ARMuseumSetup
{
    const string PotTitle = "Moche Stirrup-Spout Vessel";
    const string PotDescription =
        "Ceramic vessel, Moche culture, north coast of Peru (laser scan).\n" +
        "A jar with a looped stirrup handle and spout, joined to a seated figure wearing a wide round headdress. " +
        "Moche potters modelled vessels like this by hand and in moulds, and many were buried as offerings.";

    const string TolimaTitle = "Tolima Gold Bird Figure";
    const string TolimaDescription =
        "Gold ornament, Tolima region, Colombia (laser scan).\n" +
        "A crested bird-like being with a long curved beak, standing on a cylinder. " +
        "Goldsmiths of Colombia's Magdalena valley cast pieces like this using the lost-wax method.";

    [MenuItem("AR Museum/Setup Scene")]
    static void SetupMenu() { Setup(true); }

    public static bool Setup(bool interactive)
    {
        if (Resources.Load<TMP_Settings>("TMP Settings") == null)
        {
            Fail(interactive, "TextMeshPro resources are missing.\n\nGo to Window > TextMeshPro > Import TMP Essential Resources, " +
                "click Import, then run AR Museum > Setup Scene again.");
            return false;
        }

        GameObject holdPoint = GameObject.Find("HoldPoint");
        GameObject artefactsRoot = GameObject.Find("Artefacts");
        GameObject xrOrigin = GameObject.Find("XR Origin");
        if (holdPoint == null || artefactsRoot == null || xrOrigin == null)
        {
            Fail(interactive, "Could not find 'XR Origin', 'HoldPoint' and 'Artefacts' in the open scene.\nOpen the Museum scene and check the names.");
            return false;
        }
        if (GameObject.Find("AR Session") == null)
            Debug.LogWarning("AR Museum: no 'AR Session' in the scene. Add it with GameObject > XR > AR Session.");

        // ---------- Materials (scans have no textures) ----------
        Material gold = MakeLitMaterial("Gold", new Color(1.0f, 0.74f, 0.22f), 0.75f, 0.72f);
        Material clay = MakeLitMaterial("Terracotta", new Color(0.66f, 0.33f, 0.22f), 0f, 0.35f);

        // ---------- Models with LOD Groups ----------
        GameObject pot = BuildArtefact("Assets/Models/Pot.obj", "Pot", clay, artefactsRoot.transform, new Vector3(0f, -90f, 0f), interactive);
        GameObject tolima = BuildArtefact("Assets/Models/Tolima.obj", "Tolima", gold, artefactsRoot.transform, new Vector3(-90f, 180f, 0f), interactive);
        if (pot == null || tolima == null) return false;

        // ---------- AR plane detection + raycasting ----------
        var planeManager = xrOrigin.GetComponent<ARPlaneManager>();
        if (planeManager == null) planeManager = xrOrigin.AddComponent<ARPlaneManager>();
        planeManager.planePrefab = MakePlanePrefab();
        planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
        var raycastManager = xrOrigin.GetComponent<ARRaycastManager>();
        if (raycastManager == null) raycastManager = xrOrigin.AddComponent<ARRaycastManager>();

        // ---------- Audio ----------
        AudioSource audio = holdPoint.GetComponent<AudioSource>();
        if (audio == null) audio = holdPoint.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 0f;

        // ---------- UI ----------
        EnsureEventSystem();
        GameObject oldCanvas = GameObject.Find("Museum UI");
        if (oldCanvas) Object.DestroyImmediate(oldCanvas);

        var canvasGO = new GameObject("Museum UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0f;   // fit width, so the three buttons never overlap on tall phones
        Transform canvas = canvasGO.transform;

        TMP_Text fps = MakeText(canvas, "FPSText", "FPS: --", 36, TextAlignmentOptions.TopLeft, FontStyles.Bold,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -90), new Vector2(600, 50));
        fps.color = new Color(0.4f, 1f, 0.4f);
        TMP_Text lod = MakeText(canvas, "LODText", "LOD -", 36, TextAlignmentOptions.TopLeft, FontStyles.Bold,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -138), new Vector2(900, 50));
        lod.color = new Color(1f, 0.85f, 0.3f);

        TMP_Text title = MakeText(canvas, "TitleText", "Title", 58, TextAlignmentOptions.Center, FontStyles.Bold,
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -240), new Vector2(-80, 90));
        title.textWrappingMode = TextWrappingModes.Normal;
        title.enableAutoSizing = true; title.fontSizeMin = 36; title.fontSizeMax = 58;

        TMP_Text hint = MakeText(canvas, "HintText", "", 34, TextAlignmentOptions.Center, FontStyles.Italic,
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -330), new Vector2(-80, 100));
        hint.textWrappingMode = TextWrappingModes.Normal;
        hint.color = new Color(1f, 1f, 1f, 0.9f);

        var panel = new GameObject("DescriptionPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas, false);
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        var pr = (RectTransform)panel.transform;
        pr.anchorMin = new Vector2(0, 0); pr.anchorMax = new Vector2(1, 0); pr.pivot = new Vector2(0.5f, 0);
        pr.anchoredPosition = new Vector2(0, 40); pr.sizeDelta = new Vector2(-60, 400);

        TMP_Text desc = MakeText(panel.transform, "DescriptionText", "Description", 34, TextAlignmentOptions.TopLeft, FontStyles.Normal,
            Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-60, -50));
        desc.textWrappingMode = TextWrappingModes.Normal;
        desc.enableAutoSizing = true; desc.fontSizeMin = 24; desc.fontSizeMax = 34;

        Button prev = MakeButton(canvas, "PrevButton", "< Previous", new Vector2(0, 0), new Vector2(40, 470), 300);
        Button hold = MakeButton(canvas, "HoldButton", "Hold in hand", new Vector2(0.5f, 0), new Vector2(0, 470), 360);
        Button next = MakeButton(canvas, "NextButton", "Next >", new Vector2(1, 0), new Vector2(-40, 470), 300);

        // ---------- Manager ----------
        GameObject oldManager = GameObject.Find("Manager");
        if (oldManager) Object.DestroyImmediate(oldManager);
        var manager = new GameObject("Manager");

        var viewer = manager.AddComponent<ArtefactViewer>();
        viewer.artefacts = new[]
        {
            new Artefact { title = PotTitle, description = PotDescription, model = pot,
                           narration = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Pot.wav") },
            new Artefact { title = TolimaTitle, description = TolimaDescription, model = tolima,
                           narration = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Tolima.wav") },
        };
        viewer.titleText = title;
        viewer.descriptionText = desc;
        viewer.hintText = hint;
        viewer.holdButtonLabel = hold.GetComponentInChildren<TMP_Text>();
        viewer.audioSource = audio;
        viewer.holdPoint = holdPoint.transform;
        viewer.raycastManager = raycastManager;
        viewer.planeManager = planeManager;

        manager.AddComponent<FPSCounter>().label = fps;
        var lodDisplay = manager.AddComponent<LODDisplay>();
        lodDisplay.label = lod;
        lodDisplay.groups = new[] { pot.GetComponent<LODGroup>(), tolima.GetComponent<LODGroup>() };

        UnityEventTools.AddPersistentListener(next.onClick, new UnityAction(viewer.Next));
        UnityEventTools.AddPersistentListener(prev.onClick, new UnityAction(viewer.Previous));
        UnityEventTools.AddPersistentListener(hold.onClick, new UnityAction(viewer.ToggleHold));

        pot.SetActive(true);
        tolima.SetActive(false);

        EditorSceneManager.MarkSceneDirty(manager.scene);
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = manager;
        if (interactive)
            EditorUtility.DisplayDialog("AR Museum", "Scene is set up and saved.\n\nBuild to your phone with AR Museum > Fix Rotations and Build.", "OK");
        Debug.Log("AR Museum: scene set up.");
        return true;
    }

    static void Fail(bool interactive, string message)
    {
        if (interactive) EditorUtility.DisplayDialog("AR Museum", message, "OK");
        Debug.LogError("AR Museum: " + message);
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
    }

    static Material MakeLitMaterial(string name, Color color, float metallic, float smoothness)
    {
        EnsureFolder("Assets", "Materials");
        string path = $"Assets/Materials/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // White dots on a transparent background, tiled per metre by the plane's UVs
    static GameObject MakePlanePrefab()
    {
        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets", "Prefabs");

        const string texPath = "Assets/Materials/PlaneDots.png";
        if (!File.Exists(texPath))
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
                    float a = Mathf.Clamp01((9f - d) / 1.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.mipmapEnabled = true;
            ti.SaveAndReimport();
        }

        const string matPath = "Assets/Materials/PlaneDots.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        mat.SetTextureScale("_BaseMap", new Vector2(12f, 12f)); // ~8 cm between dots
        mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.85f));
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);

        const string prefabPath = "Assets/Prefabs/ARPlaneDots.prefab";
        var go = new GameObject("ARPlaneDots", typeof(ARPlane), typeof(ARPlaneMeshVisualizer), typeof(MeshFilter), typeof(MeshRenderer));
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject BuildArtefact(string modelPath, string name, Material mat, Transform parent, Vector3 uprightEuler, bool interactive)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model == null)
        {
            Fail(interactive, $"Model not found: {modelPath}");
            return null;
        }

        Transform old = parent.Find(name);
        if (old) Object.DestroyImmediate(old.gameObject);

        var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = name;
        go.transform.localPosition = Vector3.zero;
        go.transform.localEulerAngles = uprightEuler;   // upright orientation worked out from the scan data
        go.transform.localScale = Vector3.one;

        var lodRenderers = new Renderer[3];
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;   // avoids dark shadow-map blotches on the scans
            for (int i = 0; i < 3; i++)
                if (r.name.Contains("_LOD" + i)) lodRenderers[i] = r;
        }
        for (int i = 0; i < 3; i++)
        {
            if (lodRenderers[i] == null)
            {
                Fail(interactive, $"{name}: could not find a child named '{name}_LOD{i}'.");
                return null;
            }
            lodRenderers[i].transform.localPosition = Vector3.zero;
        }

        // LOD Group: switch by how big the object looks on screen
        LODGroup group = go.GetComponent<LODGroup>();
        if (group == null) group = go.AddComponent<LODGroup>();
        group.SetLODs(new[]
        {
            new LOD(0.20f, new[] { lodRenderers[0] }),  // close
            new LOD(0.08f, new[] { lodRenderers[1] }),  // middle distance
            new LOD(0.01f, new[] { lodRenderers[2] }),  // far; below 1% of screen it is culled
        });
        group.fadeMode = LODFadeMode.None;
        group.RecalculateBounds();
        return go;
    }

    static void EnsureEventSystem()
    {
        var es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null) es = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        var legacy = es.GetComponent<StandaloneInputModule>();
        if (legacy) Object.DestroyImmediate(legacy);
        if (es.GetComponent<InputSystemUIInputModule>() == null) es.gameObject.AddComponent<InputSystemUIInputModule>();
    }

    static TMP_Text MakeText(Transform parent, string name, string text, float size, TextAlignmentOptions align, FontStyles style,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(anchorMin.x == anchorMax.x ? anchorMin.x : 0.5f, anchorMin.y == anchorMax.y ? anchorMin.y : 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.alignment = align; t.fontStyle = style;
        t.color = Color.white; t.raycastTarget = false;
        return t;
    }

    static Button MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, float width)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(width, 120);
        go.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.1f, 0.8f);
        TMP_Text t = MakeText(go.transform, "Label", label, 40, TextAlignmentOptions.Center, FontStyles.Bold,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        t.color = new Color(1f, 0.85f, 0.4f);
        return go.GetComponent<Button>();
    }
}
