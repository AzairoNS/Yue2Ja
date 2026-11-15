# 相容性基準與資料依據

## OpenUtau

官方儲存庫：https://github.com/stakira/OpenUtau

本次檢查並編譯的 commit：`2005b9670ac312aaf0bbf2b42767fb70fe9185dd`。

- `OpenUtau.Plugin.Builtin/KOtoJAPhonemizer.cs`：參考其 IMF 資料流與直接覆寫 Process 的方式，沒有繼承 BaseKoreanPhonemizer，也沒有使用韓文拆解。
- `OpenUtau.Core/OpenUtau.Core.csproj` 與 `OpenUtau.Plugin.Builtin/OpenUtau.Plugin.Builtin.csproj`：TargetFramework 均為 `net10.0`。
- `OpenUtau.Core/Api/Phonemizer.cs`：namespace 為 `OpenUtau.Api`；Phonemizer 與 attribute 實際在 `OpenUtau.Core.dll`。需要覆寫 `SetSinger(USinger)`、`Process(Note[], Note?, Note?, Note?, Note?, Note[])`；Result 含 Phoneme[]，phoneme 的 position 是相對 tick。
- `OpenUtau.Core/Ustx/USinger.cs`：namespace 為 `OpenUtau.Core.Ustx`；本插件使用 `TryGetMappedOto(string, int, string, out UOto)` 與 `UOto.Alias`。
- `OpenUtau.Core/DocManager.cs`：`SearchAllPlugins()` 搜尋資料目錄 Plugins，透過 `Assembly.LoadFile()` / `GetExportedTypes()` 找到公開的 Phonemizer 子類，再交給 `PhonemizerFactory.Get(Type)` 讀取 attribute。
- `OpenUtau.Core/Api/PhonemizerFactory.cs`：依 attribute 註冊並以無參數建構子實例化。插件 ID 為 `Yue2Ja.CantoneseToJapanesePhonemizer`。

沒有修改官方核心或既有 Phonemizer。沒有使用自製 API stub 作為編譯／相容性證據。尚未驗證其他 OpenUtau commit 或舊版 .NET runtime；沒有使用者既有安裝版本可供比較。

## 粵拼音節表

