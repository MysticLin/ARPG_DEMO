# ARPG_DEMO

一款用 Unity 2022.3 制作的 2D 俯视角 ARPG 个人项目：探索、战斗、任务、背包商店、技能树一应俱全，带本地 + 云端双存档。当前版本 **v1.0.2**，项目已冻结，作为求职作品集展示。

## 快速试玩（推荐）

不想克隆工程的话，直接下载 [v1.0.2 Windows 试玩包](https://github.com/MysticLin/ARPG_DEMO/releases/tag/v1.0.2-demo)。

解压后双击 `ARPGDemo.exe`，点「离线游玩」即可开始，无需登录和后端。

## 玩法一览

- **探索与任务**：与 NPC 对话接取任务，对话内容会根据任务进度、对话历史和到访过的地点动态变化
- **战斗**：弓箭远程战斗，带对象池、顿帧、伤害飘字、屏幕震动等打击反馈；敌人是 7 状态状态机 AI（巡逻 / 追击 / 攻击 / 击退 / 搜索 / 脱战回拉）
- **成长**：经验与属性系统 + 技能树（火 / 冰 / 雷 / 毒四系 + 基础属性强化）
- **背包与商店**：格子背包、装备切换、掉落拾取、商店买卖，物品数据由 ScriptableObject 配置
- **世界**：基于 Tilemap 网格的 A* 寻路（敌人与 NPC 共用），支持高低两层地形——上下桥、跨层寻路、按脚底 Y 排序
- **存档**：本地 JSON 存档 3 槽；登录后可经后端 API 同步云存档（技能解锁状态一并同步）

## 操作

| 按键 | 功能 |
| --- | --- |
| WASD / 方向键 | 移动 |
| 鼠标 | 瞄准与射击 |
| B | 打开 / 关闭背包 |
| Esc | 关闭最上层窗口 / 暂停 |

## 运行方式

1. 用 **Unity 2022.3.62f3** 打开本工程
2. 构建场景顺序已配置好：入口是 `Assets/Scenes/Boot.unity`（登录 / 主菜单），之后进入 `Assets/Scenes/RPG.unity`（主世界）
3. 直接运行 Boot 场景即可游玩；不登录也能玩，登录只影响云存档同步

## 技术架构

脚本位于 `Assets/scripts`，共 91 个、约 8200 行，按系统分模块，五层结构：

```
启动层    Boot 场景：BootLogin（登录）→ BootMenu（主菜单）→ BootLoader（按存档决定落点场景）
持久层    PersistentRoot 跨场景常驻：GameManager / SaveManager / ApiClient / PauseService / SceneLoader
数据层    ScriptableObject 驱动：ItemSO / DialogueSO / QuestSO / SkillSO / LocationSO / ActorSO
玩法层    Player / Enemy（状态机 AI）/ NPC / Quest / SkillTree / 背包商店 / World（A* 寻路）/ 高度层
表现层    UIWindowManager 窗口栈统一管理 UI；Health / HitStop / 伤害飘字等战斗反馈
```

几个值得一提的实现：

- **血量与背包重构为纯 C# 模型 + 事件**，逻辑与 UI 解耦，可独立测试
- **A\* 寻路**为自研 Tilemap 网格实现：八方向、Chebyshev 启发、斜走需两侧正交格可走；按高度层拆分寻路图，敌人与 NPC 共用同一服务
- **世界状态持久化**：捡过的掉落、击杀的敌人跨场景、跨存档不刷新
- **引用计数暂停**：任意窗口打开即暂停，全部关闭才恢复，多窗口叠加不冲突

## 关于云存档后端

云存档依赖一个独立的后端服务（默认 `http://localhost:5174`，接口为 `/api/auth/*`、`/api/players/:id/saves`、`/api/saves/:id/full`），**后端代码不在本仓库内**。没有后端时游戏可正常离线游玩，仅云同步不可用；`ApiClient` 的 `baseUrl` 可在 Inspector 中修改。

## 版本状态

- v1.0.2（2026-12-12）：增加离线入口、断网回退、防串档，调整白布遮罩
- v1.0-demo（2026-12-09）：`feat/database` 分支合并入 `main` 后冻结
- 开发环境：Unity 2022.3.62f3、Cinemachine 2.10.7、TextMesh Pro
