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

只取標準韻母拼寫及 eu/em/en/ep/et/om/op 等邊緣／借詞韻母範圍內、字音表已見的組合，去除漢字、權重與詞彙聲調，再另處理 m/ng 成音節鼻音。這不是詞典或漢字轉寫表，也不要求使用者下載 Rime。未收錄的方言、臨時擬聲或新借詞組合會安全失敗。對於通過的非入聲組合，聲調 1–6 均可輸入；入聲只接受 1/3/6。
