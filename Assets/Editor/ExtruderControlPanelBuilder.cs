#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using Object = UnityEngine.Object;

/// <summary>
/// Procedurally builds the yellow COLLIN laboratory extruder control panel
/// (the machine shown on the reference photo) and stores it as a prefab.
/// Menu: Tools > Extruder Control Panel > Rebuild Model
/// </summary>
public static class ExtruderControlPanelBuilder
{
    const string MaterialFolder = "Assets/Scenes/Prefabs/Extruder/Materials/ECP";
    const string MeshFolder = "Assets/Scenes/Prefabs/Extruder/Meshes/ECP";
    const string PrefabPath = "Assets/Scenes/Prefabs/Extruder/ExtruderControlPanel.prefab";
    const string RootName = "ExtruderControlPanel";
    const string SceneParent = "Trainable/Objects";
    static readonly Vector3 ScenePosition = new Vector3(3.8f, 0f, -1.2f);

    static Dictionary<string, Material> mats;
    static Dictionary<string, Mesh> meshCache;
    static Font labelFont;

    // ------------------------------------------------------------------
    // Entry point
    // ------------------------------------------------------------------
    [MenuItem("Tools/Extruder Control Panel/Rebuild Model")]
    public static void Build()
    {
        EnsureFolder(MaterialFolder);
        EnsureFolder(MeshFolder);
        meshCache = new Dictionary<string, Mesh>();
        CreateMaterials();

        var root = new GameObject(RootName);
        try
        {
            BuildModel(root.transform);

            AssetDatabase.SaveAssets();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        PlaceInstance();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ExtruderControlPanel] Model rebuilt: " + PrefabPath);
    }

    [MenuItem("Tools/Extruder Control Panel/Frame In Scene")]
    public static void FrameInScene()
    {
        var go = GameObject.Find(RootName);
        if (go == null) return;
        Selection.activeGameObject = go;
        SceneView.lastActiveSceneView?.FrameSelected();
    }

    // ------------------------------------------------------------------
    // Assets
    // ------------------------------------------------------------------
    static void CreateMaterials()
    {
        mats = new Dictionary<string, Material>();

        Texture2D yellowTex = PaintTexture("ECP_YellowPaint", new Color(1.00f, 0.76f, 0.035f), 0.07f, 7);
        Texture2D yellowDarkTex = PaintTexture("ECP_YellowPaintDark", new Color(0.84f, 0.61f, 0.022f), 0.09f, 17);
        Texture2D greyTex = PaintTexture("ECP_GreyPaint", new Color(0.34f, 0.35f, 0.36f), 0.14f, 23);
        Texture2D greyLightTex = PaintTexture("ECP_GreyLightPaint", new Color(0.46f, 0.47f, 0.48f), 0.12f, 29);
        Texture2D frameTex = PaintTexture("ECP_FramePaint", new Color(0.33f, 0.37f, 0.29f), 0.20f, 31, true);
        Texture2D steelTex = PaintTexture("ECP_Steel", new Color(0.60f, 0.61f, 0.63f), 0.07f, 41);
        Texture2D blackTex = PaintTexture("ECP_BlackPlastic", new Color(0.045f, 0.045f, 0.050f), 0.25f, 53);
        Texture2D hopperTex = PaintTexture("ECP_HopperMetal", new Color(0.34f, 0.38f, 0.31f), 0.30f, 67, true);
        Texture2D platformTex = PaintTexture("ECP_PlatformPaint", new Color(0.52f, 0.49f, 0.42f), 0.18f, 71);
        Texture2D dialTex = DialTexture("ECP_DialFace", false);
        Texture2D meterTex = DialTexture("ECP_MeterFace", true);

        // detailed instrument faces (tick marks + printed labels)
        Texture2D jumo0 = JumoFaceTexture("ECP_Jumo_3209", "3209", 11, 150f);
        Texture2D jumo1 = JumoFaceTexture("ECP_Jumo_3210", "3210", 23, 158f);
        Texture2D jumo2 = JumoFaceTexture("ECP_Jumo_3211", "3211", 37, 146f);
        Texture2D jumo3 = JumoFaceTexture("ECP_Jumo_3208", "3208", 51, 152f);
        Texture2D currentFace = CurrentMeterFaceTexture();
        Texture2D tachoFace = MeterFaceTexture("ECP_TachoFace", true, "3218", 0f, 100f);
        Texture2D ammeterFace = MeterFaceTexture("ECP_AmmeterFace", false, "3219", 0f, 25f);
        Texture2D mainLabel = MainSwitchLabelTexture();
        Texture2D logo = CollinLogoTexture();
        Texture2D knobScale = KnobScaleTexture();
        Texture2D speedScale = SpeedScaleTexture();

        Add(mats, "Yellow", Standard("ECP_Yellow", Color.white, 0.10f, 0.55f, yellowTex));
        Add(mats, "YellowDark", Standard("ECP_YellowDark", Color.white, 0.05f, 0.50f, yellowDarkTex));
        Add(mats, "Grey", Standard("ECP_Grey", Color.white, 0.10f, 0.42f, greyTex));
        Add(mats, "GreyLight", Standard("ECP_GreyLight", Color.white, 0.12f, 0.44f, greyLightTex));
        Add(mats, "DarkGrey", Standard("ECP_DarkGrey", new Color(0.15f, 0.16f, 0.17f), 0.20f, 0.35f, null));
        Add(mats, "Frame", Standard("ECP_Frame", Color.white, 0.30f, 0.38f, frameTex));
        Add(mats, "Steel", Standard("ECP_Steel", Color.white, 0.80f, 0.58f, steelTex));
        Add(mats, "DarkSteel", Standard("ECP_DarkSteel", new Color(0.22f, 0.23f, 0.25f), 0.85f, 0.50f, null));
        Add(mats, "Black", Standard("ECP_Black", Color.white, 0.10f, 0.38f, blackTex));
        Add(mats, "Rubber", Standard("ECP_Rubber", new Color(0.025f, 0.025f, 0.028f), 0.0f, 0.18f, null));
        Add(mats, "White", Standard("ECP_White", new Color(0.90f, 0.89f, 0.84f), 0.0f, 0.30f, null));
        Add(mats, "Dial", Standard("ECP_Dial", Color.white, 0.0f, 0.18f, dialTex));
        Add(mats, "Meter", Standard("ECP_Meter", Color.white, 0.0f, 0.18f, meterTex));
        Add(mats, "Red", Standard("ECP_Red", new Color(0.58f, 0.035f, 0.025f), 0.0f, 0.42f, null));
        Add(mats, "RedGloss", Standard("ECP_RedGloss", new Color(0.72f, 0.035f, 0.02f), 0.0f, 0.66f, null));
        Add(mats, "Green", Standard("ECP_Green", new Color(0.05f, 0.32f, 0.07f), 0.0f, 0.45f, null));
        Add(mats, "Brass", Standard("ECP_Brass", new Color(0.62f, 0.44f, 0.15f), 0.90f, 0.60f, null));
        Add(mats, "Hopper", Standard("ECP_Hopper", Color.white, 0.55f, 0.38f, hopperTex));
        Add(mats, "Amber", Standard("ECP_Amber", new Color(1f, 0.45f, 0.02f), 0f, 0.5f, null, new Color(1.2f, 0.35f, 0.01f)));
        Add(mats, "LedGreen", Standard("ECP_LedGreen", new Color(0.1f, 0.9f, 0.25f), 0f, 0.5f, null, new Color(0.15f, 1.4f, 0.3f)));
        Add(mats, "LedRed", Standard("ECP_LedRed", new Color(1f, 0.08f, 0.03f), 0f, 0.5f, null, new Color(1.4f, 0.05f, 0.02f)));

        Add(mats, "JumoBezel", Standard("ECP_JumoBezel", new Color(0.64f, 0.65f, 0.64f), 0.25f, 0.46f, null));
        Add(mats, "KnobSilver", Standard("ECP_KnobSilver", new Color(0.60f, 0.61f, 0.62f), 0.65f, 0.55f, null));
        Add(mats, "Platform", Standard("ECP_Platform", Color.white, 0.0f, 0.22f, platformTex));
        Add(mats, "Jumo0", Standard("ECP_Jumo0", Color.white, 0.0f, 0.12f, jumo0));
        Add(mats, "Jumo1", Standard("ECP_Jumo1", Color.white, 0.0f, 0.12f, jumo1));
        Add(mats, "Jumo2", Standard("ECP_Jumo2", Color.white, 0.0f, 0.12f, jumo2));
        Add(mats, "Jumo3", Standard("ECP_Jumo3", Color.white, 0.0f, 0.12f, jumo3));
        Add(mats, "CurrentFace", Standard("ECP_CurrentFace", Color.white, 0.0f, 0.12f, currentFace));
        Add(mats, "TachoFace", Standard("ECP_TachoFace", Color.white, 0.0f, 0.12f, tachoFace));
        Add(mats, "AmmeterFace", Standard("ECP_AmmeterFace", Color.white, 0.0f, 0.12f, ammeterFace));
        Add(mats, "MainLabel", UnlitTexture("ECP_MainLabel", mainLabel));
        Add(mats, "Logo", UnlitTexture("ECP_Logo", logo));
        Add(mats, "KnobScale", Standard("ECP_KnobScale", Color.white, 0.0f, 0.18f, knobScale));
        Add(mats, "SpeedScale", Standard("ECP_SpeedScale", Color.white, 0.0f, 0.18f, speedScale));

        Add(mats, "LineBeige", Unlit("ECP_LineBeige", new Color(0.72f, 0.67f, 0.48f)));
        Add(mats, "LineBlack", Unlit("ECP_LineBlack", new Color(0.035f, 0.035f, 0.04f)));
        Add(mats, "LineRed", Unlit("ECP_LineRed", new Color(0.45f, 0.03f, 0.02f)));
    }

    static void Add(Dictionary<string, Material> dict, string key, Material mat)
    {
        dict[key] = mat;
    }

    static Material M(string key)
    {
        Material mat;
        return mats.TryGetValue(key, out mat) ? mat : mats["Grey"];
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    static Material Standard(string name, Color color, float metallic, float smoothness, Texture2D tex, Color? emission = null)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = Shader.Find("Standard");
        m.SetColor("_Color", color);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Glossiness", smoothness);
        m.SetTexture("_MainTex", tex);
        m.SetTextureScale("_MainTex", Vector2.one);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Unlit(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Unlit/Color"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = Shader.Find("Unlit/Color");
        m.SetColor("_Color", color);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Mesh SaveMesh(string name, Mesh mesh)
    {
        Mesh cached;
        if (meshCache != null && meshCache.TryGetValue(name, out cached))
        {
            Object.DestroyImmediate(mesh);
            return cached;
        }

        string path = MeshFolder + "/" + name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null)
            AssetDatabase.DeleteAsset(path);
        mesh.name = name;
        AssetDatabase.CreateAsset(mesh, path);
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (meshCache != null) meshCache[name] = saved;
        return saved;
    }

    static Material UnlitTexture(string name, Texture2D tex)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Unlit/Texture"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = Shader.Find("Unlit/Texture");
        m.SetTexture("_MainTex", tex);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D SaveTexture(string name, Texture2D tex)
    {
        string path = MaterialFolder + "/" + name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) != null)
            AssetDatabase.DeleteAsset(path);
        tex.name = name;
        AssetDatabase.CreateAsset(tex, path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ------------------------------------------------------------------
    // Procedural textures
    // ------------------------------------------------------------------
    static Texture2D PaintTexture(string name, Color baseColor, float variation, int seed, bool rust = false)
    {
        const int S = 512;
        var px = new Color32[S * S];
        var rnd = new System.Random(seed);
        var rustColor = new Color(0.32f, 0.17f, 0.075f);
        var chipColor = new Color(0.20f, 0.19f, 0.17f);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float n1 = Mathf.PerlinNoise((x + seed * 13) * 0.017f, (y + seed * 29) * 0.017f);
                float n2 = Mathf.PerlinNoise((x + seed * 7) * 0.085f, (y + seed * 3) * 0.085f);
                float n3 = Mathf.PerlinNoise((x + seed) * 0.31f, (y + seed) * 0.31f);
                float f = 1f + (n1 - 0.5f) * variation + (n2 - 0.5f) * variation * 0.35f + (n3 - 0.5f) * 0.025f;

                Color c = baseColor * f;
                if (rust)
                {
                    float rn = Mathf.PerlinNoise((x + seed * 5) * 0.021f, (y + seed * 11) * 0.021f);
                    if (rn > 0.63f)
                        c = Color.Lerp(c, rustColor, Mathf.Clamp01((rn - 0.63f) * 2.8f));
                }
                px[y * S + x] = c;
            }
        }

