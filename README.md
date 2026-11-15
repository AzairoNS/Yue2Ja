# CantoneseToJapanesePhonemizer v0.1

OpenUtau 外部 DLL 插件。輸入單個帶 1–6 聲調的粵拼，例如 `maa1`；亦可使用 `嗎[maa1]` 的 phonetic hint。不會自動轉換漢字。

架構參考官方 KOtoJA 的 IMF 與直接 `Process()` 控制。粵拼以獨立解析器處理，沒有韓文 Unicode 拆解。

## 建置與測試

需要 .NET 10 SDK。已驗證的 OpenUtau commit：`2005b9670ac312aaf0bbf2b42767fb70fe9185dd`（`net10.0`）。原本 Yue2Ja 儲存庫沒有專案或 DLL，因此本次以官方此版本作為相容性基準。

預設目錄：

```text
parent/
  Yue2Ja/
  OpenUtau-reference/
```

準備官方原始碼後執行：

```sh
git clone https://github.com/stakira/OpenUtau.git ../OpenUtau-reference
git -C ../OpenUtau-reference checkout 2005b9670ac312aaf0bbf2b42767fb70fe9185dd
dotnet build Yue2Ja.slnx -c Release
dotnet test Yue2Ja.slnx -c Release --no-build
```

亦可指定其他原始碼目錄：

```sh
dotnet build Yue2Ja.slnx -c Release -p:OpenUtauSourceDir=/absolute/path/to/OpenUtau
dotnet test Yue2Ja.slnx -c Release -p:OpenUtauSourceDir=/absolute/path/to/OpenUtau
```

只有已安裝的官方 DLL 時，可單獨編譯插件：

```sh
dotnet build src/Yue2Ja/Yue2Ja.csproj -c Release -p:OpenUtauCorePath=/absolute/path/to/OpenUtau.Core.dll
```

這個選項不代表任何其他 OpenUtau 版本均相容；須重新檢查該版本的 TargetFramework 與 API。整合測試建議使用原始碼參考，以取得完整 runtime dependencies。

## 安裝與操作

1. 將 `src/Yue2Ja/bin/Release/net10.0/Yue2Ja.dll` 放到 OpenUtau 資料目錄的 `Plugins` 資料夾。不要把建置用的 `OpenUtau.Core.dll` 或其相依 DLL 複製進 Plugins。
2. 重新啟動對應版本的 OpenUtau，選擇 `YUE to JA` / `Cantonese to Japanese Phonemizer`。
3. 選擇有 `ま` CV 錄音的日文音源，輸入 `maa1`，應輸出音源實際的 mapped alias（例如 `ま` 或 `まC4`）。
4. 換用沒有對應錄音的音源，應沒有成功的 phoneme；v0.1 回傳空 `Result.phonemes`，不冒充成功或輸出未確認的字串。

目前只搜尋簡單平假名 CV。純 VCV 音源即使含有 `- ま`，也不代表能匹配 `ま`。

## 模組與限制

- `CantoneseSyllable`：Initial（聲母）、Medial（韻核）、Final（韻尾）、Tone 與原始粵拼。`nei5` 為 `n/e/i/5`；`syu1` 為 `s/yu/空/1`；`ng5` 為 `空/ng/空/5`。
- `CantoneseJyutpingParser`：單音節解析，合法聲母／韻母組合表，成音節鼻音 `m`、`ng`。保留原輸入；比較時接受 ASCII 大小寫與首尾空白。拒絕無聲調、7–9 調、漢字、多音節、非法拼寫及入聲 2/4/5。不驗證每個字的詞彙聲調。
- `BasicJapaneseMapper`：最小 CV 示範，包含本次 14 個案例。只涵蓋零聲母及 m/n/s/z/j/g/k、gw/kw 的粗略映射與鼻音。**韻尾和聲調不會被唱出**，雙元音只取韻核；不是完整粵語發音引擎。
- `JapaneseAliasResolver`：集中使用 `TryGetMappedOto()`，支援首 phoneme 的 alternate、voiceColor、toneShift；只回傳確認存在的 `oto.Alias`。
- `CantoneseTiming`：目前單個 phoneme 固定於 note-relative tick 0。
- `CantoneseToJapanesePhonemizer`：管理 singer 並串接各模組，以 `Process()` 直接產生 OpenUtau Result。

上述模組可分別替換或擴充 ChineseToJapanese 表、ENtoJA fallback 及 KOtoJA 式韻尾時間策略。這些擴充尚未實作。

本次亦未實作：漢字轉粵拼、完整 Japanese Mapping Engine、完整 VCV/CVVC 搜尋、YAML 自訂映射、跨音符連音優化。

詳細 API、音節表依據及驗收證據見 [docs/compatibility.md](docs/compatibility.md) 與 [docs/validation.md](docs/validation.md)。
