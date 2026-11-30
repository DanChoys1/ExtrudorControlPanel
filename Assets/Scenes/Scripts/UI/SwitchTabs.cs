using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class SwitchTabs : MonoBehaviour
{
    [Serializable]
    struct Switch
    {
        public Button btn;
        public GameObject panel;
    }

    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] Switch[] switchs;

    Switch currSwt;
    Color prevBtnColor;

    void Awake()
    {
        foreach (Switch sw in switchs)
        {
            sw.btn.onClick.AddListener(() => ActivePanel(sw));
            //���������� ������������, ����� ��������� ������� ������� �������
            HideTab(sw.panel);
            sw.panel.SetActive(true);
        }

        if (switchs.Length > 0) ActivePanel(switchs.First());
    }

    void ActivePanel(Switch sw)
    {
        if (currSwt.panel) HideTab(currSwt.panel);
        if (currSwt.btn) currSwt.btn.GetComponent<Image>().color = prevBtnColor;

        currSwt = sw;
        scrollRect.content = currSwt.panel.GetComponent<RectTransform>();
        //currSwt.panel.SetActive(true);
        Image btnImage = currSwt.btn.GetComponent<Image>();
        prevBtnColor = btnImage.color;
        btnImage.color = currSwt.panel.GetComponent<Image>().color;
    }

    // Текущий индекс открытой вкладки (-1, если ещё ничего не открыто).
    public int CurrentIndex()
    {
        if (switchs == null) return -1;

        for (int i = 0; i < switchs.Length; i++)
        {
            if (switchs[i].panel == currSwt.panel && switchs[i].btn == currSwt.btn)
            {
                return i;
            }
        }

        return -1;
    }

    // Программное переключение вкладки (используется выбором модели экструдера).
    public void Activate(int index)
    {
        if (switchs == null || index < 0 || index >= switchs.Length) return;
        if (switchs[index].panel == null) return;
        if (index == CurrentIndex()) return;

        // Панель уводится «за экран» в Awake; возвращаем её на место,
        // чтобы ScrollRect показал содержимое с начала.
        RectTransform rectTr = switchs[index].panel.GetComponent<RectTransform>();
        if (rectTr != null)
        {
            rectTr.anchoredPosition = Vector2.zero;
        }

        ActivePanel(switchs[index]);
    }

    void HideTab(GameObject tab)
    {
        RectTransform rectTr = tab.GetComponent<RectTransform>();
        rectTr.anchoredPosition = new Vector2(0, -rectTr.rect.height);
    }
}