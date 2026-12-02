using Extruder;
using ExtruderColor;
using Program;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using Types;
using UnityEngine;
using Vector = System.Numerics.Vector2;

// Выводит результаты расчёта сценария. Обе модели (Single/Dual) используют один
// и тот же набор элементов формы:
//   * текстовый блок G / Id / Fs / Dmix (обучаемый и инструктор),
//   * тренды G, Id, Fs, Dmix,
//   * графики P(Z) и T(Z) — у Dual две серии (шнек 1 и шнек 2),
//   * рабочую точку «расход — давление» в головке,
//   * таблицу Z-P-T и журнал.
// Модель влияет только на источник данных (QPT+DIE или QPTDual+RectanDual)
// и на состав колонок таблиц, который задаётся в ApplyTableColumns.
// График степени заполнения канала (X) считается только в одношнековой модели,
// поэтому для Dual он скрывается.
public class Recalculates : MonoBehaviour
{
    [SerializeField] private EntryValuePanel _entrPanel;
    [SerializeField] private CurrTimeUpdate _operTime;

    ////////// Ввод: общие поля панели управления //////////
    [SerializeField] private TMP_Text _shnekSpeed;
    [SerializeField] private TMP_Text _shnekSpeedTarget;
    [SerializeField] private TMP_Text _voronkaSpeed;
    [SerializeField] private TMP_Text _voronkaSpeedTarget;
    [SerializeField] private TMP_Text _voronkaFr;
    [SerializeField] private TMP_Text _knifeSpeed;
    [SerializeField] private TMP_Text _knifeSpeedTarget;
    [SerializeField] private TMP_Text _knifeFr;

    [SerializeField] private TMP_Text _temp1;
    [SerializeField] private TMP_Text _tempTarget1;
    [SerializeField] private TMP_Text _tempDopLabel11;
    [SerializeField] private TMP_Text _tempDopLabel12;
    [SerializeField] private MeasuringtTemp _measTemp1;

    [SerializeField] private TMP_Text _temp2;
    [SerializeField] private TMP_Text _tempTarget2;
    [SerializeField] private TMP_Text _tempDopLabel21;
    [SerializeField] private TMP_Text _tempDopLabel22;
    [SerializeField] private MeasuringtTemp _measTemp2;

    // Третья зона термостатирования корпуса — есть только у двухшнекового
    // экструдера. Необязательное поле: если не привязано, температура берётся
    // из данных формы (CollectData) без возможности правки на панели.
    //[SerializeField] private TMP_Text _temp3;
    //[SerializeField] private TMP_Text _tempTarget3;
    //[SerializeField] private TMP_Text _tempDopLabel31;
    //[SerializeField] private TMP_Text _tempDopLabel32;
    //[SerializeField] private MeasuringtTemp _measTemp3;

    [SerializeField] private TMP_Text       _scenarioLabel;

    ////////// Вывод обучаемого //////////
    [SerializeField] private TMP_Text       _resText;

    [SerializeField] private WindowGraph    _GTrendGraph;
    [SerializeField] private WindowGraph    _IdTrendGraph;
    [SerializeField] private WindowGraph    _FsTrendGraph;
    [SerializeField] private WindowGraph    _YTrendGraph;

    [SerializeField] private WindowGraph    _XGraph;
    [SerializeField] private WindowGraph    _PGraph;
    [SerializeField] private WindowGraph    _TGraph;
    [SerializeField] private WindowGraph    _WorkDotGraph;
    [SerializeField] private TableManager   _XPTTabel;

    [SerializeField] private TableManager   _logTabel;

    ////////// Вывод инструктора //////////
    [SerializeField] private TMP_Text       _resTextInstructor;

    [SerializeField] private WindowGraph    _GTrendGraphInstructor;
    [SerializeField] private WindowGraph    _IdTrendGraphInstructor;
    [SerializeField] private WindowGraph    _FsTrendGraphInstructor;
    [SerializeField] private WindowGraph    _YTrendGraphInstructor;

    [SerializeField] private WindowGraph    _XGraphInstructor;
    [SerializeField] private WindowGraph    _PGraphInstructor;
    [SerializeField] private WindowGraph    _TGraphInstructor;
    [SerializeField] private WindowGraph    _WorkDotGraphInstructor;

    [SerializeField] private TableManager   _logTabelInstructor;

    [SerializeField] private CollectData collectData;

    [SerializeField] private CreateDuplicates _createDuplicates;

    // Строки-заголовки панелей результатов. В них дополнительно выводится
    // цветовая сводка L*a*b* и ΔE, чтобы характеристики цвета были видны
    // и обучаемому, и инструктору без переключения на журнал.
    private TMP_Text _colorSummary;
    private TMP_Text _colorSummaryInstructor;

    private const string ResultsTitle = "Выходные параметры процесса экструзии:";

    private QPT_DIE_Adapter _qdAdapter =  new QPT_DIE_Adapter();

