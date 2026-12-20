using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;

namespace Messenger
{
    /// <summary>
    /// 远程对话没有 PlayerEncounter 上下文。
    /// 原版 MapEventHelper.OnConversationEnd 会直接访问 PlayerEncounter.Current，
    /// 在远程对话结束（例如“说服离队→打开交易”这条分支）时会空引用崩溃。
    /// 这里只在“远程对话 且 没有遭遇”时跳过它，正常地图遭遇对话不受影响。
    /// </summary>
    [HarmonyPatch(typeof(Helpers.MapEventHelper), nameof(Helpers.MapEventHelper.OnConversationEnd))]
    internal static class RemoteConversationEndGuard
    {
        private static bool Prefix()
        {
            if (MessengerConversation.IsRemoteConversationActive && PlayerEncounter.Current == null)
            {
                Log.Info("Skip MapEventHelper.OnConversationEnd for remote conversation without encounter.");
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(ConversationManager), nameof(ConversationManager.EndConversation))]
    internal static class ConversationEndGuard
    {
        private static void Postfix()
        {
            MessengerConversation.IsRemoteConversationActive = false;
        }
    }
}
