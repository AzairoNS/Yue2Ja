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

## v0.1.4：m/p/t/k 的 CVVC 韻尾優先

參照 [官方 JapanesePresampPhonemizer.cs](https://github.com/openutau/OpenUtau/blob/master/OpenUtau.Plugin.Builtin/JapanesePresampPhonemizer.cs) 的 VC 建構：`vowel + presamp.AliasRules.VCPAD + consonant`，再透過 `TryGetMappedOto()` 找錄音。韻尾 m/p/t/k 優先查找這類 VC，全部失敗才進入日文 fallback 的 VCV、* CV、CV。alternate 優先只在同一候選內套用，普通 VC 仍優先於帶 alternate 的 VCV fallback。

新增 JapaneseAliasSettings，使用真正 Core DLL 中的 `Classic.Presamp` 讀取 VCPAD/VCVPAD；無 presamp.ini 時採官方預設空格。這只使用其分隔符，不移植完整 presamp engine。SetSinger 每次重設音源設定，不新增 watcher 或更改核心。

此變更沒有修改 BasicJapaneseMapper.cs，保留 eo→お。m/n/ng 的成音節鼻音及 n/ng/i/u 韻尾不會誤觸 m/p/t/k 的優先 VC 查找。VC stop 不產生元音，重建相鄰前音符 context 時會依其實際 VC／fallback 選擇處理。

## v0.1.5：gw/kw 優先與四組韻母展開

基於 main `07f0654`（PR #3 已合併）。gw/kw 的候選列表先放對應母音的拗音，再放原が／か行；AliasResolver 會先窮盡第一候選的各種形式才進入下一候選。新增小假名ぁ/ぃ/ぅ/ぉ的母音辨認，確保拗音後的韻尾仍使用正確 context。

不更動 Parser 的 IMF 與原始粵拼：僅映射層將 ik/ing 轉成 e + i + k/ng、uk/ung 轉成 o + u + k/ng。GetSegments 因而可回傳三段。Process 只把原始韻尾傳給最後一段；前音符 context 重建使用倒數第二段的母音與最後一段 index，因此不會把 CVVC 提早插在中間滑音。

CantoneseTiming 支援三段的不同位置，保留舊兩段結果。每個尾段的預留量為 max(1, min(120, duration/3))；三段於 480 ticks 為 0、240、360，3 ticks 為 0、1、2。不是完整 OTO 時間算法。

BasicJapaneseMapper 既有 eo→お 保持不變。沒有擴大合法粵拼聲母／韻母表；未收錄的借詞拼寫仍安全失敗。

## v0.1.6：閉音節後重新起音與 gw/kw 拆分 fallback

基於 PR #4 合併後的 main `7977a2a`。前字原始 Jyutping Final 為 m/p/t/k 時，後字第一段以 CV、- CV、* CV 查找，使用 presamp 的分隔符。不再依前字的日文 fallback 重建 n/u/o context；原韻尾是 n/ng 或成音節鼻音的情況不受影響。phoneticHint 優先權保留。

BasicJapaneseMapper 的 gw/kw 首選候選只保留拗音，取消原が／か行候選。第一段錄音未命中時才建立拆分方案，以 ぐ/く 加對應獨立母音代替原拗音；剩餘滑音／韻尾接在後面。Process 先選方案，再逐段分配 index 並驗證錄音。若首選錄音存在但後段失敗，不以拆分方案隱藏缺音。

拆分加特殊韻母可達四段。時間預留採 max(1, min(120, duration/max(3, segmentCount)))，維持既有兩／三段位置，又保證四段在短音符中不重疊。尾段 CVVC 與屬性使用實際最後 index。

原 eo→お、合法粵拼表及 ik/ing/uk/ung 的展開規則均保留。

## v0.1.7：c→ちゃ行、syu→す

基於 PR #5 合併後 main `5a6272e`。只修改映射與必要的日文母音 context：c 的 a/i/u/e/o 對應ちゃ/ち/ちゅ/ちぇ/ちょ；s + yu 對應す，保留原 Final，因此 syut/syun 繼續產生 t/n 韻尾。

新增ち結尾的 i context，確保 cit 的 VC 為 i t；ちゃ/ちゅ/ちぇ/ちょ 沿用既有小假名 context。cik/cing/cuk/cung 仍使用特殊三段韻母，VC 仍只作用於最後一段。無 Parser、G2P、時間或查找優先序變更。

## v0.1.8：voice color 先於 Alias 順位

基於 PR #6 合併後 main `716214d`。已檢查正式 Core 的 ClassicSinger.TryGetMappedOto：帶 color 的 overload 若指定聲色找不到該 Alias，仍會呼叫不帶聲色的查找並回傳成功。因此不能只看 bool 就判定找到所選聲色。

第一輪對所有候選驗證回傳 UOto.Subbanks，必須有 Color 與所選聲色一致、toneSet 含 note.tone + toneShift、且實際 Alias 等於 Prefix + candidate + Suffix 的 subbank，才視為精確聲色命中。沒有精確命中才用第二輪的原有 singer fallback。缺少 subbank metadata 不會被當成精確命中，但仍可在 fallback 輪使用。

CantoneseToJapanesePhonemizer 使用正式 Phonemizer.GetParentVoiceColor() 取得音軌預設；每個 index 的非 null voiceColor 覆寫它（包含明確空字串）。gw/kw 的合併與拆分首段方案亦在同一聲色輪內比較，不讓其他聲色的合併錄音搶先勝出。

沒有按聲色名稱指定 CV／VCV／CVVC 類型，也沒有新增 VCCV 引擎；只在既有可產生的 Alias 候選之間調整聲色優先級。既有語言解析、映射及時間位置不變。

## v0.1.9：拆分 gw/kw 的負位置聲母

基於 main `230d776`，保留使用者新增的 ng→な行映射。官方 JapanesePresampPhonemizer 已使用負的 phoneme.position 插入聲母，PhonemizerRunner 會加回音符起點並以後音符的提前位置調整前音符組尾端；本版沿用該 Result API，不直接更改前音符或核心。

只有真正選中的拆分方案會啟用提前，不能憑 OTO Alias 的前綴／後綴字串推測。提前量為 min(60, 可用前音符長度/2)，使用 prevs 的最後延長音符，沒有 prevs 時才使用 prevNeighbour。驗證其結束位置涵蓋目前起點，且目前位置大於 0；無安全空間則維持舊位置。

提前時 index 0 的 ぐ/く 保留負位置；index 1 的主母音為 0；滑音及韻尾用當前音符組內的段數計算尾端預留。提前段不計入當前音符所需的最少 ticks，故三個音符內段落可放入 3 ticks，而聲母位於前音符尾部。普通／原生拗音的舊時間不變。

只檢查了正式核心的負位置及 endPushback 流程；測試直接呼叫 Process 與 ClassicSinger，不宣稱已測試完整 GUI renderer 或 PhonemizerRunner 的背景執行流程。

## v0.1.10：韻母時間比例

基於 main `c717b9a`（PR #8 已合併）。CantoneseTiming.Place 接收 Parser 已正規化的原始 Rime 及實際 gw/kw 拆分標記，不從 OTO Alias 猜測韻母或段數。

ai/au/am/an/ang/ap/at/ak 的兩段韻母將分界設在有效長度的 1/3；ik/ing/uk/ung 的三段韻母先取約 1/4 給尾段，其餘分成兩個相近的母音段。整數運算向下取整、後段吸收餘數，每段至少 1 tick。這兩類不用 120 ticks 尾段上限；其他韻母沿用舊配置。

gw/kw 的提前／音符內聲母不計入有效韻母長度；未提前時，沿用聲母既有時間後，對剩餘部分套比例。沒有變更錄音選擇、聲色、覆寫 index 或前音符邊界算法。

## ng 聲母鼻音拆分（組件版本 0.1.11）

基於 main `305174a`。保留使用者 README 的 v1 標題及 gw/kw 拆分母音わ/うぃ/うぇ/うぉ。另將わ的 context 標成 a，避免後續 Alias 遺失 a 連接。

Initial == ng 時，GetSegments 固定產生 ん + 零聲母母音候選，再接原有滑音／韻尾。移除舊 ng→な行候選，不擴大 Parser 的合法組合表。Initial 為空、Medial 為 ng 的成音節鼻音不走此路徑。

Process 將 ng 視為已拆分聲母，沿用 GetSplitOnsetLead 的負位置、前字末音符／延長音符邊界。若可提前，計算最少音符內段數時扣除鼻音，允許單 tick 的主母音。韻母比例排除鼻音，index 0/1/2 分別可覆寫聲色與音高。

沒有相鄰前音符或可用提前長度時，維持既有音符內分段策略；不修改核心或直接移動前音符。前後 Alias 查找使用既有 a ん、n あ、* CV、CV 及閉音節重啟規則。

## 成音節 m 原生錄音（組件版本 0.1.12）

基於 PR #10 合併後 main `a041f8d`。Mapper 只在 IsSyllabicNasal 且 Medial == m 時加入 m 候選，再以ん作備用；成音節 ng 只保留ん候選。

AliasResolver 對 m 候選產生獨立 m、前母音 VC、初始 - m、其他 a/i/u/e/o VC，然後才處理ん候選。此搜尋位於既有 voice color 輪次之內，保留精確聲色優先、alternate、toneShift 和 prefix/suffix 映射。VCPAD 用於母音 VC；初始 m 同時接受 VCVPAD 及不同的 VCPAD。

原生 m 的後接 context 使用 n，與既有ん近似一致，不從 mapped Alias 的音高／聲色後綴猜測母音。沒有更改 Process、時間控制、Parser、G2P、韻尾 m 或 ng 拆分。
