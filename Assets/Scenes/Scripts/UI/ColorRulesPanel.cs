using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ExtruderColor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Редактор базы правил формирования цвета экструдата.
// Панель встраивается в сценарий инструктора (SetTaskCanvas) и позволяет
// задать эталонный цвет и опорные точки Id -> L*a*b* с допуском ΔE.
public class ColorRulesPanel : MonoBehaviour
{
    [SerializeField] private Transform content;
    [SerializeField] private TMP_Text fontTemplate;
    [SerializeField] private CollectData collectData;

    private ColorRuleSet _ruleSet;
    private readonly List<RuleRow> _rows = new List<RuleRow>();

    private TMP_InputField _refL;
    private TMP_InputField _refA;
    private TMP_InputField _refB;
    private Image _refSwatch;

    private Transform _rowsRoot;
    private TMP_Text _status;
    private Button _enabledButton;
    private TMP_Text _enabledButtonText;

    private string _scenarioName = string.Empty;
    private bool _dirty;
    private bool _built;
    private float _pollTimer;

    private static Sprite _whiteSprite;

    private static Sprite WhiteSprite
    {
        get
        {
            if (_whiteSprite == null)
            {
                Texture2D texture = Texture2D.whiteTexture;
                _whiteSprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f));
            }

            return _whiteSprite;
        }
    }

    private class RuleRow
    {
        public GameObject GameObject;
        public TMP_InputField Id;
        public TMP_InputField L;
        public TMP_InputField A;
        public TMP_InputField B;
        public TMP_InputField DeltaE;
        public Image Swatch;
    }

    private void Start()
    {
        if (content == null)
        {
            Debug.LogError("[ColorRulesPanel] Не задан контейнер content.");
            return;
        }

        if (collectData == null)
        {
            collectData = GetComponentInParent<CollectData>();
        }

        if (fontTemplate == null)
        {
            fontTemplate = GetComponentInChildren<TMP_Text>(true);
        }

        Build();
        StartCoroutine(InitializeNextFrame());
    }

    private IEnumerator InitializeNextFrame()
    {
        // Даём форме сценария завершить Start и заполнить выпадающий список.
        yield return null;
        Reload();
    }

    private void Update()
    {
        if (!_built) return;

        _pollTimer += Time.unscaledDeltaTime;
        if (_pollTimer < 0.5f) return;
        _pollTimer = 0f;

        string current = CurrentScenarioName();
        if (!string.Equals(current, _scenarioName, StringComparison.Ordinal) && !_dirty)
        {
            Reload();
        }
    }

    private void Build()
    {
        if (_built) return;
        _built = true;

        // Очищаем стандартную строку, которая лежит в GroupBox.prefab.
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Destroy(content.GetChild(i).gameObject);
        }

        ConfigureContent();

        CreateReferenceRow();
        CreateHeaderRow();

        _rowsRoot = CreateRowsRoot();

        CreateButtonsRow();
        CreateStatusRow();

        UpdateEnabledButton();
    }

    private void ConfigureContent()
    {
        var layout = content.GetComponent<VerticalLayoutGroup>();
        if (layout == null) layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.spacing = 5f;
        layout.padding = new RectOffset(6, 6, 6, 6);

        var fitter = content.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private void CreateReferenceRow()
    {
        GameObject row = CreateRowBase(content, 34f);

        CreateLabel(row.transform, "Эталон:", 70f, TextAlignmentOptions.Left);

        CreateLabel(row.transform, "L*", 28f, TextAlignmentOptions.Center);
        _refL = CreateInput(row.transform, "80", 65f);

        CreateLabel(row.transform, "a*", 28f, TextAlignmentOptions.Center);
        _refA = CreateInput(row.transform, "0", 65f);

        CreateLabel(row.transform, "b*", 28f, TextAlignmentOptions.Center);
        _refB = CreateInput(row.transform, "10", 65f);

        _refSwatch = CreateSwatch(row.transform);

        _refL.onValueChanged.AddListener(_ => RefreshReferenceSwatch());
        _refA.onValueChanged.AddListener(_ => RefreshReferenceSwatch());
        _refB.onValueChanged.AddListener(_ => RefreshReferenceSwatch());

        _refL.onEndEdit.AddListener(_ => MarkDirty());
        _refA.onEndEdit.AddListener(_ => MarkDirty());
        _refB.onEndEdit.AddListener(_ => MarkDirty());
    }

    private void CreateHeaderRow()
    {
        GameObject row = CreateRowBase(content, 28f);

        CreateLabel(row.transform, "Id", 62f, TextAlignmentOptions.Center);
        CreateLabel(row.transform, "L*", 65f, TextAlignmentOptions.Center);
        CreateLabel(row.transform, "a*", 65f, TextAlignmentOptions.Center);
        CreateLabel(row.transform, "b*", 65f, TextAlignmentOptions.Center);
        CreateLabel(row.transform, "ΔE доп.", 65f, TextAlignmentOptions.Center);
        CreateLabel(row.transform, "Цвет", 36f, TextAlignmentOptions.Center);
        CreateLabel(row.transform, "", 32f, TextAlignmentOptions.Center);
    }

    private Transform CreateRowsRoot()
    {
        var go = new GameObject("RuleRows", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(LayoutElement));
        go.transform.SetParent(content, false);

        var layout = go.GetComponent<VerticalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.spacing = 3f;

        var fitter = go.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var element = go.GetComponent<LayoutElement>();
        element.flexibleWidth = 1f;

        return go.transform;
    }

    private void CreateButtonsRow()
    {
        GameObject row = CreateRowBase(content, 36f);

        CreateButton(row.transform, "Добавить точку", 150f, AddRule);
        CreateButton(row.transform, "Сохранить", 110f, SaveRules);
        CreateButton(row.transform, "Отменить", 100f, Reload);

        _enabledButton = CreateButton(row.transform, "Цвет: вкл.", 120f, ToggleEnabled);
        _enabledButtonText = _enabledButton.GetComponentInChildren<TMP_Text>();
    }

    private void CreateStatusRow()
    {
        _status = CreateLabel(content, "", 0f, TextAlignmentOptions.Left);
        var element = _status.GetComponent<LayoutElement>();
        if (element == null) element = _status.gameObject.AddComponent<LayoutElement>();
        element.flexibleWidth = 1f;
        element.preferredHeight = 34f;
    }

    private void Reload()
    {
        _scenarioName = CurrentScenarioName();

        // Работаем с копией: несохранённые правки не должны менять
        // закэшированный набор, которым пользуется расчёт.
        _ruleSet = ColorRuleStorage.Get(_scenarioName).Clone();

        SetReferenceFields();
        RebuildRuleRows();
        UpdateEnabledButton();

        _dirty = false;
        SetStatus($"Правила для сценария «{_scenarioName}» загружены.", false);
    }

    private void SetReferenceFields()
    {
        if (_refL != null) _refL.SetTextWithoutNotify(FormatNumber(_ruleSet.ReferenceL));
        if (_refA != null) _refA.SetTextWithoutNotify(FormatNumber(_ruleSet.ReferenceA));
        if (_refB != null) _refB.SetTextWithoutNotify(FormatNumber(_ruleSet.ReferenceB));
        RefreshReferenceSwatch();
    }

    private void RebuildRuleRows()
    {
        if (_rowsRoot == null) return;

        for (int i = _rowsRoot.childCount - 1; i >= 0; i--)
        {
            GameObject child = _rowsRoot.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }

        _rows.Clear();

        var ordered = (_ruleSet.Rules ?? new List<ColorRule>())
            .Where(r => r != null)
            .OrderBy(r => r.Id)
            .ToList();

        foreach (ColorRule rule in ordered)
        {
            CreateRuleRow(rule);
        }
    }

    private void CreateRuleRow(ColorRule rule)
    {
        GameObject rowGo = CreateRowBase(_rowsRoot, 34f);

        var row = new RuleRow
        {
            GameObject = rowGo,
            Id = CreateInput(rowGo.transform, FormatNumber(rule.Id), 62f),
            L = CreateInput(rowGo.transform, FormatNumber(rule.L), 65f),
            A = CreateInput(rowGo.transform, FormatNumber(rule.A), 65f),
            B = CreateInput(rowGo.transform, FormatNumber(rule.B), 65f),
            DeltaE = CreateInput(rowGo.transform, FormatNumber(rule.DeltaEThreshold), 65f),
            Swatch = CreateSwatch(rowGo.transform)
        };

        CreateButton(rowGo.transform, "×", 32f, () => RemoveRow(row));

        row.Id.onValueChanged.AddListener(_ => UpdateRowSwatch(row));
        row.L.onValueChanged.AddListener(_ => UpdateRowSwatch(row));
        row.A.onValueChanged.AddListener(_ => UpdateRowSwatch(row));
        row.B.onValueChanged.AddListener(_ => UpdateRowSwatch(row));

        row.Id.onEndEdit.AddListener(_ => MarkDirty());
        row.L.onEndEdit.AddListener(_ => MarkDirty());
        row.A.onEndEdit.AddListener(_ => MarkDirty());
        row.B.onEndEdit.AddListener(_ => MarkDirty());
        row.DeltaE.onEndEdit.AddListener(_ => MarkDirty());

        _rows.Add(row);
        UpdateRowSwatch(row);
    }

    private void AddRule()
    {
        if (_ruleSet == null)
        {
            SetStatus("Правила ещё не загружены.", true);
            return;
        }

        // Сначала считываем уже показанные строки, иначе новая точка
        // потеряется при следующей синхронизации модели со списком.
        List<ColorRule> collected = new List<ColorRule>();
        if (_rows.Count > 0 && !TryCollectRules(out collected))
        {
            return;
        }

        ColorRule last = collected.Count > 0
            ? collected.OrderBy(r => r.Id).Last()
            : new ColorRule(0, 80, 0, 10, 5);

        var rule = new ColorRule(
            last.Id + 5.0,
            last.L,
            last.A,
            last.B,
            last.DeltaEThreshold);

        collected.Add(rule);
        _ruleSet.Rules = collected.OrderBy(r => r.Id).ToList();

        MarkDirty();
        RebuildRuleRows();
        SetStatus("Добавлена новая точка. Не забудьте сохранить.", false);
    }

    private void RemoveRow(RuleRow row)
    {
        if (row == null) return;

        _rows.Remove(row);
        if (row.GameObject != null)
        {
            row.GameObject.SetActive(false);
            Destroy(row.GameObject);
        }

        MarkDirty();
        SetStatus("Точка удалена. Не забудьте сохранить.", false);
    }

    private void ToggleEnabled()
    {
        if (_ruleSet == null) return;

        _ruleSet.Enabled = !_ruleSet.Enabled;
        UpdateEnabledButton();
        MarkDirty();
    }

    private void UpdateEnabledButton()
    {
        if (_enabledButtonText == null) return;
        _enabledButtonText.text = _ruleSet != null && _ruleSet.Enabled
            ? "Цвет: вкл."
            : "Цвет: выкл.";
    }

    private void SaveRules()
    {
        if (_ruleSet == null)
        {
            SetStatus("Правила ещё не загружены.", true);
            return;
        }

        if (!TryReadReference(out double refL, out double refA, out double refB))
        {
            SetStatus("Проверьте эталонный цвет: нужны числовые значения L*, a*, b*.", true);
            return;
        }

        if (!TryCollectRules(out List<ColorRule> rules))
        {
            return;
        }

        _ruleSet.ReferenceL = refL;
        _ruleSet.ReferenceA = refA;
        _ruleSet.ReferenceB = refB;
        _ruleSet.Rules = rules;

        if (!_ruleSet.Validate(out string error))
        {
            SetStatus(error, true);
            return;
        }

        _scenarioName = CurrentScenarioName();
        if (!ColorRuleStorage.Save(_scenarioName, _ruleSet))
        {
            SetStatus("Не удалось сохранить файл правил цвета.", true);
            return;
        }

        _dirty = false;
        SetStatus($"Сохранено для сценария «{_scenarioName}».", false);

        // Пересчитываем результаты, чтобы новые правила сразу появились
        // в панелях обучаемого и инструктора.
        Recalculates recalculates = FindObjectOfType<Recalculates>();
        if (recalculates != null)
        {
            recalculates.RefreshColorResults();
        }
    }

    private bool TryCollectRules(out List<ColorRule> rules)
    {
        rules = new List<ColorRule>();

        foreach (RuleRow row in _rows)
        {
            if (row == null) continue;

            if (!TryParse(row.Id.text, out double id) ||
                !TryParse(row.L.text, out double l) ||
                !TryParse(row.A.text, out double a) ||
                !TryParse(row.B.text, out double b) ||
                !TryParse(row.DeltaE.text, out double deltaE))
            {
                SetStatus("Проверьте числовые поля правил цвета.", true);
                return false;
            }

            rules.Add(new ColorRule(id, l, a, b, deltaE));
        }

        if (rules.Count == 0 && (_ruleSet == null || _ruleSet.Enabled))
        {
            SetStatus("Добавьте хотя бы одну точку правил цвета.", true);
            return false;
        }

        rules = rules.OrderBy(r => r.Id).ToList();
        return true;
    }

    private bool TryReadReference(out double l, out double a, out double b)
    {
        l = 0;
        a = 0;
        b = 0;

        return _refL != null && _refA != null && _refB != null &&
               TryParse(_refL.text, out l) &&
               TryParse(_refA.text, out a) &&
               TryParse(_refB.text, out b);
    }

    private void RefreshReferenceSwatch()
    {
        if (_refSwatch == null) return;
        if (TryReadReference(out double l, out double a, out double b))
        {
            _refSwatch.color = Colorimetry.LabToColor(new LabColor(l, a, b));
        }
        else
        {
            _refSwatch.color = Color.gray;
        }
    }

    private void UpdateRowSwatch(RuleRow row)
    {
        if (row == null || row.Swatch == null) return;

        if (TryParse(row.L.text, out double l) &&
            TryParse(row.A.text, out double a) &&
            TryParse(row.B.text, out double b))
        {
            row.Swatch.color = Colorimetry.LabToColor(new LabColor(l, a, b));
        }
        else
        {
            row.Swatch.color = Color.gray;
        }
    }

    private void MarkDirty()
    {
        _dirty = true;
        SetStatus("Есть несохранённые изменения.", false);
    }

    private void SetStatus(string message, bool isError)
    {
        if (_status == null) return;

        _status.text = message;
        _status.color = isError
            ? new Color(0.75f, 0.08f, 0.08f)
            : new Color(0.10f, 0.38f, 0.12f);
    }

    private string CurrentScenarioName()
    {
        string name = collectData != null ? collectData.GetScenarioName() : null;
        return string.IsNullOrWhiteSpace(name) ? ColorRuleStorage.DefaultScenario : name;
    }

    private GameObject CreateRowBase(Transform parent, float height)
    {
        var go = new GameObject("Row", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        go.transform.SetParent(parent, false);

        var image = go.GetComponent<Image>();
        image.sprite = WhiteSprite;
        image.type = Image.Type.Simple;
        image.color = new Color(1f, 1f, 1f, 0.05f);
        image.raycastTarget = false;

        var layout = go.GetComponent<HorizontalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.spacing = 4f;
        layout.padding = new RectOffset(4, 4, 2, 2);

        var element = go.GetComponent<LayoutElement>();
        element.minHeight = height;
        element.preferredHeight = height;

        return go;
    }

    private TMP_InputField CreateInput(Transform parent, string value, float width)
    {
        GameObject go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
        go.name = "Input";
        go.transform.SetParent(parent, false);

        var element = go.GetComponent<LayoutElement>();
        if (element == null) element = go.AddComponent<LayoutElement>();
        element.minWidth = width;
        element.preferredWidth = width;
        element.minHeight = 32f;
        element.preferredHeight = 32f;

        var image = go.GetComponent<Image>();
        if (image != null)
        {
            image.sprite = WhiteSprite;
            image.type = Image.Type.Simple;
            image.color = new Color(1f, 1f, 1f, 0.20f);
        }

        var input = go.GetComponent<TMP_InputField>();
        input.text = value;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.contentType = TMP_InputField.ContentType.Standard;

        ApplyFont(go, 20);
        return input;
    }

    private TMP_Text CreateLabel(Transform parent, string text, float width, TextAlignmentOptions alignment)
    {
        GameObject go = TMP_DefaultControls.CreateText(new TMP_DefaultControls.Resources());
        go.name = "Label_" + text;
        go.transform.SetParent(parent, false);

        var label = go.GetComponent<TMP_Text>();
        label.text = text;
        label.alignment = alignment;

        var element = go.GetComponent<LayoutElement>();
        if (element == null) element = go.AddComponent<LayoutElement>();
        if (width > 0f)
        {
            element.minWidth = width;
            element.preferredWidth = width;
        }
        element.minHeight = 28f;
        element.preferredHeight = 28f;

        ApplyFont(go, 20);
        return label;
    }

    private Button CreateButton(Transform parent, string text, float width, Action onClick)
    {
        GameObject go = TMP_DefaultControls.CreateButton(new TMP_DefaultControls.Resources());
        go.name = "Btn_" + text;
        go.transform.SetParent(parent, false);

        var element = go.GetComponent<LayoutElement>();
        if (element == null) element = go.AddComponent<LayoutElement>();
        element.minWidth = width;
        element.preferredWidth = width;
        element.minHeight = 32f;
        element.preferredHeight = 32f;

        var button = go.GetComponent<Button>();
        button.transition = Selectable.Transition.None;

        var image = go.GetComponent<Image>();
        if (image != null)
        {
            image.sprite = WhiteSprite;
            image.type = Image.Type.Simple;
            image.color = new Color(0.22f, 0.34f, 0.52f, 0.95f);
        }

        var label = go.GetComponentInChildren<TMP_Text>();
        if (label != null)
        {
            label.text = text;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
        }

        ApplyFont(go, 20);
        if (label != null) label.color = Color.white;

        button.onClick.AddListener(() => onClick?.Invoke());
        return button;
    }

    private Image CreateSwatch(Transform parent)
    {
        var go = new GameObject("Swatch", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        go.transform.SetParent(parent, false);

        var image = go.GetComponent<Image>();
        image.sprite = WhiteSprite;
        image.type = Image.Type.Simple;
        image.color = Color.gray;
        image.raycastTarget = false;

        var element = go.GetComponent<LayoutElement>();
        element.minWidth = 32f;
        element.preferredWidth = 32f;
        element.minHeight = 28f;
        element.preferredHeight = 28f;

        return image;
    }

    private void ApplyFont(GameObject go, int size)
    {
        TMP_FontAsset font = fontTemplate != null ? fontTemplate.font : null;
        Material material = fontTemplate != null ? fontTemplate.fontSharedMaterial : null;

        foreach (TMP_Text text in go.GetComponentsInChildren<TMP_Text>(true))
        {
            if (font != null) text.font = font;
            if (material != null) text.fontSharedMaterial = material;
            text.fontSize = size;
        }

        var input = go.GetComponent<TMP_InputField>();
        if (input != null)
        {
            if (font != null) input.fontAsset = font;
            if (input.textComponent != null)
            {
                input.textComponent.fontSize = size;
                input.textComponent.color = Color.black;
            }
            TMP_Text placeholder = input.placeholder as TMP_Text;
            if (placeholder != null)
            {
                placeholder.fontSize = size;
                placeholder.color = new Color(0f, 0f, 0f, 0.45f);
            }
        }
    }

    private static bool TryParse(string text, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;

        string normalized = text.Trim().Replace(',', '.');
        return double.TryParse(
            normalized,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out value);
    }

    private static string FormatNumber(double value)
    {
        return value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