    // Заголовки журнала: общие колонки и температура третьей зоны корпуса,
    // которая есть только у двухшнековой модели.
    private static readonly string[] LogBaseHeaders =
    {
        "Время", "N,об/мин", "Tb1,°C", "Tb2,°C"
    };
    private static readonly int[] LogBasePrecisions = { -1, 2, 2, 2 };

    private static readonly string[] LogTailHeaders =
    {
        "G,кг/ч", "ΔG,%", "Id,%", "ΔId,%", "Fs", "ΔFs,%", "Dmix", "ΔDmix,%",
        "L*", "a*", "b*", "ΔE"
    };
    private static readonly int[] LogTailPrecisions = { 2, 2, 2, 2, 2, 2, 2, 2, 1, 2, 2, 2 };

    void Start()
    {
        // Диагностика: если этого сообщения нет в Console, компонент Recalculates
        // из текущей сцены не запускался (или Console отфильтрован).
        //UnityEngine.Debug.Log("[Recalculates] Start: компонент Recalculates запущен.");

        _entrPanel.OnChangeVal += EntrPanelOnChangeVal;
        CacheColorSummaries();
    }

    // Заголовок «Выходные параметры...» уже есть в обеих панелях результатов.
    // Используем его же для компактной цветовой сводки, чтобы не менять
    // компоновку панелей и не добавлять новые элементы в префабы.
    private void CacheColorSummaries()
    {
        _colorSummary = FindResultsTitle(_resText);
        _colorSummaryInstructor = FindResultsTitle(_resTextInstructor);
    }

    private static TMP_Text FindResultsTitle(TMP_Text resText)
    {
        if (resText == null || resText.transform.parent == null) return null;

        foreach (Transform child in resText.transform.parent)
        {
            TMP_Text text = child.GetComponent<TMP_Text>();
            if (text != null && !string.IsNullOrEmpty(text.text) &&
                text.text.StartsWith("Выходные параметры", StringComparison.Ordinal))
            {
                text.richText = true;
                return text;
            }
        }

        return null;
    }

    public void SetInitData()
    {
        Clear();

        // Явный UnityEngine.Debug: сообщение должно попасть в Console Unity.
        //UnityEngine.Debug.Log("[Recalculates] SetInitData: чтение данных сценария...");

        _qdAdapter.initData = collectData.GetInitData();

        // Диагностика: сверяем только что прочитанные из сценария данные
        // с эталоном БД из ConsoleApp1/InitData.cs (см. InitDataDbCheck).
        // Проверка должна идти до ApplyInputsSingle/Dual, которые меняют N_ и
        // температуры значениями с панели.
        //InitDataDbCheck.CheckAndLog(_qdAdapter.initData);

        InitData initData = _qdAdapter.initData;
        Train train = initData.train;

        bool isDual = initData.model == ExtruderModel.Dual;

        ApplyTableColumns(initData.model);
        ApplyWidgetsForModel(isDual);

        _scenarioLabel.text = $"{train.G0:f2}\n" +
                              $"{train.Id_max:f2}\n" +
                              $"{train.Fs_max:f2}\n" +
                              $"{train.Is0:f2}\n";

        _operTime.SetTime(TimeSpan.FromMinutes(train.Time));

        // Тренды G / Id / Fs / Dmix одинаковы для обеих моделей.
        SetYMaxLine(_GTrendGraph, train.G0);
        SetYMaxLine(_YTrendGraph, train.Is0);
        SetYMaxLine(_IdTrendGraph, train.Id_max);
        SetYMaxLine(_FsTrendGraph, train.Fs_max);

        SetYMaxLine(_GTrendGraphInstructor, train.G0);
        SetYMaxLine(_YTrendGraphInstructor, train.Is0);
        SetYMaxLine(_IdTrendGraphInstructor, train.Id_max);
        SetYMaxLine(_FsTrendGraphInstructor, train.Fs_max);

        // Общие поля ввода показывают параметры выбранной модели.
        if (isDual)
        {
            ShowInputValues(initData.dataDual.N_, initData.cylinderDual);
        }
        else
        {
            ShowInputValues(initData.data.N_, initData.cyl);
        }

        RecalcOutData();
    }

    // Показывает в общих полях панели обороты червяка и температуры зон корпуса.
    void ShowInputValues(double screwSpeed, TypesDual.CYLINDER[] cylinders)
    {
        if (_shnekSpeed != null)
        {
            _shnekSpeed.text = screwSpeed.ToString();
            RecalcShnekSpeed();
        }

        SetTempText(_temp1, cylinders, 0);
        SetTempTarget1();

        SetTempText(_temp2, cylinders, 1);
        SetTempTarget2();

        //SetTempText(_temp3, cylinders, 2);
        //SetTempTarget3();
    }