        // wear scratches / paint chips
        for (int i = 0; i < 70; i++)
        {
            int x0 = rnd.Next(S), y0 = rnd.Next(S);
            int len = rnd.Next(2, 16);
            int dx = rnd.Next(-1, 2), dy = rnd.Next(-1, 2);
            if (dx == 0 && dy == 0) dx = 1;
            Color32 col = (rnd.NextDouble() < 0.35) ? (Color32)(chipColor * (0.85f + (float)rnd.NextDouble() * 0.3f))
                                                    : (Color32)(baseColor * (0.80f + (float)rnd.NextDouble() * 0.15f));
            DrawLine(px, S, x0, y0, x0 + dx * len, y0 + dy * len, col, 1);
        }

        var tex = new Texture2D(S, S, TextureFormat.RGBA32, true);
        tex.SetPixels32(px);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 4;
        tex.Apply(true, false);
        return SaveTexture(name, tex);
    }

    static Texture2D DialTexture(string name, bool meter)
    {
        const int S = 512;
        var px = new Color32[S * S];
        Color32 paper = new Color32(232, 229, 216, 255);
        Color32 ink = new Color32(28, 28, 26, 255);
        Color32 red = new Color32(170, 30, 24, 255);
        Color32 faint = new Color32(196, 193, 181, 255);

        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float v = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 6f;
                px[y * S + x] = new Color32((byte)(paper.r + v), (byte)(paper.g + v), (byte)(paper.b + v), 255);
            }

        if (meter)
        {
            float cx = S * 0.5f, cy = S * 0.17f;
            // scale arc
            for (int i = 0; i <= 240; i++)
            {
                float a = (28f + (152f - 28f) * (i / 240f)) * Mathf.Deg2Rad;
                int x = Mathf.RoundToInt(cx + Mathf.Cos(a) * S * 0.40f);
                int y = Mathf.RoundToInt(cy + Mathf.Sin(a) * S * 0.40f);
                SetPx(px, S, x, y, ink);
                SetPx(px, S, x, y - 1, ink);
            }
            // red zone at the right end of the scale
            for (int i = 0; i <= 36; i++)
            {
                float a = (138f + 14f * (i / 36f)) * Mathf.Deg2Rad;
                for (int r = 26; r < 38; r++)
                {
                    int x = Mathf.RoundToInt(cx + Mathf.Cos(a) * (S * 0.028f + r * 4f));
                    int y = Mathf.RoundToInt(cy + Mathf.Sin(a) * (S * 0.028f + r * 4f));
                    SetPx(px, S, x, y, red);
                    SetPx(px, S, x + 1, y, red);
                    SetPx(px, S, x, y + 1, red);
                }
            }
            // ticks
            for (int i = 0; i <= 40; i++)
            {
                float a = (30f + 120f * (i / 40f)) * Mathf.Deg2Rad;
                float r0 = S * 0.40f;
                float r1 = (i % 5 == 0) ? S * 0.455f : (i % 5 == 1 ? S * 0.435f : S * 0.425f);
                int x0 = Mathf.RoundToInt(cx + Mathf.Cos(a) * r0);
                int y0 = Mathf.RoundToInt(cy + Mathf.Sin(a) * r0);
                int x1 = Mathf.RoundToInt(cx + Mathf.Cos(a) * r1);
                int y1 = Mathf.RoundToInt(cy + Mathf.Sin(a) * r1);
                DrawLine(px, S, x0, y0, x1, y1, i > 34 ? red : ink, i % 5 == 0 ? 2 : 1);
            }
            // pivot shadow
            FillCircle(px, S, (int)cx, (int)cy, 26, faint);
        }
        else
        {
            float cx = S * 0.5f, cy = S * 0.5f;
            // outer ring
            for (int i = 0; i < 1200; i++)
            {
                float a = (i / 1200f) * Mathf.PI * 2f;
                for (int r = 0; r < 6; r++)
                    SetPx(px, S, Mathf.RoundToInt(cx + Mathf.Cos(a) * (S * 0.355f + r)), Mathf.RoundToInt(cy + Mathf.Sin(a) * (S * 0.355f + r)), ink);
            }
            // ticks
            for (int i = 0; i < 36; i++)
            {
                float a = (i / 36f) * Mathf.PI * 2f;
                float r0 = S * 0.20f;
                float r1 = (i % 3 == 0) ? S * 0.335f : S * 0.29f;
                int x0 = Mathf.RoundToInt(cx + Mathf.Cos(a) * r0);
                int y0 = Mathf.RoundToInt(cy + Mathf.Sin(a) * r0);
                int x1 = Mathf.RoundToInt(cx + Mathf.Cos(a) * r1);
                int y1 = Mathf.RoundToInt(cy + Mathf.Sin(a) * r1);
                DrawLine(px, S, x0, y0, x1, y1, ink, i % 3 == 0 ? 2 : 1);
            }
            // red sector
            for (int i = 0; i < 120; i++)
            {
                float a = (0.55f + (i / 120f) * 0.22f) * Mathf.PI * 2f;
                for (int r = 0; r < 5; r++)
                    SetPx(px, S, Mathf.RoundToInt(cx + Mathf.Cos(a) * (S * 0.31f + r)), Mathf.RoundToInt(cy + Mathf.Sin(a) * (S * 0.31f + r)), red);
            }
            FillCircle(px, S, (int)cx, (int)cy, 16, faint);
        }

        var tex = new Texture2D(S, S, TextureFormat.RGBA32, true);
        tex.SetPixels32(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 4;
        tex.Apply(true, false);
        return SaveTexture(name, tex);
    }

    // ------------------------------------------------------------------
    // Tiny 5x7 bitmap font, used for the printed instrument faces
    // ------------------------------------------------------------------
    static readonly Dictionary<char, string> Font5x7 = new Dictionary<char, string>
    {
        {' ', "00000/00000/00000/00000/00000/00000/00000"},
        {'0', "01110/10001/10011/10101/11001/10001/01110"},
        {'1', "00100/01100/00100/00100/00100/00100/01110"},
        {'2', "01110/10001/00001/00010/00100/01000/11111"},
        {'3', "11110/00001/00001/01110/00001/00001/11110"},
        {'4', "00010/00110/01010/10010/11111/00010/00010"},
        {'5', "11111/10000/11110/00001/00001/10001/01110"},
        {'6', "00110/01000/10000/11110/10001/10001/01110"},
        {'7', "11111/00001/00010/00100/01000/01000/01000"},
        {'8', "01110/10001/10001/01110/10001/10001/01110"},
        {'9', "01110/10001/10001/01111/00001/00010/01100"},
        {'A', "01110/10001/10001/11111/10001/10001/10001"},
        {'B', "11110/10001/10001/11110/10001/10001/11110"},
        {'C', "01110/10001/10000/10000/10000/10001/01110"},
        {'D', "11110/10001/10001/10001/10001/10001/11110"},
        {'E', "11111/10000/10000/11110/10000/10000/11111"},
        {'F', "11111/10000/10000/11110/10000/10000/10000"},
        {'G', "01110/10001/10000/10111/10001/10001/01110"},
        {'H', "10001/10001/10001/11111/10001/10001/10001"},
        {'I', "01110/00100/00100/00100/00100/00100/01110"},
        {'J', "00111/00010/00010/00010/00010/10010/01100"},
        {'K', "10001/10010/10100/11000/10100/10010/10001"},
        {'L', "10000/10000/10000/10000/10000/10000/11111"},
        {'M', "10001/11011/10101/10101/10001/10001/10001"},
        {'N', "10001/11001/10101/10011/10001/10001/10001"},
        {'O', "01110/10001/10001/10001/10001/10001/01110"},
        {'P', "11110/10001/10001/11110/10000/10000/10000"},
        {'Q', "01110/10001/10001/10001/10101/10010/01101"},
        {'R', "11110/10001/10001/11110/10100/10010/10001"},
        {'S', "01111/10000/10000/01110/00001/00001/11110"},
        {'T', "11111/00100/00100/00100/00100/00100/00100"},
        {'U', "10001/10001/10001/10001/10001/10001/01110"},
        {'V', "10001/10001/10001/10001/10001/01010/00100"},
        {'W', "10001/10001/10001/10101/10101/11011/10001"},
        {'X', "10001/10001/01010/00100/01010/10001/10001"},
        {'Y', "10001/10001/01010/00100/00100/00100/00100"},
        {'Z', "11111/00001/00010/00100/01000/10000/11111"},
        {'-', "00000/00000/00000/11111/00000/00000/00000"},
        {'.', "00000/00000/00000/00000/00000/00110/00110"},
        {'/', "00001/00010/00010/00100/01000/01000/10000"},
        {':', "00000/00110/00110/00000/00110/00110/00000"},
        {'°', "01110/01010/01110/00000/00000/00000/00000"},
        {'#', "01010/01010/11111/01010/11111/01010/01010"},
        {'~', "00000/00000/01001/10110/00000/00000/00000"},
        {'_', "00000/00000/00000/00000/00000/00000/11111"},
        {'+', "00000/00100/00100/11111/00100/00100/00000"},
        {'!', "00100/00100/00100/00100/00100/00000/00100"},
        {'(', "00010/00100/01000/01000/01000/00100/00010"},
        {')', "01000/00100/00010/00010/00010/00100/01000"}
    };

    static void DrawText(Color32[] p, int S, string text, int x, int y, int scale, Color32 col, bool center = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        text = text.ToUpperInvariant();
        int w = (text.Length * 6 - 1) * scale;
        int h = 7 * scale;
        if (center)
        {
            x -= w / 2;
            y -= h / 2;
        }

        int cursor = x;
        foreach (char ch in text)
        {
            string glyph;
            if (!Font5x7.TryGetValue(ch, out glyph)) glyph = Font5x7[' '];
            string[] rows = glyph.Split('/');
            for (int r = 0; r < 7; r++)
            {
                string row = rows[r];
                for (int c = 0; c < 5; c++)
                {
                    if (row[c] != '1') continue;
                    int bx = cursor + c * scale;
                    int by = y + (6 - r) * scale;
                    for (int yy = 0; yy < scale; yy++)
                        for (int xx = 0; xx < scale; xx++)
                            SetPx(p, S, bx + xx, by + yy, col);
                }
            }
            cursor += 6 * scale;
        }
    }

    static void FillRect(Color32[] p, int S, int x0, int y0, int x1, int y1, Color32 c)
    {
        for (int y = Mathf.Max(0, y0); y <= Mathf.Min(S - 1, y1); y++)
            for (int x = Mathf.Max(0, x0); x <= Mathf.Min(S - 1, x1); x++)
                p[y * S + x] = c;
    }

    static void BlendPx(Color32[] p, int S, int x, int y, Color c, float a)
    {
        if (x < 0 || y < 0 || x >= S || y >= S) return;
        int i = y * S + x;
        p[i] = Color.Lerp(p[i], c, Mathf.Clamp01(a));
    }

    static void FillRing(Color32[] p, int S, float cx, float cy, float r0, float r1, Color32 c)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r1));
        int x1 = Mathf.Min(S - 1, Mathf.CeilToInt(cx + r1));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r1));
        int y1 = Mathf.Min(S - 1, Mathf.CeilToInt(cy + r1));
        float r02 = r0 * r0, r12 = r1 * r1;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = x - cx, dy = y - cy;
                float d = dx * dx + dy * dy;
                if (d >= r02 && d <= r12) p[y * S + x] = c;
            }
    }

    static void FillArc(Color32[] p, int S, float cx, float cy, float a0, float a1, float r0, float r1, Color32 c)
    {
        float lo = Mathf.Min(a0, a1), hi = Mathf.Max(a0, a1);
        for (float a = lo; a <= hi; a += 0.35f)
        {
            float rad = a * Mathf.Deg2Rad;
            float ca = Mathf.Cos(rad), sa = Mathf.Sin(rad);
            for (float r = r0; r <= r1; r += 1f)
                SetPx(p, S, Mathf.RoundToInt(cx + ca * r), Mathf.RoundToInt(cy + sa * r), c);
        }
    }

    static void DrawPolarLine(Color32[] p, int S, float cx, float cy, float angleDeg, float r0, float r1, int width, Color32 c)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        float ca = Mathf.Cos(rad), sa = Mathf.Sin(rad);
        int x0 = Mathf.RoundToInt(cx + ca * r0), y0 = Mathf.RoundToInt(cy + sa * r0);
        int x1 = Mathf.RoundToInt(cx + ca * r1), y1 = Mathf.RoundToInt(cy + sa * r1);
        DrawLine(p, S, x0, y0, x1, y1, c, width);
    }

    static Texture2D JumoFaceTexture(string name, string serial, int seed, float needleValue)
    {
        const int S = 1024;
        var px = new Color32[S * S];
        Color32 paper = new Color32(242, 239, 229, 255);
        Color32 ink = new Color32(34, 34, 32, 255);
        Color32 grey = new Color32(95, 95, 92, 255);
        Color32 red = new Color32(174, 42, 34, 255);
        Color32 lampRed = new Color32(88, 26, 22, 255);

        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float n = Mathf.PerlinNoise((x + seed * 31) * 0.021f, (y + seed * 17) * 0.021f) * 9f;
                float n2 = Mathf.PerlinNoise((x + seed) * 0.13f, (y + seed) * 0.13f) * 3f;
                px[y * S + x] = new Color32((byte)(paper.r + n + n2), (byte)(paper.g + n + n2), (byte)(paper.b + n + n2), 255);
            }



        float cx = 512f, cy = 520f;
        System.Func<float, float> A = v => 210f - (v - 50f) / 350f * 240f;

        // fixed red band at 100..150 C and the black inner ring
        FillArc(px, S, cx, cy, A(150f), A(100f), 285f, 318f, red);
        FillRing(px, S, cx, cy, 320f, 334f, ink);

        // graduated scale 50..400 C
        for (int v = 50; v <= 400; v += 5)
        {
            float a = A(v);
            int width = (v % 50 == 0) ? 6 : ((v % 10 == 0) ? 4 : 3);
            float r0 = (v % 50 == 0) ? 298f : ((v % 10 == 0) ? 320f : 340f);
            DrawPolarLine(px, S, cx, cy, a, r0, 368f, width, ink);
        }

        for (int v = 50; v <= 400; v += 50)
        {
            float a = A(v) * Mathf.Deg2Rad;
            int x = Mathf.RoundToInt(cx + Mathf.Cos(a) * 415f);
            int y = Mathf.RoundToInt(cy + Mathf.Sin(a) * 415f);
            DrawText(px, S, v.ToString(), x, y, 6, ink, true);
        }

        // black actual-temperature needle
        DrawPolarLine(px, S, cx, cy, A(needleValue), 120f, 366f, 5, ink);
        FillCircle(px, S, (int)cx, (int)cy, 17, ink);

        // printed labels
        DrawText(px, S, "°C", 820, 840, 8, ink);
        DrawText(px, S, "JUMO-LAN", 512, 270, 5, ink, true);
        DrawText(px, S, "FE-KONST DIN", 240, 230, 2, grey, true);
        DrawText(px, S, "XP1", 200, 105, 2, grey, true);
        DrawText(px, S, "XP2", 660, 105, 2, grey, true);
        DrawText(px, S, "20", 300, 390, 3, ink, true);

        // serial-number sticker
        FillRect(px, S, 700, 48, 980, 126, new Color32(250, 248, 240, 255));
        FillRect(px, S, 700, 48, 980, 50, ink);
        FillRect(px, S, 700, 124, 980, 126, ink);
        FillRect(px, S, 700, 48, 702, 126, ink);
        FillRect(px, S, 978, 48, 980, 126, ink);
        DrawText(px, S, "H N° " + serial, 840, 88, 3, ink, true);

        // scale rings around the two small set-point knobs
        DrawSmallScale(px, S, 287, 137, 55, ink);
        DrawSmallScale(px, S, 737, 137, 55, ink);

        // indicator lamps and their little labels
        FillCircle(px, S, 210, 900, 18, lampRed);
        FillCircle(px, S, 280, 900, 18, new Color32(80, 80, 76, 255));
        DrawText(px, S, "XK1", 185, 944, 2, grey, true);
        DrawText(px, S, "XK2", 255, 944, 2, grey, true);

        // little splash of grime / a scratch
        var rnd = new System.Random(seed);
        for (int i = 0; i < 60; i++)
        {
            int x = rnd.Next(40, S - 40), y = rnd.Next(40, S - 40);
            float a = 0.03f + (float)rnd.NextDouble() * 0.06f;
            BlendPx(px, S, x, y, new Color(0.45f, 0.32f, 0.18f), a);
        }
        for (int i = 0; i < 12; i++)
        {
            int x = rnd.Next(80, S - 80), y = rnd.Next(80, S - 80);
            DrawLine(px, S, x, y, x + rnd.Next(-18, 19), y + rnd.Next(-18, 19), new Color32(120, 110, 95, 255), 1);
        }
        for (int i = 0; i < 4; i++)
            BlendPx(px, S, 790 + i * 3, 470, new Color(0.35f, 0.18f, 0.08f), 0.16f);

        var tex = new Texture2D(S, S, TextureFormat.RGBA32, true);
        tex.SetPixels32(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 4;
        tex.Apply(true, false);
        return SaveTexture(name, tex);
    }

    static void DrawSmallScale(Color32[] p, int S, int cx, int cy, int r, Color32 ink)
    {
        FillRing(p, S, cx, cy, r, r + 4, ink);
        for (int i = 0; i <= 10; i++)
        {
            float a = (90f + i * 27f) * Mathf.Deg2Rad; // 270 degree sweep
            float r0 = (i % 2 == 0) ? r - 13 : r - 7;
            DrawPolarLine(p, S, cx, cy, a * Mathf.Rad2Deg, r0, r, i % 2 == 0 ? 2 : 1, ink);
            if (i % 2 == 0)
                DrawText(p, S, i.ToString(), Mathf.RoundToInt(cx + Mathf.Cos(a) * (r + 16)), Mathf.RoundToInt(cy + Mathf.Sin(a) * (r + 16)), 2, ink, true);
        }
    }

    static Texture2D CurrentMeterFaceTexture()
    {
        const int W = 512, H = 768;
        var px = new Color32[W * H];
        Color32 paper = new Color32(240, 238, 228, 255);
        Color32 ink = new Color32(30, 30, 28, 255);
        Color32 grey = new Color32(90, 90, 86, 255);

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.03f, y * 0.03f) * 7f;
                px[y * W + x] = new Color32((byte)(paper.r + n), (byte)(paper.g + n), (byte)(paper.b + n), 255);
            }

        float cx = 428f, cy = 384f, R = 284f;
        System.Func<float, float> A = v => 240f - v / 6f * 120f;
        for (int i = 0; i <= 30; i++)
        {
            float v = i / 5f;
            float a = A(v);
            int width = (i % 5 == 0) ? 4 : 2;
            DrawPolarLine2(px, W, H, cx, cy, a, (i % 5 == 0) ? R - 30 : R - 16, R, width, ink);
        }
        for (int v = 0; v <= 6; v += 2)
        {
            float a = A(v) * Mathf.Deg2Rad;
            int x = Mathf.RoundToInt(cx + Mathf.Cos(a) * (R + 42));
            int y = Mathf.RoundToInt(cy + Mathf.Sin(a) * (R + 42));
            DrawText2(px, W, H, v.ToString(), x, y, 4, ink, true);
        }

        DrawText2(px, W, H, "A", 92, 560, 6, ink);
        DrawText2(px, W, H, "NEUBERGER", 256, 34, 2, grey, true);
        DrawText2(px, W, H, "2.5 OHM", 256, 720, 2, grey, true);
        DrawText2(px, W, H, "~ 250V", 256, 690, 2, grey, true);

        // needle at about 60% of full scale
        DrawPolarLine2(px, W, H, cx, cy, A(3.6f), 80f, R + 6f, 4, ink);
        FillCircle2(px, W, H, (int)cx, (int)cy, 14, ink);

        var tex = new Texture2D(W, H, TextureFormat.RGBA32, true);
        tex.SetPixels32(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 4;
        tex.Apply(true, false);
        return SaveTexture("ECP_CurrentMeterFace", tex);
    }

    static Texture2D MeterFaceTexture(string name, bool tacho, string serial, float needleValue, float maxValue)
    {
        const int S = 1024;
        var px = new Color32[S * S];
        Color32 paper = new Color32(240, 238, 228, 255);
        Color32 ink = new Color32(25, 25, 24, 255);
        Color32 grey = new Color32(86, 86, 82, 255);

        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.025f, y * 0.025f) * 6f;
                px[y * S + x] = new Color32((byte)(paper.r + n), (byte)(paper.g + n), (byte)(paper.b + n), 255);
            }

        float cx = 512f, cy = 300f, R = 380f;
        float max = Mathf.Max(1f, maxValue);
        System.Func<float, float> A = v => 200f - (v / max) * 220f;

        for (int i = 0; i <= 200; i++)
        {
            float v = max * i / 200f;
            float a = A(v);
            bool major = Mathf.Abs(v / max * 10f - Mathf.Round(v / max * 10f)) < 0.055f;
            bool mid = Mathf.Abs(v / max * 40f - Mathf.Round(v / max * 40f)) < 0.06f;
            DrawPolarLine(px, S, cx, cy, a, major ? R - 30f : (mid ? R - 17f : R - 9f), R, major ? 4 : 2, ink);
        }

        int labelStep = tacho ? 20 : 5;
        for (float v = 0; v <= max + 0.01f; v += labelStep)
        {
            float a = A(v) * Mathf.Deg2Rad;
            int x = Mathf.RoundToInt(cx + Mathf.Cos(a) * (R + 46f));
            int y = Mathf.RoundToInt(cy + Mathf.Sin(a) * (R + 46f));
            DrawText(px, S, Mathf.RoundToInt(v).ToString(), x, y, 6, ink, true);
        }

        if (tacho)
        {
            DrawText(px, S, "MIN", 190, 760, 7, ink);
            DrawText(px, S, "-1", 380, 805, 3, ink);
        }
        else
        {
            DrawText(px, S, "A", 160, 765, 9, ink);
        }

        // serial + supply sticker
        FillRect(px, S, 690, 40, 980, 116, new Color32(250, 248, 240, 255));
        FillRect(px, S, 690, 40, 980, 42, ink);
        FillRect(px, S, 690, 114, 980, 116, ink);
        FillRect(px, S, 690, 40, 692, 116, ink);
        FillRect(px, S, 978, 40, 980, 116, ink);
        DrawText(px, S, "H N° " + serial, 835, 78, 3, ink, true);
        DrawText(px, S, "~ 250V", 480, 72, 2, grey, true);

        // fixed needle is drawn in 3D; add a little central wear
        FillCircle(px, S, (int)cx, (int)cy, 10, new Color32(180, 174, 160, 255));

        var rnd = new System.Random(serial.GetHashCode());
        for (int i = 0; i < 50; i++)
        {
            int x = rnd.Next(60, S - 60), y = rnd.Next(60, S - 60);
            BlendPx(px, S, x, y, new Color(0.45f, 0.32f, 0.18f), 0.03f + (float)rnd.NextDouble() * 0.05f);
        }

        var tex = new Texture2D(S, S, TextureFormat.RGBA32, true);
        tex.SetPixels32(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 4;
        tex.Apply(true, false);
        return SaveTexture(name, tex);
    }

    static Texture2D MainSwitchLabelTexture()
    {
        const int W = 512, H = 160;
        var px = new Color32[W * H];
        FillRect(px, W, 0, 0, W - 1, H - 1, new Color32(244, 242, 233, 255));
        FillRect(px, W, 0, 0, W - 1, 2, new Color32(120, 118, 110, 255));
        FillRect(px, W, 0, H - 3, W - 1, H - 1, new Color32(120, 118, 110, 255));
        Color32 ink = new Color32(30, 30, 28, 255);
        DrawText(px, W, "HAUPTSCHALTER", 256, 104, 4, ink, true);
        DrawText(px, W, "NUR IN 0 STELLUNG", 256, 55, 3, ink, true);
        DrawText(px, W, "OEFFNEN", 256, 18, 3, ink, true);

        var tex = new Texture2D(W, H, TextureFormat.RGBA32, true);
        tex.SetPixels32(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply(true, false);
        return SaveTexture("ECP_MainSwitchLabel", tex);
    }

    static Texture2D CollinLogoTexture()
    {
        const int W = 512, H = 128;
        var px = new Color32[W * H];
        FillRect(px, W, 0, 0, W - 1, H - 1, new Color32(8, 8, 8, 255));

        // stylised gear icon in a white square
        FillRect(px, W, 18, 14, 120, 114, new Color32(245, 243, 236, 255));
        FillCircle(px, W, 69, 64, 36, new Color32(8, 8, 8, 255));
        FillCircle(px, W, 69, 64, 19, new Color32(245, 243, 236, 255));
        FillRect(px, W, 60, 55, 78, 73, new Color32(8, 8, 8, 255));

        DrawText(px, W, "COLLIN", 150, 36, 8, new Color32(245, 243, 236, 255));

        var tex = new Texture2D(W, H, TextureFormat.RGBA32, true);
        tex.SetPixels32(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply(true, false);
        return SaveTexture("ECP_CollinLogo", tex);
    }

    static Texture2D KnobScaleTexture()
    {
        const int S = 512;
        var px = new Color32[S * S];
        FillRect(px, S, 0, 0, S - 1, S - 1, new Color32(205, 203, 194, 255));
        Color32 ink = new Color32(30, 30, 28, 255);

        FillRing(px, S, 256, 256, 242, 250, ink);
        for (int i = 0; i <= 12; i++)
        {
            float a = (90f + i * 20f) * Mathf.Deg2Rad;
            DrawPolarLine(px, S, 256, 256, a * Mathf.Rad2Deg, i % 3 == 0 ? 210 : 228, 242, i % 3 == 0 ? 4 : 2, ink);
        }
        DrawText(px, S, "0", 256, 52, 7, ink, true);
        DrawText(px, S, "1", 432, 256, 7, ink, true);
        DrawText(px, S, "2", 256, 438, 7, ink, true);
        DrawText(px, S, "3", 78, 256, 7, ink, true);

        var tex = new Texture2D(S, S, TextureFormat.RGBA32, true);
        tex.SetPixels32(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply(true, false);
        return SaveTexture("ECP_KnobScale", tex);
    }

    // Шкала об/мин для BlackKnob: 0..100 вместо 0..3.
    // Ход ручки -120°..+120°, поэтому подписи идут по сектору 240°:
    //   0 — снизу-слева (210°), 50 — сверху (90°), 100 — снизу-справа (-30°).
    // Пиксели текстуры задаются снизу-вверх (SetPixels32), поэтому углы
    // совпадают с математическими без отражения.
    static Texture2D SpeedScaleTexture()
    {
        const int S = 512;
        var px = new Color32[S * S];
        FillRect(px, S, 0, 0, S - 1, S - 1, new Color32(205, 203, 194, 255));
        Color32 ink = new Color32(30, 30, 28, 255);

        FillRing(px, S, 256, 256, 242, 250, ink);

        // Деления через 5 об/мин, крупные — через 25.
        for (int i = 0; i <= 20; i++)
        {
            float value = i * 5f;
            float a = 210f - value * 2.4f;
            bool major = (i % 5 == 0);
            DrawPolarLine(px, S, 256, 256, a, major ? 210 : 228, 242, major ? 4 : 2, ink);
        }

        int[] labels = { 0, 25, 50, 75, 100 };
        foreach (int value in labels)
        {
            float a = (210f - value * 2.4f) * Mathf.Deg2Rad;
            int x = Mathf.RoundToInt(256 + Mathf.Cos(a) * 186f);
            int y = Mathf.RoundToInt(256 + Mathf.Sin(a) * 186f);
            DrawText(px, S, value.ToString(), x, y, 7, ink, true);
        }

        var tex = new Texture2D(S, S, TextureFormat.RGBA32, true);
        tex.SetPixels32(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 4;
        tex.Apply(true, false);
        return SaveTexture("ECP_SpeedScale", tex);
    }

    // Width/height aware variants for the tall, narrow current-meter face.
    static void SetPx2(Color32[] p, int W, int H, int x, int y, Color32 c)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        p[y * W + x] = c;
    }

    static void FillRect2(Color32[] p, int W, int H, int x0, int y0, int x1, int y1, Color32 c)
    {
        for (int y = Mathf.Max(0, y0); y <= Mathf.Min(H - 1, y1); y++)
            for (int x = Mathf.Max(0, x0); x <= Mathf.Min(W - 1, x1); x++)
                p[y * W + x] = c;
    }

    static void FillCircle2(Color32[] p, int W, int H, int cx, int cy, int r, Color32 c)
    {
        int r2 = r * r;
        for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
                if (x * x + y * y <= r2) SetPx2(p, W, H, cx + x, cy + y, c);
    }

    static void DrawPolarLine2(Color32[] p, int W, int H, float cx, float cy, float angleDeg, float r0, float r1, int width, Color32 c)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        float ca = Mathf.Cos(rad), sa = Mathf.Sin(rad);
        int x0 = Mathf.RoundToInt(cx + ca * r0), y0 = Mathf.RoundToInt(cy + sa * r0);
        int x1 = Mathf.RoundToInt(cx + ca * r1), y1 = Mathf.RoundToInt(cy + sa * r1);
        int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            for (int ox = -width / 2; ox <= width / 2; ox++)
                for (int oy = -width / 2; oy <= width / 2; oy++)
                    SetPx2(p, W, H, x0 + ox, y0 + oy, c);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    static void DrawText2(Color32[] p, int W, int H, string text, int x, int y, int scale, Color32 col, bool center = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        text = text.ToUpperInvariant();
        int w = (text.Length * 6 - 1) * scale;
        int h = 7 * scale;
        if (center)
        {
            x -= w / 2;
            y -= h / 2;
        }

        int cursor = x;
        foreach (char ch in text)
        {
            string glyph;
            if (!Font5x7.TryGetValue(ch, out glyph)) glyph = Font5x7[' '];
            string[] rows = glyph.Split('/');
            for (int r = 0; r < 7; r++)
            {
                string row = rows[r];
                for (int c = 0; c < 5; c++)
                {
                    if (row[c] != '1') continue;
                    int bx = cursor + c * scale;
                    int by = y + (6 - r) * scale;
                    for (int yy = 0; yy < scale; yy++)
                        for (int xx = 0; xx < scale; xx++)
                            SetPx2(p, W, H, bx + xx, by + yy, col);
                }
            }
            cursor += 6 * scale;
        }
    }

    static void SetPx(Color32[] p, int S, int x, int y, Color32 c)
    {
        if (x < 0 || y < 0 || x >= S || y >= S) return;
        p[y * S + x] = c;
    }

    static void DrawLine(Color32[] p, int S, int x0, int y0, int x1, int y1, Color32 c, int width)
    {
        int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            for (int ox = -width / 2; ox <= width / 2; ox++)
                for (int oy = -width / 2; oy <= width / 2; oy++)
                    SetPx(p, S, x0 + ox, y0 + oy, c);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    static void FillCircle(Color32[] p, int S, int cx, int cy, int r, Color32 c)
    {
        int r2 = r * r;
        for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
                if (x * x + y * y <= r2) SetPx(p, S, cx + x, cy + y, c);
    }

    // ------------------------------------------------------------------
    // Model
    // ------------------------------------------------------------------
    static void BuildModel(Transform root)
    {
        var frame = New("Frame", root).transform;
        var cabinet = New("Cabinet", root).transform;
        var panel = New("ControlPanel", cabinet).transform;
        var extruder = New("Extruder", root).transform;
        var cables = New("Cables", root).transform;

        BuildFrame(frame);
        BuildCabinet(cabinet);
        BuildControlPanel(panel);

        // Якорь лицевой панели: по нему ExtruderModelVisibility совмещает модель
        // с DualPanelTarget в сцене (замена старой ecp на месте).
        var panelAnchor = New("PanelAnchor", panel).transform;
        panelAnchor.localPosition = new Vector3(0.13f, 1.0f, -0.43f);
        panelAnchor.localRotation = Quaternion.identity;

        BuildExtruder(extruder);
        BuildHopper(extruder);
        BuildCables(cables);

        // Связка 3D-панели с формой и расчётом; ручки и стрелку компонент
        // находит сам по путям внутри prefab.
        root.gameObject.AddComponent<DualPanelController>();
    }

    static void BuildFrame(Transform t)
    {
        Material frame = M("Frame");
        Material steel = M("Steel");
        Material darkSteel = M("DarkSteel");
        Material rubber = M("Rubber");

        // longitudinal beams
        Box(t, "Beam_Left", new Vector3(-0.37f, 0.38f, -0.34f), new Vector3(2.62f, 0.08f, 0.07f), frame, true);
        Box(t, "Beam_Right", new Vector3(-0.37f, 0.38f, 0.34f), new Vector3(2.62f, 0.08f, 0.07f), frame, true);
        // cross beams
        for (int i = 0; i < 4; i++)
        {
            float x = Mathf.Lerp(-1.62f, 0.90f, i / 3f);
            Box(t, "CrossBeam_" + i, new Vector3(x, 0.38f, 0f), new Vector3(0.07f, 0.08f, 0.68f), frame, true);
        }
        // corner posts
        float[] px = { -1.55f, 0.84f };
        float[] pz = { -0.30f, 0.30f };
        foreach (float x in px)
            foreach (float z in pz)
            {
                Box(t, "Post", new Vector3(x, 0.30f, z), new Vector3(0.07f, 0.24f, 0.07f), frame, true);

                // diagonal brace to the frame
                var brace = Box(t, "Brace", new Vector3(x + (x < 0 ? 0.15f : -0.15f), 0.30f, z),
                    new Vector3(0.42f, 0.035f, 0.035f), frame, false);
                brace.transform.localRotation = Quaternion.Euler(0f, 0f, x < 0 ? -28f : 28f);

                // cabinet support block
                Box(t, "CabinetMount", new Vector3(x + (x < 0 ? 0.02f : -0.02f), 0.445f, z),
                    new Vector3(0.10f, 0.05f, 0.10f), darkSteel, false);

                // caster
                var caster = New("Caster", t).transform;
                caster.localPosition = new Vector3(x, 0f, z);
                var wheel = Cyl(t, "Wheel", new Vector3(0f, 0.085f, 0f), 0.085f, 0.052f, rubber,
                    Quaternion.Euler(0f, 0f, 90f), true);
                Cyl(t, "Hub", new Vector3(0f, 0.085f, 0f), 0.028f, 0.066f, steel, Quaternion.Euler(0f, 0f, 90f), false);
                Box(t, "ForkTop", new Vector3(0f, 0.185f, 0f), new Vector3(0.095f, 0.022f, 0.12f), darkSteel, false);
                Box(t, "ForkL", new Vector3(0f, 0.135f, -0.045f), new Vector3(0.02f, 0.11f, 0.055f), darkSteel, false);
                Box(t, "ForkR", new Vector3(0f, 0.135f, 0.045f), new Vector3(0.02f, 0.11f, 0.055f), darkSteel, false);
                Cyl(t, "Swivel", new Vector3(0f, 0.205f, 0f), 0.036f, 0.035f, steel, Quaternion.identity, false);
                // brake pedal
                if (z < 0)
                    Box(t, "Brake", new Vector3(0.055f, 0.145f, 0f), new Vector3(0.04f, 0.015f, 0.05f), darkSteel, false);
            }

        // dusty work platform / lower shelf
        Box(t, "Deck", new Vector3(-0.37f, 0.435f, 0f), new Vector3(2.30f, 0.035f, 0.66f), M("Platform"), true);
        Box(t, "DeckFrontEdge", new Vector3(-0.37f, 0.435f, -0.335f), new Vector3(2.30f, 0.05f, 0.02f), frame, false);
        Box(t, "DeckBackEdge", new Vector3(-0.37f, 0.435f, 0.335f), new Vector3(2.30f, 0.05f, 0.02f), frame, false);
        Box(t, "LowerShelf", new Vector3(-0.37f, 0.220f, 0f), new Vector3(2.10f, 0.025f, 0.54f), M("Platform"), false);
        Box(t, "LowerShelfEdge", new Vector3(-0.37f, 0.220f, -0.275f), new Vector3(2.10f, 0.04f, 0.02f), frame, false);

        // support under the extruder barrel
        Box(t, "BarrelSupport", new Vector3(-1.45f, 0.74f, 0f), new Vector3(0.065f, 0.64f, 0.08f), frame, true);
        Box(t, "BarrelSupportShoe", new Vector3(-1.45f, 1.08f, 0f), new Vector3(0.17f, 0.10f, 0.18f), darkSteel, false);
        Box(t, "BarrelSupportFoot", new Vector3(-1.45f, 0.44f, 0f), new Vector3(0.18f, 0.05f, 0.25f), frame, true);
    }

    static void BuildCabinet(Transform t)
    {
        Material yellow = M("Yellow");
        Material yellowDark = M("YellowDark");
        Material grey = M("Grey");
        Material darkGrey = M("DarkGrey");
        Material black = M("Black");
        Material steel = M("Steel");

        // main body
        Box(t, "Body", new Vector3(0.13f, 0.985f, 0f), new Vector3(1.46f, 1.03f, 0.78f), yellow, true);

        // slightly darker inset front plate
        Box(t, "FrontPlate", new Vector3(0.13f, 0.985f, -0.393f), new Vector3(1.40f, 0.965f, 0.012f), yellowDark, false);

        // top
        Box(t, "TopSlab", new Vector3(0.13f, 1.515f, 0f), new Vector3(1.50f, 0.035f, 0.82f), black, true);
        Box(t, "TopTrimFront", new Vector3(0.13f, 1.505f, -0.395f), new Vector3(1.46f, 0.022f, 0.02f), yellowDark, false);

        // lower grey door
        Box(t, "Door", new Vector3(-0.21f, 0.60f, -0.402f), new Vector3(0.70f, 0.20f, 0.022f), M("GreyLight"), false);
        Box(t, "DoorInset", new Vector3(-0.21f, 0.60f, -0.414f), new Vector3(0.62f, 0.14f, 0.008f), grey, false);
        Box(t, "DoorHandle", new Vector3(0.055f, 0.60f, -0.424f), new Vector3(0.024f, 0.09f, 0.02f), black, false);
        for (int i = 0; i < 2; i++)
            Cyl(t, "Hinge", new Vector3(-0.545f, 0.55f + i * 0.10f, -0.414f), 0.013f, 0.032f, steel, Quaternion.Euler(90f, 0f, 0f), false);

        // grab bar under the controller bank
        Box(t, "GrabBar", new Vector3(-0.22f, 0.730f, -0.452f), new Vector3(0.76f, 0.028f, 0.028f), grey, true);
        for (int i = 0; i < 2; i++)
            Cyl(t, "GrabBarStandoff", new Vector3(i == 0 ? -0.57f : 0.13f, 0.730f, -0.425f), 0.014f, 0.06f, steel, Quaternion.Euler(90f, 0f, 0f), false);

        // side vents (right-hand face)
        for (int i = 0; i < 7; i++)
            Box(t, "Vent", new Vector3(0.864f, 1.29f + i * 0.027f, 0.10f), new Vector3(0.008f, 0.012f, 0.16f), black, false);

        // rivets on the front plate
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0) ? -0.52f : 0.78f;
            float y = (i < 2) ? 1.46f : 0.53f;
            Cyl(t, "Rivet", new Vector3(x, y, -0.403f), 0.008f, 0.012f, steel, Quaternion.Euler(90f, 0f, 0f), false);
        }

        BuildSockets(t);
        BuildTopDetails(t);
    }

    static void BuildSockets(Transform t)
    {
        Material grey = M("Grey");
        Material white = M("White");
        Material darks = M("DarkSteel");
        Material black = M("Black");
        Material red = M("Red");
        Material steel = M("Steel");

        // mounting plate on the right side
        Box(t, "SocketPlate", new Vector3(0.872f, 0.95f, 0.10f), new Vector3(0.022f, 0.32f, 0.22f), grey, false);

        // white CEE socket
        Box(t, "SocketWhiteBody", new Vector3(0.900f, 1.010f, 0.10f), new Vector3(0.06f, 0.13f, 0.11f), white, false);
        Box(t, "SocketWhiteFace", new Vector3(0.932f, 1.010f, 0.10f), new Vector3(0.012f, 0.10f, 0.085f), white, false);
        Box(t, "SocketWhiteFlap", new Vector3(0.942f, 1.075f, 0.10f), new Vector3(0.014f, 0.045f, 0.09f), red, false);
        for (int i = 0; i < 3; i++)
            Cyl(t, "SocketPin", new Vector3(0.940f, 1.010f, 0.07f + i * 0.03f), 0.008f, 0.012f, black, Quaternion.Euler(0f, 0f, 90f), false);

        // blue low-voltage / 230V socket
        Box(t, "SocketBlueBody", new Vector3(0.900f, 0.870f, 0.10f), new Vector3(0.06f, 0.11f, 0.10f), darks, false);
        Box(t, "SocketBlueFace", new Vector3(0.932f, 0.870f, 0.10f), new Vector3(0.012f, 0.085f, 0.075f), M("DarkGrey"), false);
        Box(t, "SocketBlueFlap", new Vector3(0.942f, 0.925f, 0.10f), new Vector3(0.014f, 0.04f, 0.08f), M("DarkGrey"), false);
        // blue plug inserted into the socket
        Box(t, "Plug", new Vector3(0.965f, 0.870f, 0.10f), new Vector3(0.07f, 0.09f, 0.08f), M("LineBeige"), false);
        Cyl(t, "PlugCollar", new Vector3(0.945f, 0.870f, 0.10f), 0.045f, 0.02f, steel, Quaternion.Euler(0f, 0f, 90f), false);
        Box(t, "PlugCap", new Vector3(1.005f, 0.870f, 0.10f), new Vector3(0.025f, 0.05f, 0.045f), M("DarkGrey"), false);
    }

    static void BuildTopDetails(Transform t)
    {
        Material black = M("Black");
        Material steel = M("Steel");
        Material darkSteel = M("DarkSteel");
        Material grey = M("Grey");

        // black chimney / vent
        Box(t, "ChimneyBase", new Vector3(0.60f, 1.552f, 0.10f), new Vector3(0.22f, 0.06f, 0.22f), black, false);
        Cyl(t, "Chimney", new Vector3(0.60f, 1.70f, 0.10f), 0.068f, 0.29f, black, Quaternion.identity, true);
        Cyl(t, "ChimneyRing", new Vector3(0.60f, 1.575f, 0.10f), 0.078f, 0.022f, steel, Quaternion.identity, false);
        Cyl(t, "ChimneyLip", new Vector3(0.60f, 1.848f, 0.10f), 0.072f, 0.012f, darkSteel, Quaternion.identity, false);

        // cable glands
        Cyl(t, "Gland1", new Vector3(0.34f, 1.555f, -0.12f), 0.026f, 0.045f, darkSteel, Quaternion.identity, false);
        Cyl(t, "Gland2", new Vector3(0.42f, 1.555f, 0.02f), 0.022f, 0.04f, darkSteel, Quaternion.identity, false);

        // small grey junction box at the left end of the top
        Box(t, "TopBox", new Vector3(-0.44f, 1.558f, 0.12f), new Vector3(0.24f, 0.09f, 0.18f), grey, false);
        Box(t, "TopBoxLid", new Vector3(-0.44f, 1.606f, 0.12f), new Vector3(0.25f, 0.012f, 0.19f), darkSteel, false);
    }

    static void BuildControlPanel(Transform t)
    {
        BuildControllerBank(t);
        BuildMeters(t);
        BuildButtons(t);
        BuildLabels(t);
    }

    static void BuildControllerBank(Transform t)
    {
        float[] rows = { 1.36f, 1.11f, 0.86f };
        Material[] faces = { M("Jumo0"), M("Jumo1"), M("Jumo2") };
        string[] serials = { "3209", "3210", "3211" };

        for (int i = 0; i < rows.Length; i++)
        {
            BuildJumo(t, -0.40f, rows[i], faces[i], "JUMO_" + (i + 1), serials[i], i);
            BuildNarrowModule(t, -0.175f, rows[i], "CURRENT_" + (i + 1));
        }

        // fourth temperature controller, top middle (декоративный)
        BuildJumo(t, 0.115f, 1.36f, M("Jumo3"), "JUMO_4", "3208", -1);
        BuildNarrowModule(t, 0.335f, 1.36f, "CURRENT_4");
    }

    static void BuildJumo(Transform parent, float x, float y, Material faceMat, string name, string serial, int zoneIndex)
    {
        var unit = New(name, parent).transform;
        unit.localPosition = new Vector3(x, y, -0.401f);

        Box(unit, "Bezel", Vector3.zero, new Vector3(0.252f, 0.252f, 0.035f), M("JumoBezel"), false);
        Box(unit, "Inner", new Vector3(0f, 0f, -0.018f), new Vector3(0.226f, 0.226f, 0.008f), M("Black"), false);
        Quad(unit, "PrintedFace", new Vector3(0f, 0f, -0.025f), new Vector2(0.205f, 0.205f), faceMat);

        for (int i = 0; i < 4; i++)
        {
            float sx = (i % 2 == 0) ? -0.104f : 0.104f;
            float sy = (i < 2) ? 0.104f : -0.104f;
            Cyl(unit, "Screw", new Vector3(sx, sy, -0.021f), 0.005f, 0.007f, M("Steel"), Quaternion.Euler(90f, 0f, 0f), false);
        }

        // indicator lamps
        Sphere(unit, "XK1", new Vector3(-0.059f, 0.074f, -0.028f), 0.013f, M("LedRed"));
        Sphere(unit, "XK2", new Vector3(-0.043f, 0.074f, -0.028f), 0.011f, M("DarkGrey"));

        // large set-point knob
        Cyl(unit, "KnobRing", new Vector3(0f, 0f, -0.027f), 0.062f, 0.008f, M("DarkSteel"), Quaternion.Euler(90f, 0f, 0f), false);
        var pivot = New("SetpointKnob", unit).transform;
        pivot.localPosition = new Vector3(0f, 0f, -0.030f);
        pivot.localRotation = Quaternion.Euler(0f, 180f, 0f);
        AddKnobMesh(pivot.gameObject, 0.055f, 0.045f, M("KnobSilver"), true);
        Cyl(pivot, "Cap", new Vector3(0f, 0f, 0.047f), 0.018f, 0.006f, M("Steel"), Quaternion.Euler(90f, 0f, 0f), false);

        if (zoneIndex >= 0)
        {
            // Указатель встаёт на середину шкалы (225 °C): ход ручки -120..+120
            // точно совпадает со шкалой 50..400 °C.
            AddJumoPointer(pivot, 225f);
            AddVrPanelKnob(
                pivot.gameObject,
                (VrPanelKnob.PanelParameter)((int)VrPanelKnob.PanelParameter.BarrelZone1 + zoneIndex),
                50f, 400f, 90f, -120f, 120f, 5f);
        }
        else
        {
            // JUMO_4 остаётся декоративным.
            AddClickRotate(pivot.gameObject, 15f, -60f, 60f);
            AddJumoPointer(pivot, 110f);
        }

        // small bottom set-point potentiometers
        BuildSmallSetpoint(unit, -0.045f, -0.075f, "XP1");
        BuildSmallSetpoint(unit, 0.045f, -0.075f, "XP2");
    }

    static void AddJumoPointer(Transform knob, float value)
    {
        float faceAngle = 210f - (value - 50f) / 350f * 240f;
        float localAngle = 180f - faceAngle;
        var pointer = New("RedPointer", knob).transform;
        pointer.localPosition = new Vector3(0f, 0f, 0.003f);
        pointer.localRotation = Quaternion.Euler(0f, 0f, localAngle);
        var mesh = PointerMesh(0.092f, 0.022f);
        mesh = SaveMesh("JumoPointer", mesh);
        pointer.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        pointer.gameObject.AddComponent<MeshRenderer>().sharedMaterial = M("RedGloss");
    }

    static Mesh PointerMesh(float length, float width)
    {
        var mesh = new Mesh();
        Vector3 a = new Vector3(-0.012f, -width * 0.5f, 0f);
        Vector3 b = new Vector3(-0.012f, width * 0.5f, 0f);
        Vector3 c = new Vector3(length, 0f, 0f);
        mesh.vertices = new[] { a, b, c, a, b, c };
        mesh.triangles = new[] { 0, 2, 1, 3, 4, 5 };
        mesh.RecalculateNormals();
        return mesh;
    }

    static void BuildSmallSetpoint(Transform parent, float x, float y, string name)
    {
        Cyl(parent, name + "Base", new Vector3(x, y, -0.026f), 0.017f, 0.006f, M("DarkGrey"), Quaternion.Euler(90f, 0f, 0f), false);
        Cyl(parent, name + "Knob", new Vector3(x, y, -0.029f), 0.012f, 0.014f, M("KnobSilver"), Quaternion.Euler(90f, 0f, 0f), false);
        var slot = Box(parent, name + "Slot", new Vector3(x, y, -0.037f), new Vector3(0.004f, 0.016f, 0.003f), M("Black"), false);
        slot.transform.localEulerAngles = new Vector3(0f, 0f, 35f);
    }

    static void BuildNarrowModule(Transform parent, float x, float y, string name)
    {
        var unit = New(name, parent).transform;
        unit.localPosition = new Vector3(x, y, -0.401f);

        Box(unit, "Housing", Vector3.zero, new Vector3(0.095f, 0.250f, 0.030f), M("DarkGrey"), false);
        Box(unit, "MeterFrame", new Vector3(0f, 0.060f, -0.017f), new Vector3(0.068f, 0.112f, 0.006f), M("Black"), false);
        Quad(unit, "MeterFace", new Vector3(-0.012f, 0.060f, -0.022f), new Vector2(0.060f, 0.104f), M("CurrentFace"));

        // vertical maker's label on the right
        Box(unit, "LabelStrip", new Vector3(0.033f, 0.060f, -0.018f), new Vector3(0.018f, 0.115f, 0.005f), M("White"), false);
        var label = Label(unit, "FiebetzLabel", "FIEBETZ", new Vector3(0.033f, 0.060f, -0.022f), 0.0009f, Color.black);
        label.transform.localEulerAngles = new Vector3(0f, 0f, 90f);

        // red and black rocker switches
        Box(unit, "RedBezel", new Vector3(-0.012f, -0.052f, -0.017f), new Vector3(0.052f, 0.036f, 0.010f), M("Black"), false);
        Box(unit, "RedSwitch", new Vector3(-0.012f, -0.052f, -0.024f), new Vector3(0.040f, 0.026f, 0.010f), M("RedGloss"), false);
        Box(unit, "BlackBezel", new Vector3(-0.012f, -0.088f, -0.017f), new Vector3(0.052f, 0.036f, 0.010f), M("Black"), false);
        Box(unit, "BlackSwitch", new Vector3(-0.012f, -0.088f, -0.024f), new Vector3(0.040f, 0.026f, 0.010f), M("DarkGrey"), false);
        Box(unit, "RedDot", new Vector3(0.002f, -0.082f, -0.030f), new Vector3(0.008f, 0.008f, 0.003f), M("LedRed"), false);

        Cyl(unit, "Screw1", new Vector3(-0.038f, 0.115f, -0.019f), 0.004f, 0.006f, M("Steel"), Quaternion.Euler(90f, 0f, 0f), false);
        Cyl(unit, "Screw2", new Vector3(0.038f, 0.115f, -0.019f), 0.004f, 0.006f, M("Steel"), Quaternion.Euler(90f, 0f, 0f), false);
    }

    static void BuildControllerModule(Transform parent, float x, float y, float w, float h, float knobR, string name)
    {
        var module = New(name, parent).transform;
        module.localPosition = new Vector3(x, y, -0.401f);

        Box(module, "Body", Vector3.zero, new Vector3(w, h, 0.03f), M("Black"), false);
        Box(module, "Face", new Vector3(0f, 0f, -0.017f), new Vector3(w - 0.025f, h - 0.025f, 0.006f), M("White"), false);
        var face = Quad(module, "Scale", new Vector3(0f, 0f, -0.021f), new Vector2(w - 0.028f, h - 0.028f), M("Dial"));
        face.transform.localEulerAngles = Vector3.zero;

        // knob (axis is local Z, which also makes RotateClick rotate around the right axis)
        var knob = New("Knob", module).transform;
        knob.localPosition = new Vector3(0f, 0f, -0.022f);
        knob.localRotation = Quaternion.Euler(0f, 180f, 0f);
        AddKnobMesh(knob.gameObject, knobR, 0.05f, M("Black"), true);
        AddClickRotate(knob.gameObject, 15f, -60f, 60f);

        Box(knob, "Pointer", new Vector3(0f, knobR * 0.62f, 0.045f), new Vector3(0.006f, knobR * 0.55f, 0.004f), M("White"), false);
        Cyl(knob, "Cap", new Vector3(0f, 0f, 0.052f), knobR * 0.30f, 0.008f, M("Steel"), Quaternion.Euler(90f, 0f, 0f), false);

        // two indicator lamps on the right-hand side
        Cyl(module, "LedGreen", new Vector3(w * 0.32f, h * 0.24f, -0.026f), 0.0075f, 0.012f, M("LedGreen"), Quaternion.Euler(90f, 0f, 0f), false);
        Cyl(module, "LedRed", new Vector3(w * 0.32f, -h * 0.24f, -0.026f), 0.0075f, 0.012f, M("LedRed"), Quaternion.Euler(90f, 0f, 0f), false);

        if (w > 0.18f)
            Label(module, "Unit", "\u00b0C", new Vector3(-w * 0.30f, -h * 0.30f, -0.023f), 0.0011f, Color.black);
    }

    static void BuildMeters(Transform t)
    {
        BuildBigMeter(t, 0.655f, 1.36f, M("TachoFace"), "TACHOMETER", 0f, 100f, 0.25f, 0.245f);
        BuildBigMeter(t, 0.655f, 1.10f, M("AmmeterFace"), "AMMETER", 0f, 25f, 0.25f, 0.210f);
    }

    static void BuildBigMeter(Transform parent, float x, float y, Material faceMat, string name, float value, float maxValue, float w, float h)
    {
        var meter = New(name, parent).transform;
        meter.localPosition = new Vector3(x, y, -0.401f);

        Box(meter, "Bezel", Vector3.zero, new Vector3(w + 0.018f, h + 0.018f, 0.040f), M("Black"), false);
        Box(meter, "Inner", new Vector3(0f, 0f, -0.021f), new Vector3(w - 0.004f, h - 0.004f, 0.008f), M("DarkGrey"), false);
        Quad(meter, "PrintedFace", new Vector3(0f, 0f, -0.027f), new Vector2(w - 0.016f, h - 0.016f), faceMat);

        float faceH = h - 0.016f;
        float pivotY = (300f / 1024f - 0.5f) * faceH;
        float faceAngle = 200f - (value / Mathf.Max(1f, maxValue)) * 220f;
        var pivot = New("NeedlePivot", meter).transform;
        pivot.localPosition = new Vector3(0f, pivotY, -0.031f);
        pivot.localRotation = Quaternion.Euler(0f, 0f, faceAngle - 90f);
        float needleLen = 430f / 1024f * faceH;
        Box(pivot, "Needle", new Vector3(0f, needleLen * 0.5f, 0f), new Vector3(0.0035f, needleLen, 0.002f), M("Black"), false);
        Cyl(meter, "NeedleHub", new Vector3(0f, pivotY, -0.033f), 0.012f, 0.008f, M("Black"), Quaternion.Euler(90f, 0f, 0f), false);

        for (int i = 0; i < 4; i++)
        {
            float sx = (i % 2 == 0) ? -(w * 0.5f - 0.012f) : (w * 0.5f - 0.012f);
            float sy = (i < 2) ? (h * 0.5f - 0.012f) : -(h * 0.5f - 0.012f);
            Cyl(meter, "Screw", new Vector3(sx, sy, -0.023f), 0.005f, 0.006f, M("Steel"), Quaternion.Euler(90f, 0f, 0f), false);
        }
    }

    static void BuildButtons(Transform t)
    {
        BuildEmergencyButton(t, 0.55f, 0.945f);
        BuildMainSwitch(t, 0.55f, 0.70f);
        BuildBlackKnob(t, 0.81f, 0.91f);
        BuildRedLamp(t, 0.81f, 0.81f);
        BuildKeySwitch(t, 0.81f, 0.72f);
        BuildSymbolSwitch(t, 0.81f, 0.615f);
        BuildLeftHardware(t);
    }

    static void BuildEmergencyButton(Transform t, float x, float y)
    {
        Cyl(t, "EmergencyBase", new Vector3(x, y, -0.414f), 0.052f, 0.014f, M("DarkGrey"), Quaternion.Euler(90f, 0f, 0f), false);
        Cyl(t, "EmergencyCollar", new Vector3(x, y, -0.422f), 0.046f, 0.012f, M("Black"), Quaternion.Euler(90f, 0f, 0f), false);
        var emergency = New("EmergencyStop", t).transform;
        emergency.localPosition = new Vector3(x, y, -0.430f);
        emergency.localRotation = Quaternion.Euler(0f, 180f, 0f);
        AddMushroomMesh(emergency.gameObject, 0.043f, 0.030f, M("RedGloss"));
        AddClickPress(emergency.gameObject, -0.012f);
    }

    static void BuildMainSwitch(Transform t, float x, float y)
    {
        Quad(t, "MainSwitchLabel", new Vector3(x, y + 0.16f, -0.413f), new Vector2(0.24f, 0.075f), M("MainLabel"));

        Cyl(t, "MainSwitchRing", new Vector3(x, y, -0.414f), 0.122f, 0.006f, M("Yellow"), Quaternion.Euler(90f, 0f, 0f), false);
        Cyl(t, "MainSwitchPlate", new Vector3(x, y, -0.420f), 0.104f, 0.014f, M("Red"), Quaternion.Euler(90f, 0f, 0f), false);

        var handle = New("MainSwitchHandle", t).transform;
        handle.localPosition = new Vector3(x, y, -0.436f);
        handle.localRotation = Quaternion.Euler(0f, 0f, -18f);
        Box(handle, "Grip", Vector3.zero, new Vector3(0.150f, 0.045f, 0.030f), M("RedGloss"), true);
        Box(handle, "Pointer", new Vector3(0f, 0.036f, -0.018f), new Vector3(0.010f, 0.028f, 0.004f), M("White"), false);
        Cyl(handle, "Screw", new Vector3(0f, 0f, -0.019f), 0.014f, 0.008f, M("Steel"), Quaternion.Euler(90f, 0f, 0f), false);
        AddClickRotate(handle.gameObject, 15f, -90f, 90f);

        Label(t, "MainZero", "0", new Vector3(x - 0.135f, y, -0.417f), 0.0016f, Color.black);
        Label(t, "MainOne", "I", new Vector3(x, y + 0.135f, -0.417f), 0.0016f, Color.black);
    }

    static void BuildBlackKnob(Transform t, float x, float y)
    {
        Cyl(t, "BlackKnobScale", new Vector3(x, y, -0.414f), 0.075f, 0.006f, M("SpeedScale"), Quaternion.Euler(90f, 0f, 0f), false);
        Cyl(t, "BlackKnobRing", new Vector3(x, y, -0.422f), 0.055f, 0.012f, M("Steel"), Quaternion.Euler(90f, 0f, 0f), false);

        var knob = New("BlackKnob", t).transform;
        knob.localPosition = new Vector3(x, y, -0.432f);
        knob.localRotation = Quaternion.Euler(0f, 180f, 0f);
        AddKnobMesh(knob.gameObject, 0.048f, 0.045f, M("Black"), true);
        // белый указатель на торце ручки: локальный +Z смотрит наружу
        Box(knob, "Pointer", new Vector3(0f, 0.030f, 0.047f), new Vector3(0.006f, 0.030f, 0.004f), M("White"), false);
        Cyl(knob, "Cap", new Vector3(0f, 0f, 0.047f), 0.016f, 0.006f, M("Steel"), Quaternion.Euler(90f, 0f, 0f), false);

        AddVrPanelKnob(
            knob.gameObject,
            VrPanelKnob.PanelParameter.ScrewSpeed,
            0f, 100f, 10f, -120f, 120f, 1f);
    }

    static void BuildRedLamp(Transform t, float x, float y)
    {
        Box(t, "LampBezel", new Vector3(x, y, -0.414f), new Vector3(0.052f, 0.034f, 0.012f), M("Black"), false);
        Box(t, "RedLamp", new Vector3(x, y, -0.422f), new Vector3(0.034f, 0.020f, 0.008f), M("LedRed"), false);
    }

    static void BuildKeySwitch(Transform t, float x, float y)
    {
        Cyl(t, "KeyBase", new Vector3(x, y, -0.414f), 0.028f, 0.012f, M("Steel"), Quaternion.Euler(90f, 0f, 0f), false);
        Cyl(t, "KeyCollar", new Vector3(x, y, -0.422f), 0.020f, 0.010f, M("DarkGrey"), Quaternion.Euler(90f, 0f, 0f), false);

        var key = New("Key", t).transform;
        key.localPosition = new Vector3(x, y, -0.426f);
        key.localRotation = Quaternion.Euler(0f, 0f, 28f);
        Box(key, "Blade", new Vector3(0f, 0.024f, 0f), new Vector3(0.007f, 0.045f, 0.006f), M("Brass"), true);
        Cyl(key, "Bow", new Vector3(0f, -0.008f, 0f), 0.015f, 0.006f, M("Steel"), Quaternion.Euler(90f, 0f, 0f), false);

        Box(t, "EinPlate", new Vector3(x, y - 0.045f, -0.414f), new Vector3(0.065f, 0.022f, 0.006f), M("White"), false);
        Label(t, "EinText", "EIN", new Vector3(x, y - 0.045f, -0.419f), 0.0010f, Color.black);
    }

    static void BuildSymbolSwitch(Transform t, float x, float y)
    {
        Box(t, "SymbolBase", new Vector3(x, y, -0.414f), new Vector3(0.058f, 0.038f, 0.012f), M("Black"), false);
        Box(t, "SymbolRocker", new Vector3(x, y, -0.422f), new Vector3(0.042f, 0.024f, 0.008f), M("DarkGrey"), false);
        Label(t, "SymbolText", "0", new Vector3(x, y, -0.427f), 0.0010f, Color.white);
    }

    static void BuildLeftHardware(Transform t)
    {
        var knob = New("LeftSideKnob", t).transform;
        knob.localPosition = new Vector3(-0.56f, 1.15f, -0.414f);
        knob.localRotation = Quaternion.Euler(0f, 180f, 0f);
        AddKnobMesh(knob.gameObject, 0.028f, 0.040f, M("Black"), true);
        AddClickRotate(knob.gameObject, 15f, -60f, 60f);
        Box(knob, "Pointer", new Vector3(0f, 0.014f, 0.043f), new Vector3(0.005f, 0.020f, 0.003f), M("White"), false);

        Cyl(t, "LeftLock", new Vector3(-0.56f, 1.00f, -0.414f), 0.028f, 0.010f, M("Steel"), Quaternion.Euler(90f, 0f, 0f), false);
        Box(t, "LeftKeyhole", new Vector3(-0.56f, 1.00f, -0.421f), new Vector3(0.006f, 0.018f, 0.004f), M("Black"), false);
        Cyl(t, "LeftScrew", new Vector3(-0.56f, 1.32f, -0.414f), 0.016f, 0.008f, M("Steel"), Quaternion.Euler(90f, 0f, 0f), false);
    }

    static void BuildRoundKnob(Transform t, Vector3 pos, float radius, float depth, string name)
    {
        // white scale behind
        Cyl(t, name + "_Scale", new Vector3(pos.x, pos.y, -0.414f), radius + 0.018f, 0.005f, M("Dial"), Quaternion.Euler(90f, 0f, 0f), false);
        var pivot = New(name, t).transform;
        pivot.localPosition = new Vector3(pos.x, pos.y, -0.425f);
        pivot.localRotation = Quaternion.Euler(0f, 180f, 0f);
        AddKnobMesh(pivot.gameObject, radius, depth, M("Black"), true);
        Box(pivot, "Pointer", new Vector3(0f, radius * 0.60f, depth), new Vector3(0.006f, radius * 0.55f, 0.004f), M("White"), false);
    }

    static void BuildLabels(Transform t)
    {
        // COLLIN logo on the lower door (in front of the door inset)
        Quad(t, "CollinLogo", new Vector3(-0.36f, 0.60f, -0.428f), new Vector2(0.30f, 0.075f), M("Logo"));

        // hand-written channel numbers, as on the original panel
        AddHandwritten(t, "1", new Vector3(-0.555f, 1.36f, -0.417f), 0.0016f, -8f);
        AddHandwritten(t, "2", new Vector3(-0.555f, 1.11f, -0.417f), 0.0016f, -6f);
        AddHandwritten(t, "3", new Vector3(-0.555f, 0.86f, -0.417f), 0.0016f, -9f);
        AddHandwritten(t, "4", new Vector3(0.450f, 1.42f, -0.417f), 0.0014f, -5f);
        AddHandwritten(t, "N° 2", new Vector3(0.090f, 0.75f, -0.417f), 0.0012f, -4f);

        // panel corner screws
        float[] sx = { -0.55f, 0.82f };
        float[] sy = { 1.48f, 0.48f };
        foreach (float x in sx)
            foreach (float y in sy)
                Cyl(t, "PanelScrew", new Vector3(x, y, -0.402f), 0.008f, 0.008f, M("Steel"), Quaternion.Euler(90f, 0f, 0f), false);
    }

    static void AddHandwritten(Transform t, string text, Vector3 pos, float size, float angle)
    {
        var label = Label(t, "Handwritten_" + text, text, pos, size, new Color(0.58f, 0.21f, 0.06f));
        label.fontStyle = FontStyle.Italic;
        label.transform.localEulerAngles = new Vector3(0f, 0f, angle);
    }

    static void BuildPlaque(Transform t, Vector3 pos, float w, float h)
    {
        Box(t, "Plaque", pos, new Vector3(w, h, 0.008f), M("Black"), false);
        Box(t, "PlaqueIcon", new Vector3(pos.x - w * 0.36f, pos.y, pos.z - 0.006f), new Vector3(h * 0.24f, h * 0.24f, 0.003f), M("White"), false);
        var label = Label(t, "PlaqueText", "COLLIN", new Vector3(pos.x + w * 0.06f, pos.y, pos.z - 0.007f), h * 0.076f, Color.white);
        label.transform.localScale = new Vector3(2.15f, 1f, 1f);
    }

    static void BuildWarnings(Transform t)
    {
        // yellow warning triangle left of the emergency stop
        Vector3 c = new Vector3(0.155f, 0.735f, -0.415f);
        Triangle(t, "WarningEdge", c, 0.105f, 0.095f, M("Black"));
        Triangle(t, "WarningFace", c + new Vector3(0f, 0f, -0.002f), 0.092f, 0.083f, M("Yellow"));
        Box(t, "WarningMark", c + new Vector3(0f, 0.003f, -0.004f), new Vector3(0.007f, 0.030f, 0.003f), M("Black"), false);
        Sphere(t, "WarningDot", c + new Vector3(0f, -0.022f, -0.004f), 0.010f, M("Black"));
    }

    // ------------------------------------------------------------------
    // Extruder
    // ------------------------------------------------------------------
    static void BuildExtruder(Transform t)
    {
        Material steel = M("Steel");
        Material darkSteel = M("DarkSteel");
        Material black = M("Black");
        Material frame = M("Frame");

        // gearbox / drive at the cabinet end
        Box(t, "Gearbox", new Vector3(-0.68f, 1.24f, 0.14f), new Vector3(0.23f, 0.30f, 0.26f), M("DarkGrey"), true);
        Box(t, "GearboxTop", new Vector3(-0.68f, 1.40f, 0.14f), new Vector3(0.19f, 0.03f, 0.20f), darkSteel, false);
        Cyl(t, "Coupling", new Vector3(-0.56f, 1.24f, 0.06f), 0.135f, 0.10f, black, Quaternion.Euler(0f, 0f, 90f), false);
        Cyl(t, "CouplingBolt", new Vector3(-0.505f, 1.24f, 0.06f), 0.145f, 0.014f, steel, Quaternion.Euler(0f, 0f, 90f), false);

        // barrel sections (axis X)
        float y = 1.24f, z = 0.06f;
        float[] centers = { -0.745f, -1.005f, -1.265f };
        float[] lengths = { 0.23f, 0.23f, 0.23f };
        for (int i = 0; i < centers.Length; i++)
        {
            Cyl(t, "BarrelSection_" + (i + 1), new Vector3(centers[i], y, z), 0.105f, lengths[i], steel, Quaternion.Euler(0f, 0f, 90f), true);
            // heating band
            Cyl(t, "HeatingBand_" + (i + 1), new Vector3(centers[i], y, z), 0.116f, 0.075f, darkSteel, Quaternion.Euler(0f, 0f, 90f), false);
            Box(t, "BandClamp_" + (i + 1), new Vector3(centers[i], y + 0.112f, z), new Vector3(0.075f, 0.014f, 0.035f), steel, false);
            Box(t, "Thermocouple_" + (i + 1), new Vector3(centers[i] + 0.02f, y + 0.112f, z + 0.02f), new Vector3(0.03f, 0.035f, 0.03f), black, false);
        }

        // flanges between the sections, with bolt heads
        float[] flanges = { -0.88f, -1.14f, -1.40f };
        foreach (float x in flanges)
        {
            Cyl(t, "Flange", new Vector3(x, y, z), 0.125f, 0.018f, steel, Quaternion.Euler(0f, 0f, 90f), false);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Cyl(t, "FlangeBolt", new Vector3(x + 0.012f, y + Mathf.Cos(a) * 0.098f, z + Mathf.Sin(a) * 0.098f),
                    0.007f, 0.016f, steel, Quaternion.Euler(0f, 0f, 90f), false);
            }
        }

        // die head / nozzle
        Cyl(t, "DieFlange", new Vector3(-1.45f, y, z), 0.13f, 0.035f, steel, Quaternion.Euler(0f, 0f, 90f), false);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            Cyl(t, "DieBolt", new Vector3(-1.472f, y + Mathf.Cos(a) * 0.104f, z + Mathf.Sin(a) * 0.104f),
                0.007f, 0.016f, steel, Quaternion.Euler(0f, 0f, 90f), false);
        }
        Cyl(t, "DieClampRing", new Vector3(-1.405f, y, z), 0.132f, 0.032f, steel, Quaternion.Euler(0f, 0f, 90f), false);

        // small black valve handwheel on the die head
        Cyl(t, "DieHandwheel", new Vector3(-1.50f, y + 0.08f, z - 0.12f), 0.048f, 0.020f, black, Quaternion.Euler(90f, 0f, 0f), false);
        Cyl(t, "DieHandwheelHub", new Vector3(-1.50f, y + 0.08f, z - 0.132f), 0.013f, 0.012f, steel, Quaternion.Euler(90f, 0f, 0f), false);
        Lathe(t, "DieCone", new Vector3(-1.44f, y, z), Quaternion.Euler(0f, -90f, 0f), M("Steel"),
            new[] {
                new Vector2(0.115f, 0f),
                new Vector2(0.115f, 0.03f),
                new Vector2(0.075f, 0.10f),
                new Vector2(0.050f, 0.12f)
            }, 32, true, true);
        Cyl(t, "Nozzle", new Vector3(-1.60f, y, z), 0.036f, 0.10f, M("Steel"), Quaternion.Euler(0f, 0f, 90f), false);
        Cyl(t, "NozzleBrass", new Vector3(-1.575f, y, z), 0.045f, 0.018f, M("Brass"), Quaternion.Euler(0f, 0f, 90f), false);

        // feed throat and hopper base
        Cyl(t, "FeedThroat", new Vector3(-0.27f, 1.385f, z), 0.072f, 0.22f, steel, Quaternion.identity, false);
        Cyl(t, "ThroatFlangeTop", new Vector3(-0.27f, 1.495f, z), 0.092f, 0.022f, darkSteel, Quaternion.identity, false);
        Cyl(t, "ThroatFlangeBottom", new Vector3(-0.27f, 1.285f, z), 0.088f, 0.018f, darkSteel, Quaternion.identity, false);

        // support bracket
        Box(t, "BarrelSaddle", new Vector3(-1.45f, 1.15f, z), new Vector3(0.13f, 0.10f, 0.15f), frame, false);


    }

    static void BuildHopper(Transform t)
    {
        Material hopper = M("Hopper");
        Material steel = M("Steel");
        Material darkSteel = M("DarkSteel");
        Material black = M("Black");

        float x = -0.27f, z = 0.06f;
        float baseY = 1.505f;

        // square lower adapter and tapered sheet-metal hopper, like the machine on site
        Box(t, "HopperFlange", new Vector3(x, baseY + 0.02f, z), new Vector3(0.22f, 0.035f, 0.20f), darkSteel, false);
        Box(t, "HopperAdapter", new Vector3(x, baseY + 0.085f, z), new Vector3(0.18f, 0.11f, 0.16f), hopper, false);
        BoxFrustum(t, "HopperBody", new Vector3(x, baseY + 0.14f, z), 0.44f, 0.36f, 0.18f, 0.16f, 0.48f, hopper);

        // top rim and lid
        float topY = baseY + 0.14f + 0.48f;
        Box(t, "HopperRimFront", new Vector3(x, topY, z - 0.19f), new Vector3(0.46f, 0.025f, 0.025f), darkSteel, false);
        Box(t, "HopperRimBack", new Vector3(x, topY, z + 0.19f), new Vector3(0.46f, 0.025f, 0.025f), darkSteel, false);
        Box(t, "HopperRimLeft", new Vector3(x - 0.23f, topY, z), new Vector3(0.025f, 0.025f, 0.38f), darkSteel, false);
        Box(t, "HopperRimRight", new Vector3(x + 0.23f, topY, z), new Vector3(0.025f, 0.025f, 0.38f), darkSteel, false);
        Box(t, "HopperLid", new Vector3(x, topY + 0.014f, z), new Vector3(0.47f, 0.014f, 0.39f), darkSteel, false);
        Box(t, "HopperLidHandle", new Vector3(x, topY + 0.032f, z), new Vector3(0.13f, 0.012f, 0.024f), black, false);

        // front inspection window
        var win = New("HopperWindow", t).transform;
        win.localPosition = new Vector3(x, baseY + 0.39f, z - 0.157f);
        win.localRotation = Quaternion.Euler(5f, 0f, 0f);
        Box(win, "Glass", Vector3.zero, new Vector3(0.10f, 0.13f, 0.006f), M("DarkGrey"), false);
        Box(win, "FrameTop", new Vector3(0f, 0.072f, -0.002f), new Vector3(0.115f, 0.012f, 0.012f), steel, false);
        Box(win, "FrameBottom", new Vector3(0f, -0.072f, -0.002f), new Vector3(0.115f, 0.012f, 0.012f), steel, false);

        // side vibrator motor
        Cyl(t, "Vibrator", new Vector3(x + 0.18f, baseY + 0.25f, z), 0.045f, 0.11f, black, Quaternion.Euler(0f, 0f, 90f), false);
        Box(t, "VibratorBracket", new Vector3(x + 0.10f, baseY + 0.25f, z), new Vector3(0.10f, 0.05f, 0.07f), darkSteel, false);

        // two steel support rods back to the cabinet top
        SupportRod(t, new Vector3(x - 0.02f, 1.50f, z - 0.20f), new Vector3(x - 0.08f, baseY + 0.48f, z - 0.16f), 0.014f, steel);
        SupportRod(t, new Vector3(x - 0.02f, 1.50f, z + 0.20f), new Vector3(x - 0.08f, baseY + 0.48f, z + 0.16f), 0.014f, steel);
    }

    static void SupportRod(Transform parent, Vector3 a, Vector3 b, float radius, Material mat)
    {
        var go = Cyl(parent, "SupportRod", (a + b) * 0.5f, radius, Vector3.Distance(a, b), mat, Quaternion.identity, false);
        go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
    }

    // ------------------------------------------------------------------
    // Cables / hoses
    // ------------------------------------------------------------------
    static void BuildCables(Transform t)
    {
        Material beige = M("LineBeige");
        Material black = M("LineBlack");

        // thick beige hose draped across the control panel
        Cable(t, "BeigeHose", beige, 0.027f, new[]
        {
            new Vector3(-0.19f, 2.06f, 0.02f),
            new Vector3(-0.10f, 1.92f, -0.18f),
            new Vector3(0.02f, 1.76f, -0.40f),
            new Vector3(0.18f, 1.56f, -0.49f),
            new Vector3(0.36f, 1.37f, -0.51f),
            new Vector3(0.54f, 1.17f, -0.51f),
            new Vector3(0.50f, 1.01f, -0.52f),
            new Vector3(0.31f, 0.91f, -0.53f),
            new Vector3(0.10f, 0.80f, -0.54f),
            new Vector3(-0.08f, 0.68f, -0.54f)
        }, 6);

        // black supply cable from the top to the right-hand socket
        Cable(t, "PowerCable", black, 0.013f, new[]
        {
            new Vector3(0.53f, 1.56f, 0.22f),
            new Vector3(0.72f, 1.48f, 0.27f),
            new Vector3(0.88f, 1.30f, 0.23f),
            new Vector3(0.97f, 1.10f, 0.17f),
            new Vector3(0.99f, 0.94f, 0.14f),
            new Vector3(0.95f, 0.78f, 0.16f),
            new Vector3(0.91f, 0.52f, 0.10f),
            new Vector3(0.95f, 0.22f, -0.02f),
            new Vector3(1.18f, 0.07f, 0.18f)
        }, 6);

        // cable from the die down to the frame
        Cable(t, "DieCable", black, 0.017f, new[]
        {
            new Vector3(-1.67f, 1.22f, 0.14f),
            new Vector3(-1.74f, 1.05f, 0.22f),
            new Vector3(-1.63f, 0.80f, 0.29f),
            new Vector3(-1.38f, 0.55f, 0.30f),
            new Vector3(-0.95f, 0.42f, 0.28f),
            new Vector3(-0.55f, 0.40f, 0.26f)
        }, 6);

        // thin thermocouple wire from the middle band to the cabinet top
        Cable(t, "SensorWire", black, 0.006f, new[]
        {
            new Vector3(-1.00f, 1.36f, 0.08f),
            new Vector3(-0.92f, 1.50f, 0.04f),
            new Vector3(-0.78f, 1.57f, -0.02f),
            new Vector3(-0.62f, 1.50f, -0.10f)
        }, 5);
    }

    // ------------------------------------------------------------------
    // Primitive / mesh helpers
    // ------------------------------------------------------------------
    static GameObject New(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go;
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool collider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        var col = go.GetComponent<Collider>();
        if (!collider) Object.DestroyImmediate(col);
        return go;
    }

    static GameObject Cyl(Transform parent, string name, Vector3 pos, float radius, float height, Material mat, Quaternion rot, bool collider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        var col = go.GetComponent<Collider>();
        if (!collider) Object.DestroyImmediate(col);
        return go;
    }

    static GameObject Sphere(Transform parent, string name, Vector3 pos, float diameter, Material mat, bool collider = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * diameter;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Quad(Transform parent, string name, Vector3 pos, Vector2 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Triangle(Transform parent, string name, Vector3 pos, float width, float height, Material mat)
    {
        var go = New(name, parent);
        go.transform.localPosition = pos;
        var mesh = new Mesh();
        Vector3 a = new Vector3(-width * 0.5f, -height * 0.5f, 0f);
        Vector3 b = new Vector3(width * 0.5f, -height * 0.5f, 0f);
        Vector3 c = new Vector3(0f, height * 0.5f, 0f);
        mesh.vertices = new[] { a, b, c, a, b, c };
        mesh.triangles = new[] { 0, 2, 1, 3, 4, 5 };
        mesh.RecalculateNormals();
        mesh = SaveMesh("Triangle_" + Mathf.RoundToInt(width * 100000f) + "_" + Mathf.RoundToInt(height * 100000f), mesh);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        return go;
    }

    static GameObject BoxFrustum(Transform parent, string name, Vector3 bottomCenter, float topW, float topD, float bottomW, float bottomD, float height, Material mat)
    {
        var go = New(name, parent);
        go.transform.localPosition = bottomCenter;
        var mesh = BoxFrustumMesh(topW, topD, bottomW, bottomD, height);
        mesh = SaveMesh("BoxFrustum_" + name, mesh);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static Mesh BoxFrustumMesh(float topW, float topD, float bottomW, float bottomD, float height)
    {
        var mesh = new Mesh();
        float bw = bottomW * 0.5f, bd = bottomD * 0.5f;
        float tw = topW * 0.5f, td = topD * 0.5f;
        var v = new[]
        {
            new Vector3(-bw, 0f, -bd), new Vector3(bw, 0f, -bd), new Vector3(bw, 0f, bd), new Vector3(-bw, 0f, bd),
            new Vector3(-tw, height, -td), new Vector3(tw, height, -td), new Vector3(tw, height, td), new Vector3(-tw, height, td)
        };
        mesh.vertices = v;
        mesh.uv = new[]
        {
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f)
        };
        var tris = new System.Collections.Generic.List<int>
        {
            // front (-Z)
            0, 5, 1, 0, 4, 5,
            // back (+Z)
            3, 2, 6, 3, 6, 7,
            // left (-X)
            3, 4, 0, 3, 7, 4,
            // right (+X)
            1, 6, 2, 1, 5, 6,
            // bottom (-Y)
            0, 1, 2, 0, 2, 3
        };
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static GameObject Lathe(Transform parent, string name, Vector3 pos, Quaternion rot, Material mat, Vector2[] profile, int segments, bool capStart, bool capEnd)
    {
        var go = New(name, parent);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        var mesh = LatheMesh(profile, segments, capStart, capEnd);
        mesh = SaveMesh("Lathe_" + name, mesh);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        return go;
    }

    static Mesh LatheMesh(Vector2[] profile, int segments, bool capStart, bool capEnd)
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        int n = profile.Length;

        for (int i = 0; i < n; i++)
            for (int s = 0; s <= segments; s++)
            {
                float a = (s / (float)segments) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * profile[i].x, Mathf.Sin(a) * profile[i].x, profile[i].y));
                uvs.Add(new Vector2(s / (float)segments, i / (float)(n - 1)));
            }

        for (int i = 0; i < n - 1; i++)
            for (int s = 0; s < segments; s++)
            {
                int a = i * (segments + 1) + s;
                int b = a + 1;
                int c = a + segments + 1;
                int d = c + 1;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }

        if (capStart && profile[0].x > 0f)
        {
            int center = verts.Count;
            verts.Add(new Vector3(0f, 0f, profile[0].y));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int s = 0; s < segments; s++)
            {
                tris.Add(center); tris.Add(s + 1); tris.Add(s);
            }
        }

        if (capEnd && profile[n - 1].x > 0f)
        {
            int center = verts.Count;
            int start = (n - 1) * (segments + 1);
            verts.Add(new Vector3(0f, 0f, profile[n - 1].y));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int s = 0; s < segments; s++)
            {
                tris.Add(center); tris.Add(start + s); tris.Add(start + s + 1);
            }
        }

        var mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AddKnobMesh(GameObject go, float radius, float depth, Material mat, bool collider)
    {
        // profile (radius, z) from back to front, with a small chamfer
        var profile = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(radius, 0f),
            new Vector2(radius, depth - 0.007f),
            new Vector2(radius - 0.007f, depth),
            new Vector2(0f, depth)
        };
        var mesh = LatheMesh(profile, 36, true, true);
        mesh = SaveMesh("Knob_" + Mathf.RoundToInt(radius * 10000f) + "_" + Mathf.RoundToInt(depth * 10000f), mesh);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        if (collider)
        {
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0f, depth * 0.5f);
            col.size = new Vector3(radius * 2f, radius * 2f, depth);
        }
    }

    static void AddMushroomMesh(GameObject go, float radius, float depth, Material mat)
    {
        var profile = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(radius, 0f),
            new Vector2(radius, depth * 0.55f),
            new Vector2(radius * 0.86f, depth * 0.85f),
            new Vector2(radius * 0.55f, depth),
            new Vector2(0f, depth)
        };
        var mesh = LatheMesh(profile, 36, true, true);
        mesh = SaveMesh("Mushroom_" + Mathf.RoundToInt(radius * 10000f) + "_" + Mathf.RoundToInt(depth * 10000f), mesh);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0f, depth * 0.5f);
        col.size = new Vector3(radius * 2f, radius * 2f, depth);
    }

    static TextMesh Label(Transform parent, string name, string text, Vector3 pos, float size, Color color)
    {
        var go = New(name, parent);
        go.transform.localPosition = pos;
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontSize = 64;
        tm.characterSize = size;
        tm.fontStyle = FontStyle.Bold;
        tm.color = color;
        tm.font = GetFont();
        tm.richText = false;
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = tm.font.material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
        return tm;
    }

    static Font GetFont()
    {
        if (labelFont != null) return labelFont;
        labelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (labelFont == null)
            labelFont = Font.CreateDynamicFontFromOSFont("Arial", 32);
        return labelFont;
    }

    static void AddClickRotate(GameObject go, float step, float min, float max)
    {
        var comp = go.AddComponent<RotateClick>();
        var so = new SerializedObject(comp);
        so.FindProperty("rotAng").floatValue = step;
        so.FindProperty("minAng").floatValue = min;
        so.FindProperty("maxAng").floatValue = max;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Интерактивная VR-ручка: XRSimpleInteractable + XRPokeFilter + VrPanelKnob.
    // Без XRPokeFilter правый XRPokeInteractor (requirePokeFilter = true) не считает
    // ручку валидной целью, и наконечник контроллера не «входит» в ручку.
    static void AddVrPanelKnob(
        GameObject go,
        VrPanelKnob.PanelParameter parameter,
        float min, float max, float value,
        float angleMin, float angleMax,
        float step)
    {
        var simple = go.GetComponent<XRSimpleInteractable>();
        if (simple == null)
            simple = go.AddComponent<XRSimpleInteractable>();

        var collider = go.GetComponent<Collider>();
        if (collider != null && go.GetComponent<XRPokeFilter>() == null)
        {
            var pokeFilter = go.AddComponent<XRPokeFilter>();

            // Рука входит в ручку спереди: локальный +Z ручки смотрит наружу
            // (Euler(0,180,0)), поэтому нужна NegativeZ, а не Z.
            var config = pokeFilter.pokeConfiguration.Value;
            if (config != null)
            {
                config.pokeDirection = PokeAxis.NegativeZ;
            }

            pokeFilter.pokeInteractable = simple;
            pokeFilter.pokeCollider = collider;
        }

        var knob = go.AddComponent<VrPanelKnob>();

        var so = new SerializedObject(knob);
        so.FindProperty("parameter").enumValueIndex = (int)parameter;
        so.FindProperty("minValue").floatValue = min;
        so.FindProperty("maxValue").floatValue = max;
        so.FindProperty("angleAtMin").floatValue = angleMin;
        so.FindProperty("angleAtMax").floatValue = angleMax;
        so.FindProperty("step").floatValue = step;
        so.FindProperty("currentValue").floatValue = value;
        // Базовая ориентация ручек панели (локальный +Z смотрит наружу).
        so.FindProperty("baseRotationEuler").vector3Value = new Vector3(0f, 180f, 0f);
        so.FindProperty("pokeRotationSign").floatValue = -1f;
        so.FindProperty("pokeRadiusThreshold").floatValue = 0.015f;
        so.FindProperty("maxPokeDeltaPerFrame").floatValue = 25f;
        so.FindProperty("pokeMaxDistance").floatValue = 0.12f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AddClickPress(GameObject go, float depth)
    {
        var comp = go.AddComponent<BackPressClick>();
        var so = new SerializedObject(comp);
        so.FindProperty("depth").floatValue = depth;
        so.FindProperty("timeBack").floatValue = 0.6f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static LineRenderer Cable(Transform parent, string name, Material mat, float width, Vector3[] control, int subdivisions)
    {
        var go = New(name, parent);
        var lr = go.AddComponent<LineRenderer>();
        var points = SmoothPath(control, subdivisions);
        lr.useWorldSpace = false;
        lr.positionCount = points.Length;
        lr.SetPositions(points);
        lr.widthMultiplier = width;
        lr.numCapVertices = 6;
        lr.numCornerVertices = 8;
        lr.textureMode = LineTextureMode.Stretch;
        lr.alignment = LineAlignment.View;
        lr.sharedMaterial = mat;
        lr.shadowCastingMode = ShadowCastingMode.On;
        lr.receiveShadows = true;
        return lr;
    }

    static Vector3[] SmoothPath(Vector3[] control, int subdivisions)
    {
        if (control.Length < 2) return control;
        var result = new List<Vector3>();
        for (int i = 0; i < control.Length - 1; i++)
        {
            Vector3 p0 = control[Mathf.Max(i - 1, 0)];
            Vector3 p1 = control[i];
            Vector3 p2 = control[i + 1];
            Vector3 p3 = control[Mathf.Min(i + 2, control.Length - 1)];
            for (int j = 0; j < subdivisions; j++)
            {
                float u = j / (float)subdivisions;
                result.Add(CatmullRom(p0, p1, p2, p3, u));
            }
        }
        result.Add(control[control.Length - 1]);
        return result.ToArray();
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    // ------------------------------------------------------------------
    // Scene placement
    // ------------------------------------------------------------------
    static void PlaceInstance()
    {
        Transform parent = null;
        var trainable = GameObject.Find("Trainable");
        if (trainable != null)
            parent = trainable.transform.Find("Objects");

        if (parent == null)
        {
            var sceneRoot = New("Objects", null).transform;
            parent = sceneRoot;
        }

        var old = parent.Find(RootName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError("[ExtruderControlPanel] Prefab was not created: " + PrefabPath);
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = RootName;
        instance.transform.localPosition = ScenePosition;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        Selection.activeGameObject = instance;
        EditorSceneManager.MarkSceneDirty(instance.scene);
        SceneView.lastActiveSceneView?.FrameSelected();
    }
}
#endif
