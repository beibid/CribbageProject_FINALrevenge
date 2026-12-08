using System;
using System.Windows.Controls;
using System.Windows.Threading;

namespace cribbage_Royale_PROYECTO.Views.Controls
{
    public class ResendButtonCooldown
    {
        private const int WaitSeconds = 60;

        private readonly Button _resendButton;
        private readonly DispatcherTimer _timer;

        public ResendButtonCooldown(Button resendButton)
        {
            _resendButton = resendButton;
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(WaitSeconds);
            _timer.Tick += Timer_Tick;
        }

        public void Start()
        {
            _resendButton.IsEnabled = false;
            _timer.Start();
        }

        public void BeginRequest()
        {
            _resendButton.IsEnabled = false;
        }

        public void EndRequest(bool wasAccepted)
        {
            if (wasAccepted)
            {
                Start();
            }
            else
            {
                _resendButton.IsEnabled = true;
            }
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            _timer.Stop();
            _resendButton.IsEnabled = true;
        }
    }
}
