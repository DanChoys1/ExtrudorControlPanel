using System;
using Auth;
using AuthUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Окно входа. Проверяет логин/пароль по таблице Users в PostgreSQL.
/// </summary>
public class Avtorization : MonoBehaviour
{
    [SerializeField] GameObject _panel;

    [SerializeField] TMP_InputField _loginObj;
    [SerializeField] TMP_InputField _passwordObj;
    [SerializeField] Button _btn;

    private TMP_Text _message;
    private bool _busy;

    private void Awake()
    {
        if (_panel == null)
        {
            _panel = gameObject;
        }

        // Окно входа должно быть видно при старте приложения.
        _panel.SetActive(true);

        if (_passwordObj != null)
        {
            _passwordObj.contentType = TMP_InputField.ContentType.Password;
            _passwordObj.ForceLabelUpdate();
        }

        CreateMessage();
    }

    private void Start()
    {
        if (_btn != null)
        {
            _btn.onClick.AddListener(TryAvtoriz);
        }

        if (_loginObj != null)
        {
            _loginObj.onSubmit.AddListener(OnLoginSubmitted);
        }

        if (_passwordObj != null)
        {
            _passwordObj.onSubmit.AddListener(OnPasswordSubmitted);
        }

        AuthService.CurrentUserChanged += OnCurrentUserChanged;

        // Если сессия уже открыта (например, сцена перезагрузилась), не показываем
        // форму входа повторно.
        if (AuthService.IsAuthenticated && _panel != null)
        {
            _panel.SetActive(false);
        }

        try
        {
            // Готовим таблицу заранее, чтобы при первом входе не было задержки,
            // а ошибку подключения было видно сразу на форме.
            AuthService.EnsureDatabase();
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            SetMessage("Нет связи с базой данных. Проверьте connectData.info.");
        }

        if (_loginObj != null)
        {
            _loginObj.Select();
            _loginObj.ActivateInputField();
        }
    }

    private void OnDestroy()
    {
        AuthService.CurrentUserChanged -= OnCurrentUserChanged;
    }

    private void OnCurrentUserChanged(AuthUser user)
    {
        if (_panel != null)
        {
            _panel.SetActive(user == null);
        }
    }

    private void OnLoginSubmitted(string _)
    {
        if (_passwordObj != null)
        {
            _passwordObj.Select();
            _passwordObj.ActivateInputField();
        }
    }

    private void OnPasswordSubmitted(string _)
    {
        TryAvtoriz();
    }

    private void TryAvtoriz()
    {
        if (_busy)
        {
            return;
        }

        string login = _loginObj != null ? _loginObj.text : string.Empty;
        string password = _passwordObj != null ? _passwordObj.text : string.Empty;

        if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
        {
            SetMessage("Введите логин и пароль.");
            return;
        }

        _busy = true;
        if (_btn != null) _btn.interactable = false;

        string error;
        bool success = AuthService.TryLogin(login, password, out error);

        _busy = false;
        if (_btn != null) _btn.interactable = true;

        if (success)
        {
            SetMessage(string.Empty);
            if (_passwordObj != null) _passwordObj.text = string.Empty;
            if (_panel != null) _panel.SetActive(false);
        }
        else
        {
            SetMessage(error);
        }
    }

    private void CreateMessage()
    {
        if (_message != null || _loginObj == null)
        {
            return;
        }

        Transform formRoot = _loginObj.transform.parent;
        if (formRoot == null || _panel == null)
        {
            return;
        }

        TMP_Text loginText = _loginObj.textComponent;
        TMP_FontAsset font = loginText != null ? loginText.font : null;

        _message = UiFactory.CreateText(
            _panel.transform,
            "AuthMessage",
            string.Empty,
            font,
            20f,
            new Color(0.65f, 0.08f, 0.08f, 1f),
            TextAlignmentOptions.Center);

        _message.enableWordWrapping = true;

        // Размещаем сообщение сразу под формой входа. Сама форма имеет
        // фиксированный размер, поэтому её координаты известны без ожидания layout.
        RectTransform formRect = formRoot as RectTransform;
        RectTransform messageRect = (RectTransform)_message.transform;
        messageRect.anchorMin = new Vector2(0.5f, 0.5f);
        messageRect.anchorMax = new Vector2(0.5f, 0.5f);
        messageRect.pivot = new Vector2(0.5f, 1f);

        float x = formRect != null ? formRect.anchoredPosition.x : 0f;
        float y = formRect != null
            ? formRect.anchoredPosition.y - formRect.rect.height * 0.5f - 14f
            : -40f;

        messageRect.anchoredPosition = new Vector2(x, y);
        messageRect.sizeDelta = new Vector2(640f, 44f);
    }

    private void SetMessage(string text)
    {
        if (_message == null)
        {
            CreateMessage();
        }

        if (_message != null)
        {
            _message.text = text ?? string.Empty;
        }
    }
}
