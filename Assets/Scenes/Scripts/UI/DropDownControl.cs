using TMPro;
using UnityEngine;

public class DropDownControl : MonoBehaviour
{
    private SwitchPanelsDropDown sdd;
    private TMP_Dropdown dropdown;

    private void Awake()
    {
        EnsureInit();
    }

    private void EnsureInit()
    {
        if (dropdown == null)
        {
            dropdown = GetComponent<TMP_Dropdown>();
        }

        if (sdd == null)
        {
            sdd = GetComponent<SwitchPanelsDropDown>();
        }
    }

    public void SetVal(int i)
    {
        EnsureInit();
        dropdown.value = i;
        if (sdd != null)
        {
            sdd.Switch(i);
        }
    }

    public int CurrVal()
    {
        EnsureInit();
        return dropdown.value;
    }
}
