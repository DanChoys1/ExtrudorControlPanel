using System;
using System.Collections.Generic;
using System.Linq;
using Auth;
using AuthUI;
using Database;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Окно управления учётными записями. Строится в рантайме на отдельном Canvas
/// и доступно только администратору.
/// </summary>
public class AccountManagementUI : MonoBehaviour
{
    public static AccountManagementUI Instance { get; private set; }

    [SerializeField] private TMP_FontAsset _font;

    private static readonly Color OverlayColor = new Color(0.20f, 0.22f, 0.24f, 0.62f);
    private static readonly Color WindowColor = new Color(0.86f, 0.86f, 0.86f, 1f);
    private static readonly Color HeaderColor = new Color(0.20f, 0.24f, 0.29f, 1f);
    private static readonly Color ContentColor = new Color(0.94f, 0.94f, 0.94f, 1f);
    private static readonly Color RowColor = new Color(0.97f, 0.97f, 0.97f, 1f);
    private static readonly Color SelectedRowColor = new Color(0.84f, 0.90f, 0.97f, 1f);
    private static readonly Color TextColor = new Color(0.10f, 0.10f, 0.10f, 1f);
    private static readonly Color MutedTextColor = new Color(0.35f, 0.35f, 0.35f, 1f);
    private static readonly Color AccentColor = new Color(0.24f, 0.40f, 0.56f, 1f);
    private static readonly Color TechnologistColor = new Color(0.15f, 0.45f, 0.40f, 1f);
    private static readonly Color DangerColor = new Color(0.62f, 0.22f, 0.22f, 1f);
    private static readonly Color NeutralColor = new Color(0.74f, 0.74f, 0.74f, 1f);
    private static readonly Color OkColor = new Color(0.10f, 0.42f, 0.16f, 1f);
    private static readonly Color ErrorColor = new Color(0.65f, 0.10f, 0.10f, 1f);
    private static readonly Color WarningColor = new Color(0.58f, 0.38f, 0.05f, 1f);

    private RectTransform _root;
    private GameObject _windowRoot;
    private RectTransform _listContent;

    private TMP_Text _formTitle;
    private TMP_InputField _loginInput;
    private TMP_InputField _passwordInput;
    private TMP_Text _statusText;
    private Button _deleteButton;

    private readonly Dictionary<string, Button> _roleButtons = new Dictionary<string, Button>();
    private readonly Dictionary<string, TMP_Text> _roleTexts = new Dictionary<string, TMP_Text>();
    private readonly Dictionary<long, Image> _rowImages = new Dictionary<long, Image>();
    private List<AuthUser> _users = new List<AuthUser>();

    private long _selectedId = -1;
    private string _selectedRole = UserRoles.Trainee;
    private bool _isDraft;

    private long _pendingDeleteId = -1;
    private float _pendingDeleteUntil;

    private bool _built;

