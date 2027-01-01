# CantoneseToJapanesePhonemizer v1

OpenUtau 外部 DLL 插件。輸入單個漢字（`媽`、`妈`）、無聲調粵拼（`maa`）或帶聲調粵拼（`maa1`）。使用官方同款 `csharp-pinyin` 的 `Pinyin.Jyutping` 進行漢字 G2P；亦可用 `媽[maa]` 的 phonetic hint 覆寫讀音。每個音符支援單字／單音節，多字歌詞請先拆到不同音符。

架構參考官方 KOtoJA 的 IMF 與直接 `Process()` 控制。粵拼以獨立解析器處理，沒有韓文 Unicode 拆解。

強烈建議先編輯oto加上k, p, t, m行CVVC，效果更好

## 安裝與操作

1. 將新的 `src/Yue2Ja/bin/Release/net10.0/Yue2Ja.dll` 放到 OpenUtau 資料目錄的 `Plugins` 資料夾，替換舊版並移除其他位置的重複 Yue2Ja DLL。官方 OpenUtau 本身已包含相同版本的 `Pinyin.dll`；不需覆蓋它。
2. 重新啟動對應版本的 OpenUtau，選擇 `YUEtoJA` / `Cantonese to Japanese Phonemizer`。
3. 選擇有 `ま` CV 錄音的日文音源，分別輸入 `媽`、`maa`、`maa1`，應輸出音源實際的 mapped alias（例如 `ま` 或 `まC4`）。
4. 換用沒有對應錄音的音源，應沒有成功的 phoneme；缺 Alias 時回傳帶 `Phoneme.error` 的錯誤結果，訊息包含失敗段落及查找過的 Alias，不冒充成功。

句首先搜尋平假名 CV，再嘗試 `- CV`（例如 `- ま`）。相連音符及同一音符內的韻尾，依序搜尋「前段日文母音 + CV」、`* CV`、簡單 CV。例如相連的「媽、你、光」可匹配 `- ま`、`a ね + e い`、`i ぐぉ + o ん`（缺拗音時拆成 `i ぐ + u うぉ + o ん`）。這是基本 VCV Alias 搜尋，未包含完整 CVVC 或音源特有的符號規則。

如果仍然沒有輸出，請先確認選中更新後的 `YUEtoJA`，以及音源的 oto.ini 有對應 Alias/WAV。若顯示 error，可查看錯誤訊息中的段落、Alias、tone、color。`maa1` 中的 1 不會改變音符音高或查找的 Alias；詞彙聲調不影響發音成敗。

## gw/kw 與 ng 拆分聲母提前

缺拗音而拆成 `ぐ／く + 母音` 時，如果前面有相連且有足夠長度的音符，`ぐ／く` 會以負的相對位置提前到前音符尾部，母音則放在目前音符的 tick 0，模仿聲母效果。錄音和屬性仍屬於目前音符，無需手動移動音符或歌詞。

- 預設最多提前 60 ticks，且不超過前一音符組「最後一個音符」可用長度的一半。
- 前字有延長音符時，以最後延長音符限制提前量，避免吃進整個前字。
- 沒有相連前音符、存在空隙、目前位置為 0 或可用長度不足時，保留舊有拆分位置。
- 原生 `ぐぁ／ぐぃ／ぐぇ／ぐぉ`、`くぁ／くぃ／くぇ／くぉ` 不提前。

例如目前音符從 tick 480 開始、長度 480，前音符也有足夠長度時：拆分 `gwong` 的相對位置為 `ぐ=-60、うぉ=0、ん=360`（Alias 可為 `a ぐ / u うぉ / o ん`）；拆分 `gwik` 為 `ぐ=-60、うぇ=0、い=180、i k=360`。第一段仍為 index 0，之後的 voice color／alternate／toneShift 覆寫不變。

這是固定 tick 上限的基本提前，不是依 BPM 換算毫秒、OTO preutter 或 velocity 自動計算的完整聲母時間算法。

