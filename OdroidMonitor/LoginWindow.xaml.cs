using System.Windows;
using System.Windows.Controls;

namespace OdroidMonitor
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        // 로그인 탭 클릭
        private void LoginTabBtn_Click(object sender, RoutedEventArgs e)
        {
            LoginForm.Visibility = Visibility.Visible;
            RegisterForm.Visibility = Visibility.Collapsed;

            LoginTabBtn.Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(137, 180, 250));
            LoginTabBtn.Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(30, 30, 46));
            RegisterTabBtn.Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(49, 50, 68));
            RegisterTabBtn.Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(205, 214, 244));
        }

        // 회원가입 탭 클릭
        private void RegisterTabBtn_Click(object sender, RoutedEventArgs e)
        {
            LoginForm.Visibility = Visibility.Collapsed;
            RegisterForm.Visibility = Visibility.Visible;

            RegisterTabBtn.Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(166, 227, 161));
            RegisterTabBtn.Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(30, 30, 46));
            LoginTabBtn.Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(49, 50, 68));
            LoginTabBtn.Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(205, 214, 244));
        }

        // 로그인 버튼 클릭
        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string username = LoginUsername.Text.Trim();
            string password = LoginPassword.Password;

            // 입력값 검증
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ShowLoginError("아이디와 비밀번호를 입력해주세요.");
                return;
            }

            // DB 로그인 시도
            var user = DatabaseHelper.Login(username, password);

            if (user != null)
            {
                // 로그인 성공 - 메인 창 열기
                var mainWindow = new MainWindow(user);
                mainWindow.Show();
                Close();
            }
            else
            {
                ShowLoginError("아이디 또는 비밀번호가 올바르지 않습니다.");
            }
        }

        // 회원가입 버튼 클릭
        private void Register_Click(object sender, RoutedEventArgs e)
        {
            string username = RegisterUsername.Text.Trim();
            string password = RegisterPassword.Password;
            string passwordConfirm = RegisterPasswordConfirm.Password;

            // 입력값 검증
            if (string.IsNullOrWhiteSpace(username))
            {
                ShowRegisterError("아이디를 입력해주세요.");
                return;
            }

            if (username.Length < 4)
            {
                ShowRegisterError("아이디는 4자 이상이어야 합니다.");
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ShowRegisterError("비밀번호를 입력해주세요.");
                return;
            }

            if (password.Length < 6)
            {
                ShowRegisterError("비밀번호는 6자 이상이어야 합니다.");
                return;
            }

            if (password != passwordConfirm)
            {
                ShowRegisterError("비밀번호가 일치하지 않습니다.");
                return;
            }

            // DB 회원가입 시도
            bool success = DatabaseHelper.Register(username, password);

            if (success)
            {
                MessageBox.Show("회원가입이 완료되었습니다!\n로그인해주세요.",
                    "완료", MessageBoxButton.OK, MessageBoxImage.Information);
                LoginTabBtn_Click(null, null);
                LoginUsername.Text = username;
            }
            else
            {
                ShowRegisterError("이미 사용 중인 아이디입니다.");
            }
        }

        // 로그인 오류 표시
        private void ShowLoginError(string message)
        {
            LoginErrorText.Text = message;
            LoginErrorText.Visibility = Visibility.Visible;
        }

        // 회원가입 오류 표시
        private void ShowRegisterError(string message)
        {
            RegisterErrorText.Text = message;
            RegisterErrorText.Visibility = Visibility.Visible;
        }

        // 비밀번호 입력창에서 Enter 키 입력 시 로그인
        private void LoginPassword_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                Login_Click(null, null);
            }
        }
    }
}