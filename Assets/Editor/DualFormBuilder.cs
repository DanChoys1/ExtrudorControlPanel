#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Строит двухшнековую форму в Assets/Scenes/Prefabs/UI/SetTaskCanvas.prefab:
//  * вкладку DualPanel с массивами BarrelConfigurationDual / ScrewConfigurationDual /
//    ScrewConfigurationDual_a / DieConfigurationDual и группами DATA_Dual /
//    DOP_DATADual / FluxDataDual;
//  * строку выбора модели (Value.name = "ExtruderModel") в панели «Сценарий»;
//  * вкладку «Двухшнек.» в правом блоке вкладок.
// Запуск: Tools > Dual Form > Build Dual Form
public static class DualFormBuilder
{
    const string PrefabPath = "Assets/Scenes/Prefabs/UI/SetTaskCanvas.prefab";
    const string RowPath = "Assets/Scenes/Prefabs/UI/Row.prefab";
    const string ReportPath = "C:/Users/Admin/AppData/Local/Temp/opencode/dual-build-log.txt";

    enum Kind { Double, Int, DropDown }

    class Spec
    {
        public string Name;
        public Kind Kind;
        public string Label;
        public string Desc;
        public double Default;
        public string[] Options;
        public Spec(string name, Kind kind, string label, string desc, double def = 0, string[] options = null)
        {
            Name = name; Kind = kind; Label = label; Desc = desc; Default = def; Options = options;
        }
    }

    ////////// Field sets (только то, что читают формулы QPTDual/RectanDual) //////////

    static readonly Spec[] BarrelSpecs =
    {
        new Spec("L_sec",    Kind.Double, "L",     "Длина, мм", 600),
        new Spec("Del_k_",   Kind.Double, "Delta", "Толщина теплопередающей стенки, мм", 15),
        new Spec("T_W_k_",   Kind.Double, "Tb",    "Температура зоны, ºC", 90),
        new Spec("Al_W_k_",  Kind.Double, "Al",    "Коэффициент теплоотдачи к теплоносителю, Вт/(м<sup>2</sup>∙ºC)", 350),
        new Spec("a_W_k_",   Kind.Double, "a",     "Температуропроводность, м<sup>2</sup>/с ∙10<sup>8</sup>.", 1.4e-7),
        new Spec("Lam_W_k_", Kind.Double, "Lam",   "Теплопроводность теплоносителя, Вт/(м·ºC)", 0.6),
        new Spec("Q_W_k_",   Kind.Double, "Q",     "Расход потока теплоносителя, дм<sup>3</sup>/мин", 2),
    };

    // Второй шнек: поля геометрии элемента (как у одношнековой формы).
    static readonly Spec[] Screw2Specs =
    {
        new Spec("S_Type",   Kind.DropDown, "Flights",  "Наличие нарезки", 0, new[] { "С нарезкой", "Гладкий (без нарезки)" }),
        new Spec("Monolit",  Kind.Int,      "Monolit",  "Признак монолитности (1) или рыхлости (0).", 1),
        new Spec("n_Line",   Kind.Int,      "i",        "Число заходов нарезки", 1),
        new Spec("D_st",     Kind.Double,   "D_start",  "Внутренний диаметр корпуса в начале элемента, мм", 90),
        new Spec("D_fin",    Kind.Double,   "D_final",  "Внутренний диаметр корпуса в конце элемента, мм", 90),
        new Spec("L_sect",   Kind.Double,   "L",        "Длина, мм", 700),
        new Spec("step_",    Kind.Double,   "Step",     "Шаг нарезки, мм", 90),
        new Spec("H_st",     Kind.Double,   "H_start",  "Глубина канала на входе, мм", 12),
        new Spec("H_fin",    Kind.Double,   "H_final",  "Глубина канала на выходе, мм", 10),
        new Spec("e_st",     Kind.Double,   "e_start",  "Толщина витков нарезки в начале, мм", 15),
        new Spec("e_fin",    Kind.Double,   "e_final",  "Толщина витков нарезки в конце, мм", 15),
        new Spec("delta",    Kind.Double,   "delta",    "Радиальный зазор между корпусом и нарезкой, мм", 0.1),
        new Spec("W_a",      Kind.Double,   "W_cut",    "Общая ширина осевых прорезей в нарезке, мм", 3),
    };

    // Первый шнек: те же поля плюс Q1/Q2 для каждого элемента.
    static readonly Spec[] Screw1Specs = Screw2Specs.Concat(new[]
    {
        new Spec("Q1Q2", Kind.Double, "Q1/Q2",
            "Отношение расходов потоков расплава Q1/Q2 для элемента первого шнека.", 0.85),
    }).ToArray();

    static readonly Spec[] DieSpecs =
    {
        new Spec("n_cykle", Kind.Int,    "k_integer", "Количество шагов расчета в пределах участка", 150),
        new Spec("L_sect",  Kind.Double, "L",         "Длина, мм", 300),
        new Spec("W_st",    Kind.Double, "W_start",   "Ширина канала в начале участка, мм", 80),
        new Spec("W_fin",   Kind.Double, "W_final",   "Ширина канала в конце участка, мм", 100),
        new Spec("H_st",    Kind.Double, "H_start",   "Высота канала в начале участка, мм", 80),
        new Spec("H_fin",   Kind.Double, "H_final",   "Высота канала в конце участка, мм", 8),
        new Spec("T_up",    Kind.Double, "T_up",      "Температура верхней стенки канала, ºC", 90),
        new Spec("T_dn",    Kind.Double, "T_dn",      "Температура нижней стенки канала, ºC", 90),
    };

    // Полное обозначение (как в одношнековой форме) — строка «Lam_bar» в блоке корпуса.
    static readonly Spec[] BarrelDataSpecs =
    {
        new Spec("Lam_k", Kind.Double, "Lam_bar", "Теплопроводность материала, Вт/(м∙ºC)", 45.4),
    };

