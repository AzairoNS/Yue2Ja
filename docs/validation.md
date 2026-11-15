# v0.1.6 驗證記錄

基於 main `7977a2a`（PR #4 已合併）。修正 m/p/t/k 後字無法重新起音；gw/kw 拗音缺音時改為 ぐ/く + 母音，不再使用が／か行。

## 修改清單

- `src/Yue2Ja/BasicJapaneseMapper.cs`：首選拗音與拆分方案；保留其餘韻尾／滑音。
- `src/Yue2Ja/CantoneseToJapanesePhonemizer.cs`：依前字韻尾決定重新起音；先驗證首段以選擇完整方案，再逐段查找。
- `src/Yue2Ja/JapaneseAliasResolver.cs`：重新起音的 CV、- CV、* CV 優先序。
- `src/Yue2Ja/CantoneseTiming.cs`：最多四段的安全時間位置。
- `src/Yue2Ja/Yue2Ja.csproj`：版本 0.1.6。
- `tests/Yue2Ja.Tests/PhonemizerTests.cs`、`tests/Yue2Ja.Tests/ClassicSingerIntegrationTests.cs`。
- `README.md`、`docs/compatibility.md`、`docs/validation.md`。

未修改 Parser、G2P、presamp 設定讀取、OpenUtau 核心或其他 Phonemizer。eo→お 保留。

## 結果

環境：Linux x64、.NET SDK 10.0.100、正式 OpenUtau Core `2005b9670ac312aaf0bbf2b42767fb70fe9185dd`、csharp-pinyin 1.0.0。

- Release 編譯與 xUnit：186 項通過，0 失敗、0 跳過。原始碼參考仍有上游套件警告。
- 直接引用正式 Core DLL 的 Release 建置成功，0 warnings、0 errors。
- sam/sap/jat/sik 後接 maa：不使用誤導的 n/u/o 連接，而優先匹配現有 CV 或 - CV；保留 * CV 最後 fallback。
- 前字 phoneticHint 可決定閉音節，後字仍使用 index 0 的 alternate/toneShift/voiceColor。
- gw/kw 首選拗音存在時不查拆分；移除拗音後輸出 ぐ/く + あ/い/え/お，即使が／か行錄音存在也不採用。
- 正式 VoicebankLoader/ClassicSinger、不啟用 IsTest：四種 VC 收尾後接只有 - ま 的音源，能輸出下一字；gw/kw 拆分案例 gwaa/gwi/gwe/gwong/kwaa/kwok/gwik/kwik 逐一驗證完整 Alias、WAV 存在及不同時間位置。
- gwik 四段為 ぐ + u え + e い + i k；kwik 為 く + u え + e い + i k。最終 VC 的覆寫移至 index 3。
- 四段時間：480 ticks 為 0/120/240/360；240 ticks 為 0/60/120/180；4 ticks 為 0/1/2/3；480 + 240 ticks 延長組為 0/360/480/600。
- 拆分母音缺音會回報 segment 2；拗音本身可用但尾段缺音時，不藉拆分掩蓋錯誤。
- 原有普通 CV/VCV、四韻尾 VC 優先、特殊韻母、presamp、漢字、聲調及缺 WAV 測試保留；原が／か行 fallback 與閉音節連接的測試依新需求更新。

## 限制

未使用實際人聲音源或 GUI 播放；磁碟音源使用合成 WAV。重新起音以原始粵拼韻尾判定，不論前字選 VC 或日文 fallback 都重啟；成音節 m 的 Final 為空，不屬於韻尾 m。完整日文映射、CVVC 時間算法、音源私有命名及 YAML 規則仍未完成。
