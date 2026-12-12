using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SaveSlotUI : MonoBehaviour,IPointerClickHandler
{
    public SaveSummaryDto CloudSave=>cloudSave;
    [SerializeField] private int slotIndex;
    [SerializeField] private Button slotButton;
    [SerializeField] private TMP_Text slotTitle;
    [SerializeField] private TMP_Text slotInfo;
    private SaveSlotsCanvas owner;
    private SaveSummaryDto cloudSave;
    private bool cloudMode;
    public void Bind(SaveSlotsCanvas owner,int slot)
    {
        this.owner = owner;
        slotIndex = slot;
        slotButton.onClick.RemoveAllListeners();
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        if (owner == null) return;
        if (cloudMode)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                owner.OnCloudSlotClicked(slotIndex);
            else if(eventData.button==PointerEventData.InputButton.Right)
                owner.RequestDeleteCloud(slotIndex);
            return;
        }
        if (eventData.button == PointerEventData.InputButton.Left)
            owner.OnslotClicked(slotIndex);
        else if (eventData.button == PointerEventData.InputButton.Right)
            owner.RequestDelete(slotIndex);
    }
    public void SetCloudSave(SaveSummaryDto save)
    {
        cloudSave = save;
        cloudMode = true;
        Refresh();
    }
    public void ResetToLocal()
    {
        cloudSave=null;
        cloudMode=false;
        Refresh();
    }
    public void Refresh()
    {
       slotTitle.text=$"Slot{slotIndex+1}";
        if (cloudMode)
        {
            if (cloudSave == null)
            {
                slotInfo.text = "空  新建游戏";
                return;
            }
            string time = cloudSave.savedAt;
            if(DateTime.TryParse(time,out DateTime dateTime))
            {
                time=dateTime.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
            }
            slotInfo.text =
            $"{cloudSave.sceneName} " +
            $"Lv.{cloudSave.playerLevel} " +
            time;
            return;
        }
        if (SaveManager.Instance == null)
        {
            slotInfo.text = "Loading...";
            return;
        }
        SaveData data = SaveManager.Instance.ReadSlot(slotIndex);
        bool hasSave=data!=null;
        slotInfo.text= hasSave ? $"{data.sceneName}\n{data.savedAt}":"空  新建游戏";
    }
}
