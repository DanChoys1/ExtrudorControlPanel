using Assets.Scenes.Scripts.UI;
using Program;
using System.Collections.Generic;
using System.Linq;
using Types;
using TypesDual;
using UnityEngine;

public class CollectData : MonoBehaviour
{
    private List<ValuesGroup> valuesGroups;
    private List<ValuesGroupArray> valuesGroupArrays;

    private Dictionary<string, Dictionary<string, object>> datas = new();

    // Имена dual-массивов: используются для размеров вкладок по умолчанию.
    private static readonly string[] DualArrayNames =
    {
        "BarrelConfigurationDual",
        "ScrewConfigurationDual",
        "ScrewConfigurationDual_a",
        "DieConfigurationDual"
    };

    private void Start()
    {
        //SetInitData(new InitData());

        // Три зоны корпуса/секции червяков и головки — типовой случай
        // для двухшнекового экструдера (TabsManager позволяет менять число).
        valuesGroupArrays = new List<ValuesGroupArray>(GetComponentsInChildren<ValuesGroupArray>(true));
        foreach (var name in DualArrayNames)
        {
            var arr = GetValuesGroupArray(name);
            if (arr != null)
            {
                arr.SetSize(3);
            }
        }
    }

    public InitData GetInitData()
    {
        valuesGroups = new List<ValuesGroup>(GetComponentsInChildren<ValuesGroup>(true));
        valuesGroupArrays = new List<ValuesGroupArray>(GetComponentsInChildren<ValuesGroupArray>(true));

        InitData initData = new InitData(false);
        initData.model = GetModel();

        if (initData.model == ExtruderModel.Dual)
        {
            GetInitDataDual(initData);
        }
        else
        {
            GetInitDataSingle(initData);
        }

        InitValuesGroup(ref initData.train);

        return initData;
    }

    void GetInitDataSingle(InitData initData)
    {
        InitValuesGroupArray(ref initData.cyl, "BarrelConfiguration");
        InitValuesGroupArray(ref initData.sect, "ScrewConfiguration");
        InitValuesGroupArray(ref initData.S_K.S, "DieConfiguration");
        initData.S_K.Num_S = initData.S_K.S.Length;
        InitValuesGroup(ref initData.data);
        initData.vulcan = ReadERTableVulcan("Pol", initData.vulcan);
        initData.data.nS_1 = initData.sect.Count((Types.SECT sec) => sec.S_Type == 1);
        initData.data.nS_2 = initData.sect.Count((Types.SECT sec) => sec.S_Type == 2);
        initData.data.nS_korp = initData.cyl.Count();
        InitValuesGroup(ref initData.dop);
        InitValuesGroup(ref initData.fluxData);
    }

    void GetInitDataDual(InitData initData)
    {
        InitValuesGroupArray(ref initData.cylinderDual, "BarrelConfigurationDual");
        InitValuesGroupArray(ref initData.sectDual, "ScrewConfigurationDual");
        InitValuesGroupArray(ref initData.sect_aDual, "ScrewConfigurationDual_a");
        InitValuesGroupArray(ref initData.s_kDual.S, "DieConfigurationDual");
        initData.s_kDual.Num_S = initData.s_kDual.S.Length;
        for (int i = 0; i < initData.s_kDual.S.Length; ++i)
        {
            initData.s_kDual.S[i].Order = i + 1;
        }
        InitValuesGroup(ref initData.dataDual, "DATA_Dual");
        initData.vulcanDual = ReadERTableVulcanDual("PolDual", initData.vulcanDual);
        initData.dataDual.nS_1 = initData.sectDual.Count((TypesDual.SECT sec) => sec.S_Type == 1);
        initData.dataDual.nS_2 = initData.sectDual.Count((TypesDual.SECT sec) => sec.S_Type == 2);
        initData.dataDual.nS_1a = initData.sect_aDual.Count((TypesDual.SECT_a sec) => sec.S_Type == 1);
        initData.dataDual.nS_2a = initData.sect_aDual.Count((TypesDual.SECT_a sec) => sec.S_Type == 2);
        for (int i = 0; i < initData.sectDual.Length; ++i)
        {
            initData.sectDual[i].Order = i + 1;
            initData.sectDual[i].R_or_L = 1;
        }
        for (int i = 0; i < initData.sect_aDual.Length; ++i)
        {
            initData.sect_aDual[i].Order = i + 1;
            initData.sect_aDual[i].R_or_L = 1;
        }

        initData.dataDual.n_Graph = 1000;
        initData.dataDual.space = 10;

        initData.dataDual.nS_korp = initData.cylinderDual.Count();
        InitValuesGroup(ref initData.dop_dataDual, "DOP_DATADual");
        InitValuesGroup(ref initData.datDual, "FluxDataDual");

    }

