using System.Windows;

namespace OdroidMonitor
{
    public partial class PasswordChangeDialog : Window
    {
        public string NewPassword { get; private set; }

        public PasswordChangeDialog(string username)
        {
            InitializeComponent();
            TitleText.Text = $"'{username}' 비밀번호 변경";
        }

        // 변경 버튼
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            string newPassword = NewPasswordBox.Password;
            string confirmPassword = ConfirmPasswordBox.Password;

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                ShowError("비밀번호를 입력해주세요.");
                return;
            }

            if (newPassword.Length < 6)
            {
                ShowError("비밀번호는 6자 이상이어야 합니다.");
                return;
            }

            if (newPassword != confirmPassword)
            {
                ShowError("비밀번호가 일치하지 않습니다.");
                return;
            }

            NewPassword = newPassword;
            DialogResult = true;
            Close();
        }

        // 취소 버튼
        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        // 오류 표시
        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}