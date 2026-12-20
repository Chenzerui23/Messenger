# Messenger v0.1.1 · 骑砍2 信使

> 在**百科的角色页**派一名信使去找任意角色（不再要求见过面）；过几天信使到达，你就可以和他**远程对话**（走原版对话）。
>
> 同一时间只允许 **1 名信使在途**。

- 游戏版本：Mount & Blade II: Bannerlord **v1.5.7**
- 依赖：**无**（不用 Harmony）
- 平台：单人战役
- 许可证：MIT

## 使用

1. 启动器勾选 `Messenger`；
2. 按 `N` 打开百科 → 角色页，点开任意角色（不再检查 `HasMet`）；
3. 屏幕**底部居中**出现「派信使 Messenger」按钮，点它；也可以按 **F7**；
4. 确认框显示距离、预计天数、费用 → 点「派遣」扣钱出发；
5. 如果有信使在途，再点按钮只会提示「已有一名信使在路上了」，**不会扣钱**；
6. 到达当天弹出「信使已抵达」，点「开始对话」即可进入原版对话；点「稍后」则本次不对话。

## 费用与时间

```
费用 = (150 + 距离/50 × 80) × 身份系数 × 敌国系数 × 关系折扣
时间 = 1 + 距离/200 天（最多 12 天，敌国 +1）
```

| 项 | 规则 |
| --- | --- |
| 身份系数 | 普通领主 1.0、家族领袖 1.5、君主 3.0 |
| 敌国 | 费用 ×2 |
| 关系折扣 | 关系 > 0 时每点 -1%，最多 -25% |
| 最低 | 100 金 |

示例：距离 300 的普通领主 → 630 金、2 天。

## 失败与退款

信使到达时，如果对方处于以下状态，会弹窗说明原因并退还**一半费用**：

| 原因 | 说明 |
| --- | --- |
| `dead` | 对方已经去世 |
| `prisoner` | 对方正在被囚禁 |
| `battle` | 对方正在交战 |
| `siege` | 对方所在城镇被围 |
| `no_party` | 对方行踪不明，没有队伍 |

## 设计说明

- **入口**：每帧检测 `GauntletMapEncyclopediaView.IsEncyclopediaOpen`，通过 `EncyclopediaData._activeDatasource`
  判断当前页是否为 `EncyclopediaHeroPageVM`，再从 `_hero` 取角色；按钮图层挂在顶层，
  `AddLayer` 后必须调用 `UpdateLayout()`，否则 `EventManager.UsableArea` 为空、`HitTest` 永远失败（按钮看得见点不到）。
- **远程对话**：`CampaignMapConversation.OpenConversation(playerData, partnerData)`。
- **到达**：先弹询问框，玩家点「开始对话」后在下一个安全帧（`MapState` + 地图屏幕）再开对话，避免黑屏。
- **计时**：`CampaignBehaviorBase` + `DailyTickEvent`，在途信使以 `heroId|daysLeft|cost|atWar` 字符串保存，读档不丢。
- **去重**：注册行为前检查 `CampaignBehaviors`；送达时 15 秒内同英雄去重。

## 已知限制

- 依赖原版地图对话：部分需要“同队/同城”的对话选项可能不可用；
- 敌国、囚犯等特殊状态按失败处理，不提供额外对话；
- 不支持多人游戏。

## 构建

```powershell
.\build.ps1            # 产物在 dist\Messenger
```

## 仓库

- Gitee：https://gitee.com/chenzerui23/Messenger
- GitHub：https://github.com/Chenzerui23/Messenger

## 更新日志

### v0.1.8
- 再次修复远程劝离闪退：真正报错点是 `LordDefectionCampaignBehavior.conversation_leave_faction_barter_consequence` / `conversation_defection_retry_barter_on_consequence` / `defection_successful_on_consequence` 直接访问 `PlayerEncounter.Current.LeaveEncounter`，而远程对话没有遭遇对象。
- 在这三个原版 consequence 执行期间临时补一个只带 `EncounteredParty` 的 `PlayerEncounter`，执行完立刻恢复；不长期修改地图遭遇状态。
- v0.1.7 的 `OnConversationEnd` 判断是误判（原版本来就有空值检查），已移除。
- 远程对话的讨论/说服/交易选项全部保留。

