using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SaveSlotsCanvas : MonoBehaviour
{
    [SerializeField] private SaveSlotUI[] slots;
    [SerializeField] private GameObject bootMenuCanvas;
    [SerializeField] private ConfirmDialog confirmDialog;
    [SerializeField] private ApiClient api;
    private bool bound;
    private void Awake()
    {
        transform.localScale = Vector3.one;
    }
    private void OnEnable()
    {
        if(SaveManager.Instance==null)
            return;
        BindSlots();
        RefreshAll();
        StartCoroutine(LoadCloudSaves());
    }
    public void Show()
    {
        gameObject.SetActive(true);
        if(bootMenuCanvas!=null)
            bootMenuCanvas.SetActive(false);
        BindSlots();
        RefreshAll();
    }
    public void Hide()
    {
        gameObject.SetActive(false);
        if (bootMenuCanvas != null)
            bootMenuCanvas.SetActive(true);
    }
    private void BindSlots()
    {
        if (bound || slots == null) return;
        bound= true;
        for(int i=0;i<slots.Length;i++)
            slots[i].Bind(this, i);
    }
    private void RefreshAll()
    {
        if (slots == null) return;
        for(int i = 0; i < slots.Length; i++) 
            slots[i].Refresh();
    }
    private void ResetSlotsToLocal()
    {
        if (slots == null) return;
        for(int i=0;i<slots.Length;i++)
            slots[i].ResetToLocal();
    }
    public void RequestDelete(int slot)
    {
        if (SaveManager.Instance == null || !SaveManager.Instance.HasSaveInSlot(slot))
            return;
        if (confirmDialog == null)
        {
            DeleteSlot(slot);
            return;
        }
        confirmDialog.Show($"Delete Slot {slot + 1}?", () => DeleteSlot(slot));
    }
    public void DeleteSlot(int slot)
    {
        SaveManager.Instance.DeleteSlot(slot);
        RefreshAll();
    }
    public void OnslotClicked(int slot)
    {
        if (SaveManager.Instance == null) return;
        //有文件读不出来时候不删档、不新建，提示
        if(SaveManager.Instance.HasSaveFile(slot)&&
            !SaveManager.Instance.HasSaveInSlot(slot))
        {
            Debug.LogError($"存档槽{slot + 1}版本不兼容或已损毁，没做出修改");
            return;
        }
        RestoreBootHud();
        Session.SaveId = 0;

        if (SaveManager.Instance.HasSaveInSlot(slot))
        {
            SaveManager.Instance.LoadAndReload(slot);
            return;
        }
        SaveManager.Instance.SelectSlot(slot);
        SaveManager.Instance.DeleteSlot(slot);
        if (SceneLoader.Instance != null)
            SceneLoader.Instance.LoadScene("RPG", "Boot");
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene("RPG");
    }
    public void OnCloudSlotClicked(int slot)
    {
        if (slots == null || slot < 0 || slot >= slots.Length) return;
        SaveSummaryDto summary = slots[slot].CloudSave;
        if (summary == null) return;
        StartCoroutine(LoadCloudSave(summary));
    }
    public void RequestDeleteCloud(int slot)
    {
        if(slots==null||slot<0||slot>=slots.Length)
            return;
        SaveSummaryDto summary = slots[slot].CloudSave;
        if(summary==null)return;
        if (confirmDialog != null)
        {
            confirmDialog.Show("删除这个云存档?", () => StartCoroutine(DeleteCloudSave(summary)));
            return;
        }
        StartCoroutine(DeleteCloudSave(summary));
    }
    private IEnumerator LoadCloudSave(SaveSummaryDto summary)
    {
        if(api==null)api=FindObjectOfType<ApiClient>();
        yield return api.GetFullSave(summary.saveId, full =>
        {
            SaveData data = CloudSaveMapper.ToSaveData(full);
            if (data == null)
            {
                Debug.LogError("云存档转换失败");
                return;
            }
            RestoreBootHud();
            Session.SaveId=summary.saveId;
            SaveManager.Instance.LoadFromCloud(summary.slotIndex, data);
        },
        error =>
        {
            Debug.LogError("读取云存档失败: " + error);
        });

    }

    private void RestoreBootHud()
    {
        BootMenu bootMenu = bootMenuCanvas != null
            ? bootMenuCanvas.GetComponent<BootMenu>()
            : FindObjectOfType<BootMenu>(true);

        bootMenu?.RestoreForGameplay();
    }
    private IEnumerator LoadCloudSaves()
    {
        if (api == null)
            api = FindObjectOfType<ApiClient>();
        if (api == null || Session.PlayerId <= 0)
        {
            ResetSlotsToLocal();
            yield break;
        }
        yield return api.GetSaveList(Session.PlayerId, list =>
        {
            var bySlot = new Dictionary<int, SaveSummaryDto>();
            if (list.saves != null)
            {
                foreach (var save in list.saves)
                    bySlot[save.slotIndex] = save;
            }
            for (int i = 0; i < slots.Length; i++)
            {
                bySlot.TryGetValue(i, out var save);
                slots[i].SetCloudSave(save);
            }
        },
        error =>
        {
            Debug.LogError("读取云存档列表失败: " + error);
            ResetSlotsToLocal();
        });
    }
    private IEnumerator DeleteCloudSave(SaveSummaryDto summary)
    {
        if(api==null)
            api = FindObjectOfType<ApiClient>();
        yield return api.DeleteSave(summary.saveId, result =>
        {
            Debug.Log("云存档删除成功: " + result.message);
            if (Session.SaveId == summary.saveId)
                Session.SaveId = 0;
            StartCoroutine(LoadCloudSaves());
        },
        error =>
        {
            Debug.LogError("云存档删除失败: " + error);
        });
    }
}
