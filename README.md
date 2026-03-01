# 🖥 Odroid Monitoring System

실시간으로 오드로이드(Single Board Computer) 하드웨어 정보를 모니터링하는 시스템입니다.
InfluxDB, Telegraf, Grafana를 활용한 데이터 수집/시각화와 Windows WPF 모니터링 소프트웨어로 구성되어 있습니다.

---

## 📌 주요 기능

- **실시간 모니터링**: CPU, 메모리, 디스크, 네트워크 트래픽 실시간 수집
- **Grafana 대시보드**: 웹 기반 시각화 대시보드
- **WPF 모니터링 앱**: Windows 전용 실시간 모니터링 소프트웨어
- **로그인/회원가입**: PostgreSQL 기반 유저 인증 (BCrypt 암호화)
- **아이디 저장**: 로그인 시 아이디 저장/불러오기 기능
- **관리자 페이지**: 유저 권한 관리, 비밀번호 변경, 유저 삭제
- **알림 기능**: 임계치 초과 시 경고 배너 표시 (사용자 설정 가능)
- **Grafana WebView**: WPF 앱 내 Grafana 대시보드 자동 로그인 및 임베드
- **다양한 차트**: 에리어 차트, 게이지 차트, 네트워크 송수신 분리 차트

---

## 🛠 기술 스택

| 구분 | 기술 |
|------|------|
| 데이터 수집 | Telegraf |
| 데이터베이스 | InfluxDB (시계열), PostgreSQL (유저) |
| 시각화 | Grafana |
| 모니터링 앱 | WPF (.NET Framework 4.7.2) |
| 컨테이너 | Docker |

---

## 📋 전체 시스템 구조

```
오드로이드 하드웨어
      ↓
Telegraf (데이터 수집)
      ↓
InfluxDB (시계열 데이터 저장)
      ↓
Grafana (웹 대시보드) + WPF 앱 (Windows 모니터링)
      ↑
PostgreSQL (유저 데이터 저장)
```

---

## 🚀 설치 및 설정 방법

### 사전 요구사항

- 오드로이드 (Ubuntu 기반)
- Docker 설치
- Windows PC (WPF 앱 실행용)
- Visual Studio 2022

---

### 1단계 - Docker 네트워크 생성

오드로이드에서 아래 명령어 실행:

```bash
docker network create monitoring
```

---

### 2단계 - InfluxDB 설치 및 실행

```bash
docker run -d \
  --name influxdb \
  --network monitoring \
  -p 8086:8086 \
  --restart always \
  influxdb:2.0
```

InfluxDB 초기 설정 (`http://오드로이드IP:8086`):
- Organization: `YOUR_INFLUXDB_ORG`
- Bucket: `YOUR_INFLUXDB_BUCKET`
- 생성된 API Token 저장

---

### 3단계 - Telegraf 설치 및 설정

```bash
docker run -d \
  --name telegraf \
  --network host \
  --restart always \
  -v /etc/telegraf/telegraf.conf:/etc/telegraf/telegraf.conf \
  telegraf
```

`/etc/telegraf/telegraf.conf` 설정:

```toml
[agent]
  interval = "10s"
  flush_interval = "10s"

[[outputs.influxdb_v2]]
  urls = ["http://localhost:8086"]
  token = "YOUR_INFLUXDB_TOKEN"
  organization = "YOUR_INFLUXDB_ORG"
  bucket = "YOUR_INFLUXDB_BUCKET"

[[inputs.cpu]]
  percpu = true
  totalcpu = true
  collect_cpu_time = false
  report_active = true

[[inputs.mem]]

[[inputs.disk]]
  ignore_fs = ["tmpfs", "devtmpfs"]

[[inputs.net]]
  interfaces = ["eth0"]
```

> `YOUR_INFLUXDB_TOKEN` 부분을 InfluxDB에서 생성한 토큰으로 교체

---

### 4단계 - Grafana 설치 및 실행

