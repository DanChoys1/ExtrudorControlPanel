using System.Collections;
using UnityEngine;

// Показывает только ту 3D-модель экструдера, которая соответствует выбранной
// модели расчёта: старую ecp (одношнековая) или новую ExtruderControlPanel
// (двухшнековая). Переключение идёт по событию ExtruderModelSwitcher.ModelChanged.
//
// Кроме 3D-моделей:
//   * скрывает старое окно данных одношнековой модели (ControlPanelCanvas)
//     через CanvasGroup — без SetActive, чтобы не останавливать CurrTimeUpdate;
//   * ставит двухшнековую панель на место одношнековой по якорям
//     PanelAnchor (в prefab) и DualPanelTarget (в сцене).
//
// Компонент живёт на Trainable/Objects — родителе обеих моделей.
public class ExtruderModelVisibility : MonoBehaviour
{
    [SerializeField] private GameObject singleModel;
    [SerializeField] private GameObject dualModel;

    // Старый world-space HUD одношнековой модели.
    [SerializeField] private CanvasGroup singleUiGroup;

    // Куда ставить лицевую панель двухшнековой модели и её якорь в prefab.
    [SerializeField] private Transform dualPanelTarget;
    [SerializeField] private Transform dualPanelAnchor;

    [Header("Высота панели")]
    // Дополнительный подъём модели над DualPanelTarget, метры.
    // Итоговая высота центра лицевой панели = DualPanelTarget.position.y + это значение.
    // 0.542 поднимает верхний ряд ручек JUMO (y=1.36 в модели) на уровень глаз
    // при запуске (камера XR на y≈1.902).
    [SerializeField] private float panelHeightOffset = 0.542f;

    private ExtruderModelSwitcher switcher;

    private Vector3 dualOriginalPosition;
    private Quaternion dualOriginalRotation;
    private bool dualTransformSaved;

    private void Awake()
    {
        // transform.Find работает и для неактивных дочерних объектов.
        if (singleModel == null)
        {
            Transform t = transform.Find("ecp");
            if (t != null) singleModel = t.gameObject;
        }

        if (dualModel == null)
        {
            Transform t = transform.Find("ExtruderControlPanel");
            if (t != null) dualModel = t.gameObject;
        }

        if (dualPanelTarget == null)
        {
            Transform t = transform.Find("DualPanelTarget");
            if (t != null) dualPanelTarget = t;
        }

        if (dualModel != null)
        {
            dualOriginalPosition = dualModel.transform.position;
            dualOriginalRotation = dualModel.transform.rotation;
            dualTransformSaved = true;

            if (dualPanelAnchor == null)
            {
                dualPanelAnchor = dualModel.transform.Find("Cabinet/ControlPanel/PanelAnchor");
            }
        }

        if (singleUiGroup == null)
        {
            // GameObject.Find не находит выключенные объекты, но ControlPanelCanvas
            // всегда активен: скрываем его только через CanvasGroup.
            GameObject singleUi = GameObject.Find("Trainable/UI/ControlPanelCanvas");
            if (singleUi != null)
            {
                singleUiGroup = singleUi.GetComponent<CanvasGroup>();
                if (singleUiGroup == null) singleUiGroup = singleUi.AddComponent<CanvasGroup>();
            }
        }

        // На первом кадре не показываем обе модели: модель выберет Apply().
        if (singleModel != null) singleModel.SetActive(false);
        if (dualModel != null) dualModel.SetActive(false);
    }

    private void OnEnable()
    {
        switcher = FindObjectOfType<ExtruderModelSwitcher>(true);
        if (switcher != null)
        {
            switcher.ModelChanged += Apply;
        }
    }

    private IEnumerator Start()
    {
        // Даём ExtruderModelSwitcher.Start() выполнить первый Apply.
        yield return null;

        bool isDual = switcher != null
            ? switcher.IsDualModel
            : DropdownDatas.DB.IsDualSelected;

        Apply(isDual);
    }

    private void OnDisable()
    {
        if (switcher != null)
        {
            switcher.ModelChanged -= Apply;
        }
    }

    private void Apply(bool isDual)
    {
        // Модель ставим на место до включения, чтобы не было кадра на старой позиции.
        if (isDual)
        {
            PlaceDualPanel();
        }
        else
        {
            RestoreDualTransform();
        }

        SetSingleUiVisible(!isDual);

        if (singleModel != null) singleModel.SetActive(!isDual);
        if (dualModel != null) dualModel.SetActive(isDual);
    }

    // Окно данных одношнековой модели скрываем через CanvasGroup, а не SetActive:
    // внутри лежит CurrTimeUpdate, от которого зависят StartStopTrain и Recalculates.
    private void SetSingleUiVisible(bool visible)
    {
        if (singleUiGroup == null) return;

        singleUiGroup.alpha = visible ? 1f : 0f;
        singleUiGroup.blocksRaycasts = visible;
        singleUiGroup.interactable = visible;
    }

    // Совмещает PanelAnchor модели с DualPanelTarget сцены (позиция и поворот).
    // Масштаб не копируется: у ecp он 0.2, у новой модели 1.
    private void PlaceDualPanel()
    {
        if (dualModel == null || dualPanelAnchor == null || dualPanelTarget == null)
            return;

        // Подъём панели: цель + настраиваемая поправка по высоте.
        Vector3 targetPosition = dualPanelTarget.position + Vector3.up * panelHeightOffset;

        // Локальные координаты якоря относительно корня модели.
        Vector3 anchorLocal = dualModel.transform.InverseTransformPoint(dualPanelAnchor.position);
        Quaternion anchorLocalRotation =
            Quaternion.Inverse(dualModel.transform.rotation) * dualPanelAnchor.rotation;

        // Поворот корня так, чтобы ориентация якоря совпала с целью.
        Quaternion rootRotation = dualPanelTarget.rotation * Quaternion.Inverse(anchorLocalRotation);

        dualModel.transform.rotation = rootRotation;
        dualModel.transform.position = targetPosition - rootRotation * anchorLocal;
    }

    private void RestoreDualTransform()
    {
        if (dualModel == null || !dualTransformSaved) return;

        dualModel.transform.SetPositionAndRotation(dualOriginalPosition, dualOriginalRotation);
    }
}
