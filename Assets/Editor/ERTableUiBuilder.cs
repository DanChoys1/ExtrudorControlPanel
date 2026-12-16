#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Добавляет редактируемую таблицу E/R в группу свойств полимера (Pol / PolDual).
// Сам UI строк строится компонентом ERTableValue в рантайме; в префабе хранится
// только контейнер с компонентом и корректной высотой.
public static class ERTableUiBuilder
{
    public const string ObjectName = "ERTable";
    public const string ValueName = "ERIntervals";
    public const float DefaultHeight = 176f;

    public static ERTableValue Ensure(GameObject owner)
    {
        if (owner == null) return null;

        Transform old = owner.transform.Find(ObjectName);
        if (old != null)
            Object.DestroyImmediate(old.gameObject);

        var go = new GameObject(ObjectName, typeof(RectTransform), typeof(ERTableValue));
        go.transform.SetParent(owner.transform, false);
        go.transform.SetAsLastSibling();

        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, DefaultHeight);

        var value = go.GetComponent<ERTableValue>();
        value.name = ValueName;
        EditorUtility.SetDirty(value);
        return value;
    }
}
#endif
