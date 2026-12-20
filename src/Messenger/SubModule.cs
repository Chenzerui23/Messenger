using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.MountAndBlade;

namespace Messenger
{
    public class SubModule : MBSubModuleBase
    {
        private const string HarmonyId = "com.chenzerui23.messenger";
        private Harmony _harmony;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            try
            {
                _harmony = new Harmony(HarmonyId);
                _harmony.PatchAll(typeof(SubModule).Assembly);
                Log.Info("Messenger loaded, conversation guard patched.");
            }
            catch (Exception exception)
            {
                Log.Error("Messenger Harmony patch failed.", exception);
            }
        }

        protected override void OnSubModuleUnloaded()
        {
            try
            {
                _harmony?.UnpatchAll(HarmonyId);
            }
            catch (Exception exception)
            {
                Log.Error("Messenger unpatch failed.", exception);
            }

            base.OnSubModuleUnloaded();
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            base.OnGameStart(game, gameStarterObject);

            if (gameStarterObject is CampaignGameStarter campaignStarter)
            {
                var alreadyAdded = false;
                foreach (var behavior in campaignStarter.CampaignBehaviors)
                {
                    if (behavior is MessengerBehavior)
                    {
                        alreadyAdded = true;
                        break;
                    }
                }

                if (!alreadyAdded)
                {
                    campaignStarter.AddBehavior(new MessengerBehavior());
                    Log.Info("Messenger behavior registered.");
                }
                else
                {
                    Log.Info("Messenger behavior already present, skip duplicate registration.");
                }
            }
        }

        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);
            MessengerPanel.Tick();
            MessengerConversation.Tick();

            // 备用入口：F7 直接对当前百科角色派信使（按钮点不到时可用）
            if (Input.IsKeyPressed(InputKey.F7))
            {
                Log.Info("F7 pressed.");
                MessengerPanel.SendCurrent();
            }
        }
    }
}
