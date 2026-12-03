using System.Collections;
using System.Collections.Generic;
using System.Net.NetworkInformation;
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
    private void Start()
    {
        if(api==null)
            api=FindObjectOfType<ApiClient>();
        ShowLoginPanel();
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