    void ShowInputValues(double screwSpeed, CYLINDER[] cylinders)
    {
        if (_shnekSpeed != null)
        {
            _shnekSpeed.text = screwSpeed.ToString();
            RecalcShnekSpeed();
        }

        SetTempText(_temp1, cylinders, 0);
        SetTempTarget1();

        SetTempText(_temp2, cylinders, 1);
        SetTempTarget2();

        // Третьей зоны у одношнековой модели нет — поле не трогаем.
    }

    private static void SetTempText(TMP_Text text, TypesDual.CYLINDER[] cylinders, int index)
    {
        if (text == null || cylinders == null || index >= cylinders.Length) return;

        text.text = cylinders[index].T_W_k_.ToString();
    }

    private static void SetTempText(TMP_Text text, CYLINDER[] cylinders, int index)
    {
        if (text == null || cylinders == null || index >= cylinders.Length) return;

        text.text = cylinders[index].T_W_k_.ToString();
    }

    // Непривязанные виджеты (например, в конфигурации сцены без них)
    // не должны ломать расчёт.
    private static void SetYMaxLine(WindowGraph graph, double value)
    {
        if (graph != null)
        {
            graph.SetYMaxLine((float)value);
        }
    }

    // Приводит одну и ту же таблицу к набору колонок текущей модели.
    void ApplyTableColumns(ExtruderModel model)
    {
        bool isDual = model == ExtruderModel.Dual;

        List<string> logHeaders = new List<string>(LogBaseHeaders);
        List<int> logPrecisions = new List<int>(LogBasePrecisions);

        if (isDual)
        {
            // У двухшнековой модели три зоны термостатирования корпуса.
            logHeaders.Add("Tb3,°C");
            logPrecisions.Add(2);
        }

        logHeaders.AddRange(LogTailHeaders);
        logPrecisions.AddRange(LogTailPrecisions);

        _logTabel?.SetColumns(logHeaders, logPrecisions);
        _logTabelInstructor?.SetColumns(logHeaders, logPrecisions);

        // Таблица Z-P-T: у Single есть степень заполнения канала (Ws),
        // у Dual её нет, зато давление и температура показаны сразу для двух шнеков.
        if (isDual)
        {
            _XPTTabel?.SetColumns(
                new List<string> { "L,мм", "P1,МПа", "T1,°C", "P2,МПа", "T2,°C" },
                new List<int> { -1, 2, 1, 2, 1 });
        }
        else
        {
            _XPTTabel?.SetColumns(
                new List<string> { "L,мм", "Ws,мм", "P,МПа", "T,°C" },
                new List<int> { -1, 1, 2, 1 });
        }
    }

    // Показывает только те виджеты, для которых у модели есть данные.
    void ApplyWidgetsForModel(bool isDual)
    {
        // Степень заполнения канала расплавом вычисляется только у Single.
        SetActive(_XGraph, !isDual);
        SetActive(_XGraphInstructor, !isDual);
    }

    private static void SetActive(Component component, bool active)
    {
        if (component == null) return;
        if (component.gameObject.activeSelf != active)
        {
            component.gameObject.SetActive(active);
        }
    }

    void Clear()
    {
        ClearResText(_resText);
        ClearResText(_resTextInstructor);
        ResetColorSummary(_colorSummary);
        ResetColorSummary(_colorSummaryInstructor);

        ClearGraph(_GTrendGraph);
        ClearGraph(_IdTrendGraph);
        ClearGraph(_FsTrendGraph);
        ClearGraph(_YTrendGraph);
        ClearGraph(_XGraph);
        ClearGraph(_PGraph);
        ClearGraph(_TGraph);
        ClearGraph(_WorkDotGraph);
        ClearTable(_XPTTabel);
        ClearTable(_logTabel);

        ClearGraph(_GTrendGraphInstructor);
        ClearGraph(_IdTrendGraphInstructor);
        ClearGraph(_FsTrendGraphInstructor);
        ClearGraph(_YTrendGraphInstructor);
        ClearGraph(_XGraphInstructor);
        ClearGraph(_PGraphInstructor);
        ClearGraph(_TGraphInstructor);
        ClearGraph(_WorkDotGraphInstructor);
        ClearTable(_logTabelInstructor);
    }

    private static void ClearResText(TMP_Text text)
    {
        if (text == null) return;

        text.text = $"{0:f2}\n" +
                    $"{0:f2}\n" +
                    $"{0:f2}\n" +
                    $"{0:f2}\n";
    }

    private static void ShowResText(TMP_Text text, float g, float id, float fs, float y)
    {
        if (text == null) return;

        text.text = $"{g:f2}\n" +
                    $"{id:f2}\n" +
                    $"{fs:f2}\n" +
                    $"{y:f2}\n";
    }

    private static void ResetColorSummary(TMP_Text text)
    {
        if (text == null) return;
        text.text = ResultsTitle;
    }

