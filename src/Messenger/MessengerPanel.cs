using System;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace Messenger
{
    /// <summary>
    /// Shows a "send messenger" button while the encyclopedia is open on a hero page, and handles
    /// the cost confirmation. Relies on plain reflection so it does not need Harmony.
    /// </summary>
    internal static class MessengerPanel
    {
        private const string LayerName = "MessengerLayer";
        private const string MovieName = "MessengerButton";
        private const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static ScreenBase _screen;
        private static GauntletLayer _layer;
        private static MessengerPanelVM _vm;
        private static Hero _currentHero;

        internal static void Tick()
        {
            try
            {
                if (Campaign.Current == null || Hero.MainHero == null || Hero.MainHero.IsDead)
                {
                    Hide();
                    return;
                }

                var top = ScreenManager.TopScreen;
                if (top == null)
                {
                    Hide();
                    return;
                }

                var view = FindEncyclopediaView(top);
                if (view == null || !IsEncyclopediaOpen(view))
                {
                    Hide();
                    return;
                }

                var data = GetField(view, "_encyclopediaData");
                var page = data == null ? null : GetField(data, "_activeDatasource");
                if (page == null || page.GetType().Name != "EncyclopediaHeroPageVM")
                {
                    Hide();
                    return;
                }

                var hero = GetField(page, "_hero") as Hero;
                if (hero == null)
                {
                    Hide();
                    return;
                }

                EnsureLayer(top);
                _currentHero = hero;
                if (_vm != null)
                {
                    _vm.ButtonText = hero.HasMet ? Localization.ButtonText : Localization.NotMet;
                    _vm.IsVisible = true;
                }
            }
            catch (Exception exception)
            {
                Log.Error("Could not update the encyclopedia messenger button.", exception);
                Hide();
            }
        }

        internal static void SendCurrent()
        {
            try
            {
                var hero = _currentHero;
                if (hero == null)
                {
                    return;
                }

                if (!hero.HasMet)
                {
                    Message(Localization.NotMet);
                    return;
                }

                if (hero.PartyBelongedTo == null)
                {
                    Message(Localization.ReasonNoParty);
                    return;
                }

                if (hero.PartyBelongedTo == MobileParty.MainParty)
                {
                    Message(Localization.AlreadyInParty);
                    return;
                }

                var distance = hero.PartyBelongedTo.Position.Distance(MobileParty.MainParty.Position);
                var atWar = hero.MapFaction != null && Hero.MainHero.MapFaction != null
                            && hero.MapFaction.IsAtWarWith(Hero.MainHero.MapFaction);
                var relation = (int)hero.GetRelationWithPlayer();
                var isRuler = hero.MapFaction is Kingdom kingdom && kingdom.Leader == hero;
                var isClanLeader = hero.Clan != null && hero.Clan.Leader == hero;

                var cost = MessengerEngine.ComputeCost(distance, relation, isRuler, isClanLeader, atWar);
                var days = MessengerEngine.ComputeDays(distance, atWar);

                if (MessengerBehavior.Instance == null || !MessengerBehavior.Instance.CanAfford(cost))
                {
                    Message(Localization.NotEnoughGold);
                    return;
                }

                var text = string.Format(Localization.SendText, hero.Name, (int)distance, days, cost,
                    atWar ? Localization.SendTextWar : string.Empty);

                InformationManager.ShowInquiry(new InquiryData(
                    Localization.SendTitle,
                    text,
                    true,
                    true,
                    Localization.SendConfirm,
                    Localization.SendCancel,
                    () => MessengerBehavior.Instance.Send(hero, cost, days, atWar),
                    null), false, false);
            }
            catch (Exception exception)
            {
                Log.Error("Could not open the messenger dialog.", exception);
            }
        }

        private static void EnsureLayer(ScreenBase screen)
        {
            if (_layer != null && ReferenceEquals(_screen, screen))
            {
                return;
            }

            if (_layer != null && _screen != null)
            {
                try
                {
                    _screen.RemoveLayer(_layer);
                }
                catch
                {
                }
            }

            _vm = new MessengerPanelVM();
            _layer = new GauntletLayer(LayerName, 300, false);
            _layer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.Mouse);
            _layer.LoadMovie(MovieName, _vm);
            screen.AddLayer(_layer);
            if (!_layer.IsActive)
            {
                screen.ActivateAllLayers();
            }

            _screen = screen;
            Log.Info("Messenger button layer attached to " + screen.GetType().Name + ".");
        }

        private static void Hide()
        {
            if (_vm != null)
            {
                _vm.IsVisible = false;
            }

            _currentHero = null;
        }

        private static object FindEncyclopediaView(ScreenBase screen)
        {
            foreach (var field in screen.GetType().GetFields(All))
            {
                if (field.Name.IndexOf("ncyclopedia", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                var value = field.GetValue(screen);
                if (value != null && value.GetType().Name == "GauntletMapEncyclopediaView")
                {
                    return value;
                }
            }

            return null;
        }

        private static bool IsEncyclopediaOpen(object view)
        {
            var property = view.GetType().GetProperty("IsEncyclopediaOpen", All);
            return property != null && (bool)property.GetValue(view);
        }

        private static object GetField(object target, string name)
        {
            if (target == null)
            {
                return null;
            }

            var field = target.GetType().GetField(name, All);
            return field?.GetValue(target);
        }

        private static void Message(string text)
        {
            try
            {
                InformationManager.DisplayMessage(new InformationMessage(text));
            }
            catch (Exception exception)
            {
                Log.Error("Could not display message.", exception);
            }
        }
    }
}