    // Теплофизика шнеков. Обозначения и описания — как у одношнекового шнека
    // (T_screw/Delta_s/Al_med/T_med/a_med/Lam_med/Q_med), только разложены по блокам.
    static readonly Spec[] Screw1DataSpecs =
    {
        new Spec("N_",       Kind.Double, "N",         "Частота вращения, об/мин", 10),
        new Spec("Lam_s",    Kind.Double, "Lam_scr",   "Теплопроводность материала, Вт/(м∙ºC)", 45.4),
        new Spec("T_scr",    Kind.Double, "T_screw",   "Температура шнека, ºC", 0),
        new Spec("Del_s",    Kind.Double, "Delta_s",   "Толщина теплопередающей стенки, мм", 10),
        new Spec("Al_W_s",   Kind.Double, "Al_med",    "Коэффициент теплоотдачи к теплоносителю, Вт/(м<sup>2</sup>∙ºC)", 0.1),
        new Spec("T_W_s",    Kind.Double, "T_med",     "Температура теплоносителя, ºC", 90),
        new Spec("a_W",      Kind.Double, "a_med",     "Температуропроводность, м<sup>2</sup>/с ∙10<sup>8</sup>.", 2e-5),
        new Spec("Lam_W",    Kind.Double, "Lam_med",   "Теплопроводность теплоносителя, Вт/(м∙ºC)", 0.026),
        new Spec("Q_W_s",    Kind.Double, "Q_med",     "Расход потока теплоносителя, дм<sup>3</sup>/мин", 2),
        new Spec("n_Integr", Kind.Int,    "n_Integr",  "Количество шагов расчета по длине нарезанной секции шнека", 250),
    };

    static readonly Spec[] Screw2DataSpecs =
    {
        new Spec("Del_s_a",   Kind.Double, "Delta_s",  "Толщина теплопередающей стенки, мм", 10),
        new Spec("Al_W_s_a",  Kind.Double, "Al_med",   "Коэффициент теплоотдачи к теплоносителю, Вт/(м<sup>2</sup>∙ºC)", 0.1),
        new Spec("T_W_s_a",   Kind.Double, "T_med",    "Температура теплоносителя, ºC", 90),
        new Spec("a_W_a",     Kind.Double, "a_med",    "Температуропроводность, м<sup>2</sup>/с ∙10<sup>8</sup>.", 2e-5),
        new Spec("Lam_W_a",   Kind.Double, "Lam_med",  "Теплопроводность теплоносителя, Вт/(м∙ºC)", 0.026),
        new Spec("Q_W_s_a",   Kind.Double, "Q_med",    "Расход потока теплоносителя, дм<sup>3</sup>/мин", 2),
    };

    static readonly Spec[] PolymerDualSpecs =
    {
        new Spec("T0_",      Kind.Double, "T0",       "Температура приведения, ºC", 90),
        new Spec("Mu0_max",  Kind.Double, "Mu0",      "Коэффициент консистенции при температуре приведения, кПа·с<sup>n</sup>", 90),
        new Spec("b_",       Kind.Double, "B",        "Температурный коэффициент вязкости, ºC<sup>-1</sup>", 0.02),
        new Spec("m_",       Kind.Double, "n",        "Индекс течения расплава", 0.15),
        new Spec("Ro_",      Kind.Double, "Ro",       "Плотность расплава, кг/м<sup>3</sup>", 1250),
        new Spec("T_St",     Kind.Double, "T_start",  "Температура полимера на входе в экструдер, ºC", 60),
        new Spec("a_T_",     Kind.Double, "a",        "·10<sup>-8</sup>   Температуропроводность, м<sup>2</sup>/с", 1.8e-7),
        new Spec("Lam_T_",   Kind.Double, "Lambda",   "Теплопроводность, Вт/(м·ºC)", 0.24),
        new Spec("Al_kor",   Kind.Double, "Alpha_b",  "Коэффициент теплоотдачи к корпусу, Вт/(м<sup>2</sup>∙ºC)", 100),
        new Spec("Al_scr",   Kind.Double, "Alpha_s",  "Коэффициент теплоотдачи к шнеку, Вт/(м<sup>2</sup>∙ºC)", 100),
        new Spec("T_ini",    Kind.Double, "T_ini",    "Температура начала термодеструкции, ºC.", 30),
        new Spec("T_eqv",    Kind.Double, "T_eqv",    "Температура эквивалентного режима термодеструкции, ºC.", 151),
        new Spec("t_in_eq",  Kind.Double, "t_in_eq",  "Индукционное эквивалентное время термодеструкции, с.", 40),
    };

    static readonly Spec[] DopSpecs =
    {
        new Spec("Alfa_min", Kind.Double, "Qmin/Qb", "Минимальный относительный расход материала.", 0.65),
        new Spec("Alfa_max", Kind.Double, "Qmax/Qb", "Максимальный относительный расход материала.", 0.85),
        new Spec("n_Alfa",   Kind.Int,    "nStep",   "Число шагов по относительному расходу.", 2),
        new Spec("k_V_air",  Kind.Double, "k_V_air", "Объёмная доля пустот (рыхлость).", 0),
    };

    static readonly Spec[] FluxSpecs =
    {
        new Spec("N",     Kind.Int,    "N_Alpha", "Число сопряженных материальных слоев потока.", 20),
        new Spec("iR",    Kind.Int,    "N_r/R",   "Число шагов по r/R  в интервале 0 <= r/R <= 1.", 30),
        new Spec("k_Al",  Kind.Double, "k_Alph",  "Коэффициент неравномерности шага по a от 0 до 1.", 1.2),
        new Spec("k_R",   Kind.Double, "k_r/R",   "Коэффициент неравномерности шага по r/R от 0 до 1.", 1.1),
    };

    // Второй шнек: те же поля, другие типовые значения (InitData.sect_aDual).
    static readonly Dictionary<string, double> ScrewADefaults = new Dictionary<string, double>
    {
        { "H_st", 16 }, { "e_st", 12 }, { "e_fin", 12 }
    };

    [MenuItem("Tools/Dual Form/Build Dual Form")]
    public static void BuildDualForm()
    {
        var log = new StringBuilder();
        GameObject root = null;
        bool ok = false;
        try
        {
            root = PrefabUtility.LoadPrefabContents(PrefabPath);
            BuildInternal(root.transform, log);
            ok = true;
        }
        catch (Exception e)
        {
            log.AppendLine("EXCEPTION: " + e);
        }

        if (ok)
        {
            try
            {
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                log.AppendLine("SAVED " + PrefabPath);
            }
            catch (Exception e)
            {
                log.AppendLine("SAVE EXCEPTION: " + e);
                ok = false;
            }
        }

        if (root != null) PrefabUtility.UnloadPrefabContents(root);

        // В сцене могли сохраниться «свёрнутые» панели от предыдущих запусков —
        // возвращаем префабные значения (высоты/alpha), чтобы форма была видна.
        if (ok)
        {
            try
            {
                CleanSceneOverrides(log);
            }
            catch (Exception e)
            {
                log.AppendLine("CLEAN EXCEPTION: " + e);
            }
        }

        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllText(ReportPath, log.ToString(), Encoding.UTF8);
        AssetDatabase.Refresh();
        Debug.Log(ok ? "DualFormBuilder: OK" : "DualFormBuilder: FAILED (see " + ReportPath + ")");
    }