### v0.1.7
- 恢复远程对话的“讨论/说服/交易”选项（v0.1.6 的屏蔽方案太保守，已移除）。
- 真正的崩溃点是远程对话结束时的 `MapEventHelper.OnConversationEnd`：它直接访问 `PlayerEncounter.Current`，远程对话没有遭遇对象。
- 现在只在“远程对话 且 无遭遇”时跳过该方法，正常地图遭遇对话不受影响；`JoinKingdomAsClanBarterable` 本身有空值检查，交易应可正常走完。

### v0.1.6
- 修复远程对话闪退：远程对话没有 `PlayerEncounter` 上下文，走“讨论/说服/交易”分支会在 `MissionConversationVM.ExecuteContinue` 触发空引用崩溃。
- 远程对话期间屏蔽依赖遭遇上下文的分支（`main_option_discussions*`、`main_option_faction_hire`、含 `barter` 的选项），其它对话正常。
- 需要 **Bannerlord.Harmony** 前置（正式版），不再自带 0Harmony。

### v0.1.5
- 修复“人在陆地上却提示在海上”：不再用顶层屏幕名（1.5.7 陆地上也可能是 `NavalMapScreen`）判断，改用 `CampaignVec2.IsOnLand` 的实际位置。
- 只有玩家或对方真的在水上（或 `IsCurrentlyAtSea`）时才延迟对话；陆地正常打开。

### v0.1.4
- 修复海上崩溃：`NavalMapScreen` 下信使到达时不再打开地图对话（实测会直接崩游戏）；改为提示“靠岸后自动继续”，靠岸后补开。
- 判定同时看屏幕类型、`IsCurrentlyAtSea` 和 `IsInNavalAutoTravel`，避免“港口/锚地”状态下漏判。

### v0.1.3
- 取消“只能给见过面的人送信”的限制：百科角色页任意角色都可派遣。
- 修复海上触发信使对话的问题：玩家或对方在海上时不打开地图对话，提示“靠岸后自动继续”，靠岸后补开。

### v0.1.2
- 存档安全：在途信使由 `List<string>` 改为单个字符串保存（同一时间只有 1 名在途），避免列表类型在 `SyncData` 中的序列化风险。旧版本在途信使不会迁移，最多丢失一次在途。
- 稳定性：`MessengerConversation.Tick` 整体包 try/catch 并补齐 `Game.Current` / `Hero.MainHero` / `MainParty` / `PartyBelongedTo` 空检查，异常不再抛回游戏主循环。

### v0.1.1
- 按钮移到底部居中并放大，避免挡住人物界面。
- 修复：关闭百科后按钮不消失（补 `IsVisible` 绑定）。
- 修复：按钮“看得见点不到”（新增 `UpdateLayout()` 调用，图层才能通过 `HitTest`）。
- 修复：一次点击弹两个确认框（删除手动命中检测 + 800ms 冷却）。
- 新增：同一时间只允许 1 名信使在途，重复派遣不扣钱。
- 修复：到达提示重复弹出（行为重复注册 + 送达去重）。
- 修复：「信使已出发，N 天后抵达」不显示天数。
- 新增 F7 作为备用派遣入口。
- 模块名改为纯英文 `Messenger`。

### v0.1.0
- 首个版本：百科角色页派信使、按距离/身份/关系计费、到期远程对话、失败退半费。

## 常见问题

| 现象 | 处理 |
| --- | --- |
| 提示“应用程序控制策略已阻止此文件”(0x800711C7) | 这是 Windows 智能应用控制（SAC）拦截未签名 DLL：Windows 安全中心 → 应用和浏览器控制 → 智能应用控制 → 关闭，重启电脑 |
| 按钮不出现 | 确认停在**角色详情页**；看 `Messenger.log` 里的 `Panel:` 状态 |
| 点了按钮没反应 | 看日志是否有 `ExecuteSend clicked.`；没有说明点击没到按钮，把日志发我 |
| 到达后没弹窗 | 确认信使是否已到期；看日志 `Messenger arrived at ...` |
