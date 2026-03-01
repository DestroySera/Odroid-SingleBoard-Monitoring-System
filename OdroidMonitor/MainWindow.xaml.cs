using Microsoft.Web.WebView2.Core;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using OxyPlot.Annotations;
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
        private const string InfluxUrl = "http://192.168.0.5:8086";
        private const string Token = "VXEKPAWoZxsuCsJUhrBsaBsezecXmnODzMJ2Lser7D6KfxBUZdN1WbXWagGQ5mrQemihGaIHy4BicHrcxSZDoQ==";
        private const string Org = "personal_lab";
        private const string Bucket = "odroid_metrics";
        private const string GrafanaBase = "http://192.168.0.5:3000/d/ad867gw/odroid-monitoring-system?orgId=1&from=now-30m&to=now&timezone=browser";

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

        // 게이지 모델
        private PlotModel _memGaugeModel;
        private PlotModel _diskGaugeModel;

        // 네트워크 송신 데이터
        private readonly List<DataPoint> _netSentPoints = new List<DataPoint>();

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
            // CPU 에리어 차트
            _cpuModel = CreateAreaChartModel(OxyColor.FromRgb(137, 180, 250));

            // 메모리 에리어 차트 + 게이지
            _memModel = CreateAreaChartModel(OxyColor.FromRgb(166, 227, 161));
            _memGaugeModel = CreateGaugeModel(OxyColor.FromRgb(166, 227, 161));

            // 디스크 에리어 차트 + 게이지
            _diskModel = CreateAreaChartModel(OxyColor.FromRgb(250, 179, 135));
            _diskGaugeModel = CreateGaugeModel(OxyColor.FromRgb(250, 179, 135));

            // 네트워크 송수신 차트
            _netModel = CreateNetChartModel();

            CpuChart.Model = _cpuModel;
            MemChart.Model = _memModel;
            MemGauge.Model = _memGaugeModel;
            DiskChart.Model = _diskModel;
            DiskGauge.Model = _diskGaugeModel;
            NetChart.Model = _netModel;
        }

        // 에리어 차트 생성
        private PlotModel CreateAreaChartModel(OxyColor color)
        {
            var model = new PlotModel
            {
                Background = OxyColor.FromRgb(49, 50, 68),
                TextColor = OxyColor.FromRgb(205, 214, 244),
                PlotAreaBorderColor = OxyColor.FromRgb(88, 91, 112),
                PlotMargins = new OxyThickness(40, 10, 10, 30)
            };

            model.Axes.Add(new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                StringFormat = "HH:mm:ss",
                TextColor = OxyColor.FromRgb(205, 214, 244),
                TicklineColor = OxyColor.FromRgb(88, 91, 112),
                MajorGridlineStyle = LineStyle.Dot,
                MajorGridlineColor = OxyColor.FromRgb(88, 91, 112),
                FontSize = 9
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Minimum = 0,
                Maximum = 100,
                TextColor = OxyColor.FromRgb(205, 214, 244),
                TicklineColor = OxyColor.FromRgb(88, 91, 112),
                MajorGridlineStyle = LineStyle.Dot,
                MajorGridlineColor = OxyColor.FromRgb(88, 91, 112),
                LabelFormatter = value => $"{value}%",
                FontSize = 9
            });

            // 에리어 시리즈
            var area = new AreaSeries
            {
                Color = color,
                Fill = OxyColor.FromAColor(60, color),
                StrokeThickness = 2,
                MarkerType = MarkerType.None,
                LineStyle = LineStyle.Solid
            };

            model.Series.Add(area);
            return model;
        }

        // 게이지 차트 생성
        private PlotModel CreateGaugeModel(OxyColor color)
        {
            var model = new PlotModel
            {
                Background = OxyColor.FromRgb(49, 50, 68),
                PlotAreaBorderColor = OxyColors.Transparent,
                PlotMargins = new OxyThickness(35, 10, 10, 10)
            };

            // Y축 (0~100 수치 표시)
            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Minimum = 0,
                Maximum = 100,
                MajorStep = 25,
                MinorStep = 25,
                TextColor = OxyColor.FromRgb(205, 214, 244),
                TicklineColor = OxyColor.FromRgb(88, 91, 112),
                MajorGridlineStyle = LineStyle.Dot,
                MajorGridlineColor = OxyColor.FromRgb(88, 91, 112),
                LabelFormatter = value => $"{value}%",
                FontSize = 9
            });

            // X축 숨김
            model.Axes.Add(new CategoryAxis
            {
                Position = AxisPosition.Bottom,
                IsAxisVisible = false
            });

            // 배경 바 (회색)
            var bgBar = new RectangleAnnotation
            {
                MinimumX = -0.4,
                MaximumX = 0.4,
                MinimumY = 0,
                MaximumY = 100,
                Fill = OxyColor.FromRgb(88, 91, 112),
                StrokeThickness = 0
            };

            // 값 바 (컬러)
            var valueBar = new RectangleAnnotation
            {
                MinimumX = -0.4,
                MaximumX = 0.4,
                MinimumY = 0,
                MaximumY = 0,
                Fill = color,
                StrokeThickness = 0,
                Tag = "value"
            };

            // 현재 값 텍스트 표시
            var valueText = new TextAnnotation
            {
                Text = "0%",
                TextPosition = new DataPoint(0, 50),
                TextColor = OxyColors.White,
                FontSize = 13,
                FontWeight = OxyPlot.FontWeights.Bold,
                StrokeThickness = 0,
                Background = OxyColors.Transparent,
                TextHorizontalAlignment = OxyPlot.HorizontalAlignment.Center,
                TextVerticalAlignment = OxyPlot.VerticalAlignment.Middle,
                Tag = "text"
            };

            model.Annotations.Add(bgBar);
            model.Annotations.Add(valueBar);
            model.Annotations.Add(valueText);

            return model;
        }

        // 네트워크 송수신 차트 생성
        private PlotModel CreateNetChartModel()
        {
            var model = new PlotModel
            {
                Background = OxyColor.FromRgb(49, 50, 68),
                TextColor = OxyColor.FromRgb(205, 214, 244),
                PlotAreaBorderColor = OxyColor.FromRgb(88, 91, 112),
                PlotMargins = new OxyThickness(40, 10, 10, 30)
            };

            model.Axes.Add(new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                StringFormat = "HH:mm:ss",
                TextColor = OxyColor.FromRgb(205, 214, 244),
                TicklineColor = OxyColor.FromRgb(88, 91, 112),
                MajorGridlineStyle = LineStyle.Dot,
                MajorGridlineColor = OxyColor.FromRgb(88, 91, 112),
                FontSize = 9
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Minimum = 0,
                TextColor = OxyColor.FromRgb(205, 214, 244),
                TicklineColor = OxyColor.FromRgb(88, 91, 112),
                MajorGridlineStyle = LineStyle.Dot,
                MajorGridlineColor = OxyColor.FromRgb(88, 91, 112),
                LabelFormatter = value => $"{value} KB/s",
                FontSize = 9
            });

            // 수신 에리어
            model.Series.Add(new AreaSeries
            {
                Color = OxyColor.FromRgb(137, 180, 250),
                Fill = OxyColor.FromAColor(60, OxyColor.FromRgb(137, 180, 250)),
                StrokeThickness = 2,
                MarkerType = MarkerType.None,
                Title = "수신"
            });

            // 송신 에리어
            model.Series.Add(new AreaSeries
            {
                Color = OxyColor.FromRgb(243, 139, 168),
                Fill = OxyColor.FromAColor(60, OxyColor.FromRgb(243, 139, 168)),
                StrokeThickness = 2,
                MarkerType = MarkerType.None,
                Title = "송신"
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
                var netRecv = await QueryInfluxDB("net", "_field == \"bytes_recv\"", true);
                var netSent = await QueryInfluxDB("net", "_field == \"bytes_sent\"", true);

                UpdateChart(_cpuModel, _cpuPoints, cpu);
                UpdateChart(_memModel, _memPoints, mem);
                UpdateChart(_diskModel, _diskPoints, disk);
                UpdateGauge(_memGaugeModel, mem);
                UpdateGauge(_diskGaugeModel, disk);
                UpdateNetChart(netRecv, netSent);

                CpuText.Text = $"{cpu:F1} %";
                MemText.Text = $"{mem:F1} %";
                DiskText.Text = $"{disk:F1} %";
                NetText.Text = $"{netRecv / 1024:F1} KB/s";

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

        // 에리어 차트 업데이트
        private void UpdateChart(PlotModel model, List<DataPoint> points, double value)
        {
            if (model == null || model.Series.Count == 0) return;

            var series = model.Series[0] as AreaSeries;
            if (series == null) return;

            points.Add(new DataPoint(DateTimeAxis.ToDouble(DateTime.Now), value));

            if (points.Count > 50) points.RemoveAt(0);

            series.Points.Clear();
            series.Points.AddRange(points);
            model.InvalidatePlot(true);
        }

        // 게이지 업데이트
        private void UpdateGauge(PlotModel model, double value)
        {
            var valueBar = model.Annotations[1] as RectangleAnnotation;
            var valueText = model.Annotations[2] as TextAnnotation;

            if (valueBar != null)
            {
                valueBar.MaximumY = value;

                // 수치에 따라 색상 변화
                if (value >= 90)
                    valueBar.Fill = OxyColor.FromRgb(243, 139, 168); // 빨강
                else if (value >= 70)
                    valueBar.Fill = OxyColor.FromRgb(250, 179, 135); // 주황
                else
                    valueBar.Fill = model.Annotations[1].Tag?.ToString() == "value"
                        ? valueBar.Fill
                        : OxyColor.FromRgb(166, 227, 161);           // 초록
            }

            if (valueText != null)
            {
                valueText.Text = $"{value:F1}%";
                valueText.TextPosition = new DataPoint(0, value / 2); // 바 중앙에 표시
            }

            model.InvalidatePlot(true);
        }

        // 네트워크 차트 업데이트 (송수신 분리)
        private void UpdateNetChart(double recv, double sent)
        {
            if (_netModel == null || _netModel.Series.Count < 2) return;

            var recvSeries = _netModel.Series[0] as AreaSeries;
            var sentSeries = _netModel.Series[1] as AreaSeries;

            if (recvSeries == null || sentSeries == null) return;

            double time = DateTimeAxis.ToDouble(DateTime.Now);

            _netPoints.Add(new DataPoint(time, recv / 1024));
            _netSentPoints.Add(new DataPoint(time, sent / 1024));

            if (_netPoints.Count > 50) _netPoints.RemoveAt(0);
            if (_netSentPoints.Count > 50) _netSentPoints.RemoveAt(0);

            recvSeries.Points.Clear();
            sentSeries.Points.Clear();
            recvSeries.Points.AddRange(_netPoints);
            sentSeries.Points.AddRange(_netSentPoints);
            _netModel.InvalidatePlot(true);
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