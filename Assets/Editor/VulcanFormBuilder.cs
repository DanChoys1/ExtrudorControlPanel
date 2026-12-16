#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;

// Добавляет в одношнековую форму (блок полимера "Pol") строки параметров
// термодеструкции T_ini / T_eqv / t_in_eq и редактируемую таблицу E/R.
// Запуск: Tools > Vulcan Form > Add Vulcan Fields
// Идемпотентен: повторный запуск пересоздаёт только эти строки и таблицу.
public static class VulcanFormBuilder
{
    const string PrefabPath = "Assets/Scenes/Prefabs/UI/SetTaskCanvas.prefab";
    const string ReportPath = "C:/Users/Admin/AppData/Local/Temp/opencode/vulcan-build-log.txt";

    // Блок полимера одношнековой формы (ValuesGroup.name == "DATA_").
    const string PolPath =
        "Panel/Tabs/TabScrollView/Viewport/Film/Poly/Scroll View/Viewport/Content/Pol";

    class Spec
    {
        public string Name;
        public string Label;
        public string Desc;
        public double Default;
        public Spec(string name, string label, string desc, double def)
        { Name = name; Label = label; Desc = desc; Default = def; }
    }

    // name == имя поля Types.DATA_ (посимвольно!), label/desc — как в DATA_Dual.
    static readonly Spec[] Specs =
    {
        new Spec("T_ini",   "T_ini",   "Температура начала термодеструкции, ºC.",                        30),
        new Spec("T_eqv",   "T_eqv",   "Температура эквивалентного режима термодеструкции, ºC.",          151),
        new Spec("t_in_eq", "t_in_eq", "Индукционное эквивалентное время термодеструкции, с.",            40),
    };

    [MenuItem("Tools/Vulcan Form/Add Vulcan Fields")]
    public static void Build()
    {
        var log = new StringBuilder();
        GameObject root = null;
        bool ok = false;

        try
        {
            root = PrefabUtility.LoadPrefabContents(PrefabPath);

            Transform pol = root.transform.Find(PolPath);
            if (pol == null) throw new Exception("Блок не найден: " + PolPath);

            ValuesGroup vg = pol.GetComponent<ValuesGroup>();
            if (vg == null) throw new Exception("ValuesGroup отсутствует на " + pol.name);
            log.AppendLine("group '" + vg.name + "' rows before: " + CountRows(pol));

            // --- идемпотентность: убрать ранее добавленные строки ---
            foreach (var old in pol.GetComponentsInChildren<Value>(true)
                         .Where(v => !(v is ValuesGroup) &&
                                     (Specs.Any(s => s.Name == v.name) ||
                                      v.name == "t_op_eq" || v.gameObject.name == "Row_t_op_eq"))
                         .ToList())
            {
                log.AppendLine("remove old row '" + old.name + "'");
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            // --- шаблон: последняя числовая строка группы ---
            Transform template = pol.Cast<Transform>()
                .LastOrDefault(t => t.GetComponent<Value>() != null &&
                                    !(t.GetComponent<Value>() is ValuesGroup));
            if (template == null)
                throw new Exception("В блоке нет числовой строки (DoubleValue) для шаблона");

            // --- создаём 4 строки сразу после шаблона ---
            Transform prev = template;
            foreach (var s in Specs)
            {
                GameObject row = UnityEngine.Object.Instantiate(template.gameObject, pol, false);
                row.name = "Row_" + s.Name;

                var val = row.GetComponent<Value>();
                if (val == null) throw new Exception("Value отсутствует в клоне строки");
                val.name = s.Name;

                var so = new SerializedObject(val);
                var p = so.FindProperty("defaultValue");
                if (p != null) { p.doubleValue = s.Default; so.ApplyModifiedPropertiesWithoutUndo(); }

                SetText(row.transform, "Name/Text (TMP)", s.Label);
                SetText(row.transform, "Decriprtion/Text (TMP)", s.Desc);

                row.transform.SetSiblingIndex(prev.GetSiblingIndex() + 1);
                prev = row.transform;

                log.AppendLine("added '" + s.Name + "' default=" + s.Default);
            }

            ERTableUiBuilder.Ensure(pol.gameObject);
            log.AppendLine("rows after: " + CountRows(pol) + ", ERTable ensured");
            ok = true;
        }
        catch (Exception e)
        {
            log.AppendLine("EXCEPTION: " + e);
        }

        try
        {
            if (ok)
            {
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                log.AppendLine("saved " + PrefabPath);
            }
        }
        catch (Exception e)
        {
            log.AppendLine("SAVE EXCEPTION: " + e);
            ok = false;
        }
        finally
        {
            if (root != null) PrefabUtility.UnloadPrefabContents(root);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllText(ReportPath, log.ToString(), Encoding.UTF8);
        AssetDatabase.Refresh();
        UnityEngine.Debug.Log(ok
            ? "VulcanFormBuilder: OK"
            : "VulcanFormBuilder: FAILED (see " + ReportPath + ")");
    }

    static void SetText(Transform row, string path, string text)
    {
        Transform t = row.Find(path);
        if (t == null) return;
        TMP_Text tmp = t.GetComponent<TMP_Text>();
        if (tmp == null) tmp = t.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null) tmp.text = text;
    }

    static int CountRows(Transform group)
    {
        return group.GetComponentsInChildren<Value>(true)
            .Count(v => !(v is ValuesGroup) && !(v is ValuesGroupArray) &&
                        !(v is DropdownDatas) && !(v is StringValue));
    }
}
#endif
