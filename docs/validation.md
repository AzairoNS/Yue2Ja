# 成音節 m 原生錄音驗證記錄

基於 main `a041f8d`（PR #10 已合併）；組件版本 0.1.12。成音節 m 優先使用 m 或 CVVC，沒有才以ん模擬。

## 修改檔案

- `src/Yue2Ja/BasicJapaneseMapper.cs`：只有成音節 m 增加原生 m 候選，保留ん fallback。
- `src/Yue2Ja/JapaneseAliasResolver.cs`：m、前母音 VC、- m、其餘 VC 的查找，以及原生 m 的鼻音 context。
- `src/Yue2Ja/Yue2Ja.csproj`：版本 0.1.12。
- `tests/Yue2Ja.Tests/PhonemizerTests.cs`、`tests/Yue2Ja.Tests/ClassicSingerIntegrationTests.cs`。
- `README.md`、`docs/compatibility.md`、`docs/validation.md`。

未修改 Process、Timing、Parser、G2P、ng 聲母、韻尾 m 或 OpenUtau 核心。

## 結果

環境：Linux x64、.NET SDK 10.0.100、正式 OpenUtau Core `2005b9670ac312aaf0bbf2b42767fb70fe9185dd`、csharp-pinyin 1.0.0。

- Release 編譯與 xUnit：337 項通過，0 失敗、0 跳過；包含既有 307 項回歸。原始碼參考仍有上游套件警告。
- 直接引用正式 Core DLL 的 Release 建置成功，0 warnings、0 errors。
- m、- m、a m、i m、u m、e m、o m 各自只有一種可用且同時有ん時，都選原生／CVVC 候選；m/m4/首尾空白的輸入皆可。
- 所有候選都存在時，獨立 m 優先；沒有 m 時前字的 a/i/u/e/o 對應 VC 優先於其他版本。前字沒有母音（如 ng5）不會捏造 n m 候選。
- 所有原生／VC 候選缺音時回退ん；全部缺音時回報錯誤並列出嘗試過的 Alias。
- index 0 保留 alternate、toneShift、voiceColor，位置維持 tick 0；輸入 m4 的詞彙聲調不會變成 OTO 後綴。
- 後接 nei 可使用 n ね，確認原生 m 的後字 context 正確。
- sam 的韻尾 m 仍優先 a m，不改用獨立 m；成音節 ng5 仍使用ん，不查獨立 m。
- 正式 VoicebankLoader/ClassicSinger、不啟用 IsTest：七種原生／VC 錄音各自的磁碟音源均能輸出有效 Alias 並驗證 WAV 存在。
- 混色磁碟音源驗證所選聲色優先：CV 的ん_CV 可優先於主聲色 m；CVVC 可選 m_CVVC；VCV 可選 o m_VCV。
- 自訂 presamp 分隔符 VCPAD=_、VCVPAD=~，a_m、-_m、-~m 均可識別。

## 限制

未在使用者實際音源或 GUI 中播放，磁碟音源使用合成 WAV。若只有母音 VC，可用它近似延長成音節 m，但不保證錄音本身具備自然的獨立鼻音起始；只有真正的 m 樣本才是獨立發音錄音。聲色偏好優先於 Alias 類型，保留缺音時的一般 fallback。
