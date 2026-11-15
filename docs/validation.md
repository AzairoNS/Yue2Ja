# v0.1.3 驗證記錄

使用者回報 PR #1 合併後複合音節無輸出；截圖只顯示首字「媽」的 `- ま`。前版的可重現限制是：連續音第一段缺少前母音查找、第二段只搜尋獨立 CV，缺少任一段便回傳空結果。截圖與該限制相符，但未取得使用者實際 oto.ini，不能聲稱已確認其全部 Alias。

## 修改清單

- `src/Yue2Ja/JapaneseAliasResolver.cs`：非句首嘗試 context + CV、* CV、CV；回傳匹配的日文母音及缺音診斷。
- `src/Yue2Ja/CantoneseToJapanesePhonemizer.cs`：由相鄰前音符的最後一段建立 context，並傳遞到同音符內韻尾。
- `src/Yue2Ja/CantoneseTiming.cs`：透過正式 Phoneme.error API 回傳缺音原因；原有分段時間保持不變。
- `src/Yue2Ja/Yue2Ja.csproj`：版本 0.1.3。
- `tests/Yue2Ja.Tests/PhonemizerTests.cs`：context、fallback 順序、覆寫屬性、錯誤結果及不誤用錯誤 context 的測試。
- `tests/Yue2Ja.Tests/ClassicSingerIntegrationTests.cs`：完全沒有獨立 CV 的連續音／wildcard 磁碟音源與相連漢字音符測試。
- `README.md`、`docs/compatibility.md`、`docs/validation.md`。

基於 main `9f29a5c`，保留使用者最新的 eo→o 映射修改。未修改 OpenUtau 核心或其他 Phonemizer。

## 驗證

環境：Linux x64、.NET SDK 10.0.100、正式 OpenUtau Core `2005b9670ac312aaf0bbf2b42767fb70fe9185dd`、csharp-pinyin 1.0.0。

- Release 編譯及 xUnit：98 項通過，0 失敗、0 跳過。原始碼參考仍有上游套件警告。
- CV、句首 - CV、漢字／粵拼、複合音節、韻尾時間、缺 WAV、逐 index 覆寫及短音符回歸測試保留。
- 正式 VoicebankLoader/ClassicSinger、不啟用 IsTest：只有 `- ま / a ね / e い / i ご / o ん`，完全沒有獨立 `ま/ね/い/ご/ん` 的磁碟音源，經 SetUp 與 Process 能為相連「媽、你、光」產生全部 5 個有效 Alias。
- 另一組磁碟測試只有 `- ま / * ね / * い / * ご / * ん`，確認 wildcard fallback。
- 每段皆驗證 error 為 null、TryGetMappedOto 成功、WAV 存在。CV fixture 仍通過，沒有為了 VCV 破壞 CV 音源。
- context 來自最後一段的日文映射：maa→a、nei→i、gwong→n、syu→u、sik→u、jat→o；忽略實際 mapped alias 的音高／聲色後綴。
- 正確 context 優先於 wildcard/CV，並遵守 index 1 的 alternate、toneShift、voiceColor。
- 缺音回傳帶 Exception 的錯誤結果，指出 segment 2 及嘗試的 `e い, * い, い`。不會拿 `o い` 或句首 `- い` 假裝正確連接，也不會默默只輸出第一段。

## 限制

未操作使用者 OpenUtau GUI 或實際人聲音源。測試音源使用合成 WAV fixture。仍須以使用者音源的 oto.ini／錯誤訊息確認是否採用本版支援的 Alias 格式。

保留既有基本近似：m/n/ng→ん；p/t/k→ぷ/と/く。完整日文映射、CVVC、音源特有的命名、精細 OTO/毫秒韻尾時間及 YAML 自訂映射仍未完成。