標準拼寫依據：[香港語言學學會粵拼方案](https://jyutping.org/jyutping/)。IMF 的 Medial 在本專案指韻核（包括 aa、oe、eo、yu），Final 指鼻音、塞音或雙元音的 i/u 韻尾，不是漢語介音的狹義定義。

聲母／韻母組合採用顯式表，避免「所有聲母 × 所有韻母」導致 `fyu1` 等不合法組合通過。表中事實性的音節拼寫參照 [Rime Cantonese 字音表](https://github.com/rime/rime-cantonese/blob/master/jyut6ping3.chars.dict.yaml)；上游署名 [CanCLID/rime-cantonese-upstream](https://github.com/CanCLID/rime-cantonese-upstream)。該資料檔標示版本為 `2023.06.01`，本次參考快照 SHA-256：`d5c06066ae160bcba5d4340b6424f845e1a3f86caab7e67e5b1725e01458afc6`。

只取標準韻母拼寫及 eu/em/en/ep/et/om/op 等邊緣／借詞韻母範圍內、字音表已見的組合，去除漢字、權重與詞彙聲調，再另處理 m/ng 成音節鼻音。這不是詞典或漢字轉寫表，也不要求使用者下載 Rime。未收錄的方言、臨時擬聲或新借詞組合會安全失敗。v0.1.1 起聲調只作 metadata：可省略或帶單個 0–9 數字；0／省略表示未指定，7/8/9 正規化為 1/3/6。即使入聲後接 2/4/5 也不會因此拒絕發音。聲母／韻母組合仍受驗證。

## v0.1.1 G2P 與建置修正

已檢查 GitHub 上的使用者修改（`a48fa88`）並保留 `YUEtoJA`、作者 AzairoNS、語言 ZH-YUE 的註冊資訊。將 `net10.0-windows` 改為與官方 Core 相同、亦可在 Windows 執行的 `net10.0`；插件只需要 Core API，移除對 OpenUtau UI 及整個 Builtin 專案的參考。透過 `OpenUtauSourceDir` 或 `OpenUtauCorePath` 配置不同的實際目錄，不依賴使用者特定的來源碼擺放方式。

G2P 明確參考 `csharp-pinyin` 1.0.0（與本次官方 Core 相同）。`using Pinyin;` 及實際轉換集中於 `CantoneseG2p.cs`；僅引入 namespace 不會自動轉換歌詞。

對照來源：

- [官方 CantoneseSyoPhonemizer](https://github.com/openutau/OpenUtau/blob/master/OpenUtau.Plugin.Builtin/CantoneseSyoPhonemizer.cs)：SetUp 階段批次轉換漢字音符。
- [官方 CantoneseCVVCPhonemizer](https://github.com/openutau/OpenUtau/blob/master/OpenUtau.Plugin.Builtin/CantoneseCVVCPhonemizer.cs)：`Jyutping.Instance.HanziToPinyin(..., CanTone.Style.NORMAL, Pinyin.Error.Default)`。
- [csharp-pinyin 原始碼](https://github.com/wolfgitpr/csharp-pinyin)：`Pinyin/Jyutping.cs` 的 List/string overload、`ChineseG2p.IsHanzi` 的字典檢查、`CanTone.Style.NORMAL` 的去聲調行為。採用 NuGet 官方 managed Pinyin.dll，沒有複製其字典或修改其來源碼。

Process 直接呼叫亦可轉換單個漢字，因此不依賴測試程式或宿主一定先呼叫 SetUp。SetUp 轉換保留 phoneticHint、tone、position、duration、phonemeAttributes 及延長音符。

## v0.1.2 複合音節輸出

先前 Parser 已保留 Final，但 BasicJapaneseMapper 只回傳 CV，Process 和 CantoneseTiming 也只建立一個 phoneme，因此 `nei` 只能輸出 `ね`。目前新增分段映射（CV + i/u/鼻音/塞音近似），Process 逐段驗證錄音後一次回傳完整 Result。

phoneme index 現為 0、1；每段用其自己的 PhonemeAttributes 查找 OTO。基本時間位置使用音符組總長度、尾端最多 120 ticks，通常不超過總長度的三分之一，最少 1 tick（2 ticks 音符組各段佔 1 tick）。這不引入 Tempo/TimeAxis 或完整 KOtoJA 韻尾時間策略。

此變更只推送至功能分支，經 PR 檢查，未直接更新 main。塞音近似與 VCV 限制見 README。

## v0.1.3 連續音 Alias 與缺音診斷

以合併 PR #1 並含使用者 eo→o 映射調整的 main `9f29a5c` 為基礎；保留該映射修改。前版只接受第二段的獨立 CV，一旦音源只有 `e い`、`o ん` 就會讓整個 Result 為空。相連音符的第一段也沒有 `a ね`、`i ご` 搜尋。

本版從前一段「未加音高後綴的日文 CV」取得 a/i/u/e/o/n context，依序嘗試 context + CV、* CV、CV；句首維持 CV、- CV。跨音符的 context 由 prevNeighbour（含 phoneticHint 優先）解析與映射後的最後一段取得；音符內則沿用剛成功匹配段落的日文母音。

缺音使用正式 API 的 `Phonemizer.Phoneme.error`，`UPart.SetPhonemizerResponse` 會傳遞到 `UPhoneme.ErrorException`。錯誤訊息列出輸入、段落、已嘗試的 Alias、查找用的音高與聲色；錯誤 phoneme 不代表成功的錄音 Alias。仍不會在缺少第二段時只回傳 CV。

這是有限的 VCV 搜尋擴充；沒有變更韻尾時間算法、實作完整 CVVC 或處理所有音源的私有命名格式。
