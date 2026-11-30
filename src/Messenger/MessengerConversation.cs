using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.ScreenSystem;

namespace Messenger
{
    /// <summary>
    /// 延迟到安全帧再打开地图对话，避免在每日结算（地图帧内部）直接开会话导致黑屏。
    /// 整个 Tick 都包在 try/catch 内，绝不把异常抛回游戏主循环。
    /// </summary>
    internal static class MessengerConversation
    {
        private static Hero _pending;
        private static DateTime _requestedAtUtc;

        internal static void Request(Hero hero)
        {
            if (hero == null)
            {
                return;
            }

            _pending = hero;
            _requestedAtUtc = DateTime.UtcNow;
            Log.Info("Conversation requested for " + hero.Name + ", will open on a safe frame.");
        }

        internal static void Tick()
        {
            if (_pending == null)
            {
                return;
            }

            try
            {
                if ((DateTime.UtcNow - _requestedAtUtc).TotalSeconds < 0.8)
                {
                    return;
                }

                var game = Game.Current;
                if (game == null || Hero.MainHero == null || MobileParty.MainParty == null)
                {
                    return;
                }

                var state = game.GameStateManager.ActiveState;
                if (!(state is MapState))
                {
                    return;
                }

                var top = ScreenManager.TopScreen;
                if (top == null || top.GetType().Name.IndexOf("Map", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return;
                }

                var hero = _pending;
                if (hero.PartyBelongedTo == null)
                {
                    _pending = null;
                    Log.Info("Conversation target lost its party; dropped.");
                    return;
                }

                _pending = null;

                var playerData = new ConversationCharacterData(
                    Hero.MainHero.CharacterObject, MobileParty.MainParty.Party,
                    false, false, false, false, false, false);
                var partnerData = new ConversationCharacterData(
                    hero.CharacterObject, hero.PartyBelongedTo.Party,
                    false, false, false, false, false, false);

                CampaignMapConversation.OpenConversation(playerData, partnerData);
                Log.Info("Remote conversation opened with " + hero.Name + ".");
            }
            catch (Exception exception)
            {
                _pending = null;
                Log.Error("Remote conversation failed.", exception);
            }
        }
    }
}