    //////////////////////////////////////////////////////////////

    static readonly string[] PanelPaths =
    {
        "Panel/Tabs/TabScrollView/Viewport/Extruder/Body",
        "Panel/Tabs/TabScrollView/Viewport/Extruder/Head",
        "Panel/Tabs/TabScrollView/Viewport/Extruder/Right",
        "Panel/Tabs/TabScrollView/Viewport/Extruder/DualPanel",
        "Panel/Tabs/TabScrollView/Viewport/Film/Poly/Scroll View/Viewport/Content/AddEdit",
        "Panel/Tabs/TabScrollView/Viewport/Film/Poly/Scroll View/Viewport/Content/Pol",
        "Panel/Tabs/TabScrollView/Viewport/Film/Poly/Scroll View/Viewport/Content/Selector_PolymerDual",
        "Panel/Tabs/TabScrollView/Viewport/Film/Poly/Scroll View/Viewport/Content/PolDual",
        "Panel/Tabs/TabScrollView/Viewport/MM/GroupBox",
        "Panel/Tabs/TabScrollView/Viewport/MM/GroupBox (1)",
        "Panel/Tabs/TabScrollView/Viewport/MM/DOP_DATADual",
        "Panel/Tabs/TabScrollView/Viewport/MM/FluxDataDual",
    };

