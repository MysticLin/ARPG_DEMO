using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class ExpManager : MonoBehaviour
{
    public int level;
    public int currentExp;
    public int expToLevel = 10;
    public float expGrowthMultiplier = 1.2f;
    public Slider expSlider;
    public TMP_Text currentLevelText;

    public static event Action<int> OnLevelUp;
    private void Start()
    {
        if (level <= 0)
            level = 1;
        UpdateUI();
    }
    private void Update()
    {
        //if (Input.GetKeyDown(KeyCode.Return))
        //{
        //    GainExperience(2);
        //}
    }
    private void OnEnable()
    {
        Enemy_Health.OnMonsterDefeated += GainExperience;
        InventoryManager.OnExperienceGained += GainExperience;
    }
    private void OnDisable()
    {
        Enemy_Health.OnMonsterDefeated -= GainExperience;
        InventoryManager.OnExperienceGained -= GainExperience;
    }
    public void GainExperience(int amount)
    {
        currentExp += amount;
        if (currentExp >= expToLevel)
        {
            LevelUp();
        }
        UpdateUI();
    }
    private void LevelUp()
    {
        level++;
        currentExp-=expToLevel;
        expToLevel=Mathf.RoundToInt(expToLevel*expGrowthMultiplier);
        OnLevelUp?.Invoke(1);
    }
    public void UpdateUI()
    {
        expSlider.maxValue = expToLevel;
        expSlider.value = currentExp;
        currentLevelText.text = "Level:" + level;
    }
    public void RestoreProgression(int savedLevel,int savedCurrentExp,int savedExpToLevel)
    {
        level = Mathf.Max(1, savedLevel);
        currentExp = Mathf.Max(0, savedCurrentExp);
        expToLevel = Mathf.Max(1, savedExpToLevel);
        UpdateUI();
    }
}
