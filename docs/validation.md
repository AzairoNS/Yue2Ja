# v0.1.2 驗證記錄

問題：`nei`、`gwong` 的 Parser 已有正確 Final，但舊映射器只回傳 CV，因而分別只輸出 `ね`、`ご`。

## 修改檔案

- `src/Yue2Ja/BasicJapaneseMapper.cs`：CV 加可選 i/u、鼻音或塞音近似；不丟棄韻尾。
- `src/Yue2Ja/CantoneseToJapanesePhonemizer.cs`：逐段驗證 Alias，全部成功後回傳多個 phoneme。
- `src/Yue2Ja/JapaneseAliasResolver.cs`：逐 index 使用屬性；句首 fallback 只供第一段使用。
- `src/Yue2Ja/CantoneseTiming.cs`：韻尾放於音符組尾端，支援延長音符及短音符。
- `src/Yue2Ja/Yue2Ja.csproj`：版本 0.1.2。
- `tests/Yue2Ja.Tests/PhonemizerTests.cs`：完整序列、屬性、缺音與時間邊界測試。
- `tests/Yue2Ja.Tests/ClassicSingerIntegrationTests.cs`：正式音源載入及多段輸出整合測試。
- `README.md`、`docs/compatibility.md`、`docs/validation.md`。

未修改 OpenUtau 核心或其他 Phonemizer。

## 測試證據

環境：Linux x64、.NET SDK 10.0.100、正式 OpenUtau Core commit `2005b9670ac312aaf0bbf2b42767fb70fe9185dd`、csharp-pinyin 1.0.0。

- Release 編譯與 xUnit：88 項通過，0 失敗、0 跳過。原始碼參考的建置仍有上游 NuGet dependency advisories。
- 直接引用正式 Core DLL 的 Release 建置成功，0 warnings、0 errors。
- 開音節、漢字 G2P、無聲調及聲調容錯、hint、官方 Factory 載入測試均保留。
- 明確斷言 `你/nei5 → ね + い`、`光/gwong2 → ご + ん`；亦涵蓋 au、m/n/ng、p/t/k 及成音節鼻音。成音節 m/ng 仍只輸出一個 `ん`。
- 一般 480 ticks：兩段位置為 0、360；加入 240 ticks 延長音符後為 0、600。30 ticks 音符為 0、20，2 ticks 音符為 0、1。0/1/負數長度無法安放雙段時安全失敗。
- 每段分別套用 index 0/1 的 alternate、toneShift、voiceColor，檢查實際查找參數。
- 缺少第二段時不回傳只有第一段的結果；第二段不得使用句首 `- い` 冒充音符內連接。
- 正式 VoicebankLoader/ClassicSinger、不啟用 IsTest：磁碟 PCM WAV 與 oto.ini 同時驗證 `你/nei/nei5`、`光/gwong/gwong2` 的完整 Alias 序列及每段 WAV 存在。第一段 `ぞ` 有錄音但第二段 `く` 缺 WAV 時，`zoek3` 不會成功。
- `git diff --check` 通過。

## 限制

未在 OpenUtau GUI 或使用者實際人聲音源上播放；整合測試使用合成 WAV fixture。m/n/ng 均使用 `ん`；p/t/k 為帶元音的 `ぷ/と/く` 近似。第二段需要可匹配的簡單 CV，不支援完整 VCV/CVVC 連接。

完整 Japanese Mapping Engine、KOtoJA 式依 OTO/毫秒調整的韻尾時間、YAML 自訂映射、多字歌詞拆分及跨音符連音優化仍未完成。