    public void SetInitData(InitData initData)
    {
        List<ValuesGroupArray> arrays = new List<ValuesGroupArray>(GetComponentsInChildren<ValuesGroupArray>(true));
        AbjastValuesGroupArray(arrays, initData.cyl);
        AbjastValuesGroupArray(arrays, initData.sect);
        AbjastValuesGroupArray(arrays, initData.S_K.S);
        AbjastValuesGroupArray(arrays, initData.cylinderDual, "BarrelConfigurationDual");
        AbjastValuesGroupArray(arrays, initData.sectDual, "ScrewConfigurationDual");
        AbjastValuesGroupArray(arrays, initData.sect_aDual, "ScrewConfigurationDual_a");
        AbjastValuesGroupArray(arrays, initData.s_kDual.S, "DieConfigurationDual");

        valuesGroups = new List<ValuesGroup>(GetComponentsInChildren<ValuesGroup>(true));
        valuesGroupArrays = new List<ValuesGroupArray>(GetComponentsInChildren<ValuesGroupArray>(true));

        // Модель (initData.model) не устанавливается отдельно: она автоматически
        // определяется выбранной маркой экструдера, значение которой
        // восстанавливает сам SetValuesGroup для поля "Extruder" сценария.
        SetValuesGroupArrays(initData.cyl);
        SetValuesGroupArrays(initData.sect);
        SetValuesGroupArrays(initData.S_K.S);
        SetValuesGroup(initData.data);
        SetValuesGroup(initData.dop);
        SetValuesGroup(initData.fluxData);
        SetValuesGroup(initData.train);

        SetValuesGroupArrays(initData.cylinderDual, "BarrelConfigurationDual");
        SetValuesGroupArrays(initData.sectDual, "ScrewConfigurationDual");
        SetValuesGroupArrays(initData.sect_aDual, "ScrewConfigurationDual_a");
        SetValuesGroupArrays(initData.s_kDual.S, "DieConfigurationDual");
        SetValuesGroup(initData.dataDual, "DATA_Dual");
        SetValuesGroup(initData.dop_dataDual, "DOP_DATADual");
        SetValuesGroup(initData.datDual, "FluxDataDual");

        SetERTableVulcan("Pol", ERTableData.FromArrays(initData.vulcan.n_inter, initData.vulcan.t_eq_int, initData.vulcan.E_R_int));
        SetERTableVulcan("PolDual", ERTableData.FromArrays(initData.vulcanDual.n_inter, initData.vulcanDual.t_eq_int, initData.vulcanDual.E_R_int));
    }

    private ERTableValue FindERTable(string ownerName)
    {
        foreach (var table in GetComponentsInChildren<ERTableValue>(true))
        {
            if (table == null) continue;
            Transform parent = table.transform.parent;
            if (parent != null && parent.name == ownerName)
                return table;
        }
        return null;
    }

    private Types.VULCAN ReadERTableVulcan(string ownerName, Types.VULCAN fallback)
    {
        ERTableValue table = FindERTable(ownerName);
        ERTableData data = table != null ? ERTableData.FromObject(table.Val) : null;
        if (data == null || data.items == null || data.items.Count == 0)
            data = ERTableData.CreateDefault();

        var sorted = data.items.Where(i => i != null).OrderBy(i => i.t_eq_int).ToList();
        if (sorted.Count == 0) sorted = ERTableData.CreateDefault().items;

        int n = sorted.Count;
        fallback.n_inter = n;
        fallback.i_int = new int[n + 1];
        fallback.t_eq_int = new double[n + 1];
        fallback.E_R_int = new double[n + 1];
        fallback.i_int[0] = 0;
        fallback.t_eq_int[0] = 0;
        fallback.E_R_int[0] = 0;
        for (int k = 1; k <= n; k++)
        {
            fallback.i_int[k] = k;
            fallback.t_eq_int[k] = sorted[k - 1].t_eq_int;
            fallback.E_R_int[k] = sorted[k - 1].e_r_int;
        }
        return fallback;
    }

    private TypesDual.VULCAN ReadERTableVulcanDual(string ownerName, TypesDual.VULCAN fallback)
    {
        ERTableValue table = FindERTable(ownerName);
        ERTableData data = table != null ? ERTableData.FromObject(table.Val) : null;
        if (data == null || data.items == null || data.items.Count == 0)
            data = ERTableData.CreateDefault();

        var sorted = data.items.Where(i => i != null).OrderBy(i => i.t_eq_int).ToList();
        if (sorted.Count == 0) sorted = ERTableData.CreateDefault().items;

        int n = sorted.Count;
        fallback.n_inter = n;
        fallback.i_int = new int[n + 1];
        fallback.t_eq_int = new double[n + 1];
        fallback.E_R_int = new double[n + 1];
        fallback.i_int[0] = 0;
        fallback.t_eq_int[0] = 0;
        fallback.E_R_int[0] = 0;
        for (int k = 1; k <= n; k++)
        {
            fallback.i_int[k] = k;
            fallback.t_eq_int[k] = sorted[k - 1].t_eq_int;
            fallback.E_R_int[k] = sorted[k - 1].e_r_int;
        }
        return fallback;
    }

