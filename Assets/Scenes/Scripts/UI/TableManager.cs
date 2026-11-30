using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TableManager : MonoBehaviour
{
    [Serializable]
    class Column
    {
        [SerializeField]
        public string header = "";
        [SerializeField]
        public int numberPrecision = -1;
    }

    private bool isInit = false;

    private List<GameObject> gameObjectList = new List<GameObject>();

    // Строка заголовка живёт отдельно от строк с данными: Clear() и SetData()
    // удаляют только данные, заголовок остаётся.
    private GameObject headerRow;

    [SerializeField] private GameObject rowContainer;
    [SerializeField] private GameObject rowPrefab;
    [SerializeField] private GameObject cellPrefab;

    [SerializeField] private List<Column> columns = new();
    //[SerializeField] private List<string> headers = new List<string>() { "" };
    //[SerializeField] private int numberPrecision = -1;

    void Awake()
    {
        Init();
    }

    void Init()
    {
        if (isInit) return;

        isInit = true;

        // Шаблонные строки/ячейки — заготовки для Instantiate, сами они
        // не должны отображаться, даже если в префабе они оставлены активными.
        if (rowPrefab != null) rowPrefab.SetActive(false);
        if (cellPrefab != null) cellPrefab.SetActive(false);

        BuildHeader();
    }

    void BuildHeader()
    {
        if (headerRow != null)
        {
            headerRow.SetActive(false);
            Destroy(headerRow);
            headerRow = null;
        }

        if (rowContainer == null || rowPrefab == null || cellPrefab == null) return;

        // Без колонок заголовок не нужен — иначе появится пустая строка.
        if (columns.Count == 0) return;

        headerRow = AddRow(ToHeaderList(columns));
        if (headerRow == null) return;

        TMP_Text[] texts = headerRow.GetComponentsInChildren<TMP_Text>();
        foreach(var text in texts)
        {
            text.fontStyle = FontStyles.Bold;
        }
    }

    // Задаёт набор колонок таблицы (заголовки и точность).
    // Нужен, когда одна и та же таблица показывает данные разных моделей
    // с разным составом столбцов (одношнековая / двухшнековая).
    public void SetColumns(IList<string> headers, IList<int> precisions = null)
    {
        if (headers == null || headers.Count == 0) return;

        Init();

        columns.Clear();
        for (int i = 0; i < headers.Count; ++i)
        {
            columns.Add(new Column
            {
                header = headers[i],
                numberPrecision = (precisions != null && i < precisions.Count) ? precisions[i] : -1
            });
        }

        ClearObjs();
        BuildHeader();
    }

    List<string> ToHeaderList(List<Column> columnList)
    {
        List<string> headers = new List<string>();
        foreach(var column in columnList)
        {
            headers.Add(column.header);
        }
        return headers;
    }

    public void SetData<T>(List<List<T>> valueList)
    {
        Init();
        ClearObjs();
        AddData(valueList);
    }

    public void Clear()
    {
        Init();
        ClearObjs();
    }

    public void AddData<T>(List<List<T>> valueList)
    {
        Init();
        foreach (var rowList in valueList)
        {
            gameObjectList.Add(AddRow(rowList));
        }
    }

    public void AddData<T>(List<T> valueList)
    {
        Init();
        gameObjectList.Add(AddRow(valueList));
    }

    GameObject AddElement(GameObject prefab, GameObject parent)
    {
        if (prefab == null || parent == null) return null;

        GameObject newEl = Instantiate(prefab);
        newEl.transform.SetParent(parent.transform, false);
        newEl.SetActive(true);

        return newEl;
    }

    GameObject AddRow<T>(List<T> rowList)
    {
        if (rowList == null) return null;

        GameObject newRow = AddElement(rowPrefab, rowContainer);
        if (newRow == null) return null;

        int i = 0;
        foreach (var val in rowList)
        {
            GameObject newCell = AddElement(cellPrefab, newRow);
            if (newCell == null) break;

            TMP_Text cellText = newCell.GetComponentInChildren<TMP_Text>();
            if (cellText == null) { i++; continue; }

            bool hasFormat = i < columns.Count && columns[i].numberPrecision != -1;
            if (hasFormat && (val is double || val is float))
            {
                cellText.text = string.Format("{0:f" + columns[i].numberPrecision + "}", val);
            }
            else
            {
                cellText.text = val != null ? val.ToString() : string.Empty;
            }
            i++;
        }

        return newRow;
    }

    void ClearObjs()
    {
        foreach (GameObject gameObject in gameObjectList)
        {
            if (gameObject == null) continue;

            gameObject.SetActive(false);
            Destroy(gameObject);
        }
        gameObjectList.Clear();
    }
}