ng 聲母不再使用な行，固定拆為 `ん + 對應日文母音`（あ／い／う／え／お），並沿用相同的提前限制。例如 `ngaa／牙` 可匹配 `a ん + n あ`，相對位置為 -60／0；`ngo／我` 可匹配 `a ん + n お`。韻尾繼續處理，例如 `ngat → ん + あ + a t`，480 ticks 時為 -60／0／160。

鼻音為 index 0，主母音為 index 1，後面的韻尾由 index 2 起，各段保留 voice color／alternate／toneShift。缺任何一段會回報錯誤，不會改用な行或省略母音。句首、空隙後或前音符太短時，使用音符內分段，不會強行產生負位置。

成音節鼻音 `ng／ng5` 不是 ng 聲母，仍只輸出一個 `ん`，位置維持 0。既有合法粵拼組合表不變，並非任意 ng + 母音拼寫都會通過 Parser。

## 成音節 m 的錄音優先

`m／m4` 等成音節 m 現在先搜尋音源的獨立 `m` 錄音，沒有時再找 CVVC：

1. `m`（含所選 alternate）。
2. 若有已知前字母音，先找對應的 `a m／i m／u m／e m／o m`。
3. `- m`，再找其餘母音版本；沒有前字時按 `- m、a m、i m、u m、e m、o m` 搜尋。
4. 上述都沒有才使用原有 `ん` 的 CV／VCV fallback。

聲色仍優先於這個 Alias 順序：先搜尋所選 voice color 內的全部候選，再允許一般 fallback。例如所選聲色只有 `ん_CV`，它仍優先於其他聲色的獨立 `m`。每個候選都經 TryGetMappedOto 驗證，不存在的錄音不算成功。

CVVC 母音分隔符沿用 presamp 的 VCPAD；`- m` 同時支援 VCVPAD 與 VCPAD 的初始形式。成音節 m 仍只有 index 0，位置為 tick 0，不會提前或拆出多餘母音。詞彙聲調 4 不會被當作 OTO 的 alternate 後綴。

此規則只適用成音節 m：`sam` 的韻尾 m、成音節 `ng／ng5` 及 ng 聲母的 `ん + 母音` 規則不變。

## 韻母預設時間比例

以音符組（包括延長音符）的有效韻母長度計算：

| 韻母 | 預設比例 | 480 ticks 範例（各段長度） |
| --- | --- | --- |
| ai / au / am / an / ang / ap / at / ak | 前段 1/3、後段 2/3 | 160 + 320 |
| ik / ing / uk / ung | k/ng 約 1/4，其餘由 e–i/o–u 平分 | 180 + 180 + 120 |

因此 `sam` 的尾段從 tick 160 開始；`sik` 的三段起點為 0、180、360。720 ticks 的 `sik` 則為 0、270、540，韻尾長度 180，不受舊 120 ticks 上限限制。

`aai／aau／aam／aan／aang／aap／aat／aak` 等 aa 系列及其他韻母維持舊設定。比例只套用於韻母：已提前的 `ぐ／く／ん` 不佔比例；未能提前時，先保留其原有音符內長度，再對剩餘韻母套比例。例如未提前的 gwik 在 480 ticks 為 0、120、255、390，提前時則為 -60、0、180、360。

tick 必須是整數，因此會向下取整並讓餘數留給後段，且每段至少保留 1 tick。極短音符仍須滿足原本的最少段數限制。

## Voice color 優先

在 OpenUtau 選擇音軌的 voice color，或為個別 phoneme 設定 voiceColor，即可讓該聲色的錄音優先於 Alias 搜尋順位。以實際 subbank 的 color、音高範圍與 prefix/suffix 判斷，不依「CV／VCV」等名稱猜測格式。

1. 在所選聲色內，按既有 Alias 順序搜尋全部候選（包含 CVVC 韻尾、VCV、* CV、CV）。
2. 沒有任何可用候選時，才接受 OpenUtau 原有的預設錄音 fallback。

