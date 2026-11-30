using TMPro;
using UnityEngine;

public class IntValue : Value
{
    [SerializeField] private int defaultValue = 0;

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
            if (!int.TryParse(inputField.text, out int v))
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
