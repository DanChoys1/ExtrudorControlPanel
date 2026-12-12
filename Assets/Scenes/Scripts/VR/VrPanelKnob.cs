using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

// Интерактивная ручка 3D-панели экструдера.
//
// Основной VR-ввод — «poke dial»: наконечник контроллера (Poke Point у
// XRPokeInteractor) вставляется в ручку, и ручка следует за движением/проворотом
// наконечника. XRPokeFilter на ручке добавлен сборщиком prefab.
//
// Значение ручки хранится в диапазоне [minValue, maxValue] и переводится в угол
// поворота [angleAtMin, angleAtMax] вокруг локальной оси Z.
//
// ВАЖНО: во время вращения значение меняется только визуально. В форму оно
// уходит событием ValueCommitted в момент, когда пользователь вынимает
// наконечник из ручки (или сразу по клику мышью в редакторе).
//
// Ручка не знает о форме расчёта: синхронизацией занимается DualPanelController.
public class VrPanelKnob : MonoBehaviour
{
    public enum PanelParameter
    {
        BarrelZone1 = 0,
        BarrelZone2 = 1,
        BarrelZone3 = 2,
        ScrewSpeed  = 3
    }

    [SerializeField] private PanelParameter parameter;
    [SerializeField] private float minValue = 50f;
    [SerializeField] private float maxValue = 400f;
    [SerializeField] private float angleAtMin = -120f;
    [SerializeField] private float angleAtMax = 120f;
    [SerializeField] private float step = 5f;
    [SerializeField] private float currentValue = 90f;

    // Базовая ориентация ручки. Задаётся сборщиком (Euler(0,180,0)), а не
    // читается из transform: так поворот ручки не зависит от того, что успело
    // произойти с объектом до Awake при активации prefab-инстанса.
    [SerializeField] private Vector3 baseRotationEuler = new Vector3(0f, 180f, 0f);

    [Header("Poke dial")]
    // Знак поворота наконечника -> угол ручки. Если ручка крутится в обратную
    // сторону, поменять на +1 (шкалы и angleAtMin/Max при этом не трогать).
    [SerializeField] private float pokeRotationSign = -1f;

    // Если наконечник ближе этого радиуса к оси ручки, угол по позиции
    // нестабилен — используем проворот кисти (up-вектор контроллера).
    [SerializeField] private float pokeRadiusThreshold = 0.015f;

    // Максимальный поворот ручки за кадр (градусы). Защищает от рывка при
    // потере трекинга/телепорте наконечника.
    [SerializeField] private float maxPokeDeltaPerFrame = 25f;

    // Рабочая зона вокруг ручки (метры). Если наконечник уже вынимают и он
    // дальше этой зоны, вращение не применяется — выдёргивание не крутит ручку.
    // 0.12 больше зоны poke-наведения (радиус ручки 0.055 + запас 0.015).
    [SerializeField] private float pokeMaxDistance = 0.12f;

    private Quaternion baseLocalRotation;
    private XRSimpleInteractable interactable;

    private XRPokeInteractor pokeInteractor;
    private Transform pokeTip;

    private float pokeStartKnobAngle;
    private float pokeAccumulatedAngle;
    private Vector3 pokeLastUp;
    private float pokeLastTipAngle;
    private bool pokeValueChanged;

    public PanelParameter Parameter => parameter;
    public float Value => currentValue;

    // Идёт ли прямо сейчас вращение наконечником. Пока true, значение в форму
    // не пишется (DualPanelController не перетирает ручку из формы).
    public bool IsInteracting => pokeInteractor != null;

    // Событие «пользователь закончил вращение»: значение пора писать в форму.
    public event Action<VrPanelKnob> ValueCommitted;

    private float CurrentAngle =>
        Mathf.Lerp(angleAtMin, angleAtMax, Mathf.InverseLerp(minValue, maxValue, currentValue));

    private void Awake()
    {
        baseLocalRotation = Quaternion.Euler(baseRotationEuler);
        interactable = GetComponent<XRSimpleInteractable>();
        ApplyRotation();
    }

    private void OnEnable()
    {
        if (interactable == null) return;

        interactable.hoverEntered.AddListener(OnHoverEntered);
        interactable.hoverExited.AddListener(OnHoverExited);
    }

    private void OnDisable()
    {
        if (interactable != null)
        {
            interactable.hoverEntered.RemoveListener(OnHoverEntered);
            interactable.hoverExited.RemoveListener(OnHoverExited);
        }

        pokeInteractor = null;
        pokeTip = null;
        pokeValueChanged = false;
    }

