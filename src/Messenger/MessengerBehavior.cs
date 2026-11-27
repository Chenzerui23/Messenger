using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace Messenger
{
    /// <summary>
    /// Schedules messengers and opens the vanilla conversation when they arrive.
    /// Pending messengers are stored as encoded strings so the vanilla save system can persist
    /// them without a custom saveable type.
    /// </summary>
    public class MessengerBehavior : CampaignBehaviorBase
    {
        internal static MessengerBehavior Instance { get; private set; }

        private List<string> _pending = new List<string>();

        public MessengerBehavior()
        {
            Instance = this;
        }

        public override void RegisterEvents()
        {
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, OnDailyTick);
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("messengerPending", ref _pending);
        }

        internal bool CanAfford(int cost) => Hero.MainHero != null && Hero.MainHero.Gold >= cost;

        internal void Send(Hero target, int cost, int days, bool atWar)
        {
            try
            {
                if (target == null || Hero.MainHero == null || !CanAfford(cost))
                {
                    return;
                }

                Hero.MainHero.ChangeHeroGold(-cost);
                _pending.Add(Encode(target.StringId, days, cost, atWar));
                Log.Info($"Sent messenger to {target.Name} (cost {cost}, {days} day(s), war={atWar}).");
                InformationManager.DisplayMessage(new InformationMessage(
                    string.Format(Localization.SentMessage, target.Name, days)));
            }
            catch (Exception exception)
            {
                Log.Error("Could not send the messenger.", exception);
            }
        }

        private void OnDailyTick()
        {
            try
            {
                for (var i = _pending.Count - 1; i >= 0; i--)
                {
                    if (!TryParse(_pending[i], out var heroId, out var daysLeft, out var cost, out var atWar))
                    {
                        _pending.RemoveAt(i);
                        continue;
                    }

                    daysLeft--;
                    if (daysLeft > 0)
                    {
                        _pending[i] = Encode(heroId, daysLeft, cost, atWar);
                        continue;
                    }

                    _pending.RemoveAt(i);
                    Deliver(heroId, cost);
                }
            }
            catch (Exception exception)
            {
                Log.Error("Daily messenger tick failed.", exception);
            }
        }

        private void Deliver(string heroId, int cost)
        {
            var hero = FindHero(heroId);
            if (hero == null)
            {
                Log.Info("Messenger target no longer exists: " + heroId);
                return;
            }

            var failure = MessengerEngine.GetFailureReason(hero);
            if (failure != null)
            {
                var refund = cost / 2;
                Hero.MainHero.ChangeHeroGold(refund);
                Log.Info($"Messenger to {hero.Name} failed ({failure}), refunded {refund}.");
                Message(Localization.FailedTitle, string.Format(Localization.FailedText, hero.Name, ReasonText(failure), refund));
                return;
            }

            if (!(Game.Current.GameStateManager.ActiveState is MapState))
            {
                // Should not happen (daily ticks run on the map), but retry next day instead of losing the delivery.
                _pending.Add(Encode(heroId, 1, cost, false));
                Log.Info("Messenger arrived but the map is not active; retrying tomorrow.");
                return;
            }

            try
            {
                var playerData = new ConversationCharacterData(
                    Hero.MainHero.CharacterObject, MobileParty.MainParty.Party,
                    false, false, false, false, false, false);
                var partnerData = new ConversationCharacterData(
                    hero.CharacterObject, hero.PartyBelongedTo.Party,
                    false, false, false, false, false, false);

                CampaignMapConversation.OpenConversation(playerData, partnerData);
                Log.Info($"Remote conversation opened with {hero.Name}.");
            }
            catch (Exception exception)
            {
                Log.Error("Remote conversation failed.", exception);
                var refund = cost / 2;
                Hero.MainHero.ChangeHeroGold(refund);
                Message(Localization.FailedTitle, string.Format(Localization.FailedText, hero.Name, ReasonText("error"), refund));
            }
        }

        private static Hero FindHero(string heroId)
        {
            foreach (var hero in Hero.AllAliveHeroes)
            {
                if (hero.StringId == heroId)
                {
                    return hero;
                }
            }

            foreach (var hero in Hero.DeadOrDisabledHeroes)
            {
                if (hero.StringId == heroId)
                {
                    return hero;
                }
            }

            return null;
        }

        private static string Encode(string heroId, int daysLeft, int cost, bool atWar)
        {
            return heroId + "|" + daysLeft + "|" + cost + "|" + (atWar ? 1 : 0);
        }

        private static bool TryParse(string entry, out string heroId, out int daysLeft, out int cost, out bool atWar)
        {
            heroId = null;
            daysLeft = 0;
            cost = 0;
            atWar = false;

            if (string.IsNullOrEmpty(entry))
            {
                return false;
            }

            var parts = entry.Split('|');
            if (parts.Length != 4)
            {
                return false;
            }

            heroId = parts[0];
            return int.TryParse(parts[1], out daysLeft)
                   && int.TryParse(parts[2], out cost)
                   && bool.TryParse(parts[3] == "1" ? "true" : "false", out atWar);
        }

        private static string ReasonText(string reason)
        {
            switch (reason)
            {
                case "dead": return Localization.ReasonDead;
                case "prisoner": return Localization.ReasonPrisoner;
                case "battle": return Localization.ReasonBattle;
                case "siege": return Localization.ReasonSiege;
                case "no_party": return Localization.ReasonNoParty;
                default: return Localization.ReasonError;
            }
        }

        private static void Message(string title, string text)
        {
            try
            {
                InformationManager.ShowInquiry(new InquiryData(title, text, true, false,
                    Localization.Ok, string.Empty, null, null), false, false);
            }
            catch (Exception exception)
            {
                Log.Error("Could not show the messenger result.", exception);
            }
        }
    }
}
