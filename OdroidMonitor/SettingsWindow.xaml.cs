using System.Windows;

namespace OdroidMonitor
{
    public partial class SettingsWindow : Window
    {
        // 저장된 임계치 값
        public double CpuThreshold { get; private set; }
        public double MemThreshold { get; private set; }
        public double DiskThreshold { get; private set; }

        public SettingsWindow(double cpu, double mem, double disk)
        {
            InitializeComponent();

            // 현재 임계치 값으로 슬라이더 초기화
            CpuSlider.Value = cpu;
            MemSlider.Value = mem;
            DiskSlider.Value = disk;

            CpuValue.Text = $"{cpu} %";
            MemValue.Text = $"{mem} %";
            DiskValue.Text = $"{disk} %";
        }

        // 슬라이더 값 변경 시 텍스트 업데이트
        private void Slider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (CpuValue != null) CpuValue.Text = $"{(int)CpuSlider.Value} %";
            if (MemValue != null) MemValue.Text = $"{(int)MemSlider.Value} %";
            if (DiskValue != null) DiskValue.Text = $"{(int)DiskSlider.Value} %";
        }

        // 저장 버튼
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            CpuThreshold = CpuSlider.Value;
            MemThreshold = MemSlider.Value;
            DiskThreshold = DiskSlider.Value;

            DialogResult = true;
            Close();
        }

        // 취소 버튼
        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}