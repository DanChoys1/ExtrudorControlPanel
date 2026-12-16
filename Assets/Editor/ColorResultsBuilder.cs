#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Создаёт отдельную вкладку «Цвет» с образцом цвета и графиками dE/L/a/b
// для обучаемого (сцена) и инструктора (SetTaskCanvas.prefab).
// Запуск: Tools > Color > Build Color Results
public static class ColorResultsBuilder
{
    const string PrefabPath = "Assets/Scenes/Prefabs/UI/SetTaskCanvas.prefab";
    const string GraphPath = "Assets/Scenes/Prefabs/UI/Graph.prefab";
    const string FontPath = "Assets/Scenes/Fonts/times-new-roman SDF.asset";

    [MenuItem("Tools/Color/Build Color Results")]
    public static void Build()
    {
        BuildStudent();
        BuildInstructor();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("ColorResultsBuilder: OK");
    }

    //////////////////////////////////////////////////////////////
    // Обучаемый: Trainable/UI/ResCanvas
    //////////////////////////////////////////////////////////////

    static void BuildStudent()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) throw new Exception("No active scene");

        GameObject canvas = GameObject.Find("Trainable/UI/ResCanvas");
        if (canvas == null) throw new Exception("Trainable/UI/ResCanvas not found");

        Transform menu = canvas.transform.Find("Menu");
        Transform panels = canvas.transform.Find("Panels");
        Transform sourceButton = menu.Find("OpenLogButton");
        if (menu == null || panels == null || sourceButton == null)
            throw new Exception("Student ResCanvas structure not found");

        RemoveChild(menu, "OpenColorButton");
        RemoveChild(panels, "ColorPanel");

        GameObject button = UnityEngine.Object.Instantiate(sourceButton.gameObject, menu);
        button.name = "OpenColorButton";
        button.SetActive(true);
        SetText(button, "Цвет");
        var buttonRt = (RectTransform)button.transform;
        buttonRt.anchoredPosition = new Vector2(847f, -10f);
        var selected = button.GetComponent<SelectedBtn>();
        if (selected != null) selected.Name = "Цвет";

        GameObject panel = CreatePanel(panels, "ColorPanel", ResPanelColor(panels));
        panel.SetActive(true);
        ColorPanelParts parts = BuildPanelContent(panel.transform, false);

        SwitchPanels switcher = panels.GetComponent<SwitchPanels>();
        if (switcher == null) throw new Exception("SwitchPanels not found on ResCanvas/Panels");
        RemoveSwitchEntries(switcher, "ColorPanel", "Цвет");
        AddStudentSwitch(switcher, button.GetComponent<VrButton>(), panel, "Цвет");

        ColorResultsBinder binder = canvas.GetComponent<ColorResultsBinder>();
        if (binder == null) binder = canvas.AddComponent<ColorResultsBinder>();
        WireBinder(binder, false, parts);

        EditorUtility.SetDirty(canvas);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static Color ResPanelColor(Transform panels)
    {
        Transform res = panels.Find("ResPanel");
        Image img = res != null ? res.GetComponent<Image>() : null;
        return img != null ? img.color : new Color(1f, 1f, 1f, 0.392f);
    }

    static void AddStudentSwitch(SwitchPanels switcher, VrButton button, GameObject panel, string text)
    {
        var so = new SerializedObject(switcher);
        SerializedProperty arr = so.FindProperty("switchs");
        arr.arraySize++;
        SerializedProperty e = arr.GetArrayElementAtIndex(arr.arraySize - 1);
        e.FindPropertyRelative("btn").objectReferenceValue = button;
        e.FindPropertyRelative("panel").objectReferenceValue = panel;
        e.FindPropertyRelative("text").stringValue = text;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(switcher);
    }

    static void RemoveSwitchEntries(SwitchPanels switcher, string panelName, string text)
    {
        var so = new SerializedObject(switcher);
        SerializedProperty arr = so.FindProperty("switchs");
        for (int i = arr.arraySize - 1; i >= 0; i--)
        {
            SerializedProperty e = arr.GetArrayElementAtIndex(i);
            GameObject p = e.FindPropertyRelative("panel").objectReferenceValue as GameObject;
            string t = e.FindPropertyRelative("text").stringValue;
            if ((p != null && p.name == panelName) || t == text)
                arr.DeleteArrayElementAtIndex(i);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(switcher);
    }

    //////////////////////////////////////////////////////////////
    // Инструктор: SetTaskCanvas/Panel/.../Res
    //////////////////////////////////////////////////////////////

    static void BuildInstructor()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform res = root.transform.Find("Panel/Scroll View/Viewport/Panel (1)/Res");
            if (res == null) throw new Exception("Instructor Res not found");

            Transform panels = res.Find("Panels");
            Transform menuContent = res.Find("Menu/Switchs/Viewport/Content");
            Transform sourceButton = menuContent.Find("Btn1 (2)");
            if (panels == null || menuContent == null || sourceButton == null)
                throw new Exception("Instructor tabs structure not found");

            RemoveChild(menuContent, "BtnColor");
            RemoveChild(panels, "ColorPanel");

            GameObject button = UnityEngine.Object.Instantiate(sourceButton.gameObject, menuContent);
            button.name = "BtnColor";
            button.SetActive(true);
            SetText(button, "Цвет");

            GameObject panel = CreatePanel(panels, "ColorPanel", PanelColor(panels));
            panel.SetActive(true);
            ColorPanelParts parts = BuildPanelContent(panel.transform, true);

            TabsMore tabs = res.GetComponent<TabsMore>();
            if (tabs == null) throw new Exception("TabsMore not found on instructor Res");
            RemoveInstructorSwitchEntries(tabs, "ColorPanel", "BtnColor");
            AddInstructorSwitch(tabs, button.GetComponent<Button>(), panel);

            ColorResultsBinder binder = root.GetComponent<ColorResultsBinder>();
            if (binder == null) binder = root.AddComponent<ColorResultsBinder>();
            WireBinder(binder, true, parts);

            EditorUtility.SetDirty(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Color PanelColor(Transform panels)
    {
        Transform source = panels.Find("ShnekStatesPanel") ?? panels.Find("ResPanel");
        Image img = source != null ? source.GetComponent<Image>() : null;
        return img != null ? img.color : new Color(1f, 1f, 1f, 0.392f);
    }

    static void AddInstructorSwitch(TabsMore tabs, Button button, GameObject panel)
    {
        var so = new SerializedObject(tabs);
        SerializedProperty arr = so.FindProperty("switchs");
        arr.arraySize++;
        SerializedProperty e = arr.GetArrayElementAtIndex(arr.arraySize - 1);
        e.FindPropertyRelative("btn").objectReferenceValue = button;
        e.FindPropertyRelative("panel").objectReferenceValue = panel;
        e.FindPropertyRelative("pos").vector2Value = Vector2.zero;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(tabs);
    }

    static void RemoveInstructorSwitchEntries(TabsMore tabs, string panelName, string buttonName)
    {
        var so = new SerializedObject(tabs);
        SerializedProperty arr = so.FindProperty("switchs");
        for (int i = arr.arraySize - 1; i >= 0; i--)
        {
            SerializedProperty e = arr.GetArrayElementAtIndex(i);
            GameObject p = e.FindPropertyRelative("panel").objectReferenceValue as GameObject;
            GameObject b = e.FindPropertyRelative("btn").objectReferenceValue as GameObject;
            if ((p != null && p.name == panelName) || (b != null && b.name == buttonName))
                arr.DeleteArrayElementAtIndex(i);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(tabs);
    }

    //////////////////////////////////////////////////////////////
    // Общая панель
    //////////////////////////////////////////////////////////////

    class ColorPanelParts
    {
        public Image curColor;
        public TMP_Text curColorDiff;
        public WindowGraph delEGraph;
        public WindowGraph LGraph;
        public WindowGraph aGraph;
        public WindowGraph bGraph;
    }

    static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);

        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = true;
        return go;
    }

    static ColorPanelParts BuildPanelContent(Transform panel, bool instructor)
    {
        var parts = new ColorPanelParts();

        // Заголовок «Текущий цвет» и образец.
        TMP_Text label = CreateText(panel, "CurColorLabel", "Текущий цвет", 28f);
        Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(20f, -20f), new Vector2(320f, 40f), new Vector2(0f, 1f));

        var swatchGo = new GameObject("CurColorImage", typeof(RectTransform), typeof(Image));
        swatchGo.transform.SetParent(panel, false);
        var swatchRt = (RectTransform)swatchGo.transform;
        Place(swatchRt, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(20f, -65f), new Vector2(120f, 120f), new Vector2(0f, 1f));
        var swatch = swatchGo.GetComponent<Image>();
        swatch.color = Color.black;
        swatch.raycastTarget = false;
        parts.curColor = swatch;

        TMP_Text values = CreateText(panel, "ResVals",
            "dE = 0,00\nL = 0,00\na = 0,00\nb = 0,00", 28f);
        Place(values.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(160f, -65f), new Vector2(420f, 130f), new Vector2(0f, 1f));
        parts.curColorDiff = values;

        // Четыре графика 2x2 в нижней части панели.
        parts.delEGraph = CreateGraph(panel, "delEGraph", "Цветовое отклонение", "t, мин", "dE",
            new Vector2(0.01f, 0.40f), new Vector2(0.49f, 0.77f));
        parts.LGraph = CreateGraph(panel, "LGraph", "Светлота", "t, мин", "L",
            new Vector2(0.51f, 0.40f), new Vector2(0.99f, 0.77f));
        parts.aGraph = CreateGraph(panel, "aGraph",
            "Координата положения цвета в диапазоне от зеленого до красного", "t, мин", "a",
            new Vector2(0.01f, 0.01f), new Vector2(0.49f, 0.38f));
        parts.bGraph = CreateGraph(panel, "bGraph",
            "Координата положения цвета в диапазоне от синего до желтого", "t, мин", "b",
            new Vector2(0.51f, 0.01f), new Vector2(0.99f, 0.38f));

        return parts;
    }

    static TMP_Text CreateText(Transform parent, string name, string text, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        var tmp = go.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font != null)
        {
            tmp.font = font;
            tmp.fontSharedMaterial = font.material;
        }
        tmp.fontSize = size;
        tmp.color = Color.black;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.text = text;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
                      Vector2 anchoredPosition, Vector2 size, Vector2 pivot)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = size;
    }

    static WindowGraph CreateGraph(Transform panel, string name, string graphName,
                                   string xName, string yName,
                                   Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(GraphPath);
        if (asset == null) throw new Exception("Graph.prefab not found");

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset, panel);
        go.name = name;
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var graph = go.GetComponent<WindowGraph>();
        if (graph == null) throw new Exception("WindowGraph missing on Graph.prefab");

        var so = new SerializedObject(graph);
        so.FindProperty("graphName").stringValue = graphName;
        so.FindProperty("xName").stringValue = xName;
        so.FindProperty("yName").stringValue = yName;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(graph);

        return graph;
    }

    static void WireBinder(ColorResultsBinder binder, bool instructor, ColorPanelParts parts)
    {
        var so = new SerializedObject(binder);
        so.FindProperty("instructor").boolValue = instructor;
        so.FindProperty("curColor").objectReferenceValue = parts.curColor;
        so.FindProperty("curColorDiff").objectReferenceValue = parts.curColorDiff;
        so.FindProperty("delEGraph").objectReferenceValue = parts.delEGraph;
        so.FindProperty("LGraph").objectReferenceValue = parts.LGraph;
        so.FindProperty("aGraph").objectReferenceValue = parts.aGraph;
        so.FindProperty("bGraph").objectReferenceValue = parts.bGraph;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(binder);
    }

    //////////////////////////////////////////////////////////////

    static void RemoveChild(Transform parent, string name)
    {
        Transform old = parent.Find(name);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    }

    static void SetText(GameObject go, string text)
    {
        TMP_Text tmp = go.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null) tmp.text = text;
    }
}
#endif
