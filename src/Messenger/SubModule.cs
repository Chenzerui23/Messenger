using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.MountAndBlade;

namespace Messenger
{
    public class SubModule : MBSubModuleBase
    {
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            Log.Info("Messenger loaded.");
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
