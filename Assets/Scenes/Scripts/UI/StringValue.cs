using TMPro;
using UnityEngine;

public class StringValue : Value
{
    private TMP_InputField inputField;

    private void Awake()
    {
        EnsureInit();
        Val = string.Empty;
    }

    private void EnsureInit()
    {
        if (inputField == null)
        {
            inputField = GetComponentInChildren<TMP_InputField>(true);
            if (inputField == null)
            {
                inputField = GetComponent<TMP_InputField>();
            }
        }
    }

    public override object Val
    {
        get
        {
            EnsureInit();
            return inputField.text;
        }
        set
        {
            EnsureInit();
            inputField.text = (string)value;
        }
    }

    public override object DefaultVal
    {
        get
        {
            return string.Empty;
        }
    }
}