    static void CleanSceneOverrides(StringBuilder log)
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid()) return;

        CollectData cd = null;
        foreach (var r in scene.GetRootGameObjects())
        {
            var found = r.GetComponentsInChildren<CollectData>(true);
            if (found.Length > 0) { cd = found[0]; break; }
        }

        if (cd == null)
        {
            log.AppendLine("scene: CollectData not found, skip");
            return;
        }

        var instRoot = PrefabUtility.GetNearestPrefabInstanceRoot(cd.gameObject);
        if (instRoot == null)
        {
            log.AppendLine("scene: prefab instance root not found, skip");
            return;
        }

        // Убираем лишние Mask/CanvasGroup, добавленные прошлыми запусками в сцене.
        foreach (var added in PrefabUtility.GetAddedComponents(instRoot))
        {
            var comp = added.instanceComponent;
            if (comp == null) continue;
            if (comp is Mask || comp is CanvasGroup)
            {
                log.AppendLine("scene: remove added " + comp.GetType().Name + " on " + PathOf(comp.transform, cd.transform));
                UnityEngine.Object.DestroyImmediate(comp);
            }
        }

        // Возвращаем префабные размеры/позиции панелей.
        int reverted = 0;
        foreach (var path in PanelPaths)
        {
            var t = cd.transform.Find(path);
            if (t == null) continue;

            var rt = t.GetComponent<RectTransform>();
            if (rt == null) continue;

            var mods = PrefabUtility.GetPropertyModifications(instRoot);
            bool overridden = mods != null && mods.Any(m => m.target == rt &&
                (m.propertyPath == "m_SizeDelta.y" || m.propertyPath == "m_AnchoredPosition.y" ||
                 m.propertyPath == "m_AnchorMin.y" || m.propertyPath == "m_AnchorMax.y"));

            if (overridden)
            {
                var so = new SerializedObject(rt);
                PrefabUtility.RevertPropertyOverride(so.FindProperty("m_SizeDelta.y"), InteractionMode.AutomatedAction);
                PrefabUtility.RevertPropertyOverride(so.FindProperty("m_AnchoredPosition.y"), InteractionMode.AutomatedAction);
                PrefabUtility.RevertPropertyOverride(so.FindProperty("m_AnchorMin.y"), InteractionMode.AutomatedAction);
                PrefabUtility.RevertPropertyOverride(so.FindProperty("m_AnchorMax.y"), InteractionMode.AutomatedAction);
                reverted++;
                log.AppendLine("scene: reverted size/pos overrides on " + path);
            }
        }

        log.AppendLine("scene: cleaned (" + reverted + " panels)");
    }

    //////////////////////////////////////////////////////////////

    static void BuildInternal(Transform root, StringBuilder log)
    {
        var rowAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RowPath);

        var panel = Child(root, "Panel");
        var scenarioContent = Child(PathOfChildren(Child(panel, "Scroll View"), "Viewport", "Panel (1)", "Scenario", "Scroll View", "Viewport"), "Content");

        var tabs = Child(panel, "Tabs");
        var tabsMenuContent = Child(PathOfChildren(tabs, "Menu", "Switchs", "Viewport"), "Content");
        var tabViewport = Child(Child(tabs, "TabScrollView"), "Viewport");
        var extruderPanel = Child(tabViewport, "Extruder");
        var bodyContent = Child(PathOfChildren(Child(extruderPanel, "Body"), "Scroll View", "Viewport"), "Content");

        var barrelSrc = Child(bodyContent, "DynamicTabs");
        var mmPanel = Child(tabViewport, "MM");

        log.AppendLine("resolved structure ok");

        var switchTabs = tabs.GetComponent<SwitchTabs>();
        if (switchTabs == null) throw new Exception("SwitchTabs not found on Tabs");

        // ---------- идемпотентность: убрать предыдущую сборку ----------
        var oldDual = tabViewport.Find("DualPanel");
        if (oldDual != null) UnityEngine.Object.DestroyImmediate(oldDual.gameObject);
        var oldDualInExtruder = extruderPanel.Find("DualPanel");
        if (oldDualInExtruder != null) UnityEngine.Object.DestroyImmediate(oldDualInExtruder.gameObject);
        var oldBtn = tabsMenuContent.Find("BtnDual");
        if (oldBtn != null) UnityEngine.Object.DestroyImmediate(oldBtn.gameObject);
        var oldRow = scenarioContent.Find("ModelRow");
        if (oldRow != null) UnityEngine.Object.DestroyImmediate(oldRow.gameObject);
        var oldRowInExtruder = extruderPanel.Find("ModelRow");
        if (oldRowInExtruder != null) UnityEngine.Object.DestroyImmediate(oldRowInExtruder.gameObject);

        var filmContent = Child(PathOfChildren(Child(Child(tabViewport, "Film"), "Poly"), "Scroll View", "Viewport"), "Content");
        foreach (var name in new[] { "PolDual", "Selector_PolymerDual", "DATA_Dual" })
        {
            var old = filmContent.Find(name);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        foreach (var name in new[] { "DOP_DATADual", "FluxDataDual" })
        {
            var old = mmPanel.Find(name);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        }

        var tvSo = new SerializedObject(switchTabs);
        var switchsProp = tvSo.FindProperty("switchs");
        if (switchsProp.arraySize > 3) switchsProp.arraySize = 3;
        tvSo.ApplyModifiedPropertiesWithoutUndo();

        // ---------- шаблоны строк ----------
        var ddVarT = barrelSrc.GetComponentsInChildren<Value>(true).First(v => v is DropDownValue);
        var ddTemplate = UnityEngine.Object.Instantiate(ddVarT.gameObject, tabViewport, false);
        ddTemplate.name = "__ddTemplate";
        foreach (var spdd in ddTemplate.GetComponentsInChildren<SwitchPanelsDropDown>(true))
            UnityEngine.Object.DestroyImmediate(spdd, true);
        ddTemplate.SetActive(false);

        // Строки «название + выбор из БД + Add/Save», полимер и блоки «Модели»
        // берутся как шаблоны из одношнековой формы — dual-секции клонируются целиком,
        // поэтому окантовка/заголовки/отступы совпадают.
        var polymerRowSrc = FindRowWithDropdownDatas(filmContent, "Polymer");
        var polSrc = Child(filmContent, "Pol");

        // ---------- DualPanel (вкладка «Экструдер»): клоны блоков Корпус/Головка/Шнек ----------
        var dualPanelGo = new GameObject("DualPanel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        dualPanelGo.transform.SetParent(extruderPanel, false);
        dualPanelGo.layer = extruderPanel.gameObject.layer;
        var dualImg = dualPanelGo.GetComponent<Image>();
        dualImg.sprite = null;
        dualImg.color = new Color(1f, 1f, 1f, 0f);
        dualImg.raycastTarget = false;
        var dualVlg = dualPanelGo.GetComponent<VerticalLayoutGroup>();
        dualVlg.childControlWidth = false;
        dualVlg.childControlHeight = false;
        dualVlg.childForceExpandWidth = true;
        dualVlg.childForceExpandHeight = false;
        dualVlg.spacing = 0;
        var dualRt = (RectTransform)dualPanelGo.transform;
        dualRt.anchorMin = new Vector2(0, 1);
        dualRt.anchorMax = new Vector2(0, 1);
        dualRt.pivot = new Vector2(0, 1);
        dualRt.anchoredPosition = Vector2.zero;
        var dualPanel = dualPanelGo.transform;

        var blockBarrel = BuildDualBlock(Child(extruderPanel, "Body").gameObject, dualPanel, "Block_Barrel",
            "Корпус", "BarrelConfigurationDual", "Name", "Наименование",
            BarrelDataSpecs, "DATA_Dual", "Тепловые зоны корпуса",
            "BarrelConfigurationDual", BarrelSpecs, "BarrelSectionDual", 340, null, ddTemplate, rowAsset);

        var blockDie = BuildDualBlock(Child(extruderPanel, "Head").gameObject, dualPanel, "Block_Die",
            "Формующая головка", "DieConfigurationDual", "Type", "Тип",
            null, null, "Участки канала головки",
            "DieConfigurationDual", DieSpecs, "DieElementDual", 380, null, ddTemplate, rowAsset);

        var blockScrew1 = BuildDualBlock(Child(extruderPanel, "Right").gameObject, dualPanel, "Block_Screw1",
            "Шнек 1", "ScrewConfigurationDual", "Name", "Наименование",
            Screw1DataSpecs, "DATA_Dual", "Элементы шнека",
            "ScrewConfigurationDual", Screw1Specs, "ScrewElementDual", 620, null, ddTemplate, rowAsset);

        var blockScrew2 = BuildDualBlock(Child(extruderPanel, "Right").gameObject, dualPanel, "Block_Screw2",
            "Шнек 2", "ScrewConfigurationDual_a", "Name", "Наименование",
            Screw2DataSpecs, "DATA_Dual", "Элементы шнека",
            "ScrewConfigurationDual_a", Screw2Specs, "ScrewElementDual", 620, ScrewADefaults, ddTemplate, rowAsset);

        float dualHeight = 0;
        foreach (var b in new[] { blockBarrel, blockDie, blockScrew1, blockScrew2 })
            dualHeight += ((RectTransform)b.transform).sizeDelta.y;
        dualRt.sizeDelta = new Vector2(1050f, dualHeight);

        // ---------- «Плёнка»: полимер двухшнековой модели (группа того же вида, что Pol) ----------
        var polDual = UnityEngine.Object.Instantiate(polSrc.gameObject, filmContent, false);
        polDual.name = "PolDual";
        FillGroup(polDual, "DATA_Dual", PolymerDualSpecs, ddTemplate, rowAsset);

        var polymerDualRow = UnityEngine.Object.Instantiate(polymerRowSrc.gameObject, filmContent, false);
        polymerDualRow.name = "Selector_PolymerDual";
        WireSelectorRow(polymerDualRow, "PolymerDual", "Type", "Тип полимера",
            polDual.GetComponent<ValuesGroup>(), null);
        polymerDualRow.transform.SetSiblingIndex(polDual.transform.GetSiblingIndex());

        // ---------- «Модель»: доп. данные и течение для двухшнековой модели ----------
        var dopDual = CloneGroupBoxBlock(mmPanel.GetChild(0).gameObject, mmPanel, "DOP_DATADual",
            null, "DOP_DATADual", DopSpecs, ddTemplate, rowAsset);
        var fluxDual = CloneGroupBoxBlock(mmPanel.GetChild(1).gameObject, mmPanel, "FluxDataDual",
            null, "FluxDataDual", FluxSpecs, ddTemplate, rowAsset);

        // ---------- строка выбора типа экструдера: вкладка «Экструдер», сразу под маркой ----------
        var modelRow = MakeRow(extruderPanel, new Spec("ExtruderModel", Kind.DropDown, "Тип экструдера", "Тип экструдера: одношнековый / двухшнековый."), ddTemplate, rowAsset);
        modelRow.name = "ModelRow";
        SetLabel(modelRow, "Тип экструдера", "Тип экструдера: одношнековый / двухшнековый.");
        var addEditRow = Child(extruderPanel, "AddEdit");
        modelRow.transform.SetSiblingIndex(addEditRow.GetSiblingIndex() + 1);
        var modelDropdown = modelRow.GetComponentInChildren<TMP_Dropdown>(true);
        SetDropdownOptions(modelDropdown, new[] { "Одношнековый экструдер", "Двухшнековый экструдер" });

        UnityEngine.Object.DestroyImmediate(ddTemplate);

        // DualPanel — сразу после одношнековых блоков (Body/Head/Right).
        var rightBlock = Child(extruderPanel, "Right");
        dualPanel.SetSiblingIndex(rightBlock.GetSiblingIndex() + 1);

        // ---------- запись «Экструдер»: учитываем dual-селекторы ----------
        var extrDDComponent = FindDDComponent(root, "Extruder");
        if (extrDDComponent != null)
        {
            var exSo = new SerializedObject(extrDDComponent);
            var dds = exSo.FindProperty("valDropdowns");
            var wanted = new List<DropdownDatas>
            {
                FindDDComponent(extruderPanel, "BarrelConfiguration"),
                FindDDComponent(extruderPanel, "ScrewConfiguration"),
                FindDDComponent(extruderPanel, "DieConfiguration"),
                FindDDComponent(extruderPanel, "BarrelConfigurationDual"),
                FindDDComponent(extruderPanel, "ScrewConfigurationDual"),
                FindDDComponent(extruderPanel, "ScrewConfigurationDual_a"),
                FindDDComponent(extruderPanel, "DieConfigurationDual"),
            };
            dds.arraySize = wanted.Count;
            for (int i = 0; i < wanted.Count; i++)
            {
                dds.GetArrayElementAtIndex(i).objectReferenceValue = wanted[i];
            }
            exSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // Запись «Плёнка»: полимер обеих моделей.
        var filmDD = FindDDComponent(root, "Film");
        if (filmDD != null)
        {
            var fSo = new SerializedObject(filmDD);
            var dds = fSo.FindProperty("valDropdowns");
            var wanted = new List<DropdownDatas>
            {
                FindDDComponent(root, "Polymer"),
                FindDDComponent(root, "PolymerDual"),
            };
            dds.arraySize = wanted.Count;
            for (int i = 0; i < wanted.Count; i++)
            {
                dds.GetArrayElementAtIndex(i).objectReferenceValue = wanted[i];
            }
            fSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- переключатель модели (скрывает/показывает панели) ----------
        var switcher = modelRow.AddComponent<ExtruderModelSwitcher>();
        var swSo = new SerializedObject(switcher);
        swSo.FindProperty("modelDropdown").objectReferenceValue = modelDropdown;
        swSo.FindProperty("extruderDropdown").objectReferenceValue = FindDropdownDatas(root, "Extruder");

        var singlePanels = new List<GameObject>
        {
            Child(extruderPanel, "Body").gameObject,
            Child(extruderPanel, "Head").gameObject,
            rightBlock.gameObject,
            polymerRowSrc.gameObject,
            polSrc.gameObject,
            mmPanel.GetChild(0).gameObject,
            mmPanel.GetChild(1).gameObject,
        };
        var dualPanels = new List<GameObject>
        {
            dualPanelGo,
            polymerDualRow,
            polDual,
            dopDual,
            fluxDual,
        };

        var singleProp = swSo.FindProperty("singlePanels");
        singleProp.arraySize = singlePanels.Count;
        for (int i = 0; i < singlePanels.Count; i++)
        {
            singleProp.GetArrayElementAtIndex(i).objectReferenceValue = singlePanels[i];
        }

        var dualProp = swSo.FindProperty("dualPanels");
        dualProp.arraySize = dualPanels.Count;
        for (int i = 0; i < dualPanels.Count; i++)
        {
            dualProp.GetArrayElementAtIndex(i).objectReferenceValue = dualPanels[i];
        }

        // «Натуральные» высоты панелей — чтобы переключатель не зависел от состояния
        // сцены (в сцене могли сохраниться свёрнутые панели).
        WriteHeights(swSo, "singleHeights", singlePanels);
        WriteHeights(swSo, "dualHeights", dualPanels);

        swSo.ApplyModifiedPropertiesWithoutUndo();

        // Префаб сохраняем в одношнековом состоянии: dual-панели свёрнуты и скрыты,
        // как их и покажет переключатель при старте.
        foreach (var panelGo in dualPanels)
        {
            if (panelGo == null) continue;
            var prt = (RectTransform)panelGo.transform;
            // ContentSizeFitter у PolDual и других панелей не отключаем: при показе
            // панели переключатель всё равно принудительно пересчитает layout.
            prt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 0f);
            var pcg = panelGo.GetComponent<CanvasGroup>();
            if (pcg == null) pcg = panelGo.AddComponent<CanvasGroup>();
            pcg.alpha = 0f;
            pcg.blocksRaycasts = false;
            pcg.interactable = false;
        }

        log.AppendLine("switchs=" + switchsProp.arraySize + " modelRow(in Extruder) ok, dualPanels=" + dualPanels.Count + " singlePanels=" + singlePanels.Count);
        log.AppendLine("dual blocks: barrel=" + CountRows(blockBarrel.transform) + " screw1=" + CountRows(blockScrew1.transform)
                       + " screw2=" + CountRows(blockScrew2.transform) + " die=" + CountRows(blockDie.transform));
        log.AppendLine("extras: polymerDual=" + CountRows(polDual.transform) + " dop=" + CountRows(dopDual.transform) + " flux=" + CountRows(fluxDual.transform));
        foreach (var vg in extruderPanel.GetComponentsInChildren<ValuesGroup>(true))
            if (vg.transform.IsChildOf(dualPanel)) log.AppendLine("  group '" + vg.name + "' rows=" + vg.GetComponentsInChildren<Value>(true).Count(v => !(v is ValuesGroup)));
    }

    //////////////////////////////////////////////////////////////

    static void WriteHeights(SerializedObject so, string propName, List<GameObject> panels)
    {
        var prop = so.FindProperty(propName);
        if (prop == null) return;

        prop.arraySize = panels.Count;
        for (int i = 0; i < panels.Count; i++)
        {
            float h = panels[i] != null ? NaturalHeight(panels[i]) : 0f;
            prop.GetArrayElementAtIndex(i).floatValue = h;
        }
    }

    // Естественная высота панели: для панелей с ContentSizeFitter сохранённый
    // sizeDelta.y может быть 0, поэтому принудительно пересчитываем layout.
    static float NaturalHeight(GameObject panel)
    {
        RectTransform rt = (RectTransform)panel.transform;
        float h = rt.sizeDelta.y;
        if (h > 1f) return h;

        var csf = panel.GetComponent<ContentSizeFitter>();
        if (csf != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            h = rt.sizeDelta.y;
        }
        if (h <= 1f)
        {
            h = LayoutUtility.GetPreferredHeight(rt);
        }
        if (h <= 1f && panel.GetComponent<LayoutGroup>() != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            h = Mathf.Max(rt.sizeDelta.y, LayoutUtility.GetPreferredHeight(rt));
        }
        return h;
    }

    // Двухшнековый блок = клон одношнекового (Body/Head/Right): та же окантовка,
    // заголовок в рамке, отступы. Внутри заменяются только данные и имена селекторов.
    static GameObject BuildDualBlock(GameObject srcBlock, Transform parent, string blockName, string title,                                     string selectorName, string selectorLabel, string selectorDesc,
                                     Spec[] dataSpecs, string dataGroupName, string arrayLabel,
                                     string arrayName, Spec[] arraySpecs, string sectionSelectorName,
                                     float arrayHeight, Dictionary<string, double> overrides,
                                     GameObject ddTemplate, GameObject rowAsset)
    {
        var block = UnityEngine.Object.Instantiate(srcBlock, parent, false);
        block.name = blockName;

        // Заголовок блока в рамке («Корпус», «Головка», «Шнек»).
        var titleT = block.transform.Find("Name");
        if (titleT == null) titleT = block.transform.Find("Scry/Name");
        if (titleT != null)
        {
            var tt = titleT.GetComponent<TMP_Text>();
            if (tt == null) tt = titleT.GetComponentInChildren<TMP_Text>(true);
            if (tt != null) tt.text = title;
        }

        var content = BlockContent(block);

        var selectorT = content.Cast<Transform>().FirstOrDefault(c => c.GetComponentInChildren<DropdownDatas>(true) != null);
        var dataGroupT = content.Cast<Transform>().FirstOrDefault(c => c.GetComponent<ValuesGroup>() != null);
        var arrayT = content.Cast<Transform>().FirstOrDefault(c => c.GetComponent<ValuesGroupArray>() != null);
        var labelT = content.Cast<Transform>().FirstOrDefault(c =>
            c.GetComponent<ValuesGroup>() == null &&
            c.GetComponent<ValuesGroupArray>() == null &&
            c.GetComponentInChildren<DropdownDatas>(true) == null &&
            c.GetComponentInChildren<TMP_Text>(true) != null);

        ValuesGroup dataGroup = null;
        if (dataGroupT != null)
        {
            if (dataSpecs == null) UnityEngine.Object.DestroyImmediate(dataGroupT.gameObject);
            else
            {
                FillGroup(dataGroupT.gameObject, dataGroupName, dataSpecs, ddTemplate, rowAsset);
                dataGroup = dataGroupT.GetComponent<ValuesGroup>();
            }
        }

        if (labelT != null)
        {
            var lt = labelT.GetComponent<TMP_Text>();
            if (lt == null) lt = labelT.GetComponentInChildren<TMP_Text>(true);
            if (lt != null) lt.text = arrayLabel;
        }

        if (arrayT == null) throw new Exception("ValuesGroupArray missing in " + blockName);
        FillArray(arrayT.gameObject, arrayName, arraySpecs, sectionSelectorName, overrides, ddTemplate, rowAsset, arrayHeight);

        if (selectorT != null)
        {
            WireSelectorRow(selectorT.gameObject, selectorName, selectorLabel, selectorDesc,
                dataGroup, arrayT.GetComponent<ValuesGroupArray>());
        }

        return block;
    }

    static Transform BlockContent(GameObject block)
    {
        var sv = block.transform.Find("Scroll View");
        if (sv == null)
        {
            var scry = block.transform.Find("Scry");
            if (scry != null) sv = scry.Find("Scroll View");
        }

        if (sv == null) throw new Exception("Scroll View missing in " + block.name);

        var viewport = sv.Find("Viewport");
        var content = viewport != null ? viewport.Find("Content") : null;
        if (content == null) throw new Exception("Content missing in " + block.name);

        return content;
    }

    // Заполняет существующую группу (ValuesGroup) новыми строками.
    static void FillGroup(GameObject groupGo, string groupName, Spec[] specs, GameObject ddTemplate, GameObject rowAsset)
    {
        var vg = groupGo.GetComponent<ValuesGroup>();
        if (vg == null) vg = groupGo.GetComponentInChildren<ValuesGroup>(true);
        if (vg == null) throw new Exception("ValuesGroup missing in " + groupGo.name);
        vg.name = groupName;

        // Шаблон строки берём из самой группы: у одношнековых строк свои ширины
        // колонок (Name/Val/Decriprtion), а дефолты Row.prefab уже (930 px).
        var rowTemplate = groupGo.transform.Cast<Transform>()
            .FirstOrDefault(c => c.GetComponent<Value>() != null && !(c.GetComponent<Value>() is ValuesGroup));
        var layout = CaptureRowLayout(rowTemplate == null ? null : rowTemplate.gameObject);
        var textStyle = CaptureTextStyle(rowTemplate == null ? null : rowTemplate.gameObject);

        foreach (var v in groupGo.GetComponentsInChildren<Value>(true).ToList())
            if (!(v is ValuesGroup)) UnityEngine.Object.DestroyImmediate(v.gameObject);
        foreach (var ch in groupGo.transform.Cast<Transform>().ToList()) UnityEngine.Object.DestroyImmediate(ch.gameObject);

        foreach (var s in specs) MakeRow(groupGo.transform, s, ddTemplate, rowAsset, null, layout, textStyle);
    }

    // Заполняет существующий массив вкладок (ValuesGroupArray) новыми строками.
    static void FillArray(GameObject arrayGo, string arrayName, Spec[] specs, string sectionSelectorName,
                          Dictionary<string, double> overrides, GameObject ddTemplate, GameObject rowAsset, float height)
    {
        var vga = arrayGo.GetComponent<ValuesGroupArray>();
        if (vga == null) throw new Exception("ValuesGroupArray missing on " + arrayName);
        vga.name = arrayName;

        var group = arrayGo.GetComponentsInChildren<ValuesGroup>(true).FirstOrDefault();
        if (group == null) throw new Exception("ValuesGroup missing in array " + arrayName);
        var tabTemplate = group.transform.parent;

        // Селектор секции внутри вкладки (как BarrelSection/ScrewElement/DieElement).
        var secSel = tabTemplate.Cast<Transform>()
            .FirstOrDefault(c => c != group.transform && c.GetComponentInChildren<DropdownDatas>(true) != null);
        if (secSel != null)
        {
            WireSelectorRow(secSel.gameObject, sectionSelectorName, "Name", "Наименование", group, null);
        }

        // Шаблон строки из самой вкладки — сохраняет ширины колонок одношнековой формы.
        var rowTemplate = group.transform.Cast<Transform>()
            .FirstOrDefault(c => c.GetComponent<Value>() != null && !(c.GetComponent<Value>() is ValuesGroup));
        var layout = CaptureRowLayout(rowTemplate == null ? null : rowTemplate.gameObject);
        var textStyle = CaptureTextStyle(rowTemplate == null ? null : rowTemplate.gameObject);

        foreach (var v in group.GetComponentsInChildren<Value>(true).ToList())
            if (!(v is ValuesGroup)) UnityEngine.Object.DestroyImmediate(v.gameObject);
        foreach (var ch in group.transform.Cast<Transform>().ToList()) UnityEngine.Object.DestroyImmediate(ch.gameObject);

        foreach (var s in specs) MakeRow(group.transform, s, ddTemplate, rowAsset, overrides, layout, textStyle);

        var rt = (RectTransform)arrayGo.transform;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
    }

    // Настраивает строку «название + выбор из БД + Add/Save» на двухшнековые данные.
    static void WireSelectorRow(GameObject row, string ddName, string label, string desc,
                                ValuesGroup dataGroup, ValuesGroupArray array)
    {
        var dd = row.GetComponentInChildren<DropdownDatas>(true);
        if (dd == null) throw new Exception("DropdownDatas missing in selector " + ddName);
        dd.name = ddName;

        var so = new SerializedObject(dd);
        var grps = so.FindProperty("valGrps");
        grps.arraySize = dataGroup == null ? 0 : 1;
        if (dataGroup != null) grps.GetArrayElementAtIndex(0).objectReferenceValue = dataGroup;

        var arrs = so.FindProperty("valGrpsArr");
        arrs.arraySize = array == null ? 0 : 1;
        if (array != null) arrs.GetArrayElementAtIndex(0).objectReferenceValue = array;

        so.FindProperty("valDropdowns").arraySize = 0;
        so.ApplyModifiedPropertiesWithoutUndo();

        SetLabel(row, label, desc);
    }

    // Клон одноимённого блока «Модели» (GroupBox) с заменой содержимого.
    static GameObject CloneGroupBoxBlock(GameObject srcBox, Transform parent, string name, string title,
                                         string groupName, Spec[] specs, GameObject ddTemplate, GameObject rowAsset)
    {
        var box = UnityEngine.Object.Instantiate(srcBox, parent, false);
        box.name = name;

        if (title != null)
        {
            var titleT = box.transform.Find("Name/Text (TMP)");
            if (titleT != null) titleT.GetComponent<TMP_Text>().text = title;
        }

        var content = BlockContent(box);
        var groupT = content.Cast<Transform>().FirstOrDefault(c => c.GetComponentInChildren<ValuesGroup>(true) != null);
        if (groupT == null) throw new Exception("ValuesGroup missing in " + name);
        FillGroup(groupT.gameObject, groupName, specs, ddTemplate, rowAsset);

        var rt = (RectTransform)box.transform;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, specs.Length * 40 + 90);
        return box;
    }

    static Transform FindRowWithDropdownDatas(Transform parent, string ddName)
    {
        foreach (Transform ch in parent)
        {
            foreach (var dd in ch.GetComponentsInChildren<DropdownDatas>(true))
            {
                if (dd.name == ddName) return ch;
            }
        }

        throw new Exception("Row with DropdownDatas '" + ddName + "' not found under " + parent.name);
    }

    static GameObject MakeRow(Transform parent, Spec spec, GameObject ddTemplate, GameObject rowAsset,
                              Dictionary<string, double> overrides = null, RowLayout layout = null, TextStyle textStyle = null)
    {
        GameObject row;
        if (spec.Kind == Kind.DropDown && ddTemplate != null)
        {
            row = UnityEngine.Object.Instantiate(ddTemplate, parent, false);
            row.name = "Row_" + spec.Name;
            row.SetActive(true);
            foreach (var spdd in row.GetComponentsInChildren<SwitchPanelsDropDown>(true))
                UnityEngine.Object.DestroyImmediate(spdd, true);
        }
        else
        {
            row = (GameObject)PrefabUtility.InstantiatePrefab(rowAsset, parent);
            row.name = "Row_" + spec.Name;
            foreach (var v in row.GetComponentsInChildren<Value>(true).ToList())
                UnityEngine.Object.DestroyImmediate(v, true);
            row.AddComponent(spec.Kind == Kind.Int ? typeof(IntValue) : typeof(DoubleValue));
        }

        var val = row.GetComponent<Value>();
        if (val == null) throw new Exception("Value missing on row " + spec.Name);
        val.name = spec.Name;

        // Типовое значение (как в InitData) — чтобы поля не были нулевыми до ввода.
        if (spec.Kind != Kind.DropDown)
        {
            double def = spec.Default;
            if (overrides != null && overrides.TryGetValue(spec.Name, out double ov)) def = ov;
            var vso = new SerializedObject(val);
            var p = vso.FindProperty("defaultValue");
            if (p != null)
            {
                if (p.propertyType == SerializedPropertyType.Integer) p.intValue = (int)Math.Round(def);
                else p.doubleValue = def;
                vso.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        var rt = (RectTransform)row.transform;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, 40);

        // Переносим геометрию одношнековой строки: клон prefab-инстанса берёт
        // дефолтные ширины из Row.prefab, а не переопределённые в префабе.
        if (layout != null)
        {
            ApplyRowLayout(layout, row);
        }

        // И типографику: у Row.prefab свой шрифт (LiberationSans), а в форме — times-new-roman.
        ApplyTextStyle(textStyle, row);

        SetLabel(row, spec.Label, spec.Desc);
        if (spec.Options != null)
        {
            var dd = row.GetComponentInChildren<TMP_Dropdown>(true);
            if (dd != null) SetDropdownOptions(dd, spec.Options);
        }
        return row;
    }

    // Снимок геометрии строки (шаблон уничтожается при перестройке группы).
    class RectSnap
    {
        public Vector2 sizeDelta;
        public Vector2 anchorMin;
        public Vector2 anchorMax;
        public Vector2 pivot;
        public Vector2 anchoredPosition;
    }

    class RowLayout
    {
        public RectSnap self;
        public Dictionary<string, RectSnap> children = new Dictionary<string, RectSnap>();
    }

    // Снимок типографики строки — чтобы dual-строки выглядели так же, как одношнековые.
    class TextStyle
    {
        public UnityEngine.Object fontAsset;
        public UnityEngine.Object fontMaterial;
        public float fontSize;
        public FontStyles fontStyle;
        public TextAlignmentOptions alignment;
        public Color color;
    }

    static RowLayout CaptureRowLayout(GameObject row)
    {
        if (row == null) return null;

        var layout = new RowLayout { self = Snap((RectTransform)row.transform) };
        foreach (Transform c in row.transform)
        {
            var crt = c as RectTransform;
            if (crt != null) layout.children[c.name] = Snap(crt);
        }

        return layout;
    }

    static RectSnap Snap(RectTransform rt)
    {
        return new RectSnap
        {
            sizeDelta = rt.sizeDelta,
            anchorMin = rt.anchorMin,
            anchorMax = rt.anchorMax,
            pivot = rt.pivot,
            anchoredPosition = rt.anchoredPosition
        };
    }

    static void ApplyRowLayout(RowLayout layout, GameObject row)
    {
        var rt = (RectTransform)row.transform;
        rt.anchorMin = layout.self.anchorMin;
        rt.anchorMax = layout.self.anchorMax;
        rt.pivot = layout.self.pivot;
        rt.sizeDelta = layout.self.sizeDelta;
        rt.anchoredPosition = layout.self.anchoredPosition;

        foreach (Transform c in row.transform)
        {
            RectSnap snap;
            if (!layout.children.TryGetValue(c.name, out snap)) continue;

            var crt = c as RectTransform;
            if (crt == null) continue;

            crt.anchorMin = snap.anchorMin;
            crt.anchorMax = snap.anchorMax;
            crt.pivot = snap.pivot;
            crt.sizeDelta = snap.sizeDelta;
            crt.anchoredPosition = snap.anchoredPosition;
        }
    }

    // Типографика одношнековой строки (шрифт/материал/размер/начертание/выравнивание).
    static TextStyle CaptureTextStyle(GameObject row)
    {
        var text = FindRowTextGameObject(row, "Name") ?? FindRowTextGameObject(row, "Decriprtion");
        if (text == null) return null;

        var so = new SerializedObject(text);
        var fontProp = so.FindProperty("m_fontAsset");
        var matProp = so.FindProperty("m_sharedMaterial") ?? so.FindProperty("m_fontSharedMaterial");

        return new TextStyle
        {
            fontAsset = fontProp != null ? fontProp.objectReferenceValue : null,
            fontMaterial = matProp != null ? matProp.objectReferenceValue : null,
            fontSize = text.fontSize,
            fontStyle = text.fontStyle,
            alignment = text.alignment,
            color = text.color
        };
    }

    static TMP_Text FindRowTextGameObject(GameObject row, string column)
    {
        if (row == null) return null;
        var t = row.transform.Find(column + "/Text (TMP)");
        if (t == null) t = row.transform.Find(column);
        return t == null ? null : t.GetComponent<TMP_Text>();
    }

    static void ApplyTextStyle(TextStyle style, GameObject row)
    {
        if (style == null) return;

        // Шрифт/материал — всем TMP строки (подписи, поле ввода, плейсхолдер):
        // Row.prefab содержит LiberationSans, а форма построена на times-new-roman.
        foreach (var text in row.GetComponentsInChildren<TMP_Text>(true))
        {
            var so = new SerializedObject(text);
            var fontProp = so.FindProperty("m_fontAsset");
            var matProp = so.FindProperty("m_sharedMaterial") ?? so.FindProperty("m_fontSharedMaterial");

            if (fontProp != null) fontProp.objectReferenceValue = style.fontAsset;
            if (matProp != null) matProp.objectReferenceValue = style.fontMaterial;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(text);
        }

        // Размер/начертание/выравнивание/цвет — только колонкам подписи и описания.
        foreach (var column in new[] { "Name", "Decriprtion" })
        {
            var text = FindRowTextGameObject(row, column);
            if (text == null) continue;

            text.fontSize = style.fontSize;
            text.fontStyle = style.fontStyle;
            text.alignment = style.alignment;
            text.color = style.color;
            EditorUtility.SetDirty(text);
        }
    }

    static void SetLabel(GameObject row, string label, string desc)
    {
        var lt = row.transform.Find("Name/Text (TMP)");
        if (lt != null) lt.GetComponent<TMP_Text>().text = label;
        var dt = row.transform.Find("Decriprtion/Text (TMP)");
        if (dt != null) dt.GetComponent<TMP_Text>().text = desc;
    }

    static void SetDropdownOptions(TMP_Dropdown dropdown, string[] texts)
    {
        dropdown.ClearOptions();
        dropdown.AddOptions(new System.Collections.Generic.List<string>(texts));
        dropdown.SetValueWithoutNotify(0);
        dropdown.RefreshShownValue();
        EditorUtility.SetDirty(dropdown);
    }

    static TMP_Dropdown FindDropdownDatas(Transform root, string ddName)
    {
        var dd = root.GetComponentsInChildren<DropdownDatas>(true).FirstOrDefault(d => d.name == ddName);
        if (dd == null) return null;
        var so = new SerializedObject(dd);
        return so.FindProperty("dropdown").objectReferenceValue as TMP_Dropdown;
    }

    static DropdownDatas FindDDComponent(Transform root, string ddName)
    {
        return root.GetComponentsInChildren<DropdownDatas>(true).FirstOrDefault(d => d.name == ddName);
    }

    static int CountRows(Transform group)
    {
        return group.GetComponentsInChildren<Value>(true).Count(v => !(v is ValuesGroup) && !(v is ValuesGroupArray) && !(v is DropdownDatas) && !(v is StringValue));
    }

    //////////////////////////////////////////////////////////////

    static Transform Child(Transform t, string name)
    {
        var c = t.Find(name);
        if (c == null) throw new Exception("Child '" + name + "' not found under " + PathOf(t, null));
        return c;
    }

    static Transform PathOfChildren(Transform t, params string[] names)
    {
        foreach (var n in names) t = Child(t, n);
        return t;
    }

    static string PathOf(Transform t, Transform root)
    {
        var parts = new List<string>();
        while (t != null && t != root)
        {
            parts.Insert(0, t.name);
            t = t.parent;
        }
        return string.Join("/", parts);
    }
}
#endif
