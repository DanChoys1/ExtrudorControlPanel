using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Связывает 3D-панель двухшнекового экструдера с формой сценария и расчётом.
//
// Прямой поток:
//   VrPanelKnob (ручки JUMO_1..3 и BlackKnob) -> форма:
//     BarrelConfigurationDual[i].T_W_k_  и  DATA_Dual.N_
//   Событие ValueCommitted приходит, когда пользователь закончил вращать ручку
//   (вынул наконечник контроллера), после чего с дебаунсом выполняется пересчёт.
//
// Обратный поток:
//   каждые syncInterval секунд ручки и стрелка тахометра подтягиваются из формы,
//   поэтому загрузка сценария и StopTrain отражаются на 3D-панели. Ручка, которую
//   сейчас вращают, не перетирается (VrPanelKnob.IsInteracting).
//
// Само вращение ручек (poke dial / мышь в редакторе) целиком внутри VrPanelKnob:
// контроллер только читает значение и пишет его в форму.
//
// Компонент живёт на корне prefab ExtruderControlPanel и сам находит ручки,
// стрелку, CollectData и Recalculates — сценовых ссылок ему не нужно.
public class DualPanelController : MonoBehaviour
{
    [SerializeField] private float syncInterval = 0.2f;
    [SerializeField] private float recalcDelay = 0.3f;

    private readonly VrPanelKnob[] tempKnobs = new VrPanelKnob[3];
    private VrPanelKnob speedKnob;
    private Transform tachoNeedle;

    private CollectData collectData;
    private Recalculates recalculates;
    private readonly Value[] tempValues = new Value[3];
    private Value speedValue;

    private Coroutine recalcRoutine;
    private Coroutine initRoutine;
    private float nextSyncTime;
    private bool ready;

    // Угол стрелки тахометра хранится отдельно: localEulerAngles лежит в 0..360
    // и не годится для сглаживания через LerpAngle.
    private float needleAngle;
    private bool needleInitialized;

    private void OnEnable()
    {
        ResolveReferences();
        // Подписываемся сразу и идемпотентно: см. Subscribe().
        Subscribe();

        if (initRoutine != null) StopCoroutine(initRoutine);
        initRoutine = StartCoroutine(InitWhenReady());
    }

    private void OnDisable()
    {
        Unsubscribe();

        if (recalcRoutine != null)
        {
            StopCoroutine(recalcRoutine);
            recalcRoutine = null;
        }

        if (initRoutine != null)
        {
            StopCoroutine(initRoutine);
            initRoutine = null;
        }

        ready = false;
    }

    private void Update()
    {
        if (!ready) return;

        if (Time.unscaledTime >= nextSyncTime)
        {
            nextSyncTime = Time.unscaledTime + syncInterval;
            SyncFromForm();
        }

        UpdateNeedle(speedKnob != null ? speedKnob.Value : 0f);
    }

    // ------------------------------------------------------------------
    // Ссылки и готовность
    // ------------------------------------------------------------------
    private IEnumerator InitWhenReady()
    {
        float deadline = Time.realtimeSinceStartup + 20f;

        while (!IsReady())
        {
            ResolveReferences();

            if (Time.realtimeSinceStartup > deadline)
            {
                UnityEngine.Debug.LogWarning("[DualPanelController] Не удалось дождаться формы " +
                                             "(BarrelConfigurationDual / DATA_Dual.N_).");
                yield break;
            }

            yield return new WaitForSecondsRealtime(0.1f);
        }

        Subscribe();
        ready = true;
        initRoutine = null;

        SyncFromForm();
        UpdateNeedle(speedKnob != null ? speedKnob.Value : 0f);
    }

    private bool IsReady()
    {
        if (speedKnob == null || tachoNeedle == null) return false;

        for (int i = 0; i < tempKnobs.Length; i++)
        {
            if (tempKnobs[i] == null) return false;
        }

        for (int i = 0; i < tempValues.Length; i++)
        {
            if (tempValues[i] == null) return false;
        }

        return speedValue != null;
    }

    private void ResolveReferences()
    {
        if (tempKnobs[0] == null || tempKnobs[1] == null || tempKnobs[2] == null || speedKnob == null)
        {
            Transform panel = transform.Find("Cabinet/ControlPanel");
            if (panel != null)
            {
                if (tempKnobs[0] == null) tempKnobs[0] = FindKnob(panel, "JUMO_1/SetpointKnob");
                if (tempKnobs[1] == null) tempKnobs[1] = FindKnob(panel, "JUMO_2/SetpointKnob");
                if (tempKnobs[2] == null) tempKnobs[2] = FindKnob(panel, "JUMO_3/SetpointKnob");
                if (speedKnob == null) speedKnob = FindKnob(panel, "BlackKnob");
            }
        }

        if (tachoNeedle == null)
        {
            Transform panel = transform.Find("Cabinet/ControlPanel");
            if (panel != null) tachoNeedle = panel.Find("TACHOMETER/NeedlePivot");
        }

        if (collectData == null) collectData = FindObjectOfType<CollectData>(true);
        if (recalculates == null) recalculates = FindObjectOfType<Recalculates>(true);

        if (collectData == null) return;

        if (tempValues[0] == null || tempValues[1] == null || tempValues[2] == null)
        {
            ValuesGroupArray barrelArray = collectData.FindGroupArray("BarrelConfigurationDual");
            if (barrelArray != null)
            {
                // CollectData.Start() создаёт три группы; до этого список может быть короче.
                List<ValuesGroup> groups = barrelArray.GetGroups();
                for (int i = 0; i < tempValues.Length && i < groups.Count; i++)
                {
                    if (tempValues[i] != null) continue;

                    tempValues[i] = GetGroupValue(groups[i], "T_W_k_");
                }
            }
        }

        if (speedValue == null)
        {
            speedValue = collectData.FindValueInGroups("DATA_Dual", "N_");
        }
    }

