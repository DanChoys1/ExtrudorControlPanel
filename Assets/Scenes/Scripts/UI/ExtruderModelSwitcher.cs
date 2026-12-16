using Assets.Scenes.Scripts.UI;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Переключает форму между одношнековым и двухшнековым экструдером по строке
// «Тип экструдера» (вкладка «Экструдер», сразу под маркой экструдера).
//
// Панели не деактивируются: скрытая панель получает высоту 0 и CanvasGroup.alpha = 0,
// поэтому все компоненты остаются в Awake/Start и CollectData собирает значения
// обеих моделей (см. CollectData.GetInitData), а содержимое не рисуется.
public class ExtruderModelSwitcher : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown modelDropdown;
    [SerializeField] private TMP_Dropdown extruderDropdown;

    // Одношнековая форма: корпус / головка / шнек, полимер и блоки «Модели».
    [SerializeField] private List<GameObject> singlePanels = new List<GameObject>();

    // «Натуральные» высоты одиночных панелей (пишутся сборщиком префаба),
    // чтобы восстановление не зависело от текущего состояния сцены.
    [SerializeField] private List<float> singleHeights = new List<float>();

    // Двухшнековая форма: панель корпуса/шнеков/головки, полимер и блоки «Модели».
    [SerializeField] private List<GameObject> dualPanels = new List<GameObject>();
    [SerializeField] private List<float> dualHeights = new List<float>();

    private readonly Dictionary<GameObject, float> heights = new Dictionary<GameObject, float>();
    private readonly Dictionary<GameObject, bool> fitterEnabled = new Dictionary<GameObject, bool>();
    private readonly Dictionary<GameObject, CanvasGroup> groups = new Dictionary<GameObject, CanvasGroup>();
    private bool prepared;

    // Текущая выбранная модель (для переключения 3D-моделей в сцене).
    public bool IsDualModel { get; private set; }

    // Событие вызывается из Apply(): при старте, выборе модели и выборе марки
    // экструдера. Не статическое: слушатели подписываются на конкретный экземпляр.
    public event Action<bool> ModelChanged;

    private void Awake()
    {
        Prepare();

        if (modelDropdown != null)
        {
            modelDropdown.onValueChanged.AddListener(OnModelChanged);
        }

        if (extruderDropdown != null)
        {
            extruderDropdown.onValueChanged.AddListener(OnExtruderChanged);
        }
    }

    private void Start()
    {
        // Тип экструдера по умолчанию берётся из выбранной марки экструдера
        // (Extruder -> ExtruderType -> MathModel), иначе — из строки «Тип экструдера».
        int index = Mathf.Clamp(modelDropdown != null ? modelDropdown.value : 0, 0, 1);

        if (extruderDropdown != null && extruderDropdown.options.Count > 0)
        {
            string brand = extruderDropdown.options[Mathf.Clamp(extruderDropdown.value, 0, extruderDropdown.options.Count - 1)].text;
            try
            {
                string modelName = DropdownDatas.DB.GetMathModelName(brand);
                if (!string.IsNullOrEmpty(modelName))
                {
                    index = DatabaseCollectData.IsDualModel(modelName) ? 1 : 0;
                }
            }
            catch (System.Exception e)
            {
                Debug.Log("ExtruderModelSwitcher: не удалось определить модель: " + e.Message);
            }
        }

        if (modelDropdown != null)
        {
            modelDropdown.SetValueWithoutNotify(index);
        }

        Apply(index);
    }

    private void Prepare()
    {
        if (prepared) return;
        prepared = true;

        PreparePanels(singlePanels, singleHeights);
        PreparePanels(dualPanels, dualHeights);
    }

    private void PreparePanels(List<GameObject> panels, List<float> naturalHeights)
    {
        for (int i = 0; i < panels.Count; i++)
        {
            var panel = panels[i];
            if (panel == null) continue;

            var rt = panel.GetComponent<RectTransform>();
            var csf = panel.GetComponent<ContentSizeFitter>();
            // Если у панели есть ContentSizeFitter, при показе её нужно включать,
            // даже если в сохранённом (скрытом) состоянии он был выключен.
            fitterEnabled[panel] = csf != null;

            float current = rt != null ? rt.sizeDelta.y : 0f;
            float natural = (i < naturalHeights.Count && naturalHeights[i] > 1f) ? naturalHeights[i] : current;
            heights[panel] = natural;

            var cg = panel.GetComponent<CanvasGroup>();
            if (cg == null) cg = panel.AddComponent<CanvasGroup>();
            groups[panel] = cg;
        }
    }

    // Выбор модели вручную (0 — одношнековая, 1 — двухшнековая).
    public void OnModelChanged(int index)
    {
        Apply(index);
    }

    // При выборе марки экструдера модель подстраивается под её тип.
    public void OnExtruderChanged(int index)
    {
        if (extruderDropdown == null) return;

        var options = extruderDropdown.options;
        if (index < 0 || index >= options.Count) return;

        string brand = options[index].text;
        string modelName;
        try
        {
            modelName = DropdownDatas.DB.GetMathModelName(brand);
        }
        catch (System.Exception e)
        {
            Debug.Log("ExtruderModelSwitcher: не удалось определить модель: " + e.Message);
            return;
        }

        int want = DatabaseCollectData.IsDualModel(modelName) ? 1 : 0;
        if (modelDropdown != null && modelDropdown.value != want)
        {
            modelDropdown.SetValueWithoutNotify(want);
        }

        Apply(want);
    }

    private void Apply(int index)
    {
        Prepare();

        bool isDual = index != 0;

        // Сохранение/восстановление записей в БД выбирает ключи по этой модели.
        DropdownDatas.DB.IsDualSelected = isDual;

        SetPanelsVisible(singlePanels, !isDual);
        SetPanelsVisible(dualPanels, isDual);

        RebuildLayout();

        IsDualModel = isDual;
        ModelChanged?.Invoke(isDual);
    }

    private void SetPanelsVisible(List<GameObject> panels, bool visible)
    {
        for (int i = 0; i < panels.Count; i++)
        {
            SetVisible(panels[i], visible);
        }
    }

    private void SetVisible(GameObject panel, bool visible)
    {
        if (panel == null) return;

        var rt = panel.GetComponent<RectTransform>();
        var csf = panel.GetComponent<ContentSizeFitter>();

        CanvasGroup cg;
        if (!groups.TryGetValue(panel, out cg) || cg == null)
        {
            cg = panel.GetComponent<CanvasGroup>();
            if (cg == null) cg = panel.AddComponent<CanvasGroup>();
            groups[panel] = cg;
        }

        if (visible)
        {
            float height = 0f;
            bool hasHeight = heights.TryGetValue(panel, out height) && height > 1f;

            if (csf != null)
            {
                bool fitterWasEnabled;
                bool shouldEnable = !fitterEnabled.TryGetValue(panel, out fitterWasEnabled) || fitterWasEnabled || !hasHeight;
                csf.enabled = shouldEnable;
            }

            if (rt != null)
            {
                if (hasHeight)
                {
                    rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                }
                else
                {
                    // Сохранённой высоты нет (0/1) — не оставляем панель нулевой:
                    // включаем ContentSizeFitter и пересчитываем layout.
                    if (csf != null) csf.enabled = true;
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
                    float rebuilt = Mathf.Max(rt.rect.height, LayoutUtility.GetPreferredHeight(rt));
                    if (rebuilt > 1f)
                        rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rebuilt);
                }
            }

            if (rt != null && csf != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            }

            cg.alpha = 1f;
            cg.blocksRaycasts = true;
            cg.interactable = true;
        }
        else
        {
            if (csf != null)
            {
                csf.enabled = false;
            }

            if (rt != null)
            {
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 0f);
            }

            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
        }
    }

    private void RebuildLayout()
    {
        for (int i = 0; i < dualPanels.Count; i++)
        {
            RebuildParent(dualPanels[i]);
        }

        for (int i = 0; i < singlePanels.Count; i++)
        {
            RebuildParent(singlePanels[i]);
        }

        // После переключения single <-> dual пересчитываем все LayoutGroup
        // вверх по иерархии, чтобы высота формы учитывала новую видимую панель.
        foreach (var panel in dualPanels)
        {
            if (panel == null) continue;
            foreach (var group in panel.GetComponentsInParent<LayoutGroup>(true))
            {
                if (group != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)group.transform);
            }
        }
    }

    private static void RebuildParent(GameObject panel)
    {
        if (panel == null || panel.transform.parent == null) return;

        var groups = panel.transform.parent.GetComponentsInParent<VerticalLayoutGroup>();
        for (int i = 0; i < groups.Length; i++)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(groups[i].transform as RectTransform);
        }
    }
}
