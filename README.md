# Messenger · 骑砍2 信使

> 在**百科的角色页**点一下，花钱派信使去找你见过的人；过几天信使到达后，直接和对方**远程对话**（原版对话树）。

- 游戏版本：Mount & Blade II: Bannerlord **v1.5.7**
- 依赖：**无**（不用 Harmony）
- 平台：单人战役
- 许可证：MIT

## 使用

1. 启动器勾选 `Messenger - 信使`；
2. 按 `N` 打开百科 → 角色页，选一个**你见过**的人；
3. 屏幕右下角出现 **「派信使 Messenger」**（没见过的人按钮提示“还没见过”）；
4. 点它 → 确认框显示距离、预计天数、费用；
5. 确认后扣钱，信使出发；
6. `X` 天后（游戏日）对方可会面 → **自动打开原版对话**；不可会面 → 弹窗说明原因并**退还一半费用**。

## 费用与时间

```
费用 = (150 + 距离/50 × 80) × 身份系数 × 敌国系数 × 关系折扣
时间 = 1 + 距离/200 天（最多 12 天，敌国 +1 天）
```

| 项 | 规则 |
| --- | --- |
| 身份系数 | 普通领主 1.0、家族领袖 1.5、君主 3.0 |
| 敌国 | 费用 ×2、时间 +1 天 |
| 关系折扣 | 关系 > 0 时每点 -1%，最多 -25% |
| 最低费用 | 100 金 |

示例：

| 距离 | 普通领主 | 家族领袖 | 君主 | 敌国（普通） |
| --- | --- | --- | --- | --- |
| 100 | 310 | 465 | 930 | 620 |
| 300 | 630 | 945 | 1890 | 1260 |
| 600 | 1110 | 1665 | 3330 | 2220 |
| 1000 | 1750 | 2625 | 5250 | 3500 |

## 失败与退款

信使到达时，如果对方处于以下状态，会弹窗告知原因并退还**一半费用**：

- 已经去世（`dead`）
- 正在被囚禁（`prisoner`）
- 正在交战（`battle`）
- 所在城镇被围（`siege`）
- 行踪不明、没有队伍（`no_party`）

若打开对话时抛异常，同样退一半。

## 实现要点

- **入口**：不覆盖百科 prefab。每帧检测 `GauntletMapEncyclopediaView.IsEncyclopediaOpen`，
  通过 `EncyclopediaData._activeDatasource` 判断当前页是否为 `EncyclopediaHeroPageVM`，
  再从 `_hero` 取角色；满足条件时把自带按钮图层显示出来。
- **远程会话**：`CampaignMapConversation.OpenConversation(playerData, partnerData)`。
  已通过 IL 验证它不做距离检查，只需要双方的 `ConversationCharacterData`（角色 + 队伍）。
- **计时**：`CampaignBehaviorBase` + `CampaignEvents.DailyTickEvent`；在途信使以
  `heroId|daysLeft|cost|atWar` 字符串保存，走原版 `SyncData`，读档不丢。
- **失败判定**：`MessengerEngine.GetFailureReason(hero)`，纯逻辑，可用
  `tools/simulate-messenger.ps1` 在不开游戏的情况下验证。

## 已知限制

- 对话能不能弹出取决于原版地图对话视图，静态验证已通过，但**仍需进游戏实测一次**；
- 远程对话里依赖“同队/同城”的选项可能不可用（原版条件）；
- 第一版没有地图上的信使队伍，也没有“对方回信”；
- 只支持单人战役。

## 构建

```powershell
.\build.ps1            # 产物在 dist\Messenger
```

需要 .NET SDK（只用其中的 csc）与 .NET Framework 4.7.2 参考程序集。
