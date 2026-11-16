# v0.1.8 驗證記錄

基於 main `716214d`（PR #6 已合併）。目標：使用者所選 voice color 優先於 OTO Alias 搜尋順位。

## 修改清單

- `src/Yue2Ja/JapaneseAliasResolver.cs`：精確聲色與一般 fallback 分輪搜尋；檢查 subbank color、移調後音高範圍及 prefix/suffix；同聲色內維持既有 Alias 順序。
- `src/Yue2Ja/CantoneseToJapanesePhonemizer.cs`：音軌聲色繼承、逐 index 覆寫、gw/kw 首段方案的聲色優先。
- `src/Yue2Ja/Yue2Ja.csproj`：版本 0.1.8。
- `tests/Yue2Ja.Tests/PhonemizerTests.cs`：測試音源的彩色錄音具有正式 subbank metadata。
- `tests/Yue2Ja.Tests/ClassicSingerIntegrationTests.cs`：混合多聲色磁碟音源的整合測試。
- `README.md`、`docs/compatibility.md`、`docs/validation.md`。

未更動 Parser、G2P、BasicJapaneseMapper、時間控制、OpenUtau 核心或其他 Phonemizer。

## 結果

環境：Linux x64、.NET SDK 10.0.100、正式 OpenUtau Core `2005b9670ac312aaf0bbf2b42767fb70fe9185dd`、csharp-pinyin 1.0.0。

- Release 編譯與 xUnit：230 項通過，0 失敗、0 跳過。原始碼參考仍有上游套件警告。
- 直接引用正式 Core DLL 的 Release 建置成功，0 warnings、0 errors。
- 真正 ClassicSinger 混合音源：證明 TryGetMappedOto("a ね", 60, "CV") 會回傳預設聲色的 a ね；新查找會跳過此第一輪假命中，找到同聲色的ね_CV，韻尾亦選い_CV。
- 選 VCV 聲色則使用 a ね_VCV / e い_VCV；未指定聲色或聲色不存在時，仍可使用預設 a ね / e い。
- m 韻尾選 CV 聲色時用ん_CV，優先於預設 a m；選 VCV 用 a ん_VCV；選 CVVC 用 a m_CVVC。
- 音軌預設 CV 可供未指定的段落繼承；index 1 可獨立覆寫成 VCV，或以空字串指定主聲色。
- 所選聲色的基本 Alias 可優先於其他聲色的 alternate；各段仍使用自己的 alternate、toneShift、voiceColor。
- 所選 CV 聲色的 gwong 拆分 ぐ_CV + お_CV + ん_CV，優先於預設聲色的合併ぐぉ。
- 驗證 C1-B3/C4-B7 聲域與 toneShift；另一組驗證任意聲色名 my-cv-color 及 cv_ 前綴／_C4 後綴。
- 新整合案例均使用正式 VoicebankLoader/ClassicSinger 與合法磁碟 WAV，不啟用 IsTest；既有 215 項回歸測試亦通過。

## 限制

未在使用者實際人聲音源或 GUI 中播放，fixture 使用合成 WAV。聲色優先以 subbank 設定及現有 Alias 候選為準，不根據聲色名稱自動切換／新增未實作的音素格式。所選聲色缺錄音時仍允許一般 fallback，不是嚴格禁止跨聲色模式。
