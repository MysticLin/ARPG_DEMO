using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Unity.VisualScripting;
using UnityEngine;

public static class CloudSaveMapper
{
  public static SaveData ToSaveData(FullSaveResponse full)
    {
        if(full==null||full.save==null)
            return null;
        var save=full.save;
        var data = new SaveData
        {
            sceneName = save.sceneName,
            spwanId = save.spawnId,
            version = SaveManager.CurrentVersion,
            playerX = save.playerX,
            playerY = save.playerY,
            playerElevation = save.playerElevation,
            savedAt = save.savedAt,
            currentHealth = save.currentHealth,
            maxHealth = save.maxHealth,
            gold = save.gold,
            hasSlotIndex = true,
            hasProgression = true,
            level = save.playerLevel,
            currentExp = save.experience,
            expToLevel = CalculateExpToLevel(save.playerLevel),
            skillPoints = save.skillPoints,
            skills = new List<SkillSaveEntry>(),
            items = new List<ItemSaveEntry>(),
            activeQuests = new List<QuestSaveEntry>(),
            completedQuestIds = new List<string>(),
            worldStates = new List<SceneWorldState>()
        };
        //背包
        int quickbarCount = InventoryManager.Instance != null ? InventoryManager.Instance.QuickbarSlotCount
            : 0;
        if (full.inventory != null)
        {
            foreach(var slot in full.inventory)
            {
                int localSlot=slot.containerType==0?slot.slotIndex
                    :quickbarCount+slot.slotIndex;
                data.items.Add(new ItemSaveEntry
                {
                    itemId = slot.itemId,
                    quantity = slot.quantity,
                    slotIndex = localSlot
                });
            }
        }
        //技能
        if (full.skills != null)
        {
           foreach(var skill in full.skills)
            {
                data.skills.Add(new SkillSaveEntry
                {
                    skillId = skill.skillId,
                    level = skill.level,
                    unlocked = skill.unlocked
                });
            }
        }
        //任务
        if (full.quests != null)
        {
            foreach(var quest in full.quests)
            {
                if (quest.status == 3)
                {
                    data.completedQuestIds.Add(quest.questId);
                }
                else if (quest.status == 1 || quest.status == 2)
                {
                    data.activeQuests.Add(new QuestSaveEntry
                    {
                        questId = quest.questId,
                        objectiveProgress = new[] { quest.progress }
                    });
                }
            }
        }
        //世界状态
        if (full.world != null)
        {
            var byScene = new Dictionary<string, SceneWorldState>();
            foreach(var state in full.world)
            {
                if(!byScene.TryGetValue(state.sceneName,out var sceneState))
                {
                    sceneState = new SceneWorldState
                    {
                        sceneName = state.sceneName
                    };
                    byScene[state.sceneName]=sceneState;
                }
                if (state.objectId.StartsWith("enemy_"))
                    sceneState.deadEnemyIds.Add(state.objectId);
                else
                    sceneState.removedLootIds.Add(state.objectId);
            }
            data.worldStates.AddRange(byScene.Values);
        }
        return data;
    }
    private static int CalculateExpToLevel(int playerLevel)
    {
        int exp = 10;
        for (int i = 1; i < playerLevel; i++)
            exp = Mathf.RoundToInt(exp * 1.2f);
        return Mathf.Max(1, exp);
    }
    public static FullSaveRequest ToFullSaveRequest(SaveData data)
    {
        var request = new FullSaveRequest
        {
            save = new SaveDto
            {
                saveId = Session.SaveId,
                playerId = Session.PlayerId,
                slotIndex = SaveManager.Instance.CurrentSlot,
                sceneName = data.sceneName,
                spawnId = data.spwanId,
                playerX = data.playerX,
                playerY = data.playerY,
                playerElevation = data.playerElevation,
                currentHealth = data.currentHealth,
                maxHealth = data.maxHealth,
                gold = data.gold,
                playerLevel = data.level,
                experience = data.currentExp,
                skillPoints = data.skillPoints,
                dataVersion = SaveManager.CurrentVersion,
                savedAt = data.savedAt
            },
            inventory = BuildInventory(data),
            skills = BuildSkills(data),
            quests = BuildQuests(data),
            world = BuildWorld(data),
        };
        return request;
    }
    private static InventoryDto[] BuildInventory(SaveData data)
    {
        var list=new List<InventoryDto>();
        int quickbar=InventoryManager.Instance!=null?InventoryManager.Instance
            .QuickbarSlotCount : 0;
        if (data.items != null)
        {
            foreach(var item in data.items)
            {
                bool isQuickbar = item.slotIndex < quickbar;
                list.Add(new InventoryDto
                {
                    containerType = isQuickbar ? 0 : 1,
                    slotIndex=isQuickbar?
                    item.slotIndex
                    :item.slotIndex-quickbar,
                    itemId=item.itemId,
                    quantity=item.quantity,
                });
            }
        }
        return list.ToArray();
    }
    private static SkillDto[] BuildSkills(SaveData data)
    {
        var list = new List<SkillDto>();
        if (data.skills != null)
        {
            foreach(var skill in data.skills)
            {
                list.Add(new SkillDto
                {
                    skillId = skill.skillId,
                    level = skill.level,
                    unlocked = skill.unlocked
                });
            }
        }
        return list.ToArray();
    }
    private static QuestDto[] BuildQuests(SaveData data)
    {
        var list = new List<QuestDto>();
        if (data.activeQuests != null)
        {
            foreach(var quest in data.activeQuests)
            {
                int progress = quest.objectiveProgress != null &&
                             quest.objectiveProgress.Length > 0 ?
                             quest.objectiveProgress[0]
                             : 0;
                list.Add(new QuestDto
                {
                    questId = quest.questId,
                    status = 1,
                    progress = progress,
                });
            }
        }
        if (data.completedQuestIds != null)
        {
            foreach(string questId in data.completedQuestIds)
            {
                list.Add(new QuestDto
                {
                    questId = questId,
                    status = 3,
                    progress = 0,
                });
            }
        }
        return list.ToArray();
    }
    private static WorldDto[] BuildWorld(SaveData data)
    {
        var list = new List<WorldDto>();
        if(data.worldStates==null)
            return list.ToArray();  
        foreach(var scene in data.worldStates)
        {
            if (scene.deadEnemyIds != null)
            {
                foreach(string id in scene.deadEnemyIds)
                {
                    list.Add(new WorldDto
                    {
                        sceneName = scene.sceneName,
                        objectId = id,
                        state = 1
                    });
                }
            }
            if (scene.removedLootIds != null)
            {
                foreach(string id in scene.removedLootIds)
                {
                    list.Add(new WorldDto
                    {
                        sceneName = scene.sceneName,
                        objectId = id,
                        state = 1
                    });
                }
            }
        }
        return list.ToArray();
    }
}
