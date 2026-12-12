using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BootLogin : MonoBehaviour
{
    [SerializeField] private ApiClient api;
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private GameObject loginPanel;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private Button registerButton;
     private bool enteredOffline;
     private Button offlineButton;
     private Button accountButton;
     private Button backButton;
     private GameObject loginButtonObject;
    private void Start()
    {
        if(api==null)
            api=FindObjectOfType<ApiClient>();
        CreateEntryButtons();
        ShowLoginPanel();
        ShowEntryMode();
    }
    private void CreateEntryButtons()
    {
        if (registerButton == null || loginPanel == null) return;
        loginButtonObject=registerButton.transform.parent!=null?
            registerButton.transform.parent.gameObject
            : null;
        offlineButton = CreateEntryButton("OfflineButton", "离线游玩", 42f, OnOfflineClicked);
        accountButton = CreateEntryButton("AccountButton", "账号登录", -93f, ShowAccountMode);
        backButton = CreateEntryButton("BackButton", "返回", -390f, ShowEntryMode);
    }
    private Button CreateEntryButton(string buttonName,string labelText,float y,UnityEngine.Events.UnityAction action)
    {
        Button button = Instantiate(registerButton, loginPanel.transform);
        button.name= buttonName; 
        RectTransform rect=button.GetComponent<RectTransform>();
        RectTransform templateRect=registerButton.GetComponent<RectTransform>();
        if (rect != null && templateRect != null)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta =templateRect.sizeDelta;
            rect.anchoredPosition = new Vector2(0f, y);
        }
        TMP_Text label=button.GetComponentInChildren<TMP_Text>(true);
        if(label != null) label.text = labelText;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
        return button;
    }
    private void ShowEntryMode()
    {
        SetAccountFormVisible(false);
        if (offlineButton != null) offlineButton.gameObject.SetActive(true);
        if (accountButton != null) accountButton.gameObject.SetActive(true);
        if(backButton!=null)backButton.gameObject.SetActive(false);
        if (statusText != null) statusText.text = "";
    }
    private void ShowAccountMode()
    {
        SetAccountFormVisible(true);
        if (offlineButton != null) offlineButton.gameObject.SetActive(false);
        if(accountButton!=null)accountButton.gameObject.SetActive(false);
        if (backButton != null) backButton.gameObject.SetActive(true);
    }
    private void SetAccountFormVisible(bool visible)
    {
        if(usernameInput!=null)usernameInput.gameObject.SetActive(visible);
        if (passwordInput != null) passwordInput.gameObject.SetActive(visible);
        if (loginButtonObject != null) loginButtonObject.SetActive(visible);
    }
    private void OnOfflineClicked()
    {
        enteredOffline = true;
        Session.PlayerId = 0;
        Session.UserName = null;
        Session.SaveId = 0;
        Session.token = null;
        if (statusText != null)
            statusText.text = "离线模式：使用本地存档";
        ShowMainMenuPanel();
    }
    private void ShowLoginPanel()
    {
        if (loginPanel != null)
            loginPanel.SetActive(true);
        if(mainMenuPanel!=null)
            mainMenuPanel.SetActive(false);
    }
    private void ShowMainMenuPanel()
    {
        if (loginPanel != null)
            loginPanel.SetActive(false);
        if(mainMenuPanel!=null)
            mainMenuPanel.SetActive(true);
    }
    public void OnLoginClicked()
    {
        StartCoroutine(LoginRoutine());
    }
    public void OnRegisterClicked()
    {
        StartCoroutine(RegisterRoutine());
    }
    private IEnumerator RegisterRoutine()
    {
        string username = usernameInput.text.Trim();
        string password = passwordInput.text;
        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password) ||
            password.Length < 6)
        {
            statusText.text = "用户名不能为空，密码至少6位";
            yield break;
        }
        statusText.text = "注册中...";
        yield return api.Register( username,password,
        result =>
        {
            if(enteredOffline)return;
            statusText.text = "注册成功，正在登录...";
            StartCoroutine(LoginRoutine());
        },
        error =>
        {
            statusText.text = "注册失败";
            Debug.LogError(error);
        });
    }
    private IEnumerator LoginRoutine()
    {
        if (api == null)
        {
            statusText.text = "ApiClient 未找到";
            yield break;
        }
        string username=usernameInput.text.Trim();
        string password = passwordInput.text;
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            statusText.text = "用户名和密码不能为空";
            yield break;
        }
        statusText.text = "登录中...";
        yield return api.Login(username, password, login =>
        {
            if (enteredOffline)return;
            Session.PlayerId = login.playerId;
            Session.UserName = login.userName;
            Session.token = login.token;
            statusText.text = "登录成功";
            Debug.Log("登录成功，PlayerId= " + login.playerId);
            ShowMainMenuPanel();
            StartCoroutine(api.GetSaveList(login.playerId, list =>
            {
                Debug.Log("存档数量: " + list.saves.Length);
                foreach (var save in list.saves)
                {
                    Debug.Log("SaveId=" + save.saveId +
                        " Slot=" + save.slotIndex +
                        " Scene=" + save.sceneName +
                        " Level=" + save.playerLevel);
                }
            },
            error =>
            {
                Debug.LogError("读取存档列表失败: " + error);
            }));
        },
        error =>
        {
            statusText.text = "登录失败";
            Debug.LogError(error);
        });
    }
}
public static class Session
{
    public static int PlayerId;
    public static string UserName;
    public static int SaveId;
    public static string token;
}
