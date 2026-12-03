using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Связывает цветовую панель (образец цвета, текст и графики) с Recalculates.
// Компонент живёт на активном корне Canvas/панели, поэтому привязка
// происходит сразу при старте, даже если сама вкладка «Цвет» скрыта.
public class ColorResultsBinder : MonoBehaviour
{
    [SerializeField] private bool instructor;
    [SerializeField] private Image curColor;
    [SerializeField] private TMP_Text curColorDiff;
    [SerializeField] private WindowGraph delEGraph;
    [SerializeField] private WindowGraph LGraph;
    [SerializeField] private WindowGraph aGraph;
    [SerializeField] private WindowGraph bGraph;

    private void Awake()
    {
        Recalculates recalculates = FindObjectOfType<Recalculates>();
        if (recalculates == null) return;

        recalculates.BindColorUi(instructor, curColor, curColorDiff, delEGraph, LGraph, aGraph, bGraph);
    }
}
