# v0.1.4 驗證記錄

目的：m/p/t/k 韻尾優先搜尋 oto.ini 的 CVVC 之 VC 錄音，沒有才回退 VCV／CV。基於 main `aa509c8`，不修改使用者的 BasicJapaneseMapper.cs（eo→お）。

## 修改檔案

- `src/Yue2Ja/JapaneseAliasSettings.cs`（新增）：使用官方 Classic.Presamp 讀取 VCPAD/VCVPAD，缺檔使用空格。
- `src/Yue2Ja/JapaneseAliasResolver.cs`：優先 VC tier，保留 alternate、toneShift、voiceColor；之後才 VCV／* CV／CV。
- `src/Yue2Ja/CantoneseToJapanesePhonemizer.cs`：載入音源設定、傳遞原始韻尾子音；重建前音符 context 時區分真正 stop VC 與含母音 fallback。
- `src/Yue2Ja/Yue2Ja.csproj`：版本 0.1.4。
- `tests/Yue2Ja.Tests/PhonemizerTests.cs`、`tests/Yue2Ja.Tests/ClassicSingerIntegrationTests.cs`。
- `README.md`、`docs/compatibility.md`、`docs/validation.md`。

未修改 OpenUtau 核心、其他 Phonemizer、粵拼 Parser 或既有韻尾時間算法。

## 結果

環境：Linux x64、.NET SDK 10.0.100、正式 OpenUtau Core `2005b9670ac312aaf0bbf2b42767fb70fe9185dd`、csharp-pinyin 1.0.0。

- Release 編譯及 xUnit：133 項通過，0 失敗、0 跳過。原始碼參考仍有上游套件警告。
- 直接引用正式 Core DLL 的 Release 建置成功，0 warnings、0 errors。
- sam→さ + a m、sap→さ + a p、jat→や + a t、sik→し + i k：當 VC、VCV、CV 都存在時選 VC；只有 VC 而無日文韻尾錄音也能成功。
- 四個韻尾逐一驗證 VC 不存在時可回退 VCV；再驗證 VCV 不存在時可回退 CV。
- VC 使用 index 1 的 alternate、toneShift、voiceColor；VC 的基本 Alias 優先於 VCV 的 alternate。
- 正式 VoicebankLoader/ClassicSinger 的磁碟音源（不啟用 IsTest）涵蓋四韻尾、預設空格及自訂 VCPAD=_、VCVPAD=~；自訂 pad 下缺 VC 也可回退正確 VCV。每個輸出 Alias 都通過 TryGetMappedOto 並有 WAV。
- 換音源後不保留前個音源的自訂分隔符。
- n/ng/i/u 不進入 m/p/t/k VC 優先階段；錯誤訊息同時列出 VC 與 fallback 候選。
- 真正 a p 的錄音不會令下一音符誤用 fallback ぷ 的 u 作為 context。
- CV、VCV、wildcard、漢字 G2P、聲調容錯、短音符、延長音符與缺 WAV 回歸測試保留。

## 限制

未在使用者實際人聲音源或 OpenUtau GUI 中播放；測試音源為合法合成 WAV fixture。VC 選擇沿用既有最多 120 ticks、通常不超過音符組三分之一的簡單時間位置，沒有移植完整 JapanesePresamp 的 OTO/毫秒時間算法。

只加入指定四個韻尾的 VC 優先與 presamp 分隔符；未實作完整 CVVC 引擎、所有自訂 Alias 模板或 presamp 檔案 watcher。修改 presamp.ini 後需重新載入音源。