    private static void ShowColorSummary(TMP_Text text, ColorEvaluation color)
    {
        if (text == null) return;

        if (!color.HasValue)
        {
            text.text = ResultsTitle;
            return;
        }

        string colorTag = color.IsWithinTolerance ? "#1B5E20" : "#B00020";
        text.text = $"{ResultsTitle}   " +
                    $"<color={colorTag}>Цвет: L*={color.L:F1} a*={color.A:F1} b*={color.B:F1} " +
                    $"ΔE={color.DeltaE:F2}/{color.Threshold:F2}</color>";
    }

    private static void ClearGraph(WindowGraph graph)
    {
        if (graph != null) graph.Clear();
    }

    private static void ClearTable(TableManager table)
    {
        if (table != null) table.Clear();
    }

    void EntrPanelOnChangeVal(TMP_Text valText)
    {
        if (valText == _shnekSpeed)
        {
            RecalcShnekSpeed();
            RecalcOutData();
        }
        else if (valText == _voronkaSpeed)
        {
            if (_voronkaSpeedTarget != null) _voronkaSpeedTarget.text = _voronkaSpeed.text;
            RecalcVoronkaFr();
        }
        else if (valText == _voronkaFr)
        {
            RecalcVoronkaSpeed();
        }
        else if (valText == _knifeSpeed)
        {
            if (_knifeSpeedTarget != null) _knifeSpeedTarget.text = _knifeSpeed.text;
            RecalcKnifeFr();
        }
        else if (valText == _knifeFr)
        {
            RecalcKnifeSpeed();
        }
        else if (valText == _temp1)
        {
            SetTempTarget1();
            RecalcOutData();
        }
        else if (valText == _temp2)
        {
            SetTempTarget2();
            RecalcOutData();
        }
        //else if (valText == _temp3)
        //{
        //    SetTempTarget3();
        //    RecalcOutData();
        //}
    }

    //////////////// RECALC OUT DATA ////////////////

    // Публичный запрос пересчёта из интерфейса инструктора: после сохранения
    // правил цвета нужно сразу обновить сводку и журнал.
    public void RefreshColorResults()
    {
        RecalcOutData();
    }

    // Пересчёт выходных данных для текущей модели. Источник данных разный,
    // а все результаты выводятся в общие виджеты.
    void RecalcOutData()
    {
        if (_qdAdapter.initData == null)
        {
            //UnityEngine.Debug.LogWarning("[Recalculates] RecalcOutData: initData == null, пересчёт пропущен.");
            return;
        }

        //UnityEngine.Debug.Log("[Recalculates] RecalcOutData: запуск пересчёта.");
        RecalcOutDataAsync();
    }