例如所選 CV 聲色有 `ね_CV`，而預設聲色有較早搜尋的 `a ね`，會選 `ね_CV`。m/p/t/k 同理：所選聲色的 `ん_CV` 可優先於預設聲色的 `a m`；同一聲色內仍維持 VC 優先。

每段以自身 index 的 voiceColor 覆寫音軌設定；未指定（null）時繼承音軌預設，明確空字串則使用主聲色與既有搜尋順序。未選非空聲色時，行為與前版相同。toneShift 與 alternate 仍按各段套用。

gw/kw 亦先考慮所選聲色的首段方案：該聲色的拆分錄音可優先於其他聲色的合併拗音。這是逐段偏好，不要求整個音節全部使用同一聲色；所選聲色缺少某段時，該段仍可 fallback。

## 模組與限制

- `CantoneseSyllable`：Initial（聲母）、Medial（韻核）、Final（韻尾）、Tone 與原始粵拼。`nei5` 為 `n/e/i/5`；`syu1` 為 `s/yu/空/1`；`ng5` 為 `空/ng/空/5`。
- `CantoneseJyutpingParser`：單音節解析，合法聲母／韻母組合表，成音節鼻音 `m`、`ng`。保留原輸入；比較時接受 ASCII 大小寫與首尾空白。聲調可省略，亦可有單個 0–9 後綴；0／省略表示未指定，7/8/9 正規化為 1/3/6。不以詞彙聲調或入聲聲調組合拒絕發音。仍拒絕多音節、非法聲母／韻母及多個數字後綴。
- `CantoneseG2p`：使用 `using Pinyin;` 與 `Jyutping.Instance.HanziToPinyin(..., CanTone.Style.NORMAL, ...)`。SetUp 批次轉換單字漢字，Process 亦支援獨立漢字呼叫；保留音符欄位及 hint 優先權。不自動選擇多字歌詞的第一個音節。
- `BasicJapaneseMapper`：將音節映射為 CV 加可選滑音及韻尾（最多四段），保留雙元音的 i/u 及鼻音／塞音韻尾。仍只涵蓋零聲母及 m/n/s/c/z/j/g/k、gw/kw 及拆分 ng 的粗略 CV 映射；聲調不影響 Alias，不是完整粵語發音引擎。
- `JapaneseAliasResolver`：集中使用 `TryGetMappedOto()`，分別支援每個 phoneme index 的 alternate、voiceColor、toneShift；只回傳確認存在的 `oto.Alias`。
- `CantoneseTiming`：先計算一般時間位置，針對指定韻母套用上方比例；其餘保留最多 120 ticks 的既有尾段預留。拆分 gw/kw/ng 共用相同提前限制，所有位置均相對目前音符起點。
- `CantoneseToJapanesePhonemizer`：管理 singer 並串接各模組，以 `Process()` 直接產生 OpenUtau Result。

複合音節現在會輸出多個 Alias，而不是只輸出第一段：

| 輸入 | 日文近似 Alias |
| --- | --- |
| `你` / `nei` | `ね` + `い` |
| `牙` / `ngaa` | `ん` + `あ`（相連前字可提前 `ん`） |
| `我` / `ngo` | `ん` + `お` |
| `光` / `gwong` | 優先 `ぐぉ` + `ん`，缺拗音時拆成 `ぐ + うぉ + ん` |
| `sau` | `さ` + `う` |
| `caa / ci / cyu / ce / co` | `ちゃ / ち / ちゅ / ちぇ / ちょ` |
| `syu / syut / syun` | `す` / `す + u t` / `す + u ん` |
| `sam` | `さ` + 優先 `a m`，無錄音時回退 `a ん`／`* ん`／`ん` |
| `san` / `sang` | `さ` + `ん`（或相應連續音 Alias） |
| `sap` / `jat` | 優先 `さ + a p`／`や + a t`，再回退日文 `ぷ`／`と` 的 VCV／CV |
| `sik` / `sing` | `せ + い + i k`／`せ + い + ん` |
| `suk` / `sung` | `そ + う + u k`／`そ + う + ん` |