    private static VrPanelKnob FindKnob(Transform panel, string path)
    {
        Transform t = panel.Find(path);
        return t != null ? t.GetComponent<VrPanelKnob>() : null;
    }

    private static Value GetGroupValue(ValuesGroup group, string fieldName)
    {
        if (group == null) return null;

        try
        {
            Dictionary<string, Value> vals = group.GetVals();
            if (vals.TryGetValue(fieldName, out Value value)) return value;
        }
        catch (System.ArgumentException)
        {
            // Дубликаты имён в группе: пропускаем, значение подхватится на следующей попытке.
        }

        return null;
    }

    private void Subscribe()
    {
        // Повторная подписка безопасна: сначала снимаем обработчик, затем ставим.
        // Так исключены и дубли, и потерянная подписка после пересоздания prefab.
        for (int i = 0; i < tempKnobs.Length; i++)
        {
            if (tempKnobs[i] == null) continue;

            tempKnobs[i].ValueCommitted -= OnKnobCommitted;
            tempKnobs[i].ValueCommitted += OnKnobCommitted;
        }

        if (speedKnob != null)
        {
            speedKnob.ValueCommitted -= OnKnobCommitted;
            speedKnob.ValueCommitted += OnKnobCommitted;
        }
    }

    private void Unsubscribe()
    {
        for (int i = 0; i < tempKnobs.Length; i++)
        {
            if (tempKnobs[i] != null) tempKnobs[i].ValueCommitted -= OnKnobCommitted;
        }

        if (speedKnob != null) speedKnob.ValueCommitted -= OnKnobCommitted;
    }

    // ------------------------------------------------------------------
    // Форма -> ручки
    // ------------------------------------------------------------------
    private void SyncFromForm()
    {
        if (tempValues == null || speedValue == null) return;

        for (int i = 0; i < tempKnobs.Length; i++)
        {
            if (tempKnobs[i] == null || tempValues[i] == null) continue;
            // Ручку, которую сейчас крутят, из формы не перетираем.
            if (tempKnobs[i].IsInteracting) continue;

            tempKnobs[i].SetValue(ToFloat(tempValues[i].Val));
        }

        if (speedKnob != null && !speedKnob.IsInteracting)
        {
            speedKnob.SetValue(ToFloat(speedValue.Val));
        }
    }

    private static float ToFloat(object value)
    {
        if (value is double d) return (float)d;
        if (value is float f) return f;
        if (value is int i) return i;
        if (value is decimal m) return (float)m;

        return 0f;
    }

    // ------------------------------------------------------------------
    // Ручки -> форма (только по завершении вращения)
    // ------------------------------------------------------------------
    private void OnKnobCommitted(VrPanelKnob knob)
    {
        if (!ready) return;

        if (knob.Parameter == VrPanelKnob.PanelParameter.ScrewSpeed)
        {
            if (speedValue != null) speedValue.Val = RoundOne(knob.Value);
            UpdateNeedle(knob.Value);
        }
        else
        {
            int index = (int)knob.Parameter;
            if (index >= 0 && index < tempValues.Length && tempValues[index] != null)
            {
                tempValues[index].Val = RoundOne(knob.Value);
            }
        }

        ScheduleRecalc();
    }

    // Округление до 1 знака: DoubleValue.Val пишет значение в TMP_InputField.text
    // через ToString() с текущей культурой.
    private static double RoundOne(float value)
    {
        return System.Math.Round((double)value, 1);
    }

    private void ScheduleRecalc()
    {
        if (recalcRoutine != null) StopCoroutine(recalcRoutine);
        recalcRoutine = StartCoroutine(RecalcAfterDelay());
    }

    private IEnumerator RecalcAfterDelay()
    {
        yield return new WaitForSecondsRealtime(recalcDelay);
        recalcRoutine = null;

        if (recalculates == null || !ready) yield break;

        recalculates.ApplyPhysicalPanelInputs(
            speedKnob != null ? speedKnob.Value : 0f,
            tempKnobs[0] != null ? tempKnobs[0].Value : 0f,
            tempKnobs[1] != null ? tempKnobs[1].Value : 0f,
            tempKnobs[2] != null ? tempKnobs[2].Value : 0f);
    }

    // ------------------------------------------------------------------
    // Стрелка тахометра
    // ------------------------------------------------------------------
    private void UpdateNeedle(float speed)
    {
        if (tachoNeedle == null) return;

        if (!needleInitialized)
        {
            needleAngle = NormalizeAngle(tachoNeedle.localEulerAngles.z);
            needleInitialized = true;
        }

        float clamped = Mathf.Clamp(speed, 0f, 100f);
        float target = 110f - clamped / 100f * 220f;

        needleAngle = Mathf.LerpAngle(needleAngle, target, Time.deltaTime * 12f);
        tachoNeedle.localRotation = Quaternion.Euler(0f, 0f, needleAngle);
    }

    private static float NormalizeAngle(float angle)
    {
        return angle > 180f ? angle - 360f : angle;
    }
}
