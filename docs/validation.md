# v0.1.1 驗證記錄

驗證環境：Linux x64、.NET SDK 10.0.100，正式 OpenUtau Core commit `2005b9670ac312aaf0bbf2b42767fb70fe9185dd`，`csharp-pinyin` 1.0.0。

## 本次修改清單

- `src/Yue2Ja/Yue2Ja.csproj`：版本 0.1.1、明確加入 csharp-pinyin；只參考 Core，保留可配置的原始碼／DLL 路徑；TargetFramework 與官方 Core 同為 net10.0。
- `src/Yue2Ja/CantoneseG2p.cs`（新增）：實際 Pinyin.Jyutping G2P 與 SetUp 批次轉寫。
- `src/Yue2Ja/CantoneseToJapanesePhonemizer.cs`：接入 SetUp 和直接 Process 的漢字轉寫，保留使用者的作者／標籤設定。
- `src/Yue2Ja/CantoneseJyutpingParser.cs`：接受無聲調、0–9 單數字後綴，不以詞彙聲調拒絕合法音節。
- `src/Yue2Ja/CantoneseSyllable.cs`：說明未指定聲調及 7/8/9 的正規化。
- `src/Yue2Ja/JapaneseAliasResolver.cs`：句首 CV 缺音時再驗證 `- CV`。
- `tests/Yue2Ja.Tests/CantoneseJyutpingParserTests.cs`
- `tests/Yue2Ja.Tests/PhonemizerTests.cs`
- `tests/Yue2Ja.Tests/ClassicSingerIntegrationTests.cs`
- `README.md`、`docs/compatibility.md`、`docs/validation.md`

未修改 OpenUtau 核心或其他 Phonemizer。

## 結果

1. `dotnet test Yue2Ja.slnx -c Release --no-restore`：正式 Core 原始碼參考、Release 插件及測試均編譯成功；76 項測試通過，0 失敗、0 跳過。原始碼參考建置仍顯示上游 NuGet dependency advisories，本次未更動上游套件。
2. `dotnet build src/Yue2Ja/Yue2Ja.csproj -c Release -p:OpenUtauCorePath=.../OpenUtau.Core.dll`：成功，0 warnings、0 errors。產物為 `src/Yue2Ja/bin/Release/net10.0/Yue2Ja.dll`。
3. 真正 csharp-pinyin 字典測試，沒有 mock G2P：`媽`、`妈`、`嗎` 可產生可解析的粵拼；`媽`、`maa`、`maa1` 在可用 CV 錄音下輸出同一 Alias。
4. SetUp 測試：`媽`→`maa`、`你`→`nei`，保留原音符音高、位置、長度、屬性、hint 及延長音符；hint 優先。Process 未先呼叫 SetUp 亦可處理漢字。
5. Parser 測試：保留原來指定的 14 個 IMF 精確欄位案例；增加無聲調、成音節鼻音、0 後綴、7/8/9 正規化、入聲 2/4/5 的容錯。非法聲母／韻母、多音節與多數字仍安全失敗。
6. 正式 `VoicebankLoader`／`ClassicSinger` 整合測試，不啟用 IsTest：分別建立只有 `ま`、只有 `- ま` 的磁碟音源，包含合法 PCM WAV。`媽`、`妈`、`maa`、`maa1`、`maa6`、`maa7` 均能輸出存在的 Alias；缺少 WAV 的 `ね` 被正式 loader 排除，`nei5` 不會成功。
7. 官方 `Assembly.LoadFile()`／`PhonemizerFactory.Get()` 可辨認並建立更新後的插件，註冊 tag 為 `YUEtoJA`、language 為 `ZH-YUE`。
8. 檔案差異通過 `git diff --check`。

## 驗證範圍與限制

磁碟音源使用測試產生的合成音調 WAV，用以驗證正式載入及錄音存在檢查，不是日文人聲音源。未在 OpenUtau GUI 上操作，也未取得使用者出問題的音源；不能宣稱已在該音源上確認播放成功。

v0.1.1 已修正漢字沒有 G2P 呼叫、無聲調粵拼被拒絕及詞彙聲調造成拒絕等可重現問題。原先 `maa1` 在有效 `ま` CV 音源下已可通過，因此使用者現場的所有無輸出情況不能一概歸因於聲調。更新後仍需確認載入的是新 DLL，以及音源含有對應 Alias/WAV。純 VCV 的音符間銜接尚未支援。

未完成項目：多字歌詞拆分、完整 Japanese Mapping Engine、完整 VCV/CVVC 搜尋、韻尾時間控制、YAML 自訂映射及跨音符連音優化。
