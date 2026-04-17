# PCLink

USB (RNDIS) 接続で 2 台の Windows PC をリンクし、**画面転送・HID 入力転送・ストレージ共有**をひとつのアプリケーションで実現するソフトウェアです。

---

## 概要

```
[サブPC (Device)] ──USB/RNDIS──→ [メインPC (Host)]
  ・画面をキャプチャして転送           ・リモートディスプレイで表示
  ・キーボード/マウス/ペン/タッチ入力   ・受信した入力を転送
  ・iSCSI でストレージを公開           ・iSCSI イニシエーターで接続
```

---

## 機能一覧

| 機能 | 説明 |
|------|------|
| **画面転送** | DXGI Desktop Duplication API (GDI フォールバック) で画面キャプチャ → JPEG 圧縮 → TCP 転送 |
| **HID 入力転送** | Raw Input (キーボード・マウス) + Pointer API (ペン・タッチ) をキャプチャして HID レポートとして転送 |
| **ストレージ共有** | Windows iSCSI Target Server を利用してドライブ・フォルダーを共有 |
| **ペアリング** | 6 桁の共有シークレットによるデバイス認証 |
| **タスクトレイ常駐** | 両アプリとも最小化でタスクトレイに格納、通知バルーン対応 |
| **自動起動** | Windows スタートアップ登録 (HKCU Run) に対応 |

---

## アーキテクチャ

```
PCLink.sln
├── PCLink.Core          (netstandard2.0) ── 共有プロトコル・サービスライブラリ
│   ├── Protocol/        TcpConnection, ConnectionManager, PairingManager, Packet
│   ├── Display/         DxgiScreenCapture, GdiScreenCapture, DisplayTransferService,
│   │                    DisplayReceiverService, JpegFrameEncoder
│   ├── Input/           InputCaptureService, HidTransferService, HidReceiverService,
│   │                    RawInputCapture, PointerInputCapture
│   ├── Storage/         iScsiTargetManager, iScsiInitiatorManager, WmiService
│   ├── Config/          ConnectionProfile, NetworkInterfaceDetector
│   └── Security/        (将来実装)
│
├── PCLink.Host.App      (net8.0-windows / WinForms) ── メインPC 側
│   ├── MainForm         左サイドバーナビ + コンテンツパネル + ステータスバー
│   ├── ConnectionPanel  デバイス IP 入力・自動検出・接続状態インジケーター・履歴
│   ├── StatusDashboard  FPS / 遅延 / 帯域 / HID / ストレージ をリアルタイム表示
│   └── RemoteDisplayForm リモートディスプレイウィンドウ (フルスクリーン対応)
│
├── PCLink.Device.App    (net8.0-windows / WinForms) ── サブPC 側
│   ├── MainForm         コンパクト 400×600 ウィンドウ + 機能トグル
│   ├── DeviceService    TCP サーバー・各サービスのライフサイクル管理
│   └── StorageShareForm iSCSI ターゲット設定
│
├── PCLink.Tests         (net8.0 / xUnit) ── 単体テスト
└── PCLink.Installer     WiX Toolset v4 ── インストーラー (MSI + Bundle)
```

---

## 必要環境

### 共通
- Windows 10/11 x64
- .NET 8 Runtime (Windows Desktop)
- USB ケーブル (USB-C または USB-A) ── RNDIS ドライバーが必要

### メインPC (Host)
- 特別な要件なし

### サブPC (Device)
- 画面転送: DirectX 11 対応 GPU (DXGI Desktop Duplication)、または GDI フォールバック
- ストレージ共有 (オプション): Windows Server iSCSI ターゲット機能、または [StarWind Virtual SAN 無償版](https://www.starwindsoftware.com/starwind-virtual-san-free)

---

## ビルド方法

```powershell
# リポジトリをクローン
git clone https://github.com/<your-username>/PcLink.git
cd PcLink

# NuGet パッケージを復元してビルド
dotnet build PCLink.sln -c Release

# テスト実行
dotnet test PCLink.Tests/PCLink.Tests.csproj -c Release
```

### インストーラーのビルド (WiX v4 が必要)

```powershell
# WiX Toolset CLI をインストール
dotnet tool install --global wix

# 各アプリを発行
dotnet publish PCLink.Host.App   -c Release -r win-x64 --self-contained false
dotnet publish PCLink.Device.App -c Release -r win-x64 --self-contained false

# MSI をビルド
cd PCLink.Installer
wix build Product.wxs -ext WixToolset.UI.wixext -o PCLinkSetup.msi
```

---

## 使い方

### 初回セットアップ

1. USB ケーブルで 2 台の PC を接続する
2. サブPC に RNDIS ドライバーが認識されていることを確認 (デバイスマネージャーで「USB Ethernet/RNDIS Gadget」)
3. 両 PC に `PCLink.Host.App.exe` / `PCLink.Device.App.exe` をそれぞれ配置して起動する

### 接続手順

```
[サブPC] PCLink Device を起動 → 「開始」ボタンをクリック → 待機状態になる

[メインPC] PCLink Host を起動 → 「接続」パネル
           → 「自動検出」ボタンで RNDIS IP を取得 (通常 192.168.137.2)
           → 「接続」ボタンをクリック
```

### 各機能の操作

| 操作 | 方法 |
|------|------|
| リモートディスプレイ表示 | Host → ナビ「モニター」→「リモートディスプレイを開く」 |
| フルスクリーン切替 | リモートディスプレイウィンドウで **F11** キー |
| ストレージ共有設定 | Device → 「ストレージ設定...」ボタン |
| 切断 | タスクトレイアイコン右クリック → 「切断」 |

---

## ネットワーク構成

| 用途 | プロトコル | ポート |
|------|----------|--------|
| 制御チャンネル | TCP | 7100 |
| 画面転送 | TCP | 7101 |
| HID 入力 | TCP | 7102 |
| iSCSI | TCP | 3260 |
| ハートビート | TCP | 7199 |

Windows Defender ファイアウォールで上記ポートの受信を許可してください。

```powershell
# ファイアウォール規則の追加 (管理者権限で実行)
New-NetFirewallRule -DisplayName "PCLink" -Direction Inbound -Protocol TCP `
  -LocalPort 7100,7101,7102,3260,7199 -Action Allow
```

---

## 既知の制限事項・今後の予定

- [ ] **仮想ディスプレイドライバー** (IddCx) ── EV 証明書と WHQL 認定が必要なため将来フェーズで対応
- [ ] **暗号化** ── Security モジュールは未実装 (TCP は現状平文)
- [ ] **ペアリング UI** ── 6 桁コードの入力 UI は未実装
- [ ] **音声転送** ── 未実装
- [ ] **複数モニター** ── 現状は主モニターのみ対応

---

## ライセンス

MIT License — 詳細は [LICENSE](LICENSE) を参照してください。
