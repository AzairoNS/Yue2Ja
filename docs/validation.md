# v0.1.5 驗證記錄

基於 main `07f0654`（PR #3 合併）。目標：gw/kw 拗音錄音優先、ik/ing/uk/ung 三段輸出。保留 eo→お 與 m/p/t/k 的 CVVC 優先。

## 修改檔案

- `src/Yue2Ja/BasicJapaneseMapper.cs`：拗音候選優先；四組韻母展開為三段，聲母保留在第一段。
- `src/Yue2Ja/JapaneseAliasResolver.cs`：支援小假名母音 context。
- `src/Yue2Ja/CantoneseToJapanesePhonemizer.cs`：CVVC 只在最後一段查找；按實際最後 index 重建前音符韻尾。
- `src/Yue2Ja/CantoneseTiming.cs`：三段位置不重疊；保留兩段位置。
- `src/Yue2Ja/Yue2Ja.csproj`：版本 0.1.5。
- `tests/Yue2Ja.Tests/PhonemizerTests.cs`、`tests/Yue2Ja.Tests/ClassicSingerIntegrationTests.cs`。
- `README.md`、`docs/compatibility.md`、`docs/validation.md`。

未修改 Parser、G2P、OpenUtau 核心或其他 Phonemizer。

## 驗證結果

環境：Linux x64、.NET SDK 10.0.100、正式 OpenUtau Core `2005b9670ac312aaf0bbf2b42767fb70fe9185dd`、csharp-pinyin 1.0.0。

- Release 編譯與 xUnit：158 項通過，0 失敗、0 跳過。原始碼參考仍有上游套件警告。
- 直接引用正式 Core DLL 的 Release 建置成功，0 warnings、0 errors。
- gw/kw 同時有拗音句首錄音及普通 CV 時選拗音，移除拗音錄音後才回退が／か行。涵蓋 gwaa、gwi、gwe、gwong、kwaa、kwok；kwik/gwik 與三段韻母的組合亦通過。
- 明確斷言 sik→せ + e い + i k、sing→せ + e い + i ん、suk→そ + o う + u k、sung→そ + o う + u ん；亦覆蓋漢字「色」「星」。
- 第三段 CVVC 使用 index 2 的 alternate/toneShift/voiceColor；中間滑音使用 index 1，不提前查找 e k。
- 三段位置：480 ticks 為 0/240/360，30 ticks 為 0/10/20，3 ticks 為 0/1/2。2 ticks 無法安放三段時安全失敗。
- 中間滑音缺錄音時回報 segment 2 錯誤，不跳過滑音或只輸出第一段。
- 正式 VoicebankLoader/ClassicSinger 磁碟音源、不啟用 IsTest：四韻母及 gwik/kwik，只有句首 CV、連接滑音和 VC/VCV 韻尾的音源可輸出全部三段。每段都通過 TryGetMappedOto 並驗證 WAV 存在。
- 前音符 sik 的真正 VC 韻尾以 index 2 與 i context 重建，後音符不誤用 fallback く 的 u。
- 既有兩段 CVVC 的 k 案例以 sak 驗證；保留 CV、VCV、wildcard、presamp pads、G2P、聲調、缺 WAV 及延長音符回歸。

## 限制

未在使用者實際音源或 GUI 中播放；音源 fixture 使用合成 WAV。未提供完整日文映射、CVVC 時間算法或私有 Alias 規則。原粵拼合法組合表不變，並非所有可寫出的 gw/kw + 母音拼寫都被接受。
