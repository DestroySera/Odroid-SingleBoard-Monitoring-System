using System;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace OdroidMonitor
{
    public partial class SplashScreen : Window
    {
        public SplashScreen()
        {
            InitializeComponent();
            Loaded += SplashScreen_Loaded;
        }

        private void SplashScreen_Loaded(object sender, RoutedEventArgs e)
        {
            // 3.3초 후 FadeOut 완료 시점에 로그인 창 열기
            var timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(3.3)
            };

            timer.Tick += (s, args) =>
            {
                timer.Stop();
                OpenLoginWindow();
            };

            timer.Start();
        }

        private void OpenLoginWindow()
        {
            var loginWindow = new LoginWindow();
            loginWindow.Show();
            Close();
        }
    }
}