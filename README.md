# Gyro2RStick

8BitDo Pro 3 の D-input モードで取得したジャイロを、仮想 Xbox 360 コントローラーのRスティックに変換する軽量なWindowsアプリです。物理スティック、トリガー、標準ボタンも仮想コントローラーに転送します。

## 必要なもの

- Windows 10 (1903以降) / Windows 11
- 8BitDo Pro 3 Bluetooth Gamepad。モードスイッチを **D** にしてBluetooth接続してください。
- **ViGEmBus** ドライバー。仮想Xbox 360コントローラーを作るために必要です。[公式リリースページ](https://github.com/nefarius/ViGEmBus/releases)から入手できます。配布元のViGEmプロジェクトは2023年に終了・アーカイブされており、ドライバーは現在メンテナンスされていません。導入前に配布元と署名を確認してください。
- ソースからビルド・起動する場合は .NET 8 SDK。自己完結型の公開ファイルを使う場合、.NET Runtime は不要です。
- [HidHide](https://github.com/nefarius/HidHide/releases) は必須ではありません。ゲームが物理コントローラーと仮想コントローラーの両方を拾って二重入力になる場合に限り、物理コントローラーをゲームから隠す用途で任意に利用します。隠す場合もこのアプリには入力デバイスへのアクセスを許可してください。

## 起動

```powershell
dotnet run --project src\Gyro2RStick\Gyro2RStick.csproj
```

起動後、コントローラーを静止させてジャイロのゼロ点補正が終わるまで待ちます。終了は `Ctrl+C` です。ゲーム側では「Xbox 360 Controller」を選択してください。

## 調整

`src\Gyro2RStick\gyro2rstick.json` の値を調整し、アプリを再起動します。

- `MaxRateDegreesPerSecond`: この角速度でRスティックが最大入力になります。小さいほど敏感です。
- `DeadzoneDegreesPerSecond`: 静止時の微小なジャイロノイズを無視します。
- `SmoothingMilliseconds`: ノイズ低減の平滑化時間です。遅延を減らしたい場合は小さくします。
- `CalibrationSeconds`: 起動時のゼロ点補正時間です。この間はコントローラーを動かさないでください。
- `InvertYaw` / `InvertPitch`: 水平・垂直方向の反転です。

Rスティックはジャイロ入力と物理Rスティック入力を加算し、範囲を超えないよう制限します。

8BitDo Pro 3 のHIDレポート配置は、公開されている [SDLの8BitDo HIDドライバー](https://github.com/libsdl-org/SDL/blob/main/src/joystick/hidapi/SDL_hidapi_8bitdo.c)を参照しています。

## ビルドとテスト

```powershell
dotnet test tests\Gyro2RStick.Tests\Gyro2RStick.Tests.csproj
dotnet publish src\Gyro2RStick\Gyro2RStick.csproj -c Release -r win-x64 --self-contained true
```

公開用ファイルは `src\Gyro2RStick\bin\Release\net8.0-windows\win-x64\publish` に出力されます。`gyro2rstick.json` は実行ファイルと同じフォルダーに置きます。ViGEmBusドライバーは自己完結型発行にも含まれず、別途インストールが必要です。

GitHub Actionsはプッシュ時とPull Request時にテストとWindows x64向けビルドを実行し、実行ファイル一式を `Gyro2RStick-win-x64` というActions artifactとして保存します。GitHubリポジトリにはビルド済みファイルを含めず、Actionsの実行結果からartifactをダウンロードしてください。
