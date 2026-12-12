using Assets.Scenes.Scripts.UI;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ValuesGroupArray : Value
{
    private TabsManager tabsManager;

    void Awake()
    {
        tabsManager = GetComponent<TabsManager>();
    }

    private TabsManager GetTabsManager()
    {
        if (tabsManager == null)
        {
            tabsManager = GetComponent<TabsManager>();
        }

        return tabsManager;
    }

    public override object Val
    {
        get
        {
            var arr = GetDropdownDatasVal();
            MyList<string> vals = new MyList<string>();
            foreach (var item in arr)
            {
                vals.Add(item.Val.ToString());
            }
            return vals;
        }
        set
        {
            if(value is List<string>)
                SetVal(value as List<string>);
            if (value is MyList<string>)
                SetVal(value as MyList<string>);
            //else
            //    Debug.Log("� ValuesGroupArray ��� ������� �� ���������� ������!");
        }
    }

    private void SetVal(MyList<string> otherDDs)
    {
        //if (otherDDs == null)
        //{
        //    SetSize(1);
        //}

        SetSize(otherDDs.Count);
        MyList<Value> dds = GetDropdownDatasVal();
        for (int i = 0; i < otherDDs.Count; i++)
        {
            dds[i].Val = otherDDs[i];
        }
    }

    private void SetVal(List<string> otherDDs)
    {
        SetSize(otherDDs.Count);
        MyList<Value> dds = GetDropdownDatasVal();
        for (int i = 0; i < otherDDs.Count; i++)
        {
            dds[i].Val = otherDDs[i];
        }
    }

    public override object DefaultVal
    {
        get
        {
            string def = "";
            var arr = GetDropdownDatasVal();
            if (arr.Count > 0)
            {
                def = arr.Last().Val.ToString();
            }
            return new MyList<string>() { def }; 
        }
    }

    // Группы вкладок. Перебираются через TabsManager, а не GetComponentsInChildren:
    //   * неактивный шаблон вкладки (TabPrefab) не попадает в список;
    //   * скрытый SetTaskCanvas (после «Старт») не обнуляет список, поэтому форма
    //     по-прежнему читается и пишется.
    public List<ValuesGroup> GetGroups()
    {
        TabsManager tm = GetTabsManager();
        if (tm != null && tm.TabsCount() > 0)
        {
            List<ValuesGroup> result = new List<ValuesGroup>();
            foreach (TabsManager.Tab tab in tm.GetTabs())
            {
                if (tab == null || tab.tab == null) continue;

                foreach (ValuesGroup group in tab.tab.GetComponentsInChildren<ValuesGroup>(true))
                {
                    if (group != null && GetOwningArray(group.transform) == this)
                    {
                        result.Add(group);
                    }
                }
            }

            if (result.Count > 0) return result;
        }

        return GetComponentsInChildren<ValuesGroup>().ToList();
    }

    public List<ValuesGroup> GetCurrentGroups()
    {
        TabsManager tm = GetTabsManager();
        if (tm == null || tm.GetCurrentTab() == null)
        {
            return new List<ValuesGroup>();
        }

        return tm.GetCurrentTab().tab.GetComponents<ValuesGroup>().ToList();
    }

    public MyList<Value> GetDropdownDatasVal()
    {
        MyList<Value> arr = new();

        TabsManager tm = GetTabsManager();
        if (tm != null && tm.TabsCount() > 0)
        {
            foreach (TabsManager.Tab tab in tm.GetTabs())
            {
                if (tab == null || tab.tab == null) continue;

                foreach (DropdownDatas dd in tab.tab.GetComponentsInChildren<DropdownDatas>(true))
                {
                    if (dd != null && GetOwningArray(dd.transform) == this)
                    {
                        arr.Add(dd);
                    }
                }
            }

            if (arr.Count > 0) return arr;
        }

        arr.AddRange(GetComponentsInChildren<DropdownDatas>());
        return arr;
    }

    // Ближайший ValuesGroupArray над элементом формы (обход работает и в
    // неактивной иерархии, в отличие от GetComponentInParent).
    private ValuesGroupArray GetOwningArray(Transform element)
    {
        for (Transform t = element; t != null; t = t.parent)
        {
            ValuesGroupArray arr = t.GetComponent<ValuesGroupArray>();
            if (arr != null) return arr;
        }

        return null;
    }

    public void SetSize(int size)
    {
        TabsManager tm = GetTabsManager();
        if (tm == null)
        {
            return;
        }

        if (size <= 0) size = 1;

        while (tm.TabsCount() < size)
        {
            tm.AddTab();
        }
        while (tm.TabsCount() > size)
        {
            tm.RemoveLast();
        }
    }
}
