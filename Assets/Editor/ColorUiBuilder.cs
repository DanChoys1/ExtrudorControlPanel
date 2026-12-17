#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Собирает панель правил цвета в SetTaskCanvas.prefab.
// Запуск: Tools > Color > Build Color UI
public static class ColorUiBuilder
{
    const string PrefabPath = "Assets/Scenes/Prefabs/UI/SetTaskCanvas.prefab";
    const string GroupBoxPath = "Assets/Scenes/Prefabs/UI/GroupBox.prefab";
    const string RowPath = "Assets/Scenes/Prefabs/UI/Row.prefab";
    const string AddSavePath = "Assets/Scenes/Prefabs/UI/AddSave.prefab";
    const string ColorRowPath = "Assets/Scenes/Prefabs/UI/ColorRow.prefab";
    const string PopupPath = "Assets/Scenes/Prefabs/UI/ColorPickerPopup.prefab";

    const string FilmContentPath =
        "Panel/Tabs/TabScrollView/Viewport/Film/Poly/Scroll View/Viewport/Content";

    [MenuItem("Tools/Color/Build Color UI")]
    public static void Build()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform filmContent = root.transform.Find(FilmContentPath);
            if (filmContent == null) throw new Exception("Film content not found: " + FilmContentPath);

            // Идемпотентность.
            while (true)
            {
                Transform old = filmContent.Find("ColorIntervalEditor");
                if (old == null) break;
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }
            RemoveChild(root.transform, "ColorPickerPopup");
            RemoveChild(root.transform, "ColorEditorController");
            foreach (var old in root.GetComponents<AddColorRow>().Concat<Component>(root.GetComponents<LoadColorIntervals>()).Concat(root.GetComponents<SaveColorIntervals>()).ToArray())
                UnityEngine.Object.DestroyImmediate(old);