    async void RecalcOutDataAsync()
    {
        InitData initData = _qdAdapter.initData;
        bool isDual = initData.model == ExtruderModel.Dual;

        if (isDual)
        {
            ApplyInputsDual(initData);
            await Task.Run(() => _qdAdapter.initDual());
        }
        else
        {
            ApplyInputsSingle(initData);
            await Task.Run(() => _qdAdapter.init());
        }

        Train train = _qdAdapter.initData.train;

        float g = isDual ? GDual() : G();
        float dG = g / (float)Math.Max(train.G0, 1e-5) * 100 - 100;
        float id = isDual ? IdDual() : Id();
        float dId = Math.Max(id / (float)train.Id_max * 100 - 100, 0);
        float fs = isDual ? FsDual() : Fs();
        float dFs = Math.Max(fs / (float)train.Fs_max * 100 - 100, 0);
        float y = isDual ? DmixDual() : Dmix();
        float dY = y / (float)Math.Max(train.Is0, 1e-5) * 100 - 100;

        // Цветовые координаты и отклонение от эталона по базе правил
        // текущего сценария. Правила редактируются в SetTaskCanvas.
        string scenarioName = collectData != null
            ? collectData.GetScenarioName()
            : ColorRuleStorage.DefaultScenario;
        ColorRuleSet colorRules = ColorRuleStorage.Get(scenarioName);
        ColorEvaluation color = colorRules.Evaluate(id);

        if (_createDuplicates != null) _createDuplicates.setTransitionValue(id);

        /// Показатели качества процесса
        ShowResText(_resText, g, id, fs, y);
        ShowResText(_resTextInstructor, g, id, fs, y);
        ShowColorSummary(_colorSummary, color);
        ShowColorSummary(_colorSummaryInstructor, color);

        /// Графики P(Z), T(Z) и степень заполнения X
        if (isDual)
        {
            var dual = _qdAdapter.qptDual;

            string text="";
            string text2="";
            text = dual.PZ.Count.ToString();
            for (int i = 0; i < dual.PZ.Count; i++)
            {
                text += ": " + dual.PZ[i].Count.ToString();
                for (int j = 0; j < dual.PZ[i].Count; j++)
                {
                    text2 += dual.PZ[i][j].ToString() + ' ';

                }
                text2 += '\n';
            }
            UnityEngine.Debug.Log(text);
            UnityEngine.Debug.Log(text2);

            SetGraphData(_PGraph, LastOrNull(dual.PZ), LastOrNull(dual.PZ_a));
            SetGraphData(_TGraph, LastOrNull(dual.TZ), LastOrNull(dual.TZ_a));
            SetGraphData(_PGraphInstructor, LastOrNull(dual.PZ), LastOrNull(dual.PZ_a));
            SetGraphData(_TGraphInstructor, LastOrNull(dual.TZ), LastOrNull(dual.TZ_a));
        }
        else
        {
            var single = _qdAdapter.qpt;

            SetGraphData(_PGraph, LastOrNull(single.PZ), null);
            SetGraphData(_TGraph, LastOrNull(single.TZ), null);
            SetGraphData(_XGraph, LastOrNull(single.XZ), null);

            SetGraphData(_PGraphInstructor, LastOrNull(single.PZ), null);
            SetGraphData(_TGraphInstructor, LastOrNull(single.TZ), null);
            SetGraphData(_XGraphInstructor, LastOrNull(single.XZ), null);
        }

        /// Рабочая точка «расход — давление»
        List<Vector> mt = new List<Vector>();
        List<Vector> tout = new List<Vector>();
        BuildWorkPoints(isDual, mt, tout);
        SetGraphData(_WorkDotGraph, mt, tout);
        SetGraphData(_WorkDotGraphInstructor, mt, tout);

        /// Таблица Z-P-T
        List<List<object>> xptRows = new List<List<object>>();
        if (isDual)
        {
            AppendDualXptRows(
                xptRows,
                LastOrNull(_qdAdapter.qptDual.ZXPT),
                LastOrNull(_qdAdapter.qptDual.ZXPT_a));
        }
        else
        {
            AppendXptRows(xptRows, LastOrNull(_qdAdapter.qpt.ZXPT));
        }
        _XPTTabel?.SetData(xptRows);

        /// Тренды G / Id / Fs / Dmix
        float minutes = (float)_operTime.GetMin();

        _GTrendGraph?.AddData(new Vector(minutes, g));
        _IdTrendGraph?.AddData(new Vector(minutes, id));
        _FsTrendGraph?.AddData(new Vector(minutes, fs));
        _YTrendGraph?.AddData(new Vector(minutes, y));

        _GTrendGraphInstructor?.AddData(new Vector(minutes, g));
        _IdTrendGraphInstructor?.AddData(new Vector(minutes, id));
        _FsTrendGraphInstructor?.AddData(new Vector(minutes, fs));
        _YTrendGraphInstructor?.AddData(new Vector(minutes, y));

        /// Журнал
        List<object> logRow = BuildLogRow(isDual, g, dG, id, dId, fs, dFs, y, dY, color);

        _logTabel?.AddData(logRow);
        _logTabelInstructor?.AddData(logRow);
    }

    // Переносит значения из общих полей панели в данные одношнековой модели.
    void ApplyInputsSingle(InitData initData)
    {
        initData.data.N_ = Math.Max(ParseDouble(_shnekSpeed, initData.data.N_), 0.1);

        if (initData.cyl.Length > 0)
        {
            initData.cyl[0].T_W_k_ = ParseDouble(_temp1, initData.cyl[0].T_W_k_);
        }
        if (initData.cyl.Length > 1)
        {
            initData.cyl[1].T_W_k_ = ParseDouble(_temp2, initData.cyl[1].T_W_k_);
        }
    }

    // Переносит значения из общих полей панели в данные двухшнековой модели.
    // Непривязанные поля (например, третья зона) оставляют значение из формы.
    void ApplyInputsDual(InitData initData)
    {
        initData.dataDual.N_ = Math.Max(ParseDouble(_shnekSpeed, initData.dataDual.N_), 0.1);

        if (initData.cylinderDual.Length > 0)
        {
            initData.cylinderDual[0].T_W_k_ = ParseDouble(_temp1, initData.cylinderDual[0].T_W_k_);
        }
        if (initData.cylinderDual.Length > 1)
        {
            initData.cylinderDual[1].T_W_k_ = ParseDouble(_temp2, initData.cylinderDual[1].T_W_k_);
        }
        //if (initData.cylinderDual.Length > 2)
        //{
        //    initData.cylinderDual[2].T_W_k_ = ParseDouble(_temp3, initData.cylinderDual[2].T_W_k_);
        //}
    }

    private static double ParseDouble(TMP_Text text, double fallback)
    {
        if (text == null) return fallback;

        return double.TryParse(text.text, out double value) ? value : fallback;
    }

    // Рабочая точка головки: у обеих моделей это зависимость давления от расхода.
    void BuildWorkPoints(bool isDual, List<Vector> mt, List<Vector> tout)
    {
        if (isDual)
        {
            var rectan = _qdAdapter.rectanDual;
            AppendWorkPoints(mt, tout, rectan.M_Q, rectan.M_P, rectan.Res.MP, rectan.Res.n_Q);
        }
        else
        {
            var die = _qdAdapter.die;
            AppendWorkPoints(mt, tout, die.M_Q, die.M_P, die.Res.MP, die.Res.n_Q);
        }
    }

