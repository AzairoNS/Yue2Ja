# ng 聲母拆分驗證記錄

基於 main `305174a`；組件版本 0.1.11。保留使用者 gw/kw 的わ/うぃ/うぇ/うぉ 修改與 README v1 標題。

## 修改檔案

- `src/Yue2Ja/BasicJapaneseMapper.cs`：移除 ng→な行，改為鼻音 + 母音，保留韻尾。
- `src/Yue2Ja/CantoneseToJapanesePhonemizer.cs`：ng 選用拆分聲母的負位置與最少段數策略。
- `src/Yue2Ja/CantoneseTiming.cs`：更新拆分聲母說明，時間算法不變。
- `src/Yue2Ja/JapaneseAliasResolver.cs`：補上わ的 a 母音 context，支援使用者目前的 gw/kw 方案。
- `src/Yue2Ja/Yue2Ja.csproj`：組件版本 0.1.11。
- `tests/Yue2Ja.Tests/PhonemizerTests.cs`、`tests/Yue2Ja.Tests/ClassicSingerIntegrationTests.cs`。
- `README.md`、`docs/compatibility.md`、`docs/validation.md`。

未修改 Parser、G2P、presamp、OpenUtau 核心或其他 Phonemizer。

## 結果

環境：Linux x64、.NET SDK 10.0.100、正式 OpenUtau Core `2005b9670ac312aaf0bbf2b42767fb70fe9185dd`、csharp-pinyin 1.0.0。

- Release 編譯與 xUnit：307 項通過，0 失敗、0 跳過。原始碼參考仍有上游套件警告。
- 直接引用正式 Core DLL 的 Release 建置成功，0 warnings、0 errors。
- ngaa/nge/ngo/ngit 及漢字牙/我驗證鼻音、主母音、尾段；相連 480-tick 音符的鼻音為 -60，主母音為 0。不選仍存在於音源中的な行錄音。
- ngam/ngang/ngak/ngat 保留對應韻尾與 a 韻母比例；ngaai 保留 aa 系列的原比例。
- 前音符 20 ticks 時只提前 10，僅 1 tick、句首、空隙後或當前位置 0 時不提前。可提前時，ngaa 的主母音可放入 1 tick。
- 前字最後延長音符只有 24 ticks 時，提前量為 12；ngo 後的 nei 使用 o ね context，沒有誤留鼻音 context。
- 成音節 ng/ng5 維持單個ん及 tick 0，與 ng 聲母拆分區分。
- 缺鼻音或母音會分別回報 segment 1/2，不回退な行或丟棄段落。
- m/p/t/k 後使用 - ん 重啟，仍可提前至前字尾部。
- 正式 VoicebankLoader/ClassicSinger、不啟用 IsTest：九組 Jyutping/漢字磁碟案例驗證全部 Alias、WAV 及時間位置。
- 另一組正式混色音源驗證鼻音 index 0、主母音 index 1、VC 尾段 index 2 分別套用 CV 聲色、alternate 及音高位移。
- 既有 273 項測試依使用者已修改的 gw/kw 母音更新 fixture，全部通過；特別涵蓋わ後面的 a context。

## 限制

未在使用者實際人聲音源或 GUI 中播放，磁碟測試使用合成 WAV。ん為 ng 的日文近似，沒有新增精確粵語鼻音錄音格式。

仍使用既有合法粵拼表；母音映射不代表允許任意 ng + 母音拼寫。沒有可用的前音符尾部時，使用音符內原分段策略。負位置仍是最多 60 ticks、最多前音符可用長度一半的啟發式算法，未增加 OTO/毫秒時間算法。
