using Auth;
using AuthUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Панель администратора, открывающаяся по Esc.
/// Панель видна только пользователю с правами администратора и содержит
/// кнопку «Управление учетными записями».
/// </summary>
public class AdminMenuController : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset _font;

    private RectTransform _root;
    private GameObject _panel;
    private bool _built;

    private void Awake()
    {
        EnsureRoot();
        Build();
        AuthService.CurrentUserChanged += OnCurrentUserChanged;
    }

    private void OnDestroy()
    {
        AuthService.CurrentUserChanged -= OnCurrentUserChanged;
    }

    private void OnCurrentUserChanged(AuthUser user)
    {
        if (_panel != null && (user == null || !user.IsAdmin))
        {
            _panel.SetActive(false);
        }
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
        {
            return;
        }

        // Сначала Esc закрывает окно управления учётными записями.
        if (AccountManagementUI.Instance != null && AccountManagementUI.Instance.IsOpen)
        {
            AccountManagementUI.Instance.Close();
            return;
        }

        // Панель доступна только авторизованному администратору.
        if (!AuthService.IsAdmin)
        {
            return;
        }

        if (_panel != null)
        {
            _panel.SetActive(!_panel.activeSelf);
        }
    }

    private void EnsureRoot()
    {
        if (_root != null) return;

        _root = GetComponent<RectTransform>();
        if (_root == null)
        {
            _root = gameObject.AddComponent<RectTransform>();
        }

        UiFactory.Stretch(_root);
    }

    private void Build()
    {
        if (_built || _root == null) return;
        _built = true;

        RectTransform panel = UiFactory.CreatePanel(
            "AdminEscPanel",
            _root,
            new Color(0.42f, 0.42f, 0.42f, 0.55f));

        UiFactory.Stretch(panel);
        _panel = panel.gameObject;

        // Кнопка по центру экрана.
        Button manageButton = UiFactory.CreateButton(
            panel,
            "ManageAccountsButton",
            "Управление учетными записями",
            _font,
            new Color(0.92f, 0.92f, 0.92f, 1f),
            new Color(0.12f, 0.12f, 0.12f, 1f),
            34f,
            OnManageAccountsClicked);

        RectTransform buttonRect = (RectTransform)manageButton.transform;
        UiFactory.Centered(buttonRect, 640f, 104f);

        // Небольшая подсказка, чтобы панель не выглядела «пустой».
        TextMeshProUGUI hint = UiFactory.CreateText(
            panel,
            "Hint",
            "Нажмите Esc, чтобы закрыть",
            _font,
            20f,
            new Color(1f, 1f, 1f, 0.75f),
            TextAlignmentOptions.Center);

        RectTransform hintRect = (RectTransform)hint.transform;
        hintRect.anchorMin = new Vector2(0.5f, 0f);
        hintRect.anchorMax = new Vector2(0.5f, 0f);
        hintRect.pivot = new Vector2(0.5f, 0f);
        hintRect.anchoredPosition = new Vector2(0f, 28f);
        hintRect.sizeDelta = new Vector2(800f, 40f);

        _panel.SetActive(false);
    }

    private void OnManageAccountsClicked()
    {
        if (_panel != null)
        {
            _panel.SetActive(false);
        }

        if (AccountManagementUI.Instance != null)
        {
            AccountManagementUI.Instance.Open();
        }
    }
}
