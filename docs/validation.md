# v0.1.9 驗證記錄

基於 main `230d776`。目標：gw/kw 拆分中的 ぐ/く 在相連前音符尾部發聲，主母音在當前起點開始。保留使用者新增的 ng 聲母映射及既有 voice color 優先。

## 修改清單

- `src/Yue2Ja/CantoneseTiming.cs`：安全提前量、負位置聲母、主母音置零與剩餘尾段時間。
- `src/Yue2Ja/CantoneseToJapanesePhonemizer.cs`：追蹤實際拆分方案，按可提前空間調整最少所需長度，再交給時間模組。
- `src/Yue2Ja/Yue2Ja.csproj`：版本 0.1.9。
- `tests/Yue2Ja.Tests/PhonemizerTests.cs`、`tests/Yue2Ja.Tests/ClassicSingerIntegrationTests.cs`。
- `README.md`、`docs/compatibility.md`、`docs/validation.md`。

未修改 BasicJapaneseMapper、Parser、G2P、AliasResolver、音源或 OpenUtau 核心。

## 驗證結果

環境：Linux x64、.NET SDK 10.0.100、正式 OpenUtau Core `2005b9670ac312aaf0bbf2b42767fb70fe9185dd`、csharp-pinyin 1.0.0。

- Release 編譯與 xUnit：253 項通過，0 失敗、0 跳過。原始碼參考仍有上游套件警告。
- 直接引用正式 Core DLL 的 Release 建置成功，0 warnings、0 errors。
- 480-tick 相連音符：拆分 gwaa/kwaa 為 -60/0，gwong 為 -60/0/360，kwik 為 -60/0/240/360。
- 提前量最多 60 ticks，前音符為 80 ticks 時提前 40、2 ticks 時提前 1；前音符僅 1 tick 時不提前。
- 前組有最後 24-tick 延長音符時只提前 12；當前組包含 240-tick 延長時，gwik 位置為 -12/0/480/600。
- 當前 3-tick 的四段拆分，在前字可提前時為 -60/0/1/2；第一段使用前字尾部，不占當前音符最少長度。
- 原生ぐぉ的位置仍為 0/360；無相連前字、實際有空隙或當前位置為 0 時，不產生負位置，保留舊結果。
- sam/sap/jat/sik 後的拆分仍使用 - ぐ 重啟，並可提前至前字尾部。
- 正式 ClassicSinger 磁碟音源、不啟用 IsTest：gwaa/kwaa/gwong/kwik 的全部 Alias、WAV 及負位置通過驗證。當前起點 480，第一段相對 -60，對應時間 420；母音相對 0，對應 480。
- 所選 CV 聲色可繼續優先於預設拗音；提前的 index 0 保留 alternate、toneShift、voiceColor，後續 index 不重排。
- 既有 230 項回歸測試全部通過。

## 範圍與限制

已閱讀正式 JapanesePresampPhonemizer 的負位置聲母及 PhonemizerRunner 的位置／尾端調整處理；未呼叫內部背景 runner 或操作 GUI。磁碟測試使用合成 WAV，實際人聲音源播放仍待驗證。

提前量為 tick 啟發式上限，尚未依 OTO preutter、BPM 或 velocity 計算毫秒長度。句首／空隙後沒有可使用的前音符尾部時維持原行為。原生拗音不提前。