聲母 c 使用ちゃ行（a/i/u/e/o 對應ちゃ/ち/ちゅ/ちぇ/ちょ），保留原有韻尾與特殊韻母拆分。syu/syut/syun 的首段使用す，syut 的 t 及 syun 的 n 不省略；syut 仍優先找 u t，缺音時才回退 VCV／CV，不回退到舊しゅ。

gw/kw 第一段依母音優先嘗試 `ぐぁ／ぐぃ／ぐぇ／ぐぉ`、`くぁ／くぃ／くぇ／くぉ`；同一拗音的 CV、句首／連續音候選都找不到後，才拆為 `ぐ／く + わ／うぃ／うぇ／うぉ`，不再回退が／か行。輸入仍受既有合法粵拼組合表驗證，沒有新增不合法的拼寫。

-ik/-ing 的韻核映射為 e + i，-uk/-ung 映射為 o + u；聲母接於 e/o 上，例如 sik→せ + い + k。三段的 index 分別為 0、1、2，各自套用覆寫；若 gw/kw 亦需拆分，則最多四段（例如 gwik→ぐ + うぇ + い + i k），韻尾 index 相應為 3。末段 k 繼續優先找 `i k`／`u k`，不存在才使用 `i く`／`u く`、`* く` 或 `く`。VCV 音源的完整例子為 `せ + e い + i k`。

每一段都必須有錄音並通過 `TryGetMappedOto()`；缺少任何一段會回傳錯誤結果，不退回只有 CV 的不完整發音。韻尾 m/p/t/k 優先依官方 JapanesePresampPhonemizer 的 VC 組合方式查找「母音 + VCPAD + 原始韻尾子音」。找不到才嘗試原有的 VCV → * CV → CV。n/ng 仍近似 `ん`；m 缺 VC 時亦回退 `ん`，p/t/k 缺 VC 時才使用帶日文元音的 `ぷ`／`と`／`く` 近似。句首 `- CV` fallback 只適用於第一段。m/p/t/k 韻尾後的下一字亦重新起音，依序找 CV、- CV、* CV，不沿用 n/u/o 等 context；這以原始粵拼韻尾判定，包含前字使用日文 fallback 的情況。成音節 m 不視為韻尾 m。第二段亦可使用相連母音的 Alias（`e い`、`o ん`）或 `* CV`。母音 context 來自日文映射結果，不會把 OTO 的音高／聲色後綴誤當母音。

`presamp.ini` 的 `VCPAD`、`VCVPAD` 由官方 `Classic.Presamp` 解析器讀取，缺檔時均預設空格。例如 VCPAD=_ 時，`sap` 的首選韻尾為 `a_p`。換音源時重讀設定並重設分隔符；修改設定後需重新載入音源。這不是完整 presamp 規則引擎，不含監看檔案或所有自訂 Alias 模板。

每段繼續使用各自 index 的 alternate／toneShift／voiceColor，包含優先 VC 的查找。m/p/t/k 後的新字會重新起音，不把前字 fallback 的 u/o 或鼻音 n 當成下一字的 VCV context。

只有第一段的拗音錄音不存在時才啟用 gw/kw 拆分；如果拗音本身有錄音、只是後面的韻尾缺音，會保留錯誤而不改用另一個聲母方案。拆分中的母音、滑音與韻尾都必須有對應錄音，不可省略。

上述模組可分別替換或擴充 ChineseToJapanese 表、ENtoJA fallback 及 KOtoJA 式韻尾時間策略。這些擴充尚未實作。

尚未實作：完整 Japanese Mapping Engine、完整 VCV/CVVC 搜尋、YAML 自訂映射、跨音符連音優化。

詳細 API、音節表依據及驗收證據見 [docs/compatibility.md](docs/compatibility.md) 與 [docs/validation.md](docs/validation.md)。
