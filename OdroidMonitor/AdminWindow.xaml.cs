using System.Windows;

namespace OdroidMonitor
{
    public partial class AdminWindow : Window
    {
        public AdminWindow()
        {
            InitializeComponent();
            LoadUsers();
        }

        // 유저 목록 불러오기
        private void LoadUsers()
        {
            UserGrid.ItemsSource = DatabaseHelper.GetAllUsers();
        }

        // 새로고침
        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadUsers();
        }

        // 유저 삭제
        private void DeleteUser_Click(object sender, RoutedEventArgs e)
        {
            var selected = UserGrid.SelectedItem as User;

            if (selected == null)
            {
                MessageBox.Show("삭제할 유저를 선택해주세요.",
                    "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 자기 자신 삭제 방지
            if (selected.Id == MainWindow.CurrentUser.Id)
            {
                MessageBox.Show("자기 자신은 삭제할 수 없습니다.",
                    "경고", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"'{selected.Username}' 유저를 삭제하시겠습니까?",
                "삭제 확인", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                bool success = DatabaseHelper.DeleteUser(selected.Id);
                if (success)
                {
                    MessageBox.Show("유저가 삭제되었습니다.",
                        "완료", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadUsers();
                }
                else
                {
                    MessageBox.Show("삭제 중 오류가 발생했습니다.",
                        "오류", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // 관리자 권한 변경
        private void ToggleAdmin_Click(object sender, RoutedEventArgs e)
        {
            var selected = UserGrid.SelectedItem as User;

            if (selected == null)
            {
                MessageBox.Show("권한을 변경할 유저를 선택해주세요.",
                    "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 자기 자신 권한 변경 방지
            if (selected.Id == MainWindow.CurrentUser.Id)
            {
                MessageBox.Show("자기 자신의 권한은 변경할 수 없습니다.",
                    "경고", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool newStatus = !selected.IsAdmin;
            string action = newStatus ? "관리자로 변경" : "일반 유저로 변경";

            var result = MessageBox.Show(
                $"'{selected.Username}' 유저를 {action}하시겠습니까?",
                "권한 변경 확인", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                bool success = DatabaseHelper.UpdateAdminStatus(selected.Id, newStatus);
                if (success)
                {
                    MessageBox.Show($"권한이 {action}되었습니다.",
                        "완료", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadUsers();
                }
                else
                {
                    MessageBox.Show("권한 변경 중 오류가 발생했습니다.",
                        "오류", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // 비밀번호 변경
        private void ChangePassword_Click(object sender, RoutedEventArgs e)
        {
            var selected = UserGrid.SelectedItem as User;

            if (selected == null)
            {
                MessageBox.Show("비밀번호를 변경할 유저를 선택해주세요.",
                    "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 비밀번호 입력 다이얼로그
            var dialog = new PasswordChangeDialog(selected.Username);
            dialog.Owner = this;

            if (dialog.ShowDialog() == true)
            {
                bool success = DatabaseHelper.UpdatePassword(selected.Id, dialog.NewPassword);
                if (success)
                {
                    MessageBox.Show("비밀번호가 변경되었습니다.",
                        "완료", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("비밀번호 변경 중 오류가 발생했습니다.",
                        "오류", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}