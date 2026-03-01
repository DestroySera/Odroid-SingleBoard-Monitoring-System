using Microsoft.Web.WebView2.Core;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace OdroidMonitor
{
    public partial class MainWindow : Window
    {
        // InfluxDB 연결 정보
        private const string InfluxUrl = "http://YOUR_ODROID_IP:8086";
        private const string Token = "YOUR_INFLUXDB_TOKEN";
        private const string Org = "YOUR_INFLUXDB_ORG";
        private const string Bucket = "YOUR_INFLUXDB_BUCKET";
        private const string GrafanaBase = "http://YOUR_ODROID_IP:3000/d/YOUR_DASHBOARD_ID";

        // 알림 임계치 (사용자가 변경 가능)
        private double _cpuThreshold = 80.0;
        private double _memThreshold = 85.0;
        private double _diskThreshold = 90.0;

        // 차트 데이터
        private readonly List<DataPoint> _cpuPoints = new List<DataPoint>();
        private readonly List<DataPoint> _memPoints = new List<DataPoint>();
        private readonly List<DataPoint> _diskPoints = new List<DataPoint>();
        private readonly List<DataPoint> _netPoints = new List<DataPoint>();

        // OxyPlot 모델
        private PlotModel _cpuModel;
        private PlotModel _memModel;
        private PlotModel _diskModel;
        private PlotModel _netModel;

        // 타이머
        private DispatcherTimer _timer;

        private readonly HttpClient _httpClient = new HttpClient();
        private bool _webViewInitialized = false;

        // 현재 로그인한 유저
        public static User CurrentUser { get; private set; }

        public MainWindow(User user)
        {
            InitializeComponent();
            CurrentUser = user;
            InitCharts();
            StartTimer();
            InitWebView();

            // 관리자면 상단에 관리자 버튼 표시
            if (user.IsAdmin)
            {
                AdminButton.Visibility = Visibility.Visible;
            }

            Title = $"Odroid Monitor - {user.Username}";
        }

        // WebView 초기화
        // Grafana 로그인 정보
        private const string GrafanaUser = "admin";
        private const string GrafanaPassword = "admin";

        // WebView 초기화
        private async void InitWebView()
        {
            try
            {
                await GrafanaWebView.EnsureCoreWebView2Async(null);
                _webViewInitialized = true;

                // Grafana 자동 로그인 URL
                string autoLoginUrl = $"{GrafanaBase}/login";
                GrafanaWebView.CoreWebView2.Navigate(autoLoginUrl);

                // 페이지 로드 완료 후 자동 로그인 스크립트 실행
                GrafanaWebView.CoreWebView2.NavigationCompleted += GrafanaWebView_NavigationCompleted;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"WebView 초기화 오류: {ex.Message}");
            }
        }

        // Grafana 페이지 로드 완료 이벤트
        private async void GrafanaWebView_NavigationCompleted(object sender,
            Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs e)
        {
            try
            {
                string currentUrl = GrafanaWebView.CoreWebView2.Source;

                // 로그인 페이지일 때만 자동 로그인 실행
                if (currentUrl.Contains("/login"))
                {
                    string script = $@"
                setTimeout(function() {{
                    var userInput = document.querySelector('input[name=""user""]');
                    var passInput = document.querySelector('input[name=""password""]');
                    var loginBtn  = document.querySelector('button[type=""submit""]');

                    if (userInput && passInput && loginBtn) {{
                        userInput.value = '{GrafanaUser}';
                        passInput.value = '{GrafanaPassword}';

                        // React 입력 이벤트 트리거
                        var nativeInputValueSetter = Object.getOwnPropertyDescriptor(
                            window.HTMLInputElement.prototype, 'value').set;
                        nativeInputValueSetter.call(userInput, '{GrafanaUser}');
                        userInput.dispatchEvent(new Event('input', {{ bubbles: true }}));
                        nativeInputValueSetter.call(passInput, '{GrafanaPassword}');
                        passInput.dispatchEvent(new Event('input', {{ bubbles: true }}));

                        loginBtn.click();
                    }}
                }}, 1000);
            ";

                    await GrafanaWebView.CoreWebView2.ExecuteScriptAsync(script);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Grafana 자동 로그인 오류: {ex.Message}");
            }
        }

        // Grafana 탭 선택 시
        private void GrafanaTab_GotFocus(object sender, RoutedEventArgs e)
        {
            if (_webViewInitialized && GrafanaWebView.Source == null)
                GrafanaWebView.CoreWebView2.Navigate(GrafanaBase);
        }

        // Grafana 이동 버튼
        private void GrafanaGo_Click(object sender, RoutedEventArgs e)
        {
            if (_webViewInitialized && !string.IsNullOrWhiteSpace(GrafanaUrlBox.Text))
                GrafanaWebView.CoreWebView2.Navigate(GrafanaUrlBox.Text);
        }

        // 차트 초기 설정
        private void InitCharts()
        {
            _cpuModel = CreateChartModel(OxyColor.FromRgb(137, 180, 250));
            _memModel = CreateChartModel(OxyColor.FromRgb(166, 227, 161));
            _diskModel = CreateChartModel(OxyColor.FromRgb(250, 179, 135));
            _netModel = CreateChartModel(OxyColor.FromRgb(243, 139, 168));

            CpuChart.Model = _cpuModel;
            MemChart.Model = _memModel;
            DiskChart.Model = _diskModel;
            NetChart.Model = _netModel;
        }

        // 차트 모델 생성
        private PlotModel CreateChartModel(OxyColor color)
        {
            var model = new PlotModel
            {
                Background = OxyColor.FromRgb(49, 50, 68),
                TextColor = OxyColor.FromRgb(205, 214, 244),
                PlotAreaBorderColor = OxyColor.FromRgb(88, 91, 112)
            };

            model.Axes.Add(new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                StringFormat = "HH:mm:ss",
                TextColor = OxyColor.FromRgb(205, 214, 244),
                TicklineColor = OxyColor.FromRgb(88, 91, 112)
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Minimum = 0,
                Maximum = 100,
                TextColor = OxyColor.FromRgb(205, 214, 244),
                TicklineColor = OxyColor.FromRgb(88, 91, 112)
            });

            model.Series.Add(new LineSeries
            {
                Color = color,
                StrokeThickness = 2,
                MarkerType = MarkerType.None
            });

            return model;
        }

        // 타이머 시작
        private void StartTimer()
        {
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(5)
            };
            _timer.Tick += async (s, e) => await FetchAllData();
            _timer.Start();

            Loaded += async (s, e) => await FetchAllData();
        }

        // 갱신 주기 변경
        private void IntervalCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_timer == null) return;

            var selected = (IntervalCombo.SelectedItem as ComboBoxItem)?.Content.ToString();

            if (selected == "3초")
                _timer.Interval = TimeSpan.FromSeconds(3);
            else if (selected == "5초")
                _timer.Interval = TimeSpan.FromSeconds(5);
            else if (selected == "10초")
                _timer.Interval = TimeSpan.FromSeconds(10);
            else if (selected == "30초")
                _timer.Interval = TimeSpan.FromSeconds(30);
            else
                _timer.Interval = TimeSpan.FromSeconds(5);
        }

        // 전체 데이터 가져오기
        private async Task FetchAllData()
        {
            try
            {
                var cpu = await QueryInfluxDB("cpu", "_field == \"usage_active\" and r.cpu == \"cpu-total\"");
                var mem = await QueryInfluxDB("mem", "_field == \"used_percent\"");
                var disk = await QueryInfluxDB("disk", "_field == \"used_percent\" and r.path == \"/\"");
                var net = await QueryInfluxDB("net", "_field == \"bytes_recv\"", true);

                UpdateChart(_cpuModel, _cpuPoints, cpu);
                UpdateChart(_memModel, _memPoints, mem);
                UpdateChart(_diskModel, _diskPoints, disk);
                UpdateChart(_netModel, _netPoints, net / 1024);

                CpuText.Text = $"{cpu:F1} %";
                MemText.Text = $"{mem:F1} %";
                DiskText.Text = $"{disk:F1} %";
                NetText.Text = $"{net / 1024:F1} KB/s";

                SetConnectionStatus(true);
                CheckAlerts(cpu, mem, disk);
            }
            catch (Exception ex)
            {
                SetConnectionStatus(false);
                Console.WriteLine($"데이터 오류: {ex.Message}");
            }
        }

        // 연결 상태 표시
        private void SetConnectionStatus(bool isOnline)
        {
            if (isOnline)
            {
                StatusDot.Fill = new SolidColorBrush(Color.FromRgb(166, 227, 161));
                StatusText.Text = $"오드로이드 온라인  |  마지막 갱신: {DateTime.Now:HH:mm:ss}";
            }
            else
            {
                StatusDot.Fill = new SolidColorBrush(Color.FromRgb(243, 139, 168));
                StatusText.Text = "오드로이드 오프라인 - 연결을 확인해주세요";
                CpuText.Text = "-- %";
                MemText.Text = "-- %";
                DiskText.Text = "-- %";
                NetText.Text = "-- KB/s";
            }
        }

        // 알림 체크
        private void CheckAlerts(double cpu, double mem, double disk)
        {
            var alerts = new List<string>();

            if (cpu > _cpuThreshold) alerts.Add($"CPU {cpu:F1}%");
            if (mem > _memThreshold) alerts.Add($"메모리 {mem:F1}%");
            if (disk > _diskThreshold) alerts.Add($"디스크 {disk:F1}%");

            if (alerts.Count > 0)
            {
                AlertText.Text = $"⚠ 임계치 초과: {string.Join(" / ", alerts)}";
                AlertBorder.Visibility = Visibility.Visible;
            }
            else
            {
                AlertBorder.Visibility = Visibility.Collapsed;
            }
        }

        // InfluxDB 쿼리
        private async Task<double> QueryInfluxDB(string measurement, string fieldFilter, bool isDerivative = false)
        {
            string derivativePart = isDerivative
                ? "|> derivative(unit: 1s, nonNegative: true)\n  "
                : "";

            string query = $"from(bucket: \"{Bucket}\")\n" +
                           $"  |> range(start: -1m)\n" +
                           $"  |> filter(fn: (r) => r._measurement == \"{measurement}\")\n" +
                           $"  |> filter(fn: (r) => r.{fieldFilter})\n" +
                           $"  {derivativePart}|> last()";

            var request = new HttpRequestMessage(HttpMethod.Post,
                $"{InfluxUrl}/api/v2/query?org={Org}");

            request.Headers.Add("Authorization", $"Token {Token}");
            request.Content = new StringContent(
                $"{{\"query\":\"{EscapeQuery(query)}\",\"type\":\"flux\"}}",
                Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();

            return ParseCsvValue(body);
        }

        // CSV 값 파싱
        private double ParseCsvValue(string csv)
        {
            var lines = csv.Split('\n');
            foreach (var line in lines)
            {
                if (line.StartsWith("#") || string.IsNullOrWhiteSpace(line)) continue;
                var cols = line.Split(',');
                if (cols.Length > 6 && double.TryParse(cols[6],
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out double val))
                {
                    return val;
                }
            }
            return 0;
        }

        // 차트 업데이트
        private void UpdateChart(PlotModel model, List<DataPoint> points, double value)
        {
            var series = (LineSeries)model.Series[0];
            points.Add(new DataPoint(DateTimeAxis.ToDouble(DateTime.Now), value));

            if (points.Count > 50) points.RemoveAt(0);

            series.Points.Clear();
            series.Points.AddRange(points);
            model.InvalidatePlot(true);
        }

        // 쿼리 이스케이프
        private string EscapeQuery(string query)
        {
            return query
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "");
        }

        // 임계치 설정 창 열기
        private void OpenSettings_Click(object sender, RoutedEventArgs e)
        {
            var settings = new SettingsWindow(_cpuThreshold, _memThreshold, _diskThreshold)
            {
                Owner = this
            };

            if (settings.ShowDialog() == true)
            {
                _cpuThreshold = settings.CpuThreshold;
                _memThreshold = settings.MemThreshold;
                _diskThreshold = settings.DiskThreshold;
            }
        }

        // 관리자 창 열기
        private void OpenAdmin_Click(object sender, RoutedEventArgs e)
        {
            var adminWindow = new AdminWindow();
            adminWindow.Owner = this;
            adminWindow.ShowDialog();
        }
    }
}