```bash
docker run -d \
  --name grafana \
  --network monitoring \
  -p 3000:3000 \
  --restart always \
  grafana/grafana
```

Grafana 설정 (`http://오드로이드IP:3000`):
1. 기본 로그인: `admin` / `admin`
2. **Configuration → Data Sources → Add data source → InfluxDB** 선택
3. 아래 정보 입력:
   - URL: `http://influxdb:8086`
   - Query Language: `Flux`
   - Organization: `YOUR_INFLUXDB_ORG`
   - Token: `YOUR_INFLUXDB_TOKEN`
   - Default Bucket: `YOUR_INFLUXDB_BUCKET`
4. **Save & Test** 클릭

---

### 5단계 - Grafana 대시보드 구성

각 패널 Flux 쿼리:

**CPU 사용률**
```flux
from(bucket: "YOUR_INFLUXDB_BUCKET")
  |> range(start: -1h)
  |> filter(fn: (r) => r._measurement == "cpu")
  |> filter(fn: (r) => r._field == "usage_active")
  |> filter(fn: (r) => r.cpu == "cpu-total")
```

**메모리 사용률**
```flux
from(bucket: "YOUR_INFLUXDB_BUCKET")
  |> range(start: -1h)
  |> filter(fn: (r) => r._measurement == "mem")
  |> filter(fn: (r) => r._field == "used_percent")
```

**디스크 사용량**
```flux
from(bucket: "YOUR_INFLUXDB_BUCKET")
  |> range(start: -1h)
  |> filter(fn: (r) => r._measurement == "disk")
  |> filter(fn: (r) => r._field == "used_percent")
  |> filter(fn: (r) => r.path == "/")
```

**네트워크 트래픽**
```flux
from(bucket: "YOUR_INFLUXDB_BUCKET")
  |> range(start: -1h)
  |> filter(fn: (r) => r._measurement == "net")
  |> filter(fn: (r) => r._field == "bytes_recv" or r._field == "bytes_sent")
  |> derivative(unit: 1s, nonNegative: true)
```

---

### 6단계 - PostgreSQL 설치 및 설정

```bash
docker run -d \
  --name postgres \
  --network monitoring \
  -e POSTGRES_PASSWORD=YOUR_PASSWORD \
  -e POSTGRES_USER=admin \
  -e POSTGRES_DB=odroid_users \
  -p 5432:5432 \
  --restart always \
  postgres:15
```

테이블 생성:

```bash
docker exec -it postgres psql -U admin -d odroid_users
```

```sql
CREATE TABLE users (
    id SERIAL PRIMARY KEY,
    username VARCHAR(50) UNIQUE NOT NULL,
    password VARCHAR(255) NOT NULL,
    is_admin BOOLEAN DEFAULT FALSE,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- 관리자 계정 생성
INSERT INTO users (username, password, is_admin)
VALUES ('admin', 'admin1234', TRUE);
```

---

### 7단계 - Docker 네트워크 연결 확인

```bash
docker network connect monitoring influxdb
docker network connect monitoring grafana
docker network connect monitoring postgres
```

> Telegraf는 host 모드로 실행되므로 네트워크 연결 불필요

---

### 8단계 - WPF 앱 설정

`DatabaseHelper.cs` 연결 문자열 수정:

```csharp
private const string ConnStr = "Host=오드로이드IP;Port=5432;Database=YOUR_DATABASE_NAME;Username=YOUR_DATABASE_USERNAME;Password=YOUR_PASSWORD;";
```

`MainWindow.xaml.cs` InfluxDB 연결 정보 수정:

```csharp
private const string InfluxUrl       = "http://오드로이드IP:8086";
private const string Token           = "YOUR_INFLUXDB_TOKEN";
private const string Org             = "YOUR_INFLUXDB_ORG";
private const string Bucket          = "YOUR_INFLUXDB_BUCKET";
private const string GrafanaBase     = "http://오드로이드IP:3000/d/YOUR_DASHBOARD_ID";
private const string GrafanaUser     = "YOUR_GRAFANA_USER";
private const string GrafanaPassword = "YOUR_GRAFANA_PASSWORD";
```

