using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem.Conversation;

namespace Messenger
{
    /// <summary>
    /// 远程对话没有 PlayerEncounter 上下文：对话里走“讨论/说服/交易”分支时会触发
    /// MissionConversationVM.ExecuteContinue 空引用崩溃。这里在远程对话期间屏蔽这些入口。
    /// </summary>
    [HarmonyPatch(typeof(ConversationManager), nameof(ConversationManager.AddToCurrentOptions))]
    internal static class ConversationOptionGuard
    {
        private static bool _warned;

        private static bool Prefix(string id)
        {
            if (!MessengerConversation.IsRemoteConversationActive || string.IsNullOrEmpty(id))
            {
                return true;
            }

            if (id.StartsWith("main_option_discussions", StringComparison.Ordinal) ||
                id == "main_option_faction_hire" ||
                id.IndexOf("barter", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (!_warned)
                {
                    _warned = true;
                    Log.Info("Blocked encounter-dependent dialogue option in remote conversation: " + id);
                }

                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(ConversationManager), nameof(ConversationManager.EndConversation))]
    internal static class ConversationEndGuard
    {
        private static void Prefix()
        {
            MessengerConversation.IsRemoteConversationActive = false;
        }
    }
}