    private void Update()
    {
        if (pokeInteractor == null || pokeTip == null) return;

        Vector3 axis = GetPokeAxisWorld();

        // Оба «предыдущих» значения обновляем всегда, чтобы при переходе между
        // режимами «смещение по кругу» и «проворот кисти» не было скачка.
        float tipAngle = GetTipAngle(pokeTip);
        float tipDelta = Mathf.DeltaAngle(pokeLastTipAngle, tipAngle);
        pokeLastTipAngle = tipAngle;

        float upDelta = 0f;
        Vector3 currentUp = GetProjectedUp(pokeTip, axis);
        if (currentUp.sqrMagnitude > 0.001f && pokeLastUp.sqrMagnitude > 0.001f)
        {
            upDelta = Vector3.SignedAngle(pokeLastUp, currentUp, axis);
        }
        pokeLastUp = currentUp;

        // Наконечник вне рабочей зоны (ручку уже покидают) — не доворачиваем.
        if (pokeMaxDistance > 0f)
        {
            float sqrDistance = (pokeTip.position - transform.position).sqrMagnitude;
            if (sqrDistance > pokeMaxDistance * pokeMaxDistance)
            {
                return;
            }
        }

        float radius = GetTipRadius(pokeTip);
        float delta = radius >= pokeRadiusThreshold ? tipDelta : upDelta;

        if (maxPokeDeltaPerFrame > 0f)
        {
            delta = Mathf.Clamp(delta, -maxPokeDeltaPerFrame, maxPokeDeltaPerFrame);
        }

        pokeAccumulatedAngle += delta * pokeRotationSign;
        if (SetFromAngle(pokeStartKnobAngle + pokeAccumulatedAngle))
        {
            // Значение изменилось, но в форму пока не пишем — дождёмся выхода наконечника.
            pokeValueChanged = true;
        }
    }

    // Устанавливает значение и возвращает true, если оно изменилось.
    // Событие ValueCommitted здесь не вызывается — это делает вызывающий код.
    public bool SetValue(float value)
    {
        float clamped = Mathf.Clamp(value, minValue, maxValue);
        if (Mathf.Approximately(clamped, currentValue)) return false;

        currentValue = clamped;
        ApplyRotation();
        return true;
    }

    // Угол ручки (angleAtMin..angleAtMax) -> значение.
    private bool SetFromAngle(float angle)
    {
        float t = Mathf.InverseLerp(angleAtMin, angleAtMax, Mathf.Clamp(angle, angleAtMin, angleAtMax));
        return SetValue(Mathf.Lerp(minValue, maxValue, t));
    }

    // Отладочный шаг (мышь в редакторе): применяется сразу, вращения нет.
    public void Step(int direction)
    {
        if (SetValue(currentValue + direction * step))
        {
            ValueCommitted?.Invoke(this);
        }
    }

    private void ApplyRotation()
    {
        float t = Mathf.InverseLerp(minValue, maxValue, currentValue);
        float angle = Mathf.Lerp(angleAtMin, angleAtMax, t);
        transform.localRotation = baseLocalRotation * Quaternion.Euler(0f, 0f, angle);
    }

    // ------------------------------------------------------------------
    // Poke
    // ------------------------------------------------------------------
    private void OnHoverEntered(HoverEnterEventArgs args)
    {
        if (pokeInteractor != null) return;

        XRPokeInteractor poke = args.interactorObject as XRPokeInteractor;
        if (poke == null) return;

        pokeInteractor = poke;
        pokeTip = poke.attachTransform != null ? poke.attachTransform : poke.transform;

        pokeStartKnobAngle = CurrentAngle;
        pokeAccumulatedAngle = 0f;
        pokeValueChanged = false;

        Vector3 axis = GetPokeAxisWorld();
        pokeLastUp = GetProjectedUp(pokeTip, axis);
        pokeLastTipAngle = GetTipAngle(pokeTip);
    }

    private void OnHoverExited(HoverExitEventArgs args)
    {
        if (!ReferenceEquals(args.interactorObject, pokeInteractor)) return;

        pokeInteractor = null;
        pokeTip = null;

        // Пользователь вынул наконечник — только теперь применяем значение.
        if (pokeValueChanged)
        {
            pokeValueChanged = false;
            ValueCommitted?.Invoke(this);
        }
    }

    // Ось вращения ручки в мире: локальный +Z ручки после Euler(0,180,0) смотрит наружу.
    private Vector3 GetPokeAxisWorld()
    {
        return transform.TransformDirection(Vector3.forward);
    }

    // Up-вектор наконечника, спроецированный на плоскость ручки.
    private Vector3 GetProjectedUp(Transform tip, Vector3 axis)
    {
        Vector3 projected = Vector3.ProjectOnPlane(tip.rotation * Vector3.up, axis);
        if (projected.sqrMagnitude < 0.001f)
        {
            projected = Vector3.ProjectOnPlane(tip.rotation * Vector3.right, axis);
        }

        return projected.normalized;
    }

    // Угол наконечника в плоскости панели относительно центра ручки.
    private float GetTipAngle(Transform tip)
    {
        Transform reference = transform.parent != null ? transform.parent : transform;
        Vector3 tipLocal = reference.InverseTransformPoint(tip.position);
        Vector3 centerLocal = reference.InverseTransformPoint(transform.position);

        Vector2 v = new Vector2(tipLocal.x - centerLocal.x, tipLocal.y - centerLocal.y);
        return Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
    }

    // Расстояние наконечника от оси ручки в плоскости панели.
    private float GetTipRadius(Transform tip)
    {
        Transform reference = transform.parent != null ? transform.parent : transform;
        Vector3 tipLocal = reference.InverseTransformPoint(tip.position);
        Vector3 centerLocal = reference.InverseTransformPoint(transform.position);

        Vector2 v = new Vector2(tipLocal.x - centerLocal.x, tipLocal.y - centerLocal.y);
        return v.magnitude;
    }

    // ------------------------------------------------------------------
    // Отладка мышью в редакторе
    // ------------------------------------------------------------------
    private void OnMouseDown()
    {
        Step(+1);
    }

    private void OnMouseOver()
    {
        if (Input.GetMouseButtonDown(1))
        {
            Step(-1);
        }
    }
}
