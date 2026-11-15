# v0.1 驗證記錄

驗證環境：Linux x64、.NET SDK 10.0.100，官方 OpenUtau commit `2005b9670ac312aaf0bbf2b42767fb70fe9185dd`。工作目錄原本是空白儲存庫。

## 修改檔案清單

本次均為新增：

- `.gitignore`、`global.json`、`Yue2Ja.slnx`
- `src/Yue2Ja/Yue2Ja.csproj`
- `src/Yue2Ja/CantoneseToJapanesePhonemizer.cs`
- `src/Yue2Ja/CantoneseSyllable.cs`
- `src/Yue2Ja/CantoneseJyutpingParser.cs`
- `src/Yue2Ja/BasicJapaneseMapper.cs`
- `src/Yue2Ja/JapaneseAliasResolver.cs`
- `src/Yue2Ja/CantoneseTiming.cs`
- `tests/Yue2Ja.Tests/Yue2Ja.Tests.csproj`
- `tests/Yue2Ja.Tests/CantoneseJyutpingParserTests.cs`
- `tests/Yue2Ja.Tests/PhonemizerTests.cs`
- `tests/Yue2Ja.Tests/ClassicSingerIntegrationTests.cs`
- `README.md`、`docs/compatibility.md`、`docs/validation.md`

## 結果

- 官方 Core 原始碼 Release 編譯成功，0 errors。完整首次建置有 1220 個上游 warnings；包含原有 nullable/analyzer 及 NuGet dependency advisories，本次沒有變更上游來消除它們。
- Yue2Ja Release DLL 成功產生。完整 solution 建置為 0 errors、1225 warnings（上游及轉遞的套件警告）；另外以 OpenUtauCorePath 直接參考同一官方 DLL 建置，為 0 errors、0 warnings。部署輸出沒有附帶 Core DLL。
- 59 項 xUnit 測試通過，0 失敗、0 跳過。包含要求的 14 個 IMF 精確欄位測試、額外的複合韻核／聲母測試、非法組合／聲調及安全失敗測試。
- Factory 測試使用實際 `Assembly.LoadFile()`、exported types 及官方 `PhonemizerFactory.Get()`／`Create()`，可辨認並建立插件。
- Alias 單元測試涵蓋 14 個輸入、mapped alias、tick 0、alternate fallback、音高位移、聲色、換 singer、phonetic hint、缺音及缺輸入。
- 磁碟音源整合測試使用正式 `VoicebankLoader`／`ClassicSinger`，不啟用 `VoicebankLoader.IsTest`。建立 UTF-8 character/oto 檔及合法 PCM WAV，確認 `maa1` 回傳有效 `ま` Alias，且檔案確實存在；同一音源中 `missing.wav=ね` 因缺 WAV 被正式 loader 排除，`nei5` 回傳空結果。

此音源為測試產生的合成音調 fixture，用以驗證正式載入與錄音存在檢查，不是人聲日文音源，也沒有驗證音訊渲染品質。

## 尚待人工驗收與未完成項目

沒有啟動 OpenUtau GUI，也沒有可用的真實日文人聲音源。本次已用正式 factory 和 ClassicSinger 驗證辨認／Alias 路徑，但「GUI 選單中出現插件、使用真實日文音源播放」仍需依 README 步驟人工驗收，不能宣稱已完成。

功能範圍尚不包含漢字自動轉粵拼、完整 Japanese Mapping Engine、完整 VCV/CVVC 搜尋、韻尾時間控制、YAML、自訂映射或跨音符連音。ChineseToJapanese 表、ENtoJA fallback、KOtoJA 韻尾策略只保留獨立模組的擴充位置。