    public bool IsOpen { get { return _windowRoot != null && _windowRoot.activeSelf; } }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[Accounts] На сцене несколько окон управления учётными записями.");
        }

        Instance = this;
        EnsureRoot();
        Build();
        _windowRoot.SetActive(false);
        AuthService.CurrentUserChanged += OnCurrentUserChanged;
    }

    private void OnDestroy()
    {
        AuthService.CurrentUserChanged -= OnCurrentUserChanged;

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnCurrentUserChanged(AuthUser user)
    {
        // При смене пользователя окно не должно оставаться открытым для роли без прав.
        if (user == null || !user.IsAdmin)
        {
            Close();
        }
    }

    public void Open()
    {
        if (!AuthService.IsAdmin)
        {
            return;
        }

        if (!_built)
        {
            EnsureRoot();
            Build();
        }

        RefreshList();
        ResetForm(true);
        SetStatus(string.Empty, MutedTextColor);

        _windowRoot.SetActive(true);
        _windowRoot.transform.SetAsLastSibling();
    }

    public void Close()
    {
        if (_windowRoot != null)
        {
            _windowRoot.SetActive(false);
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

        if (_font == null)
        {
            _font = TMP_Settings.defaultFontAsset;
        }

        RectTransform overlay = UiFactory.CreatePanel("AccountManagementOverlay", _root, OverlayColor);
        UiFactory.Stretch(overlay);
        _windowRoot = overlay.gameObject;

        RectTransform window = UiFactory.CreatePanel("Window", overlay, WindowColor);
        UiFactory.Centered(window, 1300f, 800f);

        BuildHeader(window);
        BuildListPanel(window);
        BuildFormPanel(window);
    }

    private void BuildHeader(RectTransform window)
    {
        RectTransform header = UiFactory.CreatePanel("Header", window, HeaderColor);
        header.anchorMin = new Vector2(0f, 1f);
        header.anchorMax = new Vector2(1f, 1f);
        header.pivot = new Vector2(0.5f, 1f);
        header.anchoredPosition = Vector2.zero;
        header.sizeDelta = new Vector2(0f, 72f);

        TextMeshProUGUI title = UiFactory.CreateText(
            header,
            "Title",
            "Управление учетными записями",
            _font,
            32f,
            Color.white,
            TextAlignmentOptions.MidlineLeft);
        UiFactory.TopLeft((RectTransform)title.transform, 24f, 0f, 900f, 72f);

        Button closeButton = UiFactory.CreateButton(
            header,
            "Close",
            "×",
            _font,
            new Color(0.55f, 0.18f, 0.18f, 1f),
            Color.white,
            38f,
            Close);

        RectTransform closeRect = (RectTransform)closeButton.transform;
        closeRect.anchorMin = new Vector2(1f, 0.5f);
        closeRect.anchorMax = new Vector2(1f, 0.5f);
        closeRect.pivot = new Vector2(1f, 0.5f);
        closeRect.anchoredPosition = new Vector2(-16f, 0f);
        closeRect.sizeDelta = new Vector2(56f, 52f);
    }

    private void BuildListPanel(RectTransform window)
    {
        RectTransform listPanel = UiFactory.CreatePanel("ListPanel", window, ContentColor);
        UiFactory.TopLeft(listPanel, 24f, 96f, 760f, 680f);

        // Кнопки управления таблицей — над таблицей.
        Button addButton = UiFactory.CreateButton(
            listPanel,
            "AddButton",
            "Добавить",
            _font,
            AccentColor,
            Color.white,
            22f,
            OnAddNew);
        UiFactory.TopLeft((RectTransform)addButton.transform, 0f, 0f, 200f, 46f);

        _deleteButton = UiFactory.CreateButton(
            listPanel,
            "DeleteButton",
            "Удалить",
            _font,
            DangerColor,
            Color.white,
            22f,
            OnDeleteSelected);
        UiFactory.TopLeft((RectTransform)_deleteButton.transform, 216f, 0f, 200f, 46f);
        _deleteButton.interactable = false;

        RectTransform listHeader = UiFactory.CreatePanel("ListHeader", listPanel, new Color(0.80f, 0.80f, 0.80f, 1f));
        UiFactory.TopLeft(listHeader, 0f, 56f, 760f, 40f);

        TextMeshProUGUI loginHeader = UiFactory.CreateText(
            listHeader, "LoginHeader", "Логин", _font, 21f, TextColor, TextAlignmentOptions.MidlineLeft);
        UiFactory.TopLeft((RectTransform)loginHeader.transform, 12f, 0f, 320f, 40f);

        TextMeshProUGUI roleHeader = UiFactory.CreateText(
            listHeader, "RoleHeader", "Роль", _font, 21f, TextColor, TextAlignmentOptions.MidlineLeft);
        UiFactory.TopLeft((RectTransform)roleHeader.transform, 340f, 0f, 400f, 40f);

        RectTransform scrollRoot = UiFactory.CreateRect("Scroll", listPanel);
        UiFactory.TopLeft(scrollRoot, 8f, 104f, 744f, 568f);

        RectTransform content;
        UiFactory.CreateScrollView(scrollRoot, "ScrollRect", out content);
        _listContent = content;
    }

    private void BuildFormPanel(RectTransform window)
    {
        RectTransform formPanel = UiFactory.CreatePanel("FormPanel", window, ContentColor);
        UiFactory.TopLeft(formPanel, 808f, 96f, 468f, 680f);

        _formTitle = UiFactory.CreateText(
            formPanel, "FormTitle", "Новая запись", _font, 26f, TextColor, TextAlignmentOptions.MidlineLeft);
        UiFactory.TopLeft((RectTransform)_formTitle.transform, 16f, 0f, 436f, 44f);

        TextMeshProUGUI formHint = UiFactory.CreateText(
            formPanel,
            "FormHint",
            "Заполните поля и нажмите «Сохранить»",
            _font,
            17f,
            MutedTextColor,
            TextAlignmentOptions.MidlineLeft);
        UiFactory.TopLeft((RectTransform)formHint.transform, 16f, 44f, 436f, 24f);

        TextMeshProUGUI loginLabel = UiFactory.CreateText(
            formPanel, "LoginLabel", "Логин", _font, 20f, MutedTextColor, TextAlignmentOptions.MidlineLeft);
        UiFactory.TopLeft((RectTransform)loginLabel.transform, 16f, 76f, 436f, 28f);

        _loginInput = UiFactory.CreateInput(formPanel, "LoginInput", "Введите логин", _font);
        UiFactory.TopLeft((RectTransform)_loginInput.transform, 16f, 106f, 436f, 50f);

        TextMeshProUGUI passwordLabel = UiFactory.CreateText(
            formPanel, "PasswordLabel", "Пароль", _font, 20f, MutedTextColor, TextAlignmentOptions.MidlineLeft);
        UiFactory.TopLeft((RectTransform)passwordLabel.transform, 16f, 168f, 436f, 28f);

        _passwordInput = UiFactory.CreateInput(formPanel, "PasswordInput", "Введите пароль", _font, true);
        UiFactory.TopLeft((RectTransform)_passwordInput.transform, 16f, 198f, 436f, 50f);

        TextMeshProUGUI passwordHint = UiFactory.CreateText(
            formPanel,
            "PasswordHint",
            "Пустое поле — пароль не меняется",
            _font,
            17f,
            MutedTextColor,
            TextAlignmentOptions.MidlineLeft);
        UiFactory.TopLeft((RectTransform)passwordHint.transform, 16f, 250f, 436f, 24f);

        TextMeshProUGUI roleLabel = UiFactory.CreateText(
            formPanel, "RoleLabel", "Роль", _font, 20f, MutedTextColor, TextAlignmentOptions.MidlineLeft);
        UiFactory.TopLeft((RectTransform)roleLabel.transform, 16f, 282f, 436f, 28f);

        CreateRoleButton(formPanel, UserRoles.Admin, "Администратор", 16f);
        CreateRoleButton(formPanel, UserRoles.Technologist, "Технолог", 164f);
        CreateRoleButton(formPanel, UserRoles.Trainee, "Обучаемый", 312f);

        Button saveButton = UiFactory.CreateButton(
            formPanel, "SaveButton", "Сохранить", _font, AccentColor, Color.white, 22f, OnSave);
        UiFactory.TopLeft((RectTransform)saveButton.transform, 16f, 384f, 210f, 52f);

        Button cancelButton = UiFactory.CreateButton(
            formPanel, "CancelButton", "Отмена", _font, NeutralColor, TextColor, 22f, OnCancel);
        UiFactory.TopLeft((RectTransform)cancelButton.transform, 242f, 384f, 210f, 52f);

        _statusText = UiFactory.CreateText(
            formPanel,
            "Status",
            string.Empty,
            _font,
            20f,
            MutedTextColor,
            TextAlignmentOptions.TopLeft);
        UiFactory.TopLeft((RectTransform)_statusText.transform, 16f, 456f, 436f, 200f);
        _statusText.enableWordWrapping = true;
    }

    private void CreateRoleButton(Transform parent, string role, string label, float x)
    {
        Button button = UiFactory.CreateButton(
            parent,
            "Role_" + role,
            label,
            _font,
            NeutralColor,
            TextColor,
            17f,
            () => SetRole(role));

        UiFactory.TopLeft((RectTransform)button.transform, x, 312f, 140f, 46f);
        _roleButtons[role] = button;
        _roleTexts[role] = button.GetComponentInChildren<TMP_Text>();
    }

    private void RefreshList()
    {
        if (_listContent == null) return;

        for (int i = _listContent.childCount - 1; i >= 0; i--)
        {
            GameObject child = _listContent.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }

        _rowImages.Clear();

        try
        {
            _users = AuthService.GetUsers();
        }
        catch (Exception ex)
        {
            _users = new List<AuthUser>();
            Debug.LogException(ex);
            SetStatus("Не удалось загрузить список пользователей.", ErrorColor);
            return;
        }

        foreach (AuthUser user in _users)
        {
            CreateUserRow(user);
        }

        UpdateRowSelection();
    }

    private void CreateUserRow(AuthUser user)
    {
        string displayLogin = user.Login;
        if (AuthService.CurrentUser != null && user.Id == AuthService.CurrentUser.Id)
        {
            displayLogin += " (вы)";
        }

        RectTransform row = UiFactory.CreatePanel("User_" + user.Id, _listContent, RowColor);

        LayoutElement layoutElement = row.gameObject.AddComponent<LayoutElement>();
        layoutElement.minHeight = 52f;
        layoutElement.preferredHeight = 52f;
        layoutElement.flexibleWidth = 1f;

        Button rowButton = row.gameObject.AddComponent<Button>();
        rowButton.targetGraphic = row.GetComponent<Image>();
        AuthUser capturedUser = user;
        rowButton.onClick.AddListener(() => SelectUser(capturedUser));

        TextMeshProUGUI loginText = UiFactory.CreateText(
            row, "Login", displayLogin, _font, 23f, TextColor, TextAlignmentOptions.MidlineLeft);
        UiFactory.TopLeft((RectTransform)loginText.transform, 12f, 0f, 320f, 52f);

        TextMeshProUGUI roleText = UiFactory.CreateText(
            row,
            "Role",
            UserRoles.GetDisplayName(user.Role),
            _font,
            21f,
            GetRoleColor(user.Role),
            TextAlignmentOptions.MidlineLeft);
        UiFactory.TopLeft((RectTransform)roleText.transform, 340f, 0f, 400f, 52f);

        _rowImages[user.Id] = row.GetComponent<Image>();
    }

    private static Color GetRoleColor(string role)
    {
        switch (role)
        {
            case UserRoles.Admin:
                return AccentColor;
            case UserRoles.Technologist:
                return TechnologistColor;
            default:
                return MutedTextColor;
        }
    }

    private void SelectUser(AuthUser user)
    {
        _selectedId = user.Id;
        _isDraft = false;
        _selectedRole = UserRoles.IsValid(user.Role) ? user.Role : UserRoles.Trainee;

        if (_loginInput != null)
        {
            _loginInput.text = user.Login;
        }

        if (_passwordInput != null)
        {
            _passwordInput.text = string.Empty;
        }

        if (_formTitle != null)
        {
            _formTitle.text = "Редактирование записи";
        }

        SetRole(_selectedRole);
        UpdateRowSelection();
        UpdateDeleteButton();
        SetStatus("Выбран пользователь: " + user.Login, MutedTextColor);
    }

    private void OnAddNew()
    {
        ResetForm(true);
        SetStatus(string.Empty, MutedTextColor);

        if (_loginInput != null)
        {
            _loginInput.Select();
            _loginInput.ActivateInputField();
        }
    }

    private void OnCancel()
    {
        ResetForm(false);
        SetStatus(string.Empty, MutedTextColor);
    }

    private void SetRole(string role)
    {
        if (!UserRoles.IsValid(role))
        {
            role = UserRoles.Trainee;
        }

        _selectedRole = role;

        foreach (KeyValuePair<string, Button> pair in _roleButtons)
        {
            bool selected = pair.Key == role;
            Image image = pair.Value.targetGraphic as Image;
            if (image != null)
            {
                image.color = selected ? AccentColor : NeutralColor;
            }

            TMP_Text text;
            if (_roleTexts.TryGetValue(pair.Key, out text) && text != null)
            {
                text.color = selected ? Color.white : TextColor;
            }
        }
    }

    private void OnSave()
    {
        string login = _loginInput != null ? _loginInput.text : string.Empty;
        string password = _passwordInput != null ? _passwordInput.text : string.Empty;

        if (_isDraft)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                SetStatus("Заполните логин и пароль. Запись не добавлена.", WarningColor);
                return;
            }

            string createError;
            if (!AuthService.CreateUser(login, password, _selectedRole, out createError))
            {
                SetStatus(createError, ErrorColor);
                return;
            }

            RefreshList();
            ResetForm(false);
            SetStatus("Пользователь добавлен.", OkColor);
            return;
        }

        if (_selectedId <= 0)
        {
            SetStatus("Нажмите «Добавить», чтобы создать запись.", WarningColor);
            return;
        }

        string updateError;
        if (!AuthService.UpdateUser(_selectedId, login, _selectedRole, password, out updateError))
        {
            SetStatus(updateError, ErrorColor);
            return;
        }

        long updatedId = _selectedId;
        RefreshList();

        AuthUser updated = _users.FirstOrDefault(u => u.Id == updatedId);
        if (updated != null)
        {
            SelectUser(updated);
        }

        SetStatus("Изменения сохранены.", OkColor);
    }

    private void OnDeleteSelected()
    {
        if (_isDraft)
        {
            SetStatus("Новая запись ещё не сохранена.", WarningColor);
            return;
        }

        if (_selectedId <= 0)
        {
            SetStatus("Выберите пользователя в таблице.", WarningColor);
            return;
        }

        if (AuthService.CurrentUser != null && AuthService.CurrentUser.Id == _selectedId)
        {
            SetStatus("Нельзя удалить текущую учётную запись.", ErrorColor);
            return;
        }

        DeleteUserById(_selectedId);
    }

    private void DeleteUserById(long userId)
    {
        if (!ConfirmDelete(userId))
        {
            return;
        }

        string error;
        if (!AuthService.DeleteUser(userId, out error))
        {
            SetStatus(error, ErrorColor);
            return;
        }

        RefreshList();
        ResetForm(false);
        SetStatus("Пользователь удалён.", OkColor);
    }

    /// <summary>Защита от случайного удаления: второй клик по «Удалить» в течение 3 секунд.</summary>
    private bool ConfirmDelete(long userId)
    {
        if (_pendingDeleteId == userId && Time.unscaledTime <= _pendingDeleteUntil)
        {
            _pendingDeleteId = -1;
            return true;
        }

        _pendingDeleteId = userId;
        _pendingDeleteUntil = Time.unscaledTime + 3f;
        SetStatus("Нажмите «Удалить» ещё раз, чтобы подтвердить.", WarningColor);
        return false;
    }

    private void ResetForm(bool newRecord)
    {
        _selectedId = -1;
        _isDraft = newRecord;
        _pendingDeleteId = -1;
        _selectedRole = UserRoles.Trainee;

        if (_loginInput != null) _loginInput.text = string.Empty;
        if (_passwordInput != null) _passwordInput.text = string.Empty;
        if (_formTitle != null) _formTitle.text = newRecord ? "Новая запись" : "Выберите запись";

        SetRole(_selectedRole);
        UpdateRowSelection();
        UpdateDeleteButton();
    }

    private void UpdateRowSelection()
    {
        foreach (KeyValuePair<long, Image> pair in _rowImages)
        {
            if (pair.Value == null) continue;

            pair.Value.color = pair.Key == _selectedId ? SelectedRowColor : RowColor;
        }
    }

    private void UpdateDeleteButton()
    {
        if (_deleteButton == null) return;

        bool currentUser = AuthService.CurrentUser != null && AuthService.CurrentUser.Id == _selectedId;
        _deleteButton.interactable = !_isDraft && _selectedId > 0 && !currentUser;
    }

    private void SetStatus(string message, Color color)
    {
        if (_statusText == null) return;

        _statusText.text = message;
        _statusText.color = color;
    }
}
