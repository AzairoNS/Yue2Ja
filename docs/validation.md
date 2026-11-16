# v0.1.10 驗證記錄

基於 main `c717b9a`。調整指定韻母的預設時序，不修改 Alias 或語言映射。

## 修改檔案

- `src/Yue2Ja/CantoneseTiming.cs`：八組 a 韻母的 1/3–2/3 比例；ik/ing/uk/ung 的 3/8–3/8–1/4 近似比例與整數／短音符處理。
- `src/Yue2Ja/CantoneseToJapanesePhonemizer.cs`：傳遞原始 Rime 及實際拆分標記至時間模組。
- `src/Yue2Ja/Yue2Ja.csproj`：版本 0.1.10。
- `tests/Yue2Ja.Tests/PhonemizerTests.cs`、`tests/Yue2Ja.Tests/ClassicSingerIntegrationTests.cs`。
- `README.md`、`docs/compatibility.md`、`docs/validation.md`。

未修改 BasicJapaneseMapper、Parser、G2P、AliasResolver、voice color、OpenUtau 核心或其他 Phonemizer。

## 驗證結果

環境：Linux x64、.NET SDK 10.0.100、正式 OpenUtau Core `2005b9670ac312aaf0bbf2b42767fb70fe9185dd`、csharp-pinyin 1.0.0。

- Release 編譯與 xUnit：273 項通過，0 失敗、0 跳過。原始碼參考仍有上游套件警告。
- 直接引用正式 Core DLL 的 Release 建置成功，0 warnings、0 errors。
- sai/sau/sam/san/sang/sap/sat/sak 各自驗證 480 ticks 為 0/160、480+240 延長組為 0/240，以及 2/3/5 ticks 的整數與最少長度。
- 對應 aa 系列 saai/saau/saam/saan/saang/saap/saat/saak 均維持 480 ticks 時的 0/360，避免範圍誤擴。
- sik/sing/suk/sung 各自驗證 480 ticks 為 0/180/360、720 ticks 為 0/270/540、960 ticks 為 0/360/720。長音符尾段超過 120 ticks，確認採比例而非舊固定上限。
- 四韻母於 30 ticks 為 0/11/23、5 ticks 為 0/2/4、3 ticks 為 0/1/2，維持位置嚴格遞增。
- 提前 gwik 的 480 ticks 位置為 -60/0/180/360；未提前為 0/120/255/390。720 ticks 且前字最後延長只容許提前 12 時為 -12/0/270/540。
- gwai 提前時位置 -60/0/160，未提前為 0/240/320，驗證 ぐ 的時間不佔韻母比例。
- 正式 ClassicSinger 磁碟音源、不啟用 IsTest：sam/sat/sik/sing/suk/sung 的完整 Alias、WAV 及所需時間比例均通過。
- 既有 253 項測試保留，針對受影響韻母更新時間預期；voice color、CVVC 優先、重新起音、拗音首選、拆分、漢字及 ng 聲母等行為保持原樣。

## 限制

未在實際人聲音源或 GUI 中播放，磁碟音源使用合成 WAV。比例屬預設 phoneme 起點，仍受 OpenUtau 的音符邊界、使用者時間覆寫與錄音參數影響，不是音訊波形的精確聲學長度。

整數 tick 與極短音符無法完全維持數學比例，以每段至少 1 tick 為先。除指定韻母之外仍沿用原時間策略；未新增 YAML 或可調整比例設定介面。
