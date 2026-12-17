using Extruder;
using Program;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using Types;
using UnityEngine;
using UnityEngine.UI;
using Database;
using Microsoft.EntityFrameworkCore;
using Vector = System.Numerics.Vector2;

// Выводит результаты расчёта сценария. Обе модели (Single/Dual) используют один
// и тот же набор элементов формы:
//   * текстовый блок G / Id / Fs / Dmix (обучаемый и инструктор; у Dual без Fs),
//   * тренды G, Id, Fs, Dmix (Fs и X только у Single),
//   * графики P(Z) и T(Z) — у Dual две серии (шнек 1 и шнек 2),
//   * рабочую точку «расход — давление» в головке,
//   * таблицу Z-P-T и журнал.
// Модель влияет только на источник данных (QPT+DIE или QPTDual+RectanDual)
// и на состав колонок таблиц, который задаётся в ApplyTableColumns.
// График степени заполнения канала (X) считается только в одношнековой модели,
// поэтому для Dual он скрывается.
// Имена полей _IdTrendGraph/_YTrendGraph сохранены для совместимости со сценой:
// _IdTrendGraph показывает Id (текущий MVUL), _YTrendGraph — Dmix.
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
    [SerializeField] private TMP_Text       _scenarioHeaderLabel;
    [SerializeField] private TMP_Text       _scenarioTargetsLabel;
    [SerializeField] private TMP_Text       _scenarioEquals;

    ////////// Вывод обучаемого //////////
    [SerializeField] private TMP_Text       _resText;
    [SerializeField] private TMP_Text       _resLabel;
    [SerializeField] private TMP_Text       _resTargetsLabel;
    [SerializeField] private TMP_Text       _resEquals;

    [SerializeField] private WindowGraph    _GTrendGraph;
    [SerializeField] private WindowGraph    _IdTrendGraph; // теперь тренд MVUL
    [SerializeField] private WindowGraph    _FsTrendGraph;
    [SerializeField] private WindowGraph    _YTrendGraph;  // теперь тренд SSDS

    [SerializeField] private WindowGraph    _XGraph;
    [SerializeField] private WindowGraph    _PGraph;
    [SerializeField] private WindowGraph    _TGraph;
    [SerializeField] private WindowGraph    _WorkDotGraph;
    [SerializeField] private TableManager   _XPTTabel;

    [SerializeField] private TableManager   _logTabel;

    ////////// Вывод инструктора //////////
    [SerializeField] private TMP_Text       _resTextInstructor;
    [SerializeField] private TMP_Text       _resLabelInstructor;
    [SerializeField] private TMP_Text       _instructorTargetsLabel;
    [SerializeField] private TMP_Text       _resEqualsInstructor;

    [SerializeField] private WindowGraph    _GTrendGraphInstructor;
    [SerializeField] private WindowGraph    _IdTrendGraphInstructor; // теперь тренд MVUL
    [SerializeField] private WindowGraph    _FsTrendGraphInstructor;
    [SerializeField] private WindowGraph    _YTrendGraphInstructor;  // теперь тренд SSDS

    [SerializeField] private WindowGraph    _XGraphInstructor;
    [SerializeField] private WindowGraph    _PGraphInstructor;
    [SerializeField] private WindowGraph    _TGraphInstructor;
    [SerializeField] private WindowGraph    _WorkDotGraphInstructor;

    [SerializeField] private TableManager   _logTabelInstructor;

    [SerializeField] private CollectData collectData;

    [SerializeField] private CreateDuplicates _createDuplicates;

    // Плёнка, для которой берутся правила цвета. Если поле не задано,
    // используется публичное FilmName (его может выставить StartStopTrain).
    [SerializeField] private TMP_Dropdown _filmDropdown;
    public string FilmName;

    // Результаты цвета. Поля необязательные: сцена может быть собрана
    // без цветовой панели, расчёт при этом продолжает работать.
    [SerializeField] private Image curColor;
    [SerializeField] private TMP_Text curColorDiff;
    [SerializeField] private Image curColorInstructor;
    [SerializeField] private TMP_Text curColorDiffInstructor;
    [SerializeField] private WindowGraph delEGraph;
    [SerializeField] private WindowGraph delEGraphInstructor;
    [SerializeField] private WindowGraph LGraph;
    [SerializeField] private WindowGraph aGraph;
    [SerializeField] private WindowGraph bGraph;
    [SerializeField] private WindowGraph LGraphInstructor;
    [SerializeField] private WindowGraph aGraphInstructor;
    [SerializeField] private WindowGraph bGraphInstructor;

    // Привязка цветовой панели из ColorResultsBinder.
    public void BindColorUi(bool instructor, Image color, TMP_Text diff,
                            WindowGraph de, WindowGraph l, WindowGraph a, WindowGraph b)
    {
        if (instructor)
        {
            curColorInstructor = color;
            curColorDiffInstructor = diff;
            delEGraphInstructor = de;
            LGraphInstructor = l;
            aGraphInstructor = a;
            bGraphInstructor = b;
        }
        else
        {
            curColor = color;
            curColorDiff = diff;
            delEGraph = de;
            LGraph = l;
            aGraph = a;
            bGraph = b;
        }
    }

    private QPT_DIE_Adapter _qdAdapter =  new QPT_DIE_Adapter();

    // Заголовки журнала: общие колонки и температура третьей зоны корпуса,
    // которая есть только у двухшнековой модели.
    private static readonly string[] LogBaseHeaders =
    {
        "Время", "N,об/мин", "Tb1,°C", "Tb2,°C"
    };
    private static readonly int[] LogBasePrecisions = { -1, 2, 2, 2 };

    // id/dId в журнале — Id/ΔId, y/dY — Dmix/ΔDmix.
    // У двухшнековой модели Fs не рассчитывается, поэтому колонок Fs/ΔFs там нет.
    private static readonly string[] LogTailHeadersSingle =
    {
        "G,кг/ч", "ΔG,%", "Id,%", "ΔId,%", "Fs", "ΔFs,%", "Dmix", "ΔDmix,%",
        "dE", "L", "a", "b"
    };
    private static readonly int[] LogTailPrecisionsSingle = { 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2 };

    private static readonly string[] LogTailHeadersDual =
    {
        "G,кг/ч", "ΔG,%", "Id,%", "ΔId,%", "Dmix", "ΔDmix,%",
        "dE", "L", "a", "b"
    };
    private static readonly int[] LogTailPrecisionsDual = { 2, 2, 2, 2, 2, 2, 2, 2, 2, 2 };

    private ExtruderModelSwitcher _modelSwitcher;

    void OnEnable()
    {
        if (_modelSwitcher != null)
        {
            _modelSwitcher.ModelChanged -= OnExtruderModelChanged;
        }

        _modelSwitcher = FindObjectOfType<ExtruderModelSwitcher>(true);
        if (_modelSwitcher != null)
        {
            _modelSwitcher.ModelChanged += OnExtruderModelChanged;
        }
    }

    void OnDisable()
    {
        if (_modelSwitcher != null)
        {
            _modelSwitcher.ModelChanged -= OnExtruderModelChanged;
        }
    }

    void Start()
    {
        _entrPanel.OnChangeVal += EntrPanelOnChangeVal;

        // Синхронизация на случай, если переключатель уже применил модель до Start().
        if (_modelSwitcher != null)
        {
            OnExtruderModelChanged(_modelSwitcher.IsDualModel);
        }
    }

    private void OnExtruderModelChanged(bool isDual)
    {
        UpdateModelDependentLabels(isDual);
        ApplyWidgetsForModel(isDual);
        ResetResultValues(isDual);
        if (_qdAdapter.initData != null)
        {
            UpdateScenarioValues(_qdAdapter.initData.train, isDual);
        }
        else
        {
            ResetScenarioValues(isDual);
        }
    }

    private void ResetResultValues(bool isDual)
    {
        ClearResText(_resText, false, !isDual);
        ClearResText(_resTextInstructor, false, !isDual);
    }

    private void ResetScenarioValues(bool isDual)
    {
        if (_scenarioLabel == null) return;
        _scenarioLabel.text = isDual
            ? $"{0f:f2}\n{0f:f2}\n{0f:f2}"
            : $"{0f:f2}\n{0f:f2}\n{0f:f2}\n{0f:f2}";
    }

    public void SetInitData()
    {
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

        Clear(!isDual);
        ApplyTableColumns(initData.model);
        ApplyWidgetsForModel(isDual);
        UpdateModelDependentLabels(isDual);
        UpdateScenarioValues(train, isDual);

        float maxE = GetMaxDelE();
        _operTime.SetTime(TimeSpan.FromMinutes(train.Time));

        // Тренды G / Id / Fs / Dmix (Fs только для одношнековой модели).
        SetYMaxLine(_GTrendGraph, train.G0);
        SetYMaxLine(_YTrendGraph, train.Is0);      // линия цели Dmix
        SetYMaxLine(_IdTrendGraph, train.Id_max);  // линия цели Id
        SetYMaxLine(_FsTrendGraph, train.Fs_max);

        SetYMaxLine(_GTrendGraphInstructor, train.G0);
        SetYMaxLine(_YTrendGraphInstructor, train.Is0);      // линия цели Dmix
        SetYMaxLine(_IdTrendGraphInstructor, train.Id_max);  // линия цели Id
        SetYMaxLine(_FsTrendGraphInstructor, train.Fs_max);

        SetYMaxLine(delEGraph, maxE);
        SetYMaxLine(delEGraphInstructor, maxE);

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

        logHeaders.AddRange(isDual ? LogTailHeadersDual : LogTailHeadersSingle);
        logPrecisions.AddRange(isDual ? LogTailPrecisionsDual : LogTailPrecisionsSingle);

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
        // Степень заполнения канала расплавом и Fs вычисляются только у Single.
        SetActive(_XGraph, !isDual);
        SetActive(_XGraphInstructor, !isDual);
        SetActive(_FsTrendGraph, !isDual);
        SetActive(_FsTrendGraphInstructor, !isDual);
    }

    private const string InstructorResultSingle = "G\nId\nFs\nDmix";
    private const string InstructorResultDual = "G\nId\nDmix";
    private const string StudentResultSingle = InstructorResultSingle;
    private const string StudentResultDual = InstructorResultDual;
    private const string EqualsSingle = "=\n=\n=\n=";
    private const string EqualsDual = "=\n=\n=";
    private const string ScenarioHeaderSingle = "G<sub>0</sub>\nId<sub>max</sub>\nFs<sub>max</sub>\nDmix<sub>0</sub>";
    private const string ScenarioHeaderDual = "G<sub>0</sub>\nId<sub>max</sub>\nDmix<sub>0</sub>";

    private static readonly string[] ScenarioTargetsSingle =
    {
        "- Производительность экструдера",
        "- Максимальный индекс термодеструкции экструдата",
        "- Максимальная доля твердой фазы в экструдате",
        "- Средняя степень смешения экструдата"
    };
    private static readonly string[] ResultTargetsSingle =
    {
        "- Производительность экструдера",
        "- Индекс термодеструкции экструдата",
        "- Доля твердой фазы в экструдате",
        "- Средняя степень смешения экструдата"
    };
    private static readonly string[] InstructorTargetsSingle =
    {
        "- Производительность.",
        "- Индекс термодеструкции экструдата.",
        "- Доля твердой фазы в экструдате.",
        "- Средняя степень смешения экструдата."
    };

    private static string BuildTargetsText(string[] singleLines, bool isDual)
    {
        if (!isDual) return string.Join("\n", singleLines);
        // У Dual строка про долю твердой фазы (Fs, индекс 2) скрывается;
        // исходный Single-текст восстанавливается при переключении обратно.
        if (singleLines.Length <= 2) return string.Join("\n", singleLines);
        var lines = new List<string>();
        for (int i = 0; i < singleLines.Length; i++)
        {
            if (i == 2) continue;
            lines.Add(singleLines[i]);
        }
        return string.Join("\n", lines);
    }

    // Детерминированное обновление подписей по явным ссылкам.
    private void UpdateModelDependentLabels(bool isDual)
    {
        string equals = isDual ? EqualsDual : EqualsSingle;
        if (_resLabel != null)
            _resLabel.text = isDual ? StudentResultDual : StudentResultSingle;
        if (_resLabelInstructor != null)
            _resLabelInstructor.text = isDual ? InstructorResultDual : InstructorResultSingle;
        if (_resEquals != null)
            _resEquals.text = equals;
        if (_resEqualsInstructor != null)
            _resEqualsInstructor.text = equals;
        if (_scenarioEquals != null)
            _scenarioEquals.text = equals;
        if (_scenarioHeaderLabel != null)
            _scenarioHeaderLabel.text = isDual ? ScenarioHeaderDual : ScenarioHeaderSingle;
        if (_scenarioTargetsLabel != null)
            _scenarioTargetsLabel.text = BuildTargetsText(ScenarioTargetsSingle, isDual);
        if (_resTargetsLabel != null)
            _resTargetsLabel.text = BuildTargetsText(ResultTargetsSingle, isDual);
        if (_instructorTargetsLabel != null)
            _instructorTargetsLabel.text = BuildTargetsText(InstructorTargetsSingle, isDual);
    }

    private void UpdateScenarioValues(Train train, bool isDual)
    {
        if (_scenarioLabel == null) return;
        if (isDual)
        {
            _scenarioLabel.text = $"{train.G0:f2}\n" +
                                  $"{train.Id_max:f2}\n" +
                                  $"{train.Is0:f2}";
        }
        else
        {
            _scenarioLabel.text = $"{train.G0:f2}\n" +
                                  $"{train.Id_max:f2}\n" +
                                  $"{train.Fs_max:f2}\n" +
                                  $"{train.Is0:f2}";
        }
    }

    private static void SetActive(Component component, bool active)
    {
        if (component == null) return;
        if (component.gameObject.activeSelf != active)
        {
            component.gameObject.SetActive(active);
        }
    }

    void Clear(bool includeFs)
    {
        ClearResText(_resText, false, includeFs);
        ClearResText(_resTextInstructor, false, includeFs);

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

        ClearGraph(delEGraph);
        ClearGraph(delEGraphInstructor);
        ClearGraph(LGraph);
        ClearGraph(aGraph);
        ClearGraph(bGraph);
        ClearGraph(LGraphInstructor);
        ClearGraph(aGraphInstructor);
        ClearGraph(bGraphInstructor);
    }

    private static void ClearResText(TMP_Text text, bool withDiff = false, bool withFs = true)
    {
        if (text == null) return;

        var lines = new List<string> { $"{0:f2}", $"{0:f2}" };
        if (withFs) lines.Add($"{0:f2}");
        lines.Add($"{0:f2}");
        if (withDiff) lines.Add($"{0:f2}");
        text.text = string.Join("\n", lines);
    }

    private static void ShowResText(TMP_Text text, float g, float id, float fs, float y,
                                    bool includeFs, float? diff = null)
    {
        if (text == null) return;

        var lines = new List<string> { $"{g:f2}", $"{id:f2}" };
        if (includeFs) lines.Add($"{fs:f2}");
        lines.Add($"{y:f2}");
        if (diff.HasValue) lines.Add($"{diff.Value:f2}");
        text.text = string.Join("\n", lines);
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

    // Защита от параллельных пересчётов: при быстром вращении ручки 3D-панели
    // Task.Run(() => _qdAdapter.initDual()) не должен запускаться несколько раз.
    // Пока идёт расчёт, запрос только взводит флаг и повторяется после завершения.
    private bool _recalculating;
    private bool _recalcQueued;

    async void RecalcOutDataAsync()
    {
        if (_recalculating)
        {
            _recalcQueued = true;
            return;
        }

        _recalculating = true;
        try
        {
            await RecalcOutDataAsyncCore();
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogError("[Recalculates] " + e);
        }
        finally
        {
            _recalculating = false;
            if (_recalcQueued)
            {
                _recalcQueued = false;
                RecalcOutData();
            }
        }
    }

    async Task RecalcOutDataAsyncCore()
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

        // id: текущий расчёт MVUL (индекс термодеструкции экструдата, %),
        // обозначение в интерфейсе — Id. Старый расчёт сохранён в Id()/IdDual().
        float id = isDual ? MvulDual() : Mvul();

        // train.Id_max — максимальный допустимый Id (%).
        float dId = Math.Max(id / (float)Math.Max(train.Id_max, 1e-5) * 100 - 100, 0);

        // Fs рассчитывается только для одношнековой модели; у Dual его нет.
        float fs = 0f;
        float dFs = 0f;
        if (!isDual)
        {
            fs = Fs();
            dFs = Math.Max(fs / (float)train.Fs_max * 100 - 100, 0);
        }

        // y: Dmix (средняя степень смешения).
        // Для Dual Dmix пока не считается — выводим 0 (решение заказчика).
        float y = isDual ? 0f : (float)_qdAdapter.qpt.SSDS;

        // Для Dual Dmix = 0, поэтому и отклонение 0 (а не -100).
        float dY = isDual ? 0f : y / (float)Math.Max(train.Is0, 1e-5) * 100 - 100;

        // Цвет/ΔE определяются по текущему Id (числовое значение MVUL).
        (Vector3 lab, Color color, float diff) = GetColorAndDiffFromBaseById(id);

        if (_createDuplicates != null)
        {
            _createDuplicates.setTransitionValue(id);
            _createDuplicates.setExtrudatColor(color, diff >= 0);
        }

        /// Показатели качества процесса: id = Id, y = Dmix; Fs только для Single.
        ShowResText(_resText, g, id, fs, y, !isDual);
        ShowResText(_resTextInstructor, g, id, fs, y, !isDual);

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

        /// Тренды G / MVUL / Fs / SSDS.
        /// Поля _IdTrendGraph и _YTrendGraph сохранены, но теперь это MVUL и SSDS.
        float minutes = (float)_operTime.GetMin();

        _GTrendGraph?.AddData(new Vector(minutes, g));
        _IdTrendGraph?.AddData(new Vector(minutes, id));
        _FsTrendGraph?.AddData(new Vector(minutes, fs));
        _YTrendGraph?.AddData(new Vector(minutes, y));

        _GTrendGraphInstructor?.AddData(new Vector(minutes, g));
        _IdTrendGraphInstructor?.AddData(new Vector(minutes, id));
        _FsTrendGraphInstructor?.AddData(new Vector(minutes, fs));
        _YTrendGraphInstructor?.AddData(new Vector(minutes, y));

        /// Цветовые характеристики
        UpdateColorUi(lab, color, diff, minutes);

        /// Журнал: id/dId — Id/ΔId, y/dY — Dmix/ΔDmix; у Dual без Fs/ΔFs.
        List<object> logRow = BuildLogRow(isDual, g, dG, id, dId, fs, dFs, y, dY, lab, diff);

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

    // Ввод с физической 3D-панели (VR): обороты червяка и температуры трёх зон
    // корпуса. T1/T2 проходят через поля HUD (их перезаписывает ApplyInputsDual),
    // T3 пишется прямо в данные расчёта: отдельного поля на HUD для третьей зоны нет.
    public void ApplyPhysicalPanelInputs(double n, double t1, double t2, double t3)
    {
        if (_qdAdapter.initData == null) return;

        InitData initData = _qdAdapter.initData;
        if (initData.model != ExtruderModel.Dual) return;

        if (_shnekSpeed != null) _shnekSpeed.text = n.ToString("f1");
        if (_temp1 != null) _temp1.text = t1.ToString("f1");
        if (_temp2 != null) _temp2.text = t2.ToString("f1");

        if (initData.cylinderDual != null && initData.cylinderDual.Length > 2)
        {
            initData.cylinderDual[2].T_W_k_ = t3;
        }

        RecalcShnekSpeed();
        SetTempTarget1();
        SetTempTarget2();
        RecalcOutData();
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

    // Строка журнала: у Dual три зоны корпуса и нет колонок Fs/ΔFs.
    List<object> BuildLogRow(bool isDual, float g, float dG,
                             float id, float dId, // id/dId — Id/ΔId
                             float fs, float dFs,
                             float y, float dY,   // y/dY — Dmix/ΔDmix
                             Vector3 lab, float diff)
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
        if (!isDual)
        {
            row.Add(fs);
            row.Add(dFs);
        }
        row.Add(y);
        row.Add(dY);
        row.Add(diff >= 0 ? diff : 0f);
        row.Add(lab.x);
        row.Add(lab.y);
        row.Add(lab.z);

        return row;
    }

    // Обновляет цветовой образец, текст и графики (если они есть в сцене).
    void UpdateColorUi(Vector3 lab, Color color, float diff, float minutes)
    {
        if (curColor != null)
        {
            curColor.color = diff >= 0 ? color : Color.gray;
        }

        if (curColorInstructor != null)
        {
            curColorInstructor.color = diff >= 0 ? color : Color.gray;
        }

        string colorText = diff >= 0
            ? $"dE = {diff:f2}\nL = {lab.x:f2}\na = {lab.y:f2}\nb = {lab.z:f2}"
            : "dE = —\nL = —\na = —\nb = —";

        if (curColorDiff != null)
        {
            curColorDiff.text = colorText;
        }

        if (curColorDiffInstructor != null)
        {
            curColorDiffInstructor.text = colorText;
        }

        if (diff < 0) return;

        delEGraph?.AddData(new Vector(minutes, diff));
        delEGraphInstructor?.AddData(new Vector(minutes, diff));

        LGraph?.AddData(new Vector(minutes, lab.x));
        LGraphInstructor?.AddData(new Vector(minutes, lab.x));

        aGraph?.AddData(new Vector(minutes, lab.y));
        aGraphInstructor?.AddData(new Vector(minutes, lab.y));

        bGraph?.AddData(new Vector(minutes, lab.z));
        bGraphInstructor?.AddData(new Vector(minutes, lab.z));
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

    // Имя плёнки: сначала селектор сценария, затем значение, выставленное извне.
    private string ResolveFilmName()
    {
        if (_filmDropdown == null)
        {
            _filmDropdown = FindFilmDropdown();
        }

        if (_filmDropdown != null)
        {
            string caption = _filmDropdown.captionText != null ? _filmDropdown.captionText.text : null;
            if (!string.IsNullOrWhiteSpace(caption)) return caption.Trim();
        }

        return string.IsNullOrWhiteSpace(FilmName) ? null : FilmName.Trim();
    }

    private static TMP_Dropdown FindFilmDropdown()
    {
        foreach (DropdownDatas dd in UnityEngine.Object.FindObjectsOfType<DropdownDatas>(true))
        {
            if (dd != null && dd.name == "Film") return dd.Dropdown;
        }

        return null;
    }

    private float GetMaxDelE()
    {
        string filmName = ResolveFilmName();
        if (filmName == null) return 0f;

        try
        {
            using var ctx = new ExtrusionContext();
            Film film = ctx.Films.AsNoTracking().FirstOrDefault(f => f.Type == filmName);
            return film == null ? 0f : (float)film.MaxDelE;
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogWarning($"[Recalculates] Не удалось прочитать MaxDelE для плёнки '{filmName}': {e.Message}");
            return 0f;
        }
    }

    // Возвращает Lab-координаты, RGB-цвет и ΔE относительно базового цвета.
    // Параметр id содержит текущий Id (числовое значение MVUL).
    // diff < 0 означает, что для текущего Id правило не найдено.
    private (Vector3 lab, Color color, float diff) GetColorAndDiffFromBaseById(float id)
    {
        string filmName = ResolveFilmName();
        if (filmName == null) return (Vector3.zero, Color.gray, -1f);

        try
        {
            using var ctx = new ExtrusionContext();
            List<ColorInterval> intervals = ctx.ColorIntervals
                .Include(ci => ci.Film)
                .Where(ci => ci.Film.Type == filmName)
                .AsNoTracking()
                .ToList();

            if (intervals.Count == 0) return (Vector3.zero, Color.gray, -1f);

            var normal = intervals
                .Where(i => !i.IsBaseColor)
                .OrderBy(i => i.MinDelE)
                .ThenBy(i => i.MaxDelE)
                .ToList();

            if (normal.Count == 0) return (Vector3.zero, Color.gray, -1f);

            ColorInterval current;
            if (id >= normal[normal.Count - 1].MaxDelE)
            {
                // Включая Id = 100 и Id > 100 — последний (сильно деструктированный) интервал.
                current = normal[normal.Count - 1];
            }
            else if (id < normal[0].MinDelE)
            {
                current = normal[0];
            }
            else
            {
                current = normal.FirstOrDefault(i => i.MinDelE <= id && id < i.MaxDelE)
                          ?? normal[normal.Count - 1];
            }

            ColorInterval baseInterval = intervals.FirstOrDefault(i => i.IsBaseColor)
                                         ?? normal[0];

            Vector3 lab = new Vector3(current.L, current.a, current.b);
            Vector3 baseLab = new Vector3(baseInterval.L, baseInterval.a, baseInterval.b);

            return (lab, ColorHelper.LabToRGB(lab), ColorHelper.GetLabColorsDiff(baseLab, lab));
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogWarning($"[Recalculates] Не удалось рассчитать цвет для плёнки '{filmName}': {e.Message}");
            return (Vector3.zero, Color.gray, -1f);
        }
    }

    private float G()
    {
        return (float)(_qdAdapter.die.RES_f.Q_fin * (_qdAdapter.qpt.DataRec.Ro_* 3600 * 1e-6));
    }
    
    // Текущий расчёт Id: доля использования индукционного периода
    // термодеструкции, % (внутреннее поле QPT.MVUL).
    // После финального пересчёта с фиксированным Q (isAloneQ = true)
    // в массиве остаётся один элемент — значение на рабочей точке.
    private float Mvul()
    {
        double[] mvul = _qdAdapter.qpt.MVUL;
        if (mvul == null || mvul.Length == 0) return 0f;

        double value = mvul[0];
        return (double.IsNaN(value) || double.IsInfinity(value)) ? 0f : (float)value;
    }

    // Старый расчёт Id. На UI больше не выводится; сохранён по требованию.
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

    // Старый расчёт Dmix. Сохранён; для Single сейчас возвращает qpt.SSDS.
    private float Dmix()
    {
        // Старый расчет
        //return (float)(_qdAdapter.qpt.Sav * t_av());

        // Перенесенный расчет из D:\Projects\ExtrudorControlPanel\ММ\TOPP\EXTRUDER QPT воскресенского
        return (float)_qdAdapter.qpt.SSDS;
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
    // G/MVUL берутся из рабочей точки; Id()/IdDual() оставлены как старый расчёт.
    // Формулы G перенесены по прямой физической аналогии:
    // RectanDual.Q_f — объёмный расход через головку (аналог die.RES_f.Q_fin),
    // QPTDual.T — температура расплава на выходе из шнеков (аналог qpt.T).
    private float GDual()
    {
        return (float)(_qdAdapter.rectanDual.Q_f * (_qdAdapter.qptDual.DataRec.Ro_ * 3600 * 1e-6));
    }

    // То же для двухшнековой модели: QPTDual хранит MVUL в Res.MVUL.
    // В QPTDual.Fin_Q нет защиты от t_in_eq = 0, поэтому NaN/Infinity отбрасываются.
    private float MvulDual()
    {
        double[] mvul = _qdAdapter.qptDual.Res.MVUL;
        if (mvul == null || mvul.Length == 0) return 0f;

        double value = mvul[0];
        return (double.IsNaN(value) || double.IsInfinity(value)) ? 0f : (float)value;
    }

    // Старый расчёт Id для Dual. На UI больше не выводится; сохранён.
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

    // TODO(dual): грубое приближение. Dmix в одношнековой модели использует Sav
    // (среднюю скорость сдвига в канале шнека), которую QPTDual не вычисляет и
    // не хранит. Здесь используется среднее время пребывания расплава в обоих
    // каналах шнеков как единственная доступная оценка интенсивности смешения.
    // Заменить точной формулой, когда появится аналог Sav для двухшнекового процесса.
    // Старый расчёт Dmix для Dual. Не вызывается; для Dual SSDS = 0.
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
