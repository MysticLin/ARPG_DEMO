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

    [Header("只在 Boot 隐藏的游戏 HUD")]
    [SerializeField] private GameObject[] gameplayHud;

    private static readonly string[] HudNames =
    {
        "PlayerUI",
        "InventoryCanvas",
        "ExpCanvas",
        "MenuBar",
    };

    private readonly List<GameObject> hiddenHud = new();

    private void Awake()
    {
        // 防止场景里 Canvas 被缩成 0 后菜单完全不可见。
        transform.localScale = Vector3.one;

        HideGameplayHud();
    }

    private void Start()
    {
        newGameButton.onClick.AddListener(NewGame);
        continueButton.onClick.AddListener(ContinueGame);
        quitButton.onClick.AddListener(Quit);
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
        if (SaveManager.Instance == null) return;
        if (SaveManager.Instance.HasSaveInSlot(0))
        {
            if (confirmDialog != null)
            {
                confirmDialog.Show("Start a new game? Slot 1 will be overwritten.",NewGameConfirmed);
                return;
            }
        }
        NewGameConfirmed();
    }
    private void NewGameConfirmed()
    {
        SaveManager.Instance.SelectSlot(0);
        SaveManager.Instance.DeleteSlot(0);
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