    private static void AppendWorkPoints(List<Vector> mt, List<Vector> tout,
                                         double[] mQ, double[] mP, double[] resMP, int nQ)
    {
        // Массивы могут быть не заполнены, если расчёт модели не состоялся.
        if (mQ == null || mP == null || resMP == null) return;

        int count = Math.Min(nQ, Math.Min(mQ.Length, Math.Min(mP.Length, resMP.Length)) - 1);
        for (int i = 0; i <= count; i++)
        {
            mt.Add(  new((float)(mQ[i] * 1e2), (float)resMP[i]));
            tout.Add(new((float)(mQ[i] * 1e2), (float)mP[i]));
        }
    }

    // Таблица Z-P-T одношнековой модели: [Z, X_PL, P, T].
    // Двухшнековая модель использует AppendDualXptRows.
    private static void AppendXptRows(List<List<object>> rows, List<List<double>> source)
    {
        if (source == null) return;

        foreach (List<double> row in source)
        {
            if (row == null || row.Count < 4) continue;
            rows.Add(new List<object> { row[0], row[1], row[2], row[3] });
        }
    }

    // Таблица Z-P-T двухшнековой модели: [L, P1, T1, P2, T2].
    // Обе серии (ZXPT и ZXPT_a) содержат точки [L, P, T] и могут иметь
    // разное число сечений, поэтому строки объединяются по координате L,
    // а значения второго шнека в чужих сечениях интерполируются.
    private static void AppendDualXptRows(List<List<object>> rows, List<List<double>> first, List<List<double>> second)
    {
        List<double> lengths = new List<double>();
        CollectXptLengths(lengths, first);
        CollectXptLengths(lengths, second);
        if (lengths.Count == 0) return;

        lengths.Sort();

        bool hasPrev = false;
        double prev = 0;
        foreach (double length in lengths)
        {
            // Одинаковые (или почти одинаковые) сечения не дублируем.
            if (hasPrev && Math.Abs(prev - length) < 1e-6) continue;
            hasPrev = true;
            prev = length;

            rows.Add(new List<object>
            {
                length,
                XptValueAt(first, length, 1),
                XptValueAt(first, length, 2),
                XptValueAt(second, length, 1),
                XptValueAt(second, length, 2),
            });
        }
    }

    private static void CollectXptLengths(List<double> lengths, List<List<double>> source)
    {
        if (source == null) return;

        foreach (List<double> row in source)
        {
            if (row == null || row.Count < 3) continue;
            lengths.Add(row[0]);
        }
    }

    // Значение колонки column (1 — P, 2 — T) из серии [L, P, T] в сечении length.
    // null — если данных для этого сечения нет.
    private static double? XptValueAt(List<List<double>> source, double length, int column)
    {
        if (source == null) return null;

        List<double> before = null;
        foreach (List<double> row in source)
        {
            if (row == null || row.Count < 3) continue;

            if (Math.Abs(row[0] - length) < 1e-6) return row[column];

            if (row[0] > length)
            {
                // За началом серии — берём крайнюю точку.
                if (before == null) return row[column];

                double span = row[0] - before[0];
                if (Math.Abs(span) < 1e-12) return row[column];

                double t = (length - before[0]) / span;
                return before[column] + (row[column] - before[column]) * t;
            }

            before = row;
        }

        // За концом серии — берём последнюю точку.
        return before != null ? before[column] : null;
    }

    // Строка журнала: у Dual три зоны корпуса, у Single — две.
    List<object> BuildLogRow(bool isDual, float g, float dG, float id, float dId,
                             float fs, float dFs, float y, float dY,
                             ColorEvaluation color)
    {
        InitData initData = _qdAdapter.initData;
        List<object> row = new List<object> { _operTime.GetTimeStr() };

        if (isDual)
        {
            row.Add(initData.dataDual.N_);
            for (int i = 0; i < 3; ++i)
            {
                row.Add(i < initData.cylinderDual.Length ? initData.cylinderDual[i].T_W_k_ : 0d);
            }
        }
        else
        {
            row.Add(initData.data.N_);
            for (int i = 0; i < 2; ++i)
            {
                row.Add(i < initData.cyl.Length ? initData.cyl[i].T_W_k_ : 0d);
            }
        }

        row.Add(g);
        row.Add(dG);
        row.Add(id);
        row.Add(dId);
        row.Add(fs);
        row.Add(dFs);
        row.Add(y);
        row.Add(dY);

        if (color.HasValue)
        {
            row.Add(color.L);
            row.Add(color.A);
            row.Add(color.B);
            row.Add(color.DeltaE);
        }
        else
        {
            row.Add("-");
            row.Add("-");
            row.Add("-");
            row.Add("-");
        }

        return row;
    }

