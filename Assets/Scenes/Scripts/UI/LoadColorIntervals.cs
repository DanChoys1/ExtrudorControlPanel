using Database;
using JetBrains.Annotations;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoadColorIntervals : MonoBehaviour
{
    [SerializeField] private GameObject intervalsPanel;
    [SerializeField] private GameObject rowPrefab;
    [SerializeField] private TMP_Dropdown filmDD;
    [SerializeField] private DoubleValue maxDelE;

    [SerializeField] private GameObject popup;
    [SerializeField] private ConfirmColorPopup conf;
    [SerializeField] private Image avgColor;

    public void Awake()
    {
        filmDD.onValueChanged.AddListener((int _) => Load());
    }

    public void Start()
    {
        // Селектор плёнки заполняется из БД в Start, поэтому первичную
        // загрузку правил откладываем на следующий кадр.
        Invoke(nameof(Load), 0.25f);
    }

    public void Load()
    {
        using var ctx = new ExtrusionContext();
        var film = ctx.Films.AsNoTracking().FirstOrDefault(f => f.Type == filmDD.captionText.text);
        var rows = intervalsPanel.transform.FindObjectsWithTag("ColorRow");
        foreach (var row in rows)
        {
            // Сначала выводим строку из панели, чтобы немедленный Save()
            // не увидел её до конца кадра (Destroy отложен).
            row.transform.SetParent(null, false);
            Destroy(row);
        }
        if (film is null) return;

        maxDelE.Val = film.MaxDelE;
        var intervals = ctx.ColorIntervals
            .Where(ci => ci.FilmId == film.Id)
            .OrderBy(ci => ci.MinDelE)
            .ThenBy(ci => ci.MaxDelE)
            .AsNoTracking()
            .ToList();

        foreach (var interval in intervals)
        {
            var row = Instantiate(rowPrefab);
            row.transform.SetParent(intervalsPanel.transform, false);

            var values = row.GetComponentsInChildren<DoubleValue>();
            values.First(v => v.name == "max_del").Val = interval.MaxDelE;
            values.First(v => v.name == "min_del").Val = interval.MinDelE;
            var toggle = row.GetComponentInChildren<Toggle>();
            toggle.isOn = interval.IsBaseColor;
            if (interval.IsBaseColor) row.GetComponent<BaseSelected>().Selected(interval.IsBaseColor);
            toggle.group = intervalsPanel.GetComponent<ToggleGroup>();
            row.GetComponentInChildren<SetColor>().Set(ColorHelper.LabToRGB(new Vector3(interval.L, interval.a, interval.b)));
            var openPicker = row.GetComponentInChildren<OpenColorPickerPopup>();
            openPicker.popup = popup;
            openPicker.conf = conf;
            openPicker.avgColor = avgColor;
        }
    }
}
