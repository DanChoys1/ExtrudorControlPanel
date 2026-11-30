using TMPro;
using UnityEngine;

public class DoubleValue : Value
{
    [SerializeField] private double defaultValue = 0;

    private TMP_InputField inputField;

    private void Awake()
    {
        EnsureInit();
        Val = defaultValue;
    }

    private void EnsureInit()
    {
        if (inputField == null)
        {
            inputField = GetComponentInChildren<TMP_InputField>(true);
        }
    }

    public override object Val
    {
        get
        {
            EnsureInit();
            if (!double.TryParse(inputField.text, out double v))
            {
                v = defaultValue;
            }
            return v;
        }
        set
        {
            EnsureInit();
            inputField.text = value.ToString();
        }
    }

    public override object DefaultVal
    {
        get
        {
            return defaultValue;
        }
    }
}
