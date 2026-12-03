using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class ApiTester : MonoBehaviour
{
    [SerializeField] private string baseUrl = "http://localhost:5174";
    private ApiClient api;
    private void Start()
    {
        api=GetComponent<ApiClient>();
        StartCoroutine(TestLogin());
    }
    private IEnumerator TestLogin()
    {
        yield return api.Login("alice", "123456", login =>
        {
            Debug.Log("登录成功，PlayerId = " + login.playerId);
            StartCoroutine(api.GetFullSave(1, save =>
            {
                Debug.Log("读档成功");
                Debug.Log("场景: " + save.save.sceneName);
                Debug.Log("等级: " + save.save.playerLevel);
                Debug.Log("金币: " + save.save.gold);
                save.save.gold += 10;
                save.save.playerLevel = 4;
                var payload = new FullSaveRequest
                {
                    save = save.save,
                    inventory = save.inventory,
                    skills = save.skills,
                    quests = save.quests,
                    world = save.world
                };
                StartCoroutine(api.PutFullSave(1, payload, result =>
                {
                    Debug.Log("保存成功: " + result.message);
                    Debug.Log("背包数: " + result.inventory);
                    Debug.Log("技能数: " + result.skills);
                    Debug.Log("任务数: " + result.quests);
                    Debug.Log("世界状态数: " + result.world);
                },
                error =>
                {
                    Debug.LogError("保存失败: " + error);
                }));
                Debug.Log("背包数量: " + save.inventory.Length);
                Debug.Log("技能数量: " + save.skills.Length);
                Debug.Log("任务数量: " + save.quests.Length);
                Debug.Log("世界状态数量: " + save.world.Length);
            },
            error => { Debug.LogError("读档失败: " + error); }));
        }, error => { Debug.LogError("登录失败: " + error); });
    }
    private IEnumerator TestApi()
    {
        var loginBody = new LoginRequest
        {
            userName = "alice",
            password = "123456"
        };
        string json=JsonUtility.ToJson(loginBody);
        using UnityWebRequest loginRequest = new UnityWebRequest(
            baseUrl + "/api/auth/login", "POST");
        byte[] body=Encoding.UTF8.GetBytes(json);
        loginRequest.uploadHandler=new UploadHandlerRaw(body);
        loginRequest.downloadHandler = new DownloadHandlerBuffer();
        loginRequest.SetRequestHeader("Content-Type", "application/json");
        yield return loginRequest.SendWebRequest();
        if (loginRequest.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("登录失败: " + loginRequest.error);
            Debug.LogError(loginRequest.downloadHandler.text);
            yield break;
        }
        Debug.Log("登录返回: " + loginRequest.downloadHandler.text);
        LoginResponse login = JsonUtility.FromJson<LoginResponse>(
            loginRequest.downloadHandler.text);
        Debug.Log("PlayerId = " + login.playerId);
        using UnityWebRequest saveRequest = UnityWebRequest.Get(baseUrl + "/api/saves/1/full");
        yield return saveRequest.SendWebRequest();
        if (saveRequest.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("读档失败: " + saveRequest.error);
            Debug.LogError(saveRequest.downloadHandler.text);
            yield break;
        }
        Debug.Log("读档返回: " + saveRequest.downloadHandler.text);
    }
    [Serializable]
    private class LoginRequest
    {
        public string userName;
        public string password;
    }
    [Serializable]
    private class LoginResponse
    {
        public int playerId;
        public string userName;
        public string lastLoginAt;
    }
}
