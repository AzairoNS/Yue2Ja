# v0.1.7 驗證記錄

基於 main `5a6272e`（PR #5 已合併）。新增 c 聲母的ちゃ行近似，將 syu/syut/syun 的首段改成す。

## 修改清單

- `src/Yue2Ja/BasicJapaneseMapper.cs`：新增 c→ちゃ/ち/ちゅ/ちぇ/ちょ，syu 系改用す。
- `src/Yue2Ja/JapaneseAliasResolver.cs`：ち的日文母音 context 為 i。
- `src/Yue2Ja/Yue2Ja.csproj`：版本 0.1.7。
- `tests/Yue2Ja.Tests/PhonemizerTests.cs`、`tests/Yue2Ja.Tests/ClassicSingerIntegrationTests.cs`。
- `README.md`、`docs/compatibility.md`、`docs/validation.md`。

未修改 Parser、G2P、時間控制、OpenUtau 核心或其他 Phonemizer。既有 eo→お、gw/kw 拆分、特殊韻母及閉音節重新起音均保留。

## 結果

環境：Linux x64、.NET SDK 10.0.100、正式 OpenUtau Core `2005b9670ac312aaf0bbf2b42767fb70fe9185dd`、csharp-pinyin 1.0.0。

- Release 編譯與 xUnit：215 項通過，0 失敗、0 跳過。原始碼參考仍有上游套件警告。
- 直接引用正式 Core DLL 的 Release 建置成功，0 warnings、0 errors。
- caa/ci/cyu/ce/co 分別輸出ちゃ/ち/ちゅ/ちぇ/ちょ；漢字「茶」經實際 Pinyin G2P 後亦匹配ちゃ。
- caam/cap/cit 保留 m/p/t 韻尾；cit 的 VC 使用 i t，驗證ち的母音 context。
- cik/cing/cuk/cung 分別輸出ちぇ + e い + i k/ん、ちょ + o う + u k/ん，保留第三段與 0/240/360 時間位置。
- syu/syu1→す，syut→す + u t，syun→す + u ん。即使舊しゅ錄音存在也不選它；只有しゅ而無す時回報缺音。
- syut 缺 u t 時仍可回退と，並確認先嘗試了 u t。
- 正式 VoicebankLoader/ClassicSinger、不啟用 IsTest：11 組新輸入使用只有句首新 CV 與對應連接韻尾的磁碟音源，每段都通過 TryGetMappedOto 並驗證 WAV 存在。
- 既有 CV、VCV、CVVC、presamp、gw/kw、四組特殊韻母、重新起音、漢字、聲調及時間邊界測試保留。

## 限制

未使用實際人聲音源或 GUI 播放；磁碟音源使用合成 WAV。c 採日文ちゃ行近似，不是粵語 c 的精確發音。完整映射與精細 OTO 時間算法仍未完成。