    // Единая точка вывода графиков: вторая серия необязательна.
    private static void SetGraphData(WindowGraph graph, List<Vector> first, List<Vector> second)
    {
        if (graph == null) return;

        if (first == null || first.Count == 0)
        {
            if (second == null || second.Count == 0)
            {
                graph.Clear();
                return;
            }

            graph.SetData(second);
            return;
        }

        if (second == null || second.Count == 0)
        {
            graph.SetData(first);
            return;
        }

        graph.SetData(first, second);
    }

    private static T LastOrNull<T>(List<T> list) where T : class
    {
        return (list != null && list.Count > 0) ? list[list.Count - 1] : null;
    }

    private float G()
    {
        return (float)(_qdAdapter.die.RES_f.Q_fin * (_qdAdapter.qpt.DataRec.Ro_* 3600 * 1e-6));
    }
    
    private float Id()
    {
        const double T_kel = 273.15;
        const double R = 8.31;

        //const double t_d = 600;
        //const double E_d = 165000;
        //const double T_d = 220 + T_kel;
        const double t_d = 300;
        const double E_d = 80000;
        const double T_d = 200 + T_kel;

        double T_ext = _qdAdapter.qpt.T + T_kel;
        return (float)(t_av() / t_d * Math.Exp(E_d / (R * T_ext * T_d) * (T_ext - T_d)) * 100);
    }

    private float Fs()
    {
        double Q = _qdAdapter.die.RES_f.Q_fin * 1e3;
        double Q_s = _qdAdapter.initData.sect.Last().H_fin * _qdAdapter.qpt.X_PL * 1e3 * _qdAdapter.qpt.v_SZ * 1e3;

        if (Q == 0) return 0;

        return (float)(Q_s / Q);
    }

    private float Dmix()
    {
        return (float)(_qdAdapter.qpt.Sav * t_av());
    }

    private double t_av()
    {
        double V = 0;
        foreach (var sect in _qdAdapter.initData.sect)
        {
            if (sect.S_Type == 1)
            {
                double z = sect.L_sect / _qdAdapter.qpt.sn;
                V += z * _qdAdapter.qpt.W * 1e3 * ((sect.H_st + sect.H_fin) / 2);
            }
            else
            {
                double D = (sect.D_st + sect.D_fin) / 2;
                double d = sect.D_st - 2 * sect.H_st;
                V += 0.25 * Math.PI * sect.L_sect * (D*D - d*d);
            }
        }

        return V / (_qdAdapter.die.RES_f.Q_fin * 1e3);
    }

    //////////////// RECALC OUT DATA (Dual) ////////////////
    // G/Id переносят формулы одношнековой модели по прямой физической аналогии:
    // RectanDual.Q_f — объёмный расход через головку (аналог die.RES_f.Q_fin),
    private float GDual()
    {
        return (float)(_qdAdapter.rectanDual.Q_f * (_qdAdapter.qptDual.DataRec.Ro_ * 3600 * 1e-6));
    }

    // QPTDual.T — температура расплава на выходе из шнеков (аналог qpt.T).
    private float IdDual()
    {
        const double T_kel = 273.15;
        const double R = 8.31;

        const double t_d = 300;
        const double E_d = 80000;
        const double T_d = 200 + T_kel;

        double T_ext = _qdAdapter.qptDual.T + T_kel;
        return (float)(t_avDual() / t_d * Math.Exp(E_d / (R * T_ext * T_d) * (T_ext - T_d)) * 100);
    }

    // TODO(dual): грубое приближение. В одношнековой модели Fs строится на X_PL
    // (степень заполнения зоны дозирования расплавом) и v_SZ (скорость в этой
    // зоне), которых QPTDual не вычисляет. Здесь вместо X_PL*v_SZ используется
    // W (ширина канала последней секции), оставшееся в QPTDual от последнего
    // просчитанного шага интегрирования — то есть подача оценивается без учёта
    // степени заполнения канала расплавом. Заменить точной формулой, когда она
    // будет определена для двухшнекового процесса.
    private float FsDual()
    {
        double Q = _qdAdapter.rectanDual.Q_f * 1e3;
        if (Q == 0) return 0;

        var lastSect = _qdAdapter.initData.sectDual.Last();
        double Q_s = lastSect.H_fin * _qdAdapter.qptDual.W * 1e3 * _qdAdapter.qptDual.u * 1e3;

        return (float)(Q_s / Q);
    }

    // TODO(dual): грубое приближение. Dmix в одношнековой модели использует Sav
    // (среднюю скорость сдвига в канале шнека), которую QPTDual не вычисляет и
    // не хранит. Здесь используется среднее время пребывания расплава в обоих
    // каналах шнеков как единственная доступная оценка интенсивности смешения.
    // Заменить точной формулой, когда появится аналог Sav для двухшнекового процесса.
    private float DmixDual()
    {
        return (float)t_avDual();
    }

