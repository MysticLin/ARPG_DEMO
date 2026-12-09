using JetBrains.Annotations;
using System;
using System.Collections;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class ApiClient : MonoBehaviour
{
    [SerializeField] private string baseUrl = "http://localhost:5174";
    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }
    public IEnumerator Login(string userName,string password,Action<LoginResponse> onSuccess
        ,Action<string> onError)
    {
        var body = new LoginRequest
        {
            userName= userName,
            password= password, 
        };
        string json=JsonUtility.ToJson(body);
        yield return Send<LoginResponse>("/api/auth/login","POST",json,onSuccess,onError);
    }
    public IEnumerator GetFullSave(int saveId,Action<FullSaveResponse> onSuccess,
        Action<string> onError)
    {
        yield return Send<FullSaveResponse>("/api/saves/" + saveId + "/full",
            "GET", null, onSuccess, onError);
    }
    public  IEnumerator PutFullSave(int saveId,FullSaveRequest payload,
        Action<SaveResult> onSuccess,Action<string> onError)
    {
        string json=JsonUtility.ToJson(payload);
        yield return Send<SaveResult>("/api/saves/" + saveId + "/full", "PUT", json
            , onSuccess, onError);
    }
    public IEnumerator GetSaveList(int playerId,Action<SaveListResponse> onSuccess,
        Action<string> onError)
    {
        yield return Send<SaveListResponse>("/api/players/" + playerId + "/saves",
            "GET", null, onSuccess, onError);
    }
    public IEnumerator CreateSave(int playerId,byte slotIndex,string sceneName,
        string spawnId,Action<CreateSaveResponse> onSuccess
        ,Action<string> onError)
    {
        var body = new CreateSaveRequest
        {
            slotIndex = slotIndex,
            sceneName = sceneName,
            spawnId = spawnId,
        };
        string json=JsonUtility.ToJson(body);
        yield return Send<CreateSaveResponse>(
            "/api/players/" + playerId + "/saves",
            "POST", json, onSuccess, onError);
    }
    public IEnumerator DeleteSave(int saveId,Action<DeleteSaveResponse> onSuccess,
        Action<string> onError)
    {
        yield return Send<DeleteSaveResponse>("/api/saves/" + saveId,
            "DELETE", null, onSuccess, onError);
    }
    public IEnumerator Register(string userName,string password,Action<RegisterResponse>
        onSuccess,Action<string> onError)
    {
        var body = new RegisterRequest
        {
            userName = userName,
            password = password
        };
        string json=JsonUtility.ToJson(body);
        yield return Send<RegisterResponse>(
            "/api/auth/register",
            "POST", json, onSuccess, onError);
    }
    private IEnumerator Send<T>(string path,string method,string json,Action<T> onSuccess,
        Action<string> onError)
    {
        using UnityWebRequest request = new UnityWebRequest(baseUrl + path, method);
        if (!string.IsNullOrEmpty(Session.token))
        {
            request.SetRequestHeader(
                "Authorization",
                "Bearer " + Session.token);
        }
        request.downloadHandler = new DownloadHandlerBuffer();
        if (!string.IsNullOrEmpty(json))
        {
            byte[] body=Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(body);
            request.SetRequestHeader("Content-Type","application/json");
        }
        yield return request.SendWebRequest();
        string text = request.downloadHandler.text;
        if (request.result != UnityWebRequest.Result.Success)
        {
            onError?.Invoke(request.error + "\n" + text);
            yield break;
        }
        T result;
        try
        {
            result = JsonUtility.FromJson<T>(text);
        }
        catch(Exception exception)
        {
            onError?.Invoke("JSON 解析失败: " + exception.Message + "\n" + text);
            yield break;
        }
        onSuccess?.Invoke(result);
    }

}
[Serializable]
public class LoginRequest
{
    public string userName;
    public string password;
}
[Serializable]
public class LoginResponse
{
    public int playerId;
    public string userName;
    public string lastLoginAt;
    public string token;
}
[Serializable]
public class FullSaveResponse
{
    public SaveDto save;
    public PlayerDto player;
    public InventoryDto[] inventory;
    public SkillDto[] skills;
    public QuestDto[] quests;
    public WorldDto[] world;
}
[Serializable]
public class SaveDto
{
    public int saveId;
    public int playerId;
    public int slotIndex;
    public string sceneName;
    public string spawnId;
    public float playerX;
    public float playerY;
    public int playerElevation;
    public int currentHealth;
    public int maxHealth;
    public int gold;
    public int playerLevel;
    public int experience;
    public int skillPoints;
    public int dataVersion;
    public string savedAt;
}
[Serializable]
public class PlayerDto
{
    public int playerId;
    public string userName;
    public string createdAt;
    public string lastLoginAt;  
}
[Serializable]
public class InventoryDto
{
    public int containerType;
    public int slotIndex;
    public string itemId;
    public string itemName;
    public int quantity;
}
[Serializable]
public class SkillDto
{
    public string skillId;
    public string skillName;
    public int level;
    public bool unlocked;
    public int maxLevel;
}
[Serializable]
public class QuestDto
{
    public string questId;
    public string title;
    public int status;
    public int progress;
    public string updateAt;
}
[Serializable]
public class WorldDto
{
    public int saveId;
    public string sceneName;
    public string objectId;
    public int state;
    public string updatedAt;
}
[Serializable]
public class SaveSummaryDto
{
    public int saveId;
    public int slotIndex;
    public string sceneName;
    public string spawnId;
    public int playerLevel;
    public int currentHealth;
    public int maxHealth;
    public int gold;
    public string savedAt;
}

[Serializable]
public class FullSaveRequest
{
    public SaveDto save;
    public InventoryDto[] inventory;
    public SkillDto[] skills;
    public QuestDto[] quests;
    public WorldDto[] world;
}
[Serializable]
public class SaveResult
{
    public string message;
    public int inventory;
    public int skills;
    public int quests;
    public int world;
}
[Serializable]
public class SaveListResponse
{
    public SaveSummaryDto[] saves;
}
[Serializable]
public class CreateSaveRequest
{
    public int slotIndex;
    public string sceneName;
    public string spawnId;
}
[Serializable]
public class CreateSaveResponse
{
    public int saveId;
    public int playerId;
    public int slotIndex;
}
[Serializable]
public class DeleteSaveResponse
{
    public string message;
}
[Serializable]
public class RegisterRequest
{
    public string userName;
    public string password;
}
[Serializable]
public class RegisterResponse
{
    public int playerId;
    public string userName;
}