    private void SetERTableVulcan(string ownerName, ERTableData data)
    {
        ERTableValue table = FindERTable(ownerName);
        if (table != null)
            table.Val = data;
    }

    // Помощники для внешних систем (3D-панель): находят элементы формы даже
    // когда SetTaskCanvas скрыт после нажатия «Старт» (includeInactive).
    public ValuesGroupArray FindGroupArray(string name)
    {
        foreach (var arr in GetComponentsInChildren<ValuesGroupArray>(true))
        {
            if (arr != null && arr.name == name)
            {
                return arr;
            }
        }

        return null;
    }

    // DATA_Dual разбита на несколько групп с одинаковым именем (N_ лежит в
    // Block_Screw1), поэтому нужен перебор всех групп, а не первая встречная.
    public Value FindValueInGroups(string groupName, string fieldName)
    {
        foreach (var group in GetComponentsInChildren<ValuesGroup>(true))
        {
            if (group == null || group.name != groupName) continue;

            try
            {
                Dictionary<string, Value> vals = group.GetVals();
                if (vals.TryGetValue(fieldName, out Value value))
                {
                    return value;
                }
            }
            catch (System.ArgumentException)
            {
                // Дубликаты имён в группе — идём дальше.
            }
        }

        return null;
    }

    // Модель расчёта определяется строкой выбора модели "ExtruderModel" на форме.
    // Если строки нет, работает прежнее автоопределение по марке экструдера
    // (Extruder -> ExtruderType -> MathModel).
    Value GetValueByName(string valueName)
    {
        foreach (var v in GetComponentsInChildren<Value>(true))
        {
            if (v.name == valueName)
            {
                return v;
            }
        }

        return null;
    }

    Value GetExtruderValue()
    {
        return GetValueByName("Extruder");
    }

    public ExtruderModel GetModel()
    {
        Value modelValue = GetValueByName("ExtruderModel");
        if (modelValue != null)
        {
            // DropDownValue возвращает номер пункта с единицы: 1 — одношнековая,
            // 2 — двухшнековая.
            try
            {
                return System.Convert.ToInt32(modelValue.Val) >= 2
                    ? ExtruderModel.Dual
                    : ExtruderModel.Single;
            }
            catch (System.Exception e)
            {
                Debug.Log("Не удалось прочитать модель экструдера: " + e.Message);
            }
        }

        Value v = GetExtruderValue();
        if (v == null) return ExtruderModel.Single;

        string brand = v.Val?.ToString();
        if (string.IsNullOrEmpty(brand)) return ExtruderModel.Single;

        string modelName = DropdownDatas.DB.GetMathModelName(brand);
        return DatabaseCollectData.IsDualModel(modelName) ? ExtruderModel.Dual : ExtruderModel.Single;
    }

    void AbjastValuesGroupArray<T>(List<ValuesGroupArray> arrays, T[] vals)
    {
        var name = typeof(T).ToString();
        foreach (var arr in arrays)
        {
            if (arr.name == name)
            {
                arr.SetSize(vals.Length);
            }
        }
    }

    void AbjastValuesGroupArray<T>(List<ValuesGroupArray> arrays, T[] vals, string name)
    {
        foreach (var arr in arrays)
        {
            if (arr.name == name)
            {
                arr.SetSize(vals.Length);
            }
        }
    }

    List<ValuesGroup> GetValuesGroups(string name)
    {
        List<ValuesGroup> grs = new List<ValuesGroup>();
        if (valuesGroups == null) return grs;

        for (int i = 0; i < valuesGroups.Count; ++i)
        {
            if (valuesGroups[i] is ValuesGroup &&
                valuesGroups[i].name == name)
            {
                grs.Add(valuesGroups[i]);
            }
        }

        if (grs.Count == 0)
        {
            //Debug.Log($"�� ����� ��� ������ {name}");
        }

        return grs;
    }

    ValuesGroupArray GetValuesGroupArray(string name)
    {
        if (valuesGroupArrays == null) return null;

        for (int i = 0; i < valuesGroupArrays.Count; ++i)
        {
            if (valuesGroupArrays[i].name == name)
            {
                return valuesGroupArrays[i];
            }
        }

        return null;
    }

