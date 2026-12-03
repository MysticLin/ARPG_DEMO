using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BootMenu : MonoBehaviour
{
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private SaveSlotsCanvas saveSlotsCanvas;
    [SerializeField] private string firstScene = "RPG";
    [SerializeField] private ConfirmDialog confirmDialog;
    [SerializeField] private ApiClient api;
    private bool startingNewGame;
    [Header("只在 Boot 隐藏的游戏 HUD")]
    [SerializeField] private GameObject[] gameplayHud;

    private static readonly string[] HudNames =
    {
        "PlayerUI",
        "InventoryCanvas",
        "ExpCanvas",
        "MenuBar",
        "StatsCanvas",
        "SkillsCanvas",
        "QuestCanvas",
        "ShopCanvas",
    };

    private readonly List<GameObject> hiddenHud = new();

    private void Awake()
    {
        transform.localScale = Vector3.one;
        HideGameplayHud();
    }

    private void Start()
    {
        newGameButton.onClick.AddListener(NewGame);
        continueButton.onClick.AddListener(ContinueGame);
        quitButton.onClick.AddListener(Quit);
        if(api==null)
            api=FindObjectOfType<ApiClient>();
    }

    private void OnDestroy()
    {
        RestoreHiddenHud();
    }

    private void HideGameplayHud()
    {
        if (gameplayHud != null && gameplayHud.Length > 0)
        {
            foreach (GameObject hud in gameplayHud)
                Hide(hud);
        }
        else
        {
            foreach (string hudName in HudNames)
                Hide(GameObject.Find(hudName));
        }

        // Boot 里连角色一起隐藏，开始游戏时再恢复。
        Hide(GameObject.FindGameObjectWithTag("Player"));
    }

    private void RestoreHiddenHud()
    {
        foreach (GameObject hud in hiddenHud)
        {
            if (hud != null)
                hud.SetActive(true);
        }

        hiddenHud.Clear();
    }

    // 读档/开始游戏前调用，确保 Player 已经激活，
    // 否则 SceneLoader 按 Tag 找不到角色，出生点会失效。
    public void RestoreForGameplay()
    {
        RestoreHiddenHud();
    }

    private void Hide(GameObject hud)
    {
        if (hud == null || !hud.activeSelf)
            return;

        hiddenHud.Add(hud);
        hud.SetActive(false);
    }

    public void NewGame()
    {
        if (startingNewGame) return;
        StartCoroutine(NewGameRoutine());
    }
    private IEnumerator NewGameRoutine()
    {
        if (Session.PlayerId <= 0)
        {
            Debug.LogError("还没有登录");
            yield break;
        }
        startingNewGame = true;
        SaveListResponse list = null;
        string error = null;
        yield return api.GetSaveList(
            Session.PlayerId,
            result => list = result,
            err => error = err);
        if (error != null)
        {
            startingNewGame=false;
            Debug.LogError("读取存档列表失败: " + error);
            yield break;
        }
        SaveSummaryDto existing = null;
        bool[] usedSlots = new bool[SaveManager.SlotCount];

        if (list != null && list.saves != null)
        {
            foreach (var save in list.saves)
            {
                if (save.slotIndex >= 0 &&
                    save.slotIndex < SaveManager.SlotCount)
                {
                    usedSlots[save.slotIndex] = true;
                }

                if (save.slotIndex == 0)
                    existing = save;
            }
        }

        int emptySlot = -1;
        for (int i = 0; i < usedSlots.Length; i++)
        {
            if (!usedSlots[i])
            {
                emptySlot = i;
                break;
            }
        }

        if (emptySlot >= 0)
        {
            yield return CreateCloudSave((byte)emptySlot);
            yield break;
        }

        if (existing == null && list != null && list.saves != null &&
            list.saves.Length > 0)
        {
            existing = list.saves[0];
        }

        if (existing != null)
        {
            if (confirmDialog != null)
            {
                confirmDialog.Show(
                    $"开始一个新游戏？存档{existing.slotIndex + 1}将被覆盖",
                    () => StartCoroutine(ResetCloudSave(existing)),
                    () => startingNewGame = false);
                yield break;
            }

            yield return ResetCloudSave(existing);
            yield break;
        }

        startingNewGame = false;
        Debug.LogError("没有可用存档槽");
    }
    private IEnumerator CreateCloudSave(byte slotIndex)
    {
        CreateSaveResponse created = null;
        string error=null;
        yield return api.CreateSave(Session.PlayerId, slotIndex, firstScene, "Boot",
            result => created = result,
            err => error = err);
        if (error != null || created == null)
        {
            startingNewGame=false;
            Debug.LogError("创建云存档失败: " + error);
            yield break;
        }
        Session.SaveId = created.saveId;
        StartLocalNewGame(slotIndex);
    }
    private IEnumerator ResetCloudSave(SaveSummaryDto existing)
    {
        FullSaveRequest request = BuildDefaultSaveRequest(
            existing.saveId,
            (byte)existing.slotIndex);
        string error=null;
        yield return api.PutFullSave(
            existing.saveId, request,
            result =>
            {
                Session.SaveId = existing.saveId;
            },
            err => error = err);
        if (error != null)
        {
            startingNewGame = false;
            Debug.LogError("重置云存档失败: " + error);
            yield break;
        }
        StartLocalNewGame((byte)existing.slotIndex);
    }
    private FullSaveRequest BuildDefaultSaveRequest(int saveId, byte slotIndex)
    {
        return new FullSaveRequest
        {
            save = new SaveDto
            {
                saveId = saveId,
                playerId = Session.PlayerId,
                slotIndex = slotIndex,
                sceneName = firstScene,
                spawnId = "Boot",
                playerX = 0,
                playerY = 0,
                playerElevation = 0,
                currentHealth = 100,
                maxHealth = 100,
                gold = 0,
                playerLevel = 1,
                experience = 0,
                skillPoints = 0,
                dataVersion = SaveManager.CurrentVersion,
                savedAt = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm")
            },
            inventory = new InventoryDto[0],
            skills = new SkillDto[0],
            quests = new QuestDto[0],
            world = new WorldDto[0]
        };
    }
    private void StartLocalNewGame(byte slotIndex)
    {
        startingNewGame = false;
        SaveManager.Instance.SelectSlot(slotIndex);
        SaveManager.Instance.DeleteSlot(slotIndex);
        WorldStateManager.Instance?.Clear();
        Load(firstScene, "Boot");
    }
    public void ContinueGame()
    {
        if(saveSlotsCanvas!=null)
            saveSlotsCanvas.Show();
    }
   private void Load(string sceneName,string spawnId)
    {
        // 场景加载时角色必须是激活状态，SceneLoader 才能按 Tag 找到并设置出生点。
        RestoreHiddenHud();

        if (SceneLoader.Instance != null)
            SceneLoader.Instance.LoadScene(sceneName, spawnId);
        else
            SceneManager.LoadScene(sceneName);
    }
    public void Quit()
    {
        Application.Quit();
    }
}
