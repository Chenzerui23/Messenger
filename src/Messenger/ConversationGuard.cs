using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;

namespace Messenger
{
    [HarmonyPatch(typeof(ConversationManager), nameof(ConversationManager.EndConversation))]
    internal static class ConversationEndGuard
    {
        private static void Postfix()
        {
            MessengerConversation.IsRemoteConversationActive = false;
        }
    }

    /// <summary>
    /// 远程对话没有 PlayerEncounter 时，劝离领主的几个原版 consequence 会直接访问
    /// PlayerEncounter.Current.LeaveEncounter（conversation_leave_faction_barter_consequence 等），
    /// 导致 ExecuteContinue 空引用崩溃。
    /// 这里只在 Current 为空时，临时放一个只带 EncounteredParty 的 PlayerEncounter，
    /// 让原方法跑完，随后立刻恢复，避免污染地图上的真实遭遇状态。
    /// </summary>
    internal static class RemoteEncounterContext
    {
        [ThreadStatic]
        private static PlayerEncounter _fake;

        internal static void Prefix()
        {
            try
            {
                if (PlayerEncounter.Current != null || Campaign.Current == null)
                {
                    return;
                }

                var hero = Hero.OneToOneConversationHero;
                var party = hero?.PartyBelongedTo?.Party;

                var fake = (PlayerEncounter)System.Runtime.Serialization.FormatterServices
                    .GetUninitializedObject(typeof(PlayerEncounter));

                if (party != null)
                {
                    typeof(PlayerEncounter)
                        .GetField("_encounteredParty", System.Reflection.BindingFlags.Instance |
                                                       System.Reflection.BindingFlags.Public |
                                                       System.Reflection.BindingFlags.NonPublic)
                        ?.SetValue(fake, party);
                }

                var property = typeof(Campaign).GetProperty("PlayerEncounter",
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic);

                property?.GetSetMethod(true)?.Invoke(Campaign.Current, new object[] { fake });
                _fake = fake;
                Log.Info("Remote encounter context installed for defection dialogue.");
            }
            catch (Exception exception)
            {
                Log.Error("Remote encounter context prefix failed.", exception);
            }
        }

        internal static void Postfix()
        {
            try
            {
                if (_fake == null)
                {
                    return;
                }

                var property = typeof(Campaign).GetProperty("PlayerEncounter",
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic);
                property?.GetSetMethod(true)?.Invoke(Campaign.Current, new object[] { null });
                _fake = null;
                Log.Info("Remote encounter context removed.");
            }
            catch (Exception exception)
            {
                Log.Error("Remote encounter context postfix failed.", exception);
            }
        }
    }
}