    public void InitValuesGroupArray<T>(ref T[] valuesGroup, string name)
    {
        ValuesGroupArray grArrs = GetValuesGroupArray(name);
        if (grArrs == null)
        {
            // Dual-группы отсутствуют в single-форме — это не ошибка.
            return;
        }

        List<ValuesGroup> grs = grArrs.GetGroups();
        if (grs.Count == 0)
        {
            //Debug.Log("�� ����� �� ������ ��� �������" + typeof(T).ToString());
            return;
        }

        valuesGroup = new T[grs.Count];
        for (int i = 0; i < grs.Count; ++i)
        {
            InitValuesGroupFromGroup(ref valuesGroup[i], grs.GetRange(i, 1));
        }
    }

    public void InitValuesGroup<T>(ref T valuesGroup)
    {
        List<ValuesGroup> grs = GetValuesGroups(typeof(T).ToString()[6..]);
        if (grs.Count == 0)
        {
            Debug.Log("�� ����� �� ������ ��� �������" + typeof(T).ToString());
            return;
        }

        InitValuesGroupFromGroup(ref valuesGroup, grs);
    }

    public void InitValuesGroup<T>(ref T valuesGroup, string name)
    {
        List<ValuesGroup> grs = GetValuesGroups(name);
        if (grs.Count == 0)
        {
            Debug.Log("�� ����� �� ������ ��� �������" + name);
            return;
        }

        InitValuesGroupFromGroup(ref valuesGroup, grs);
    }

    public void InitValuesGroupFromGroup<T>(ref T valuesGroup, List<ValuesGroup> grs)
    {
        var filds = typeof(T).GetFields();
        for (int i = 0; i < grs.Count; ++i)
        {
            var vals = grs[i].GetVals();
            foreach (var fild in filds)
            {
                if (fild.Name == "Order")
                {
                    object obj1 = valuesGroup;
                    fild.SetValue(obj1, i + 1);
                    valuesGroup = (T)obj1;
                }

                if (vals.ContainsKey(fild.Name))
                {
                    object obj = valuesGroup;
                    fild.SetValue(obj, vals[fild.Name].Val);
                    valuesGroup = (T)obj;
                }
            }
        }
    }

    public void SetValuesGroupArrays<T>(T[] valuesGroup)
    {
        ValuesGroupArray grArrs = GetValuesGroupArray(typeof(T).ToString());
        if (grArrs == null)
        {
            return;
        }

        List<ValuesGroup> grs = grArrs.GetGroups();
        if (grs.Count == 0)
        {
            //Debug.Log("�� ����� �� ������ ��� �������" + typeof(T).ToString());
            return;
        }

        for (int i = 0; i < grs.Count(); ++i)
        {
            SetValuesGroupFromGroup(valuesGroup[i], grs.GetRange(i, 1));
        }
    }

    public void SetValuesGroupArrays<T>(T[] valuesGroup, string name)
    {
        ValuesGroupArray grArrs = GetValuesGroupArray(name);
        if (grArrs == null)
        {
            // Dual-группы отсутствуют в single-форме — это не ошибка.
            return;
        }

        List<ValuesGroup> grs = grArrs.GetGroups();
        if (grs.Count == 0)
        {
            //Debug.Log("�� ����� �� ������ ��� �������" + name);
            return;
        }

        for (int i = 0; i < grs.Count(); ++i)
        {
            SetValuesGroupFromGroup(valuesGroup[i], grs.GetRange(i, 1));
        }
    }

    public void SetValuesGroup<T>(T valuesGroup)
    {
        List<ValuesGroup> grs = GetValuesGroups(typeof(T).ToString());
        if (grs.Count == 0)
        {
            //Debug.Log("�� ����� �� ������ ��� �������" + typeof(T).ToString());
            return;
        }

        SetValuesGroupFromGroup(valuesGroup, grs);
    }

    public void SetValuesGroup<T>(T valuesGroup, string name)
    {
        List<ValuesGroup> grs = GetValuesGroups(name);
        if (grs.Count == 0)
        {
            //Debug.Log("�� ����� �� ������ ��� �������" + name);
            return;
        }

        SetValuesGroupFromGroup(valuesGroup, grs);
    }

    public void SetCurrentValuesGroup<T>(T valuesGroup)
    {
        ValuesGroupArray grArrs = GetValuesGroupArray(typeof(T).ToString());
        if (grArrs == null)
        {
            return;
        }

        List<ValuesGroup> grs = grArrs.GetCurrentGroups();
        if (grs.Count == 0)
        {
            //Debug.Log("�� ����� �� ������ ��� �������" + typeof(T).ToString());
            return;
        }

        SetValuesGroupFromGroup(valuesGroup, grs);
    }

    public void SetValuesGroupFromGroup<T>(T valuesGroup, List<ValuesGroup> grs)
    {
        var filds = typeof(T).GetFields();
        for (int i = 0; i < grs.Count; ++i)
        {
            var vals = grs[i].GetVals();
            foreach (var fild in filds)
            {
                if (vals.ContainsKey(fild.Name))
                {
                    vals[fild.Name].Val = fild.GetValue(valuesGroup);
                }
            }
        }
    }
}