---

## 📦 WPF 앱 NuGet 패키지

| 패키지 | 버전 | 용도 |
|--------|------|------|
| OxyPlot.Wpf | 2.2.0 | 차트 시각화 |
| Microsoft.Web.WebView2 | 최신 | Grafana WebView |
| Npgsql | 4.1.13 | PostgreSQL 연결 |
| BCrypt.Net-Next | 4.1.0 | 비밀번호 암호화 |
| Newtonsoft.Json | 13.0.4 | JSON 파싱 |
| InfluxDB.Client | 5.0.0 | InfluxDB 연결 |

패키지 설치:

```powershell
Install-Package OxyPlot.Wpf
Install-Package Microsoft.Web.WebView2
Install-Package Npgsql -Version 4.1.13
Install-Package BCrypt.Net-Next
Install-Package Newtonsoft.Json
Install-Package InfluxDB.Client
```

---

## 📁 프로젝트 구조

```
OdroidMonitor/
├── App.xaml                    # 앱 시작점 (SplashScreen)
├── SplashScreen.xaml           # 시작 화면 (FadeOut 애니메이션)
├── SplashScreen.xaml.cs
├── LoginWindow.xaml            # 로그인/회원가입 화면
├── LoginWindow.xaml.cs
├── MainWindow.xaml             # 메인 모니터링 화면
├── MainWindow.xaml.cs
├── AdminWindow.xaml            # 관리자 페이지
├── AdminWindow.xaml.cs
├── SettingsWindow.xaml         # 임계치 설정 창
├── SettingsWindow.xaml.cs
├── PasswordChangeDialog.xaml   # 비밀번호 변경 다이얼로그
├── PasswordChangeDialog.xaml.cs
└── DatabaseHelper.cs           # PostgreSQL 연결 및 쿼리
```

---

## ⚙️ WPF 앱 주요 기능 설명

| 기능 | 설명 |
|------|------|
| 스플래시 스크린 | 앱 시작 시 FadeOut 애니메이션 로딩 화면 |
| 로그인/회원가입 | BCrypt 암호화 기반 유저 인증 |
| 아이디 저장 | 로그인 시 아이디 저장/불러오기 (로컬 파일 저장) |
| CPU 차트 | 에리어 차트로 시간별 사용률 흐름 표시 |
| 메모리 차트 | 에리어 차트 + 게이지 (수치 및 색상 변화) |
| 디스크 차트 | 에리어 차트 + 게이지 (수치 및 색상 변화) |
| 네트워크 차트 | 송신/수신 분리 에리어 차트 (KB/s 단위) |
| 갱신 주기 설정 | 3초/5초/10초/30초 선택 가능 |
| 연결 상태 표시 | 온라인(초록)/오프라인(빨강) 실시간 표시 |
| 임계치 알림 | CPU 80% / 메모리 85% / 디스크 90% 초과 시 경고 (사용자 설정 가능) |
| 게이지 색상 변화 | 70% 이상 주황, 90% 이상 빨강으로 자동 변경 |
| Grafana WebView | 앱 내에서 Grafana 대시보드 자동 로그인 후 직접 확인 |
| 관리자 페이지 | 유저 목록 조회, 권한 변경, 비밀번호 변경, 유저 삭제 |

---

## 🔒 보안 주의사항

- `DatabaseHelper.cs`의 DB 비밀번호를 환경변수로 관리 권장
- `MainWindow.xaml.cs`의 InfluxDB 토큰을 환경변수로 관리 권장
- GitHub에 올리기 전 토큰 및 비밀번호를 반드시 제거하거나 `.gitignore` 처리

`.gitignore` 권장 설정:

```
bin/
obj/
*.user
.vs/
packages/
saved_id.txt
```

---

## 📝 License

MIT License