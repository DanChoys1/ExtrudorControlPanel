#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Добавляет в панель редактирования сценария (SetTaskCanvas) блок
// «Правила цвета». Блок строится по тому же шаблону GroupBox, что и
// остальные секции формы.
// Запуск: Tools > Color Rules > Build Color Rules Panel
public static class ColorRulesFormBuilder
{
    private const string PrefabPath = "Assets/Scenes/Prefabs/UI/SetTaskCanvas.prefab";
    private const string GroupBoxPath = "Assets/Scenes/Prefabs/UI/GroupBox.prefab";
    private const string ScenarioContentPath =
        "Panel/Scroll View/Viewport/Panel (1)/Scenario/Scroll View/Viewport/Content";
    private const string PanelName = "ColorRules";
    private const float PanelHeight = 520f;

    [MenuItem("Tools/Color Rules/Build Color Rules Panel")]
    public static void BuildColorRulesPanel()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (root == null)
        {
            Debug.LogError("ColorRulesFormBuilder: не удалось загрузить " + PrefabPath);
            return;
        }

        try
        {
            Transform scenarioContent = root.transform.Find(ScenarioContentPath);
            if (scenarioContent == null)
            {
                Debug.LogError("ColorRulesFormBuilder: не найден Scenario Content");
                return;
            }

            Transform old = scenarioContent.Find(PanelName);
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            GameObject groupBoxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(GroupBoxPath);
            if (groupBoxAsset == null)
            {
                Debug.LogError("ColorRulesFormBuilder: не найден " + GroupBoxPath);
                return;
            }

            GameObject panel = (GameObject)PrefabUtility.InstantiatePrefab(groupBoxAsset, scenarioContent);
            panel.name = PanelName;

            var rect = panel.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, PanelHeight);
            rect.anchoredPosition = Vector2.zero;
            rect.localPosition = Vector3.zero;

            var layoutElement = panel.GetComponent<LayoutElement>();
            if (layoutElement == null) layoutElement = panel.AddComponent<LayoutElement>();
            layoutElement.preferredHeight = PanelHeight;
            layoutElement.minHeight = PanelHeight;
            layoutElement.flexibleWidth = 1f;

            TMP_Text title = panel.transform.Find("Name")?.GetComponent<TMP_Text>();
            if (title != null) title.text = "Правила цвета";

            Transform content = panel.transform.Find("Scroll View/Viewport/Content");
            if (content == null)
            {
                Debug.LogError("ColorRulesFormBuilder: не найден Content у GroupBox");
                return;
            }

            // В GroupBox.prefab лежит одна демонстрационная строка Row.
            // Редактор правил строит содержимое сам, поэтому шаблон убираем.
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(content.GetChild(i).gameObject);
            }

            var editor = panel.GetComponent<ColorRulesPanel>();
            if (editor == null) editor = panel.AddComponent<ColorRulesPanel>();

            var serialized = new SerializedObject(editor);
            serialized.FindProperty("content").objectReferenceValue = content;
            serialized.FindProperty("fontTemplate").objectReferenceValue = title;
            serialized.FindProperty("collectData").objectReferenceValue = root.GetComponent<CollectData>();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("ColorRulesFormBuilder: блок «Правила цвета» добавлен в " + PrefabPath);
        }
        catch (System.Exception e)
        {
            Debug.LogError("ColorRulesFormBuilder: " + e);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
#endif