    // Повторяет структуру t_av() из одношнековой модели: объём канала делится
    // на расход через головку. sn/W берутся из QPTDual так же, как t_av()
    // берёт их из QPT — это те же поля экземпляра, оставшиеся от последней
    // просчитанной секции, а не точная геометрия каждой секции в отдельности.
    // Суммируются секции обоих шнеков (sectDual и sect_aDual), так как оба
    // формируют общий поток, поступающий в RectanDual (Q_total = 2 * Q_M).
    private double t_avDual()
    {
        double V = 0;
        foreach (var sect in _qdAdapter.initData.sectDual)
        {
            if (sect.S_Type == 1)
            {
                double zLen = sect.L_sect / _qdAdapter.qptDual.sn;
                V += zLen * _qdAdapter.qptDual.W * 1e3 * ((sect.H_st + sect.H_fin) / 2);
            }
            else
            {
                double D = (sect.D_st + sect.D_fin) / 2;
                double d = sect.D_st - 2 * sect.H_st;
                V += 0.25 * Math.PI * sect.L_sect * (D * D - d * d);
            }
        }
        foreach (var sect in _qdAdapter.initData.sect_aDual)
        {
            if (sect.S_Type == 1)
            {
                double zLen = sect.L_sect / _qdAdapter.qptDual.sn;
                V += zLen * _qdAdapter.qptDual.W * 1e3 * ((sect.H_st + sect.H_fin) / 2);
            }
            else
            {
                double D = (sect.D_st + sect.D_fin) / 2;
                double d = sect.D_st - 2 * sect.H_st;
                V += 0.25 * Math.PI * sect.L_sect * (D * D - d * d);
            }
        }

        return V / (_qdAdapter.rectanDual.Q_f * 1e3);
    }

    //////////////// RECALC PARAMS ON CONTROL PANEL //////////////// 
    void RecalcShnekSpeed()
    {
        if (_shnekSpeed == null) return;

        if (_shnekSpeedTarget != null) _shnekSpeedTarget.text = _shnekSpeed.text;

        RecalcVoronkaSpeed();
        RecalcKnifeSpeed();
    }

    void RecalcVoronkaSpeed()
    {
        if (_shnekSpeed == null || _voronkaSpeed == null) return;

        double N = ParseDouble(_shnekSpeed, 0);
        double fr = ParseDouble(_voronkaFr, 0);
        _voronkaSpeed.text = string.Format("{0:f}", (1 + fr / 100) * N);
        if (_voronkaSpeedTarget != null) _voronkaSpeedTarget.text = _voronkaSpeed.text;
    }

    void RecalcVoronkaFr()
    {
        if (_shnekSpeed == null || _voronkaFr == null) return;

        double N = ParseDouble(_shnekSpeed, 0);
        double Nh = ParseDouble(_voronkaSpeed, 0);
        _voronkaFr.text = string.Format("{0:f}", (Nh / N - 1) * 100);
    }

    void RecalcKnifeSpeed()
    {
        if (_shnekSpeed == null || _knifeSpeed == null) return;

        double N = ParseDouble(_shnekSpeed, 0);
        double fr = ParseDouble(_knifeFr, 0);
        _knifeSpeed.text = string.Format("{0:f}", (1 + fr / 100) * N);
        if (_knifeSpeedTarget != null) _knifeSpeedTarget.text = _knifeSpeed.text;
    }

    void RecalcKnifeFr()
    {
        if (_shnekSpeed == null || _knifeFr == null) return;

        double N = ParseDouble(_shnekSpeed, 0);
        double Nh = ParseDouble(_knifeSpeed, 0);
        _knifeFr.text = string.Format("{0:f}", (Nh / N - 1) * 100);
    }

    void SetTempTarget1()
    {
        if (_temp1 == null) return;

        if (_tempTarget1 != null) _tempTarget1.text = _temp1.text;
        if (_tempDopLabel11 != null) _tempDopLabel11.text = _temp1.text;
        if (_tempDopLabel12 != null) _tempDopLabel12.text = _temp1.text;
        if (_measTemp1 != null) _measTemp1.SetValue(_temp1.text);
    }

    void SetTempTarget2()
    {
        if (_temp2 == null) return;

        if (_tempTarget2 != null) _tempTarget2.text = _temp2.text;
        if (_tempDopLabel21 != null) _tempDopLabel21.text = _temp2.text;
        if (_tempDopLabel22 != null) _tempDopLabel22.text = _temp2.text;
        if (_measTemp2 != null) _measTemp2.SetValue(_temp2.text);
    }

    //void SetTempTarget3()
    //{
    //    if (_temp3 == null) return;

    //    if (_tempTarget3 != null) _tempTarget3.text = _temp3.text;
    //    if (_tempDopLabel31 != null) _tempDopLabel31.text = _temp3.text;
    //    if (_tempDopLabel32 != null) _tempDopLabel32.text = _temp3.text;
    //    if (_measTemp3 != null) _measTemp3.SetValue(_temp3.text);
    //}
}
