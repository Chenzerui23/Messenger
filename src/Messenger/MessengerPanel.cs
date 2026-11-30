using System;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace Messenger
{
    internal static class MessengerPanel
    {
        private const string LayerName = "MessengerLayer";
        private const string MovieName = "MessengerButton";
        private const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        // 与 prefab 保持一致：底部居中、300×66、距底 40
        private const float ButtonWidth = 300f;
        private const float ButtonHeight = 66f;
        private const float ButtonBottom = 40f;

        private static ScreenBase _screen;
        private static GauntletLayer _layer;
        private static MessengerPanelVM _vm;
        private static Hero _currentHero;
        private static string _lastState;
        private static DateTime _lastGauntletClickUtc;

        internal static void Tick()
        {
            try
            {
                if (Campaign.Current == null || Hero.MainHero == null || Hero.MainHero.IsDead)
                {
                    Hide();
                    LogState("no-campaign");
                    return;
                }

                var top = ScreenManager.TopScreen;
                if (top == null)
                {
                    Hide();
                    RemoveLayer();
                    LogState("no-screen");
                    return;
                }

                // 有弹窗时彻底移除按钮图层，避免挡住弹窗按钮
                try
                {
                    if (InformationManager.IsAnyInquiryActive())
                    {
                        Hide();
                        RemoveLayer();
                        LogState("inquiry-active");
                        return;
                    }
                }
                catch
                {
                }

                var view = FindEncyclopediaView(top);
                if (view == null)
                {
                    Hide();
                    LogState("top=" + top.GetType().Name + " view=null");
                    return;
                }

                if (!IsEncyclopediaOpen(view))
                {
                    Hide();
                    LogState("top=" + top.GetType().Name + " view=open-false");
                    return;
                }

                var page = GetActivePage(view);
                if (page == null)
                {
                    Hide();
                    LogState("top=" + top.GetType().Name + " view=open page=null");
                    return;
                }

                if (page.GetType().Name != "EncyclopediaHeroPageVM")
                {
                    Hide();
                    LogState("page=" + page.GetType().Name);
                    return;
                }

                var hero = GetField(page, "_hero") as Hero;
                if (hero == null)
                {
                    Hide();
                    LogState("hero-page hero=null");
                    return;
                }

                EnsureLayer(top);
                _currentHero = hero;
                if (_vm != null)
                {
                    _vm.ButtonText = hero.HasMet ? Localization.ButtonText : Localization.NotMet;
                    _vm.IsVisible = true;
                }

                LogState("hero=" + hero.Name + " hasMet=" + hero.HasMet);
            }
            catch (Exception exception)
            {
                Log.Error("Panel tick failed.", exception);
                Hide();
            }
        }

        private static DateTime _lastOpenUtc;

        internal static void SendCurrent()
        {
            try
            {
                if ((DateTime.UtcNow - _lastOpenUtc).TotalMilliseconds < 800)
                {
                    Log.Info("SendCurrent ignored (cooldown).");
                    return;
                }

                _lastOpenUtc = DateTime.UtcNow;
                var hero = _currentHero;
                Log.Info("SendCurrent: hero=" + (hero == null ? "null" : hero.Name.ToString()));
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

                if (MessengerBehavior.Instance != null && MessengerBehavior.Instance.HasPending)
                {
                    Message(Localization.AlreadyInTransit);
                    return;
                }

                if (MessengerBehavior.Instance == null || !MessengerBehavior.Instance.CanAfford(cost))
                {
                    Message(Localization.NotEnoughGold);
                    return;
                }

                var text = string.Format(Localization.SendText, hero.Name, (int)distance, days, cost,
                    atWar ? Localization.SendTextWar : string.Empty);

                InformationManager.ShowInquiry(new InquiryData(
                    Localization.SendTitle, text, true, true,
                    Localization.SendConfirm, Localization.SendCancel,
                    () => MessengerBehavior.Instance.Send(hero, cost, days, atWar),
                    null), false, false);
            }
            catch (Exception exception)
            {
                Log.Error("Could not open the messenger dialog.", exception);
            }
        }

        /// <summary>
        /// 百科的 Gauntlet 图层不吃我们的鼠标事件，这里用底层输入做命中检测。
        /// </summary>
        private static void CheckManualClick()
        {
            if (_vm == null || !_vm.IsVisible)
            {
                return;
            }

            if (!Input.IsKeyReleased(InputKey.LeftMouseButton))
            {
                return;
            }

            if ((DateTime.UtcNow - _lastGauntletClickUtc).TotalMilliseconds < 400)
            {
                return;
            }

            // 有弹窗（确认框/到达提示）时不要用手动命中，否则点弹窗按钮会被再次识别成点按钮
            try
            {
                if (InformationManager.IsAnyInquiryActive())
                {
                    return;
                }
            }
            catch
            {
            }

            var resolution = Input.Resolution;
            var mouse = Input.MousePositionPixel;
            var left = (resolution.X - ButtonWidth) / 2f;
            var topFromTop = resolution.Y - ButtonBottom - ButtonHeight;
            var topFromBottom = ButtonBottom;

            var inTopOrigin = mouse.X >= left && mouse.X <= left + ButtonWidth
                              && mouse.Y >= topFromTop && mouse.Y <= topFromTop + ButtonHeight;
            var inBottomOrigin = mouse.X >= left && mouse.X <= left + ButtonWidth
                                 && mouse.Y >= topFromBottom && mouse.Y <= topFromBottom + ButtonHeight;

            if (inTopOrigin || inBottomOrigin)
            {
                Log.Info("Manual button click detected. mouse=" + mouse + " res=" + resolution);
                SendCurrent();
            }
        }

        internal static void NotifyGauntletClick()
        {
            _lastGauntletClickUtc = DateTime.UtcNow;
        }

        private static void LogState(string state)
        {
            if (state == _lastState)
            {
                return;
            }

            _lastState = state;
            Log.Info("Panel: " + state);
        }

        private static void EnsureLayer(ScreenBase screen)
        {
            if (_layer != null && ReferenceEquals(_screen, screen))
            {
                return;
            }

            if (_layer != null && _screen != null)
            {
                try { _screen.RemoveLayer(_layer); } catch { }
            }

            _vm = new MessengerPanelVM();
            var maxOrder = 0;
            try
            {
                foreach (var existing in screen.Layers)
                {
                    if (existing?.InputRestrictions != null && existing.InputRestrictions.Order > maxOrder)
                    {
                        maxOrder = existing.InputRestrictions.Order;
                    }
                }
            }
            catch
            {
            }

            _layer = new GauntletLayer(LayerName, Math.Max(100, maxOrder + 10), false);
            _layer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.Mouse);
            _layer.LoadMovie(MovieName, _vm);
            screen.AddLayer(_layer);
            if (!_layer.IsActive)
            {
                screen.ActivateAllLayers();
            }

            // 关键：新加的图层必须走一次布局，否则 EventManager.UsableArea 为空，
            // GauntletLayer.HitTest 永远 false，鼠标事件会穿透到下层。
            try
            {
                screen.UpdateLayout();
            }
            catch
            {
                try { _layer.UpdateLayout(); } catch { }
            }

            _screen = screen;
            Log.Info("Messenger button layer attached to " + screen.GetType().Name + " (order " + Math.Max(100, maxOrder + 10) + ").");
        }

        private static void Hide()
        {
            if (_vm != null)
            {
                _vm.IsVisible = false;
            }

            _currentHero = null;
        }

        private static void RemoveLayer()
        {
            if (_layer == null)
            {
                return;
            }

            try
            {
                if (_screen != null)
                {
                    _screen.RemoveLayer(_layer);
                }
            }
            catch
            {
            }

            _layer = null;
            _vm = null;
            _screen = null;
        }

        private static object FindEncyclopediaView(ScreenBase screen)
        {
            var property = screen.GetType().GetProperty("EncyclopediaScreenManager", All);
            if (property != null)
            {
                var value = property.GetValue(screen);
                if (value != null)
                {
                    return value;
                }
            }

            foreach (var field in screen.GetType().GetFields(All))
            {
                if (field.Name.IndexOf("ncyclopedia", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                var value = field.GetValue(screen);
                if (value != null && value.GetType().Name.IndexOf("EncyclopediaView", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return value;
                }
            }

            return null;
        }

        private static bool IsEncyclopediaOpen(object view)
        {
            var property = view.GetType().GetProperty("IsEncyclopediaOpen", All);
            return property != null && property.GetValue(view) is bool open && open;
        }

        private static object GetActivePage(object view)
        {
            var data = GetField(view, "_encyclopediaData");
            return data == null ? null : GetField(data, "_activeDatasource");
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
