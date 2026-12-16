using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Одна строка таблицы E/R: интервал t_eq_int (с) и значение E_R_int (К).</summary>
[Serializable]
public class ERIntervalItem
{
    public double t_eq_int;
    public double e_r_int;

    public ERIntervalItem() { }

    public ERIntervalItem(double t, double er)
    {
        t_eq_int = t;
        e_r_int = er;
    }
}

/// <summary>Значение таблицы E/R, которое хранится в Dictionary&lt;string, object&gt; и в optVals DropdownDatas.</summary>
[Serializable]
public class ERTableData
{
    public List<ERIntervalItem> items = new List<ERIntervalItem>();

    public static ERTableData CreateDefault()
    {
        var data = new ERTableData();
        data.items.Add(new ERIntervalItem(40, 9000));
        data.items.Add(new ERIntervalItem(540, 11000));
        return data;
    }

    public ERTableData Clone()
    {
        var copy = new ERTableData();
        if (items != null)
        {
            foreach (var item in items)
            {
                if (item != null)
                    copy.items.Add(new ERIntervalItem(item.t_eq_int, item.e_r_int));
            }
        }
        return copy;
    }

    /// <summary>Преобразует значение из UI/БД в ERTableData (копию).</summary>
    public static ERTableData FromObject(object value)
    {
        if (value == null) return null;
        if (value is ERTableData data) return data.Clone();
        if (value is ERIntervalItem single)
            return new ERTableData { items = new List<ERIntervalItem> { new ERIntervalItem(single.t_eq_int, single.e_r_int) } };
        if (value is IEnumerable enumerable && !(value is string))
        {
            var result = new ERTableData();
            foreach (var entry in enumerable)
            {
                if (entry is ERIntervalItem item)
                {
                    result.items.Add(new ERIntervalItem(item.t_eq_int, item.e_r_int));
                }
                else if (entry is double[] arr && arr.Length >= 2)
                {
                    result.items.Add(new ERIntervalItem(arr[0], arr[1]));
                }
            }
            return result.items.Count > 0 ? result : null;
        }
        return null;
    }

    public static ERTableData FromArrays(int nInter, double[] tEq, double[] eR)
    {
        var data = new ERTableData();
        if (tEq != null && eR != null)
        {
            int max = Math.Min(nInter, Math.Min(tEq.Length - 1, eR.Length - 1));
            for (int k = 1; k <= max; k++)
                data.items.Add(new ERIntervalItem(tEq[k], eR[k]));
        }
        return data.items.Count > 0 ? data : CreateDefault();
    }

    public bool ContentEquals(ERTableData other)
    {
        if (other == null) return false;
        int count = items != null ? items.Count : 0;
        int otherCount = other.items != null ? other.items.Count : 0;
        if (count != otherCount) return false;

        for (int i = 0; i < count; i++)
        {
            ERIntervalItem a = items[i];
            ERIntervalItem b = other.items[i];
            if (a == null || b == null)
            {
                if (a != b) return false;
                continue;
            }
            if (Math.Abs(a.t_eq_int - b.t_eq_int) > 1e-9) return false;
            if (Math.Abs(a.e_r_int - b.e_r_int) > 1e-9 * Math.Max(1d, Math.Abs(a.e_r_int))) return false;
        }
        return true;
    }
}

/// <summary>
/// Редактируемая таблица E/R внутри групп Pol / PolDual.
/// Val читается/пишется как ERTableData, поэтому штатные DropdownDatas/CollectData
/// подхватывают её по ключу name == "ERIntervals".
/// </summary>
public class ERTableValue : Value
{
    private const float RowHeight = 44f;
    private const float HeaderHeight = 40f;
    private const float FooterHeight = 44f;

    [SerializeField] private string title = "Таблица E/R";
    [SerializeField] private string tColumn = "t_eq_int, с";
    [SerializeField] private string erColumn = "E_R_int, К";
    [SerializeField] private string addLabel = "+ Добавить интервал";
    [SerializeField] private string removeLabel = "Удалить";

    private class RowWidgets
    {
        public GameObject root;
        public TMP_InputField tInput;
        public TMP_InputField erInput;
    }

    private bool built;
    private bool hasData;
    private TMP_FontAsset font;
    private readonly List<RowWidgets> rows = new List<RowWidgets>();
    private Button addButton;

