using TaleWorlds.Library;

namespace Messenger
{
    public class MessengerPanelVM : ViewModel
    {
        private bool _isVisible;
        private string _buttonText = Localization.ButtonText;

        [DataSourceProperty]
        public bool IsVisible
        {
            get => _isVisible;
            set
            {
                if (value == _isVisible)
                {
                    return;
                }

                _isVisible = value;
                OnPropertyChangedWithValue(value, "IsVisible");
            }
        }

        [DataSourceProperty]
        public string ButtonText
        {
            get => _buttonText;
            set
            {
                if (value == _buttonText)
                {
                    return;
                }

                _buttonText = value;
                OnPropertyChangedWithValue(value, "ButtonText");
            }
        }

        public void ExecuteSend()
        {
            Log.Info("ExecuteSend clicked.");
            MessengerPanel.NotifyGauntletClick();
            MessengerPanel.SendCurrent();
        }
    }
}