            GameObject groupBox = AssetDatabase.LoadAssetAtPath<GameObject>(GroupBoxPath);
            GameObject rowAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RowPath);
            GameObject addSaveAsset = AssetDatabase.LoadAssetAtPath<GameObject>(AddSavePath);
            GameObject colorRowAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ColorRowPath);
            GameObject popupAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PopupPath);

            GameObject group = (GameObject)PrefabUtility.InstantiatePrefab(groupBox, filmContent);
            group.name = "ColorIntervalEditor";
            var groupRt = (RectTransform)group.transform;
            groupRt.sizeDelta = new Vector2(groupRt.sizeDelta.x, 560f);
            SetTitle(group, "Правила формирования цвета экструдата");

            Transform content = group.transform.Find("Scroll View/Viewport/Content");
            if (content == null) throw new Exception("GroupBox content not found");

            // В GroupBox уже есть строка-заготовка Row — используем её под Max ΔE.
            Transform existingRow = content.Find("Row");
            GameObject maxRow = existingRow != null
                ? existingRow.gameObject
                : (GameObject)PrefabUtility.InstantiatePrefab(rowAsset, content);
            maxRow.name = "Row_MaxDelE";
            foreach (var v in maxRow.GetComponentsInChildren<Value>(true).ToList())
                UnityEngine.Object.DestroyImmediate(v, true);
            var maxValue = maxRow.AddComponent<DoubleValue>();
            SetSerialized(maxValue, "name", "maxDelE");
            SetSerialized(maxValue, "defaultValue", 10d);
            var maxRt = (RectTransform)maxRow.transform;
            maxRt.sizeDelta = new Vector2(maxRt.sizeDelta.x, 40f);
            SetRowLabel(maxRow, "Max dE", "Максимально допустимое цветовое отклонение плёнки");

            // Строка кнопок Add / Save.
            GameObject actions = (GameObject)PrefabUtility.InstantiatePrefab(addSaveAsset, content);
            actions.name = "Row_ColorIntervalActions";
            SetTitle(actions, "Цветовые интервалы");
            Button addButton = FindButton(actions, "Val/Add");
            Button saveButton = FindButton(actions, "Val/Save");

            // Контейнер правил.
            var intervalsGo = new GameObject("Intervals", typeof(RectTransform), typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter), typeof(ToggleGroup));
            intervalsGo.transform.SetParent(content, false);
            var intervalsRt = (RectTransform)intervalsGo.transform;
            intervalsRt.anchorMin = new Vector2(0f, 1f);
            intervalsRt.anchorMax = new Vector2(1f, 1f);
            intervalsRt.pivot = new Vector2(0.5f, 1f);
            intervalsRt.anchoredPosition = Vector2.zero;
            intervalsRt.sizeDelta = new Vector2(0f, 160f);
            var intervalsLayout = intervalsGo.GetComponent<VerticalLayoutGroup>();
            intervalsLayout.childAlignment = TextAnchor.UpperLeft;
            intervalsLayout.childControlWidth = true;
            intervalsLayout.childControlHeight = false;
            intervalsLayout.childForceExpandWidth = true;
            intervalsLayout.childForceExpandHeight = false;
            intervalsLayout.spacing = 4f;
            var intervalsFitter = intervalsGo.GetComponent<ContentSizeFitter>();
            intervalsFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var toggleGroup = intervalsGo.GetComponent<ToggleGroup>();
            toggleGroup.allowSwitchOff = false;

            // Попап выбора цвета.
            GameObject popup = (GameObject)PrefabUtility.InstantiatePrefab(popupAsset, root.transform);
            popup.name = "ColorPickerPopup";
            popup.SetActive(false);
            Image popupImage = FindImage(popup, "Popup/Image");
            Image popupAvg = FindImage(popup, "Popup/DesplayAvg");
            Button yes = FindButton(popup, "Popup/Yes");
            var confirm = popup.GetComponent<ConfirmColorPopup>();
            if (confirm == null) confirm = popup.AddComponent<ConfirmColorPopup>();
            SetSerialized(confirm, "popup", popup);
            SetSerialized(confirm, "avgColor", popupAvg);
            SetSerialized(confirm, "button", yes);
            SetSerialized(confirm, "pickerImage", popupImage);

            // Редактор правил. Компоненты вешаем на отдельный объект в корне префаба,
            // а не на prefab-instance GroupBox: иначе Unity не сохраняет ссылки
            // на объекты вне этого вложенного префаба (попап, filmDD и т.п.).
            GameObject controller = new GameObject("ColorEditorController", typeof(RectTransform));
            controller.transform.SetParent(root.transform, false);
            var addRow = controller.AddComponent<AddColorRow>();
            var load = controller.AddComponent<LoadColorIntervals>();
            var save = controller.AddComponent<SaveColorIntervals>();

            TMP_Dropdown filmDropdown = FindFilmDropdown(root);
            if (filmDropdown == null) throw new Exception("Film dropdown not found");

            WireAdd(addRow, intervalsGo.transform, colorRowAsset, addButton, popup, confirm, popupAvg);
            WireLoad(load, intervalsGo.transform, colorRowAsset, filmDropdown, maxValue, popup, confirm, popupAvg);
            WireSave(save, saveButton, intervalsGo.transform, filmDropdown, maxValue);

            EditorUtility.SetDirty(group);
            EditorUtility.SetDirty(popup);
            ApplyFont(group, "Assets/Scenes/Fonts/times-new-roman SDF.asset");
            ApplyFont(popup, "Assets/Scenes/Fonts/times-new-roman SDF.asset");
            SetInstructorResultLabel(root);

            // Убираем пустую строку-заготовку GroupBox (после всех добавлений,
            // иначе Unity не сохраняет удаление ребёнка вложенного префаба).
            Transform stray = group.transform.Find("Scroll View/Viewport/Content/Row");
            if (stray != null) UnityEngine.Object.DestroyImmediate(stray.gameObject);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.Refresh();
            Debug.Log("ColorUiBuilder: OK");
        }
        catch (Exception e)
        {
            Debug.LogError("ColorUiBuilder: " + e);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void RemoveChild(Transform parent, string name)
    {
        Transform old = parent.Find(name);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    }

    // В блоке инструктора подпись показателей содержит только G / Id / Fs / Dmix,
    // без строки dE (dE остаётся во вкладке «Цвет»).
    static void SetInstructorResultLabel(GameObject root)
    {
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            string value = text.text.Replace("\r", "").TrimEnd();
            if (value == "G\nId\nFs\nDmix" || value.StartsWith("G\nId\nFs\nDmix\n") ||
                value == "G\nMVUL\nFs\nSSDS" || value.StartsWith("G\nMVUL\nFs\nSSDS\n") ||
                value == "G\nId\nFs\nIs" || value.StartsWith("G\nId\nFs\nIs\n") ||
                value == "G\nId\nFs\nDmix\ndE" || value == "G\nId\nFs\nIs\ndE" ||
                value == "G\nMVUL\nFs\nSSDS\ndE")
            {
                text.text = "G\nId\nFs\nDmix";
                ApplyFont(text, "Assets/Scenes/Fonts/times-new-roman SDF.asset");
                EditorUtility.SetDirty(text);
                return;
            }
        }
    }

    static void ApplyFont(GameObject root, string fontPath)
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
        if (font == null) throw new Exception("Font not found: " + fontPath);

        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            ApplyFont(text, fontPath);
        }
    }

    static void ApplyFont(TMP_Text text, string fontPath)
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
        if (font == null) throw new Exception("Font not found: " + fontPath);

        var so = new SerializedObject(text);
        SerializedProperty fontProp = so.FindProperty("m_fontAsset");
        SerializedProperty materialProp = so.FindProperty("m_sharedMaterial");
        if (fontProp != null) fontProp.objectReferenceValue = font;
        if (materialProp != null) materialProp.objectReferenceValue = font.material;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(text);
    }

    static void SetTitle(GameObject go, string text)
    {
        Transform name = go.transform.Find("Name");
        if (name == null) return;
        TMP_Text tmp = name.GetComponent<TMP_Text>();
        if (tmp == null) tmp = name.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null) tmp.text = text;
    }

    static void SetRowLabel(GameObject row, string label, string description)
    {
        Transform name = row.transform.Find("Name/Text (TMP)");
        if (name != null) name.GetComponent<TMP_Text>().text = label;
        Transform desc = row.transform.Find("Decriprtion/Text (TMP)");
        if (desc != null) desc.GetComponent<TMP_Text>().text = description;
    }

    static Button FindButton(GameObject root, string path)
    {
        Transform t = root.transform.Find(path);
        if (t == null) throw new Exception("Button not found: " + path + " in " + root.name);
        return t.GetComponent<Button>();
    }

    static Image FindImage(GameObject root, string path)
    {
        Transform t = root.transform.Find(path);
        if (t == null || t.GetComponent<Image>() == null)
            throw new Exception("Image not found: " + path + " in " + root.name);
        return t.GetComponent<Image>();
    }

    static TMP_Dropdown FindFilmDropdown(GameObject root)
    {
        DropdownDatas dd = root.GetComponentsInChildren<DropdownDatas>(true)
            .FirstOrDefault(d => d.name == "Film");
        if (dd == null) return null;
        var so = new SerializedObject(dd);
        return so.FindProperty("dropdown").objectReferenceValue as TMP_Dropdown;
    }

    static void SetSerialized(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) throw new Exception("Field not found: " + field + " on " + target.GetType().Name);
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    static void SetSerialized(UnityEngine.Object target, string field, string value)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) throw new Exception("Field not found: " + field + " on " + target.GetType().Name);
        p.stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    static void SetSerialized(UnityEngine.Object target, string field, double value)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) throw new Exception("Field not found: " + field + " on " + target.GetType().Name);
        p.doubleValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    static void WireAdd(AddColorRow c, Transform intervals, GameObject rowPrefab, Button button,
                        GameObject popup, ConfirmColorPopup conf, Image avg)
    {
        SetSerialized(c, "intervals", intervals.gameObject);
        SetSerialized(c, "rowPrefab", rowPrefab);
        SetSerialized(c, "button", button);
        SetSerialized(c, "popup", popup);
        SetSerialized(c, "conf", conf);
        SetSerialized(c, "avgColor", avg);
    }

    static void WireLoad(LoadColorIntervals c, Transform intervals, GameObject rowPrefab,
                         TMP_Dropdown filmDD, DoubleValue maxDelE, GameObject popup,
                         ConfirmColorPopup conf, Image avg)
    {
        SetSerialized(c, "intervalsPanel", intervals.gameObject);
        SetSerialized(c, "rowPrefab", rowPrefab);
        SetSerialized(c, "filmDD", filmDD);
        SetSerialized(c, "maxDelE", maxDelE);
        SetSerialized(c, "popup", popup);
        SetSerialized(c, "conf", conf);
        SetSerialized(c, "avgColor", avg);
    }

    static void WireSave(SaveColorIntervals c, Button button, Transform intervals,
                         TMP_Dropdown filmDD, DoubleValue maxDelE)
    {
        SetSerialized(c, "button", button);
        SetSerialized(c, "intervalsPanel", intervals.gameObject);
        SetSerialized(c, "filmDD", filmDD);
        SetSerialized(c, "maxDelE", maxDelE);
    }
}
#endif