    private void Awake()
    {
        EnsureInit();
        if (!hasData)
        {
            SetDataInternal(ERTableData.CreateDefault());
        }
    }

    private void EnsureInit()
    {
        if (built) return;
        built = true;

        font = FindTemplateFont();

        RectTransform rt = (RectTransform)transform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = Vector2.zero;

        CreateText("Title", title, 0f, 0f, 260f, 36f, 22f, FontStyles.Bold);
        CreateText("THeader", tColumn, 260f, 0f, 240f, 36f, 20f, FontStyles.Normal);
        CreateText("ERHeader", erColumn, 520f, 0f, 240f, 36f, 20f, FontStyles.Normal);

        addButton = CreateButton("AddButton", addLabel, 260f, 0f, 220f, 36f, 18f);
        addButton.onClick.AddListener(OnAddClicked);
    }

    private TMP_FontAsset FindTemplateFont()
    {
        Transform parent = transform.parent;
        if (parent != null)
        {
            foreach (var text in parent.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text != null && text.transform.IsChildOf(transform)) continue;
                if (text != null && text.font != null) return text.font;
            }
        }
        return TMP_Settings.defaultFontAsset;
    }

    private TextMeshProUGUI CreateText(string name, string text, float x, float y, float w, float h,
                                       float fontSize, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(transform, false);
        RectTransform rt = (RectTransform)go.transform;
        TopLeft(rt, x, y, w, h);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = Color.black;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.raycastTarget = false;
        tmp.richText = false;
        return tmp;
    }

    private TMP_InputField CreateInput(string name, float x, float y, float w, float h, string value)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
        root.transform.SetParent(transform, false);
        RectTransform rt = (RectTransform)root.transform;
        TopLeft(rt, x, y, w, h);

        var bg = root.GetComponent<Image>();
        bg.color = new Color(1f, 1f, 1f, 0.92f);

        var input = root.GetComponent<TMP_InputField>();
        input.targetGraphic = bg;

        RectTransform textArea = CreateRect("Text Area", root.transform);
        Stretch(textArea, 6f, 4f, 6f, 4f);
        textArea.gameObject.AddComponent<RectMask2D>();

        RectTransform textRect = CreateRect("Text", textArea);
        Stretch(textRect);
        var text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = 20f;
        text.color = Color.black;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;
        text.enableWordWrapping = false;

        RectTransform placeholderRect = CreateRect("Placeholder", textArea);
        Stretch(placeholderRect);
        var placeholder = placeholderRect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) placeholder.font = font;
        placeholder.text = "0";
        placeholder.fontSize = 20f;
        placeholder.fontStyle = FontStyles.Italic;
        placeholder.color = new Color(0.45f, 0.45f, 0.45f, 1f);
        placeholder.alignment = TextAlignmentOptions.MidlineLeft;
        placeholder.raycastTarget = false;
        placeholder.enableWordWrapping = false;

        input.textViewport = textArea;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.pointSize = 20f;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.contentType = TMP_InputField.ContentType.Standard;
        input.text = value;
        input.ForceLabelUpdate();
        return input;
    }

    private Button CreateButton(string name, string label, float x, float y, float w, float h, float fontSize)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(transform, false);
        RectTransform rt = (RectTransform)go.transform;
        TopLeft(rt, x, y, w, h);

        var image = go.GetComponent<Image>();
        image.color = new Color(0.82f, 0.82f, 0.82f, 1f);
        var button = go.GetComponent<Button>();
        button.targetGraphic = image;

        var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);
        RectTransform textRt = (RectTransform)textGo.transform;
        Stretch(textRt, 4f, 2f, 4f, 2f);
        var tmp = textGo.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = label;
        tmp.fontSize = fontSize;
        tmp.color = Color.black;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        tmp.richText = false;
        return button;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        rt.anchoredPosition = Vector2.zero;
    }

    private static void TopLeft(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    public override object Val
    {
        get
        {
            EnsureInit();
            return SanitizeData(ReadData(), true);
        }
        set
        {
            EnsureInit();
            SetDataInternal(SanitizeData(ERTableData.FromObject(value) ?? ERTableData.CreateDefault(), true));
        }
    }

    public override object DefaultVal
    {
        get
        {
            return ERTableData.CreateDefault();
        }
    }

    private ERTableData ReadData()
    {
        var data = new ERTableData();
        foreach (var row in rows)
        {
            if (row == null) continue;
            data.items.Add(new ERIntervalItem(
                ParseDouble(row.tInput != null ? row.tInput.text : string.Empty),
                ParseDouble(row.erInput != null ? row.erInput.text : string.Empty)));
        }
        return data;
    }

    private static double ParseDouble(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return double.NaN;
        if (double.TryParse(text.Trim(), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out double v))
            return v;
        if (double.TryParse(text.Trim(), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out v))
            return v;
        return double.NaN;
    }

    // Проверка и нормализация таблицы: минимум одна строка; t_eq_int >= 0,
    // E_R_int > 0, конечные числа; строки сортируются по t_eq_int,
    // дубликаты t_eq_int схлопываются (остаётся последнее значение).
    private static ERTableData SanitizeData(ERTableData data, bool warn)
    {
        if (data == null || data.items == null || data.items.Count == 0)
            return ERTableData.CreateDefault();

        bool changed = false;
        var cleaned = new List<ERIntervalItem>();
        foreach (ERIntervalItem item in data.items)
        {
            if (item == null) { changed = true; continue; }
            double t = item.t_eq_int;
            double er = item.e_r_int;
            if (double.IsNaN(t) || double.IsInfinity(t) || t < 0d) { t = 0d; changed = true; }
            if (double.IsNaN(er) || double.IsInfinity(er) || er <= 0d) { er = 1d; changed = true; }
            cleaned.Add(new ERIntervalItem(t, er));
        }
        if (cleaned.Count == 0)
            return ERTableData.CreateDefault();

        cleaned.Sort((a, b) => a.t_eq_int.CompareTo(b.t_eq_int));
        var unique = new List<ERIntervalItem>();
        foreach (ERIntervalItem item in cleaned)
        {
            if (unique.Count > 0 &&
                Math.Abs(unique[unique.Count - 1].t_eq_int - item.t_eq_int) <= 1e-12)
            {
                unique[unique.Count - 1] = item;
                changed = true;
            }
            else
            {
                unique.Add(item);
            }
        }

        if (!changed)
        {
            if (data.items.Count != unique.Count) changed = true;
            else
            {
                for (int i = 0; i < unique.Count; i++)
                {
                    if (data.items[i] == null ||
                        data.items[i].t_eq_int != unique[i].t_eq_int ||
                        data.items[i].e_r_int != unique[i].e_r_int)
                    {
                        changed = true;
                        break;
                    }
                }
            }
        }

        if (changed && warn)
            Debug.LogWarning("[ERTableValue] Таблица E/R нормализована: проверены конечность значений, t_eq_int >= 0, E_R_int > 0, сортировка по t_eq_int и уникальность интервалов.");

        var result = new ERTableData();
        result.items = unique;
        return result;
    }

    private static string FormatDouble(double value)
    {
        return value.ToString(CultureInfo.CurrentCulture);
    }

    private void SetDataInternal(ERTableData data)
    {
        data = SanitizeData(data, false);
        hasData = true;
        ClearRows();

        for (int i = 0; i < data.items.Count; i++)
        {
            ERIntervalItem item = data.items[i];
            double t = item != null ? item.t_eq_int : 0d;
            double er = item != null ? item.e_r_int : 0d;
            AddRow(t, er);
        }

        UpdateLayoutHeight();
    }

    private void AddRow(double t, double er)
    {
        int index = rows.Count;
        float y = HeaderHeight + index * RowHeight;

        var row = new RowWidgets();
        var rowGo = new GameObject("ERRow_" + index, typeof(RectTransform));
        rowGo.transform.SetParent(transform, false);
        RectTransform rowRt = (RectTransform)rowGo.transform;
        TopLeft(rowRt, 0f, y, 0f, RowHeight - 4f);
        row.root = rowGo;

        row.tInput = CreateRowInput(rowGo.transform, "TInput", 260f, 0f, 240f, 36f, FormatDouble(t));
        row.erInput = CreateRowInput(rowGo.transform, "ERInput", 520f, 0f, 240f, 36f, FormatDouble(er));
        Button remove = CreateRowButton(rowGo.transform, "RemoveButton", removeLabel, 780f, 0f, 100f, 36f, 16f);
        int capturedIndex = index;
        remove.onClick.AddListener(() => OnRemoveClicked(capturedIndex));

        rows.Add(row);
    }

    private TMP_InputField CreateRowInput(Transform parent, string name, float x, float y, float w, float h, string value)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
        root.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)root.transform;
        TopLeft(rt, x, y, w, h);

        var bg = root.GetComponent<Image>();
        bg.color = new Color(1f, 1f, 1f, 0.92f);

        var input = root.GetComponent<TMP_InputField>();
        input.targetGraphic = bg;

        RectTransform textArea = CreateRect("Text Area", root.transform);
        Stretch(textArea, 6f, 4f, 6f, 4f);
        textArea.gameObject.AddComponent<RectMask2D>();

        RectTransform textRect = CreateRect("Text", textArea);
        Stretch(textRect);
        var text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = 20f;
        text.color = Color.black;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;
        text.enableWordWrapping = false;

        RectTransform placeholderRect = CreateRect("Placeholder", textArea);
        Stretch(placeholderRect);
        var placeholder = placeholderRect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) placeholder.font = font;
        placeholder.text = "0";
        placeholder.fontSize = 20f;
        placeholder.fontStyle = FontStyles.Italic;
        placeholder.color = new Color(0.45f, 0.45f, 0.45f, 1f);
        placeholder.alignment = TextAlignmentOptions.MidlineLeft;
        placeholder.raycastTarget = false;
        placeholder.enableWordWrapping = false;

        input.textViewport = textArea;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.pointSize = 20f;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.contentType = TMP_InputField.ContentType.Standard;
        input.text = value;
        input.ForceLabelUpdate();
        return input;
    }

    private Button CreateRowButton(Transform parent, string name, string label, float x, float y, float w, float h, float fontSize)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        TopLeft(rt, x, y, w, h);

        var image = go.GetComponent<Image>();
        image.color = new Color(0.82f, 0.82f, 0.82f, 1f);
        var button = go.GetComponent<Button>();
        button.targetGraphic = image;

        var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);
        RectTransform textRt = (RectTransform)textGo.transform;
        Stretch(textRt, 4f, 2f, 4f, 2f);
        var tmp = textGo.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = label;
        tmp.fontSize = fontSize;
        tmp.color = Color.black;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        tmp.richText = false;
        return button;
    }

    private void ClearRows()
    {
        foreach (var row in rows)
        {
            if (row != null && row.root != null)
            {
                row.root.SetActive(false);
                Destroy(row.root);
            }
        }
        rows.Clear();
    }

    private void OnAddClicked()
    {
        ERTableData data = SanitizeData(ReadData(), true);
        ERIntervalItem last = data.items.Count > 0 ? data.items[data.items.Count - 1] : null;
        double t = last != null ? last.t_eq_int + 1d : 0d;
        double er = last != null ? last.e_r_int : 1d;
        data.items.Add(new ERIntervalItem(t, er));
        SetDataInternal(data);
    }

    private void OnRemoveClicked(int index)
    {
        if (rows.Count <= 1) return;
        ERTableData data = ReadData();
        if (index < 0 || index >= data.items.Count) return;
        data.items.RemoveAt(index);
        SetDataInternal(data);
    }

    private void UpdateLayoutHeight()
    {
        float height = HeaderHeight + rows.Count * RowHeight + FooterHeight;
        RectTransform rt = (RectTransform)transform;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);

        if (addButton != null)
        {
            RectTransform addRt = (RectTransform)addButton.transform;
            TopLeft(addRt, 260f, HeaderHeight + rows.Count * RowHeight, 220f, 36f);
        }

        foreach (var row in rows)
        {
            if (row != null && row.root != null)
                row.root.SetActive(true);
        }

        // Пересчитываем layout от ближайшей группы вверх, чтобы ContentSizeFitter
        // на Pol/PolDual и скролл-контенте учёл новую высоту таблицы.
        var parents = GetComponentsInParent<LayoutGroup>(true);
        foreach (var group in parents)
        {
            if (group == null) continue;
            RectTransform grt = group.transform as RectTransform;
            if (grt != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(grt);
        }
    }
}
