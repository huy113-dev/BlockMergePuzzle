# BÁO CÁO TIẾN ĐỘ & BÀN GIAO DỰ ÁN BLOCK MERGE PUZZLE

> **Cập nhật lần cuối:** 04/12/2026 | **Unity:** `6000.0.74f1` (`WindowsEditor` · Version **`1.1`** · Build targets: **WebGL & Android**, `runInBackground = 1`) | **Thư mục dự án:** `D:\BlockMergePuzzle`

---

## 1. Trạng Thái Hiện Tại (`Level 1` – `Level 20`, `LoadingScene`, `HomeScene`, `FreshStart`, FMOD Studio, 3 Booster Hoàn Chỉnh)

- **Tổng quan tiến độ**:
  - Đã xây dựng và đóng gói **20/20 màn chơi (`Level 1` đến `Level 20`)** gồm `Assets/Scenes/Level{1..20}.unity`, `Assets/Prefabs/Levels/Level{1..20}_Board.prefab` và `Assets/Resources/Levels/level_{1..20}.json`.
  - **Cân bằng lại 7 màn chơi (`v1.1`)**: Hoán đổi bản đồ giữa **Level 10** và **Level 20** (`Lv10`: 7 cổng + 1 khối băng `150s`, `Lv20`: cây thông 4 cổng + 26 khối `170s`) và tăng thời gian các màn **Level 12 (`115s`)**, **Level 15 (`125s`)**, **Level 16 (`100s`)**, **Level 18 (`130s`)**, **Level 19 (`130s`)**.
  - Đã hoàn thiện scene khởi động **[LoadingScene.unity](file:///D:/BlockMergePuzzle/Assets/Scenes/LoadingScene.unity)** (`StartupLoadingUI.cs`), hệ thống chuyển cảnh iris **[LevelLoadingTransition.cs](file:///D:/BlockMergePuzzle/Assets/Scripts/UI/LevelLoadingTransition.cs)** (`LoadingIrisCurtain.shader`), màn hình chính **[HomeScene.unity](file:///D:/BlockMergePuzzle/Assets/Scenes/HomeScene.unity)** (`HomeUI.cs`) và scene reset chơi lại từ đầu **[FreshStart.unity](file:///D:/BlockMergePuzzle/Assets/Scenes/FreshStart.unity)** (`FreshGameLauncher.cs` → mặc định mở `LoadingScene`; `enabled: 0` trong `EditorBuildSettings` để bản build không xóa mất tiến trình playtest).
  - Đã hoàn thiện **Playtest Telemetry & Google Sheets Dashboard** (`PlaytestTelemetryManager.cs`, `TelemetryConfig.json`, `Tools/GoogleSheetsTelemetry.gs`) gửi event chơi thử lên Google Apps Script (`RawEvents` + `Detail Metrics by Level`).
  - Đã hoàn thiện **Tối ưu hiệu năng Mobile & Haptics Android native** (`MobilePerformanceAndHaptics.cs`, buffer zero-allocation trong `LevelManager.cs`, tinh chỉnh phản hồi chạm `PlayerPieceController.cs` / `PuzzlePiece.cs`) và **Custom WebGL Template (`PROJECT:MergeBlockOut`)** kèm `Assets/StreamingAssets/Master*.bank` + audio fallback `Assets/Resources/Sound/`.
  - Đã hoàn thiện đầy đủ **3 Booster** theo đúng thứ tự mở khóa **Level 8 / Level 13 / Level 16**, giữ nguyên hình dáng sprite gốc (`BG booster.png`, `booster1..3.png`), nâng cấp badge số lượt (`booster_count_badge.png`, `booster_count_badge_empty.png`), có tutorial spotlight ở màn mở khóa và đầy đủ VFX/SFX:
    - **Booster 1 — Freeze (`Level 8`, `FreezeBoosterEffectController.cs`)**: Đóng băng thời gian `15s` với hiệu ứng bay icon, va chạm đồng hồ, viền sương băng & tuyết rơi.
    - **Booster 2 — Magnet (`Level 13`, `MagnetBoosterController.cs`)**: Làm tối vùng không thể thao tác (không thể ấn vùng tối), hút nhảy đập merge (`JumpAndSlamMerge`), bay thoát cổng (`JumpToGate`), hoặc gõ `-1` băng cho **khối băng** và **cổng đóng băng** (`FindFrozenGateAtWorldPos`).
    - **Booster 3 — Magic Wand (`Level 16`, `WandBoosterController.cs`)**: Chọn 1 khối block bất kỳ, đũa phép bay thi triển phép + sóng năng lượng + mưa sao và phóng **toàn bộ các khối cùng màu (bất kể hình dạng, số hay lớp băng)** tự động thoát qua cổng cùng màu.
  - Đã bổ sung **Cơ chế Cổng Đóng Băng (`IceGate`)** trên `ExitGateView.cs` & `CustomLevelData.cs`, kèm màn hình giới thiệu tính năng **Ice Blocks (Level 6)** và **Ice Gate (Level 11)** (`IceBlocksIntroController.cs`).
  - Đã bổ sung **Cảnh báo độ khó `Hard` / `SuperHard`** (`DifficultyWarningController.cs`), **Cảnh báo sắp hết giờ `<= 15s`** (`LowTimeWarningSeconds = 15`), và **Popup xác nhận mất tim khi Replay / Về Home** (`OpenLifeConfirmPanel`, `ReplayUI`).
  - Đã nâng cấp **Shop Tab (`ShopUI`)**, **Add More Lives Popup (`AddLivesUI`)**, và **Settings Panel (`SettingUI` — Master Volume slider `+/-`, Mute, Sound, Music, Vibration)**.
  - Đã tích hợp **FMOD Studio** (`FMODProject/FMODProject.fspro`, `Assets/Plugins/FMOD/`, `SoundManager.cs`) cho cả BGM (`event:/music/BGM_Planet`) lẫn 11 SFX event, có tự động fallback sang Unity Audio / procedural SFX.
  - Đã tắt toàn bộ banner chữ đỏ báo lỗi (`FeedbackBanner` / `ShowFeedbackError`) trong `GameUI.cs`.
  - Đã bổ sung công cụ **Level Editor & Importer** (`LevelEditorWindow.cs`, `CustomLevelSceneBaker.cs`, `ProceduralBoardRenderer.cs`, `Tools/LevelEditor.html` hỗ trợ `setGateIce`) và **Trailer Studio (`TrailerStudioWindow.cs`, `TrailerHotkeysRuntime.cs`, `com.unity.recorder 5.1.8`)**.

### Danh Sách Chi Tiết 20 Màn Chơi (`Assets/Resources/Levels/level_1.json` – `level_20.json`)

| Level | Lưới | Cổng | Cổng Băng | Khối | Khối Băng | Thời Gian | Độ Khó | Mốc Tính Năng / Ghi Chú |
|---|---|---|---|---|---|---|---|---|
| **Level 1** | `5×3` | 1 | 0 | 2 | 0 | `300s` | `Easy` | Tutorial `TutorialHandGuide` 2 pha (`Merge` → `ExitGate`) |
| **Level 2** | `6×6` | 2 | 0 | 5 | 0 | `300s` | `Easy` | Chữ thập bất đối xứng |
| **Level 3** | `5×7` | 2 | 0 | 8 | 0 | `240s` | `Easy` | Bản đồ phân nhánh 3 hướng |
| **Level 4** | `8×11` | 2 | 0 | 17 | 0 | `180s` | `Easy` | Bản đồ đa hình (`2x1`, `1x2`, `L`, `2x2`) |
| **Level 5** | `7×8` | 4 | 0 | 10 | 0 | `105s` | `Hard` | Cảnh báo **Hard Level**, có khối chữ thập `Cross_3x3` |
| **Level 6** | `10×12` | 4 | 0 | 13 | 5 | `120s` | `Easy` | **Intro Khối Đóng Băng (`IceBlocks` — `BMP_IceBlocksIntroSeen`)** |
| **Level 7** | `10×12` | 3 | 0 | 11 | 2 | `120s` | `Easy` | 3 cổng kết hợp 2 khối băng |
| **Level 8** | `8×9` | 5 | 0 | 15 | 2 | `100s` | `Easy` | **Mở khóa Booster #1 (Freeze)** + Tutorial + 2 lỗ chướng ngại |
| **Level 9** | `8×11` | 5 | 0 | 12 | 1 | `120s` | `Easy` | 5 cổng xung quanh + 1 khối băng |
| **Level 10** | `8×11` | 7 | 0 | 16 | 1 | `150s` | `SuperHard` | Cảnh báo **Super Hard Level**, 7 cổng + 1 khối băng (`iceCount=9`, hoán đổi từ Lv20 cũ) |
| **Level 11** | `4×5` | 3 | 2 | 7 | 0 | `120s` | `Easy` | **Intro Cổng Đóng Băng (`IceGate` — `BMP_IceGateIntroSeen`)** |
| **Level 12** | `8×10` | 4 | 3 | 12 | 0 | `115s` | `Hard` | Cảnh báo **Hard Level**, 3 cổng đóng băng |
| **Level 13** | `10×12` | 2 | 1 | 4 | 0 | `120s` | `Easy` | **Mở khóa Booster #2 (Magnet)** + Tutorial + 1 cổng băng |
| **Level 14** | `10×12` | 4 | 0 | 18 | 0 | `120s` | `Easy` | Mật độ 18 khối đa hình dạng |
| **Level 15** | `10×11` | 4 | 0 | 15 | 2 | `125s` | `Hard` | Cảnh báo **Hard Level**, 2 khối băng |
| **Level 16** | `10×12` | 4 | 0 | 12 | 0 | `100s` | `Easy` | **Mở khóa Booster #3 (Magic Wand)** + Tutorial |
| **Level 17** | `10×12` | 5 | 0 | 19 | 1 | `120s` | `Easy` | 19 khối đa hình + 1 khối băng |
| **Level 18** | `10×12` | 5 | 4 | 18 | 0 | `130s` | `Easy` | 4/5 cổng thoát bị đóng băng |
| **Level 19** | `10×12` | 2 | 1 | 17 | 0 | `130s` | `Easy` | 2 cổng (1 cổng băng), 17 khối |
| **Level 20** | `9×11` | 4 | 0 | 26 | 0 | `170s` | `SuperHard` | Bản đồ cây thông (hoán đổi từ Lv10 cũ), cảnh báo **Super Hard Level** |

### Build Settings Scenes (`ProjectSettings/EditorBuildSettings.asset` — 24 Scenes `0..23`)
- `[0] Assets/Scenes/FreshStart.unity` *(`enabled: 0` — tắt khỏi bản build để giữ tiến trình chơi của tester; chạy thủ công trong Editor khi muốn reset)*
- `[1] Assets/Scenes/LoadingScene.unity` *(màn hình splash/loading khởi động khi build WebGL/Android)*
- `[2] Assets/Scenes/HomeScene.unity`
- `[3] Assets/Scenes/MainScene.unity`
- `[4]..[14] Assets/Scenes/Level1.unity` .. `Assets/Scenes/Level11.unity`
- `[15] Assets/Scenes/Level13.unity`
- `[16] Assets/Scenes/Level15.unity`
- `[17] Assets/Scenes/Level14.unity`
- `[18] Assets/Scenes/Level17.unity`
- `[19] Assets/Scenes/Level19.unity`
- `[20] Assets/Scenes/Level18.unity`
- `[21] Assets/Scenes/Level12.unity`
- `[22] Assets/Scenes/Level16.unity`
- `[23] Assets/Scenes/Level20.unity`

### Lưu Trữ, Git & Kết Nối MCP
- **Git Repository**: `https://github.com/huy113-dev/BlockMergePuzzle.git` — nhánh hiện tại: `feat/level-4-map`.
- **Unity MCP**: FastMCP HTTP bridge (`http://127.0.0.1:8080/mcp`), tự khởi động lại sau domain reload qua `AutoMcpStarter` trong `SceneSetupHelper.cs`.

---

## 2. Các Hệ Thống & Tính Năng Đã Hoàn Thiện

### a. Kéo Thả, Merge Slam, Gate Escape, Khối Đá, Khóa Trục & Cổng Đóng Băng (`PlayerPieceController.cs`, `LevelManager.cs`, `PuzzlePiece.cs`, `ExitGateView.cs`, `CustomLevelData.cs`)
- **Trượt đa hướng (`_currentOrigin`) & bàn phím `WASD`/mũi tên**.
- **Chướng ngại nâng cao**:
  - `PuzzlePiece.IsStone`: Khối đá cố định không thể di chuyển, bị bỏ qua khi tính `RemainingBlocksCount`, không thể chọn bằng Magnet/Magic Wand.
  - `PuzzlePiece.MoveAxisConstraint`: Khóa chỉ trượt ngang (`HorizontalOnly`) hoặc chỉ trượt dọc (`VerticalOnly`) kèm mũi tên `AxisOverlayRoot`.
- **Cổng Đóng Băng (`ExitGateView.cs`)**:
  - Bổ sung `IceCount` (`_initialIceCount`, `IsFrozen => IceCount > 0`), `SetIceCount(int, bool)`, `ResetIceToInitial()`, `DecrementIceCount()`, `PlayFrozenShake()`, `CoIceCrackPulse()`, `CoShatterIce()`, và `GateIceShatterVfxRunner` tạo hiệu ứng vỡ băng 3D trên cổng.
  - `CustomLevelData.GatePlacementData.iceCount`: Validate chống cấu hình lỗi (báo lỗi nếu tất cả cổng đều đóng băng hoặc `gate.iceCount >= nonStoneCount`).
  - `LevelManager.DecrementAllFrozenIce(PuzzlePiece escapedPiece)`: Khi một khối thoát cổng hợp lệ, giảm đồng thời `-1` băng cho toàn bộ khối & cổng đang đóng băng; đồng thời `PuzzlePiece.DecrementIceCount()` phát `SoundManager.Instance?.PlayIceFracture()`.
- **Hợp nhất & Thoát cổng**: `SlideAndSlamMerge` + `GUI/Text Shader` white flash + `Custom/SpritePortalDissolve` shader + `EscapeVfxRunner`.
- **Loại bỏ chữ đỏ báo lỗi**: `GameUI.ShowFeedbackError()` đã vô hiệu hóa hiển thị `FeedbackBanner` chữ đỏ; `PlayerPieceController` kích hoạt `PlayFrozenShake()` khi trượt vào cổng đóng băng thay vì phát âm thanh lỗi.

### b. Hệ Thống 3 Booster Đầy Đủ (`Freeze`, `Magnet`, `Magic Wand`)
Thứ tự mở khóa trong `GameUI.cs`: `BoosterFreezeUnlockLevel = 8`, `BoosterMagnetUnlockLevel = 13`, `BoosterWandUnlockLevel = 16`. Tất cả đều bảo toàn nguyên sprite nút gốc (`booster1`, `booster2`, `booster3` và nền `BG booster.png`), cập nhật badge số lượt qua `ApplyBoosterCountBadgeVisual` / `RefreshSingleBoosterVisual`, và đồng bộ chặn xung đột chéo giữa 3 booster & kéo thả khối.

1. **Booster 1 — Freeze (`FreezeBoosterEffectController.cs`)**:
   - Tutorial lần đầu tại **Level 8** (`PrefFreezeTutorialSeenKey = "BMP_FreezeTutorialSeen"`, đảm bảo tối thiểu 3 lượt).
   - Khi kích hoạt: icon `booster1` bay vòng cung đập vào `Banner_Time`, rung nhẹ màn hình, đóng băng timer **`15s`** (`FreezeBoosterDuration = 15f`), bật viền sương giá toàn màn hình (`GetFreezeScreenBorderSprite`) và 22 bông tuyết bay xung quanh, tự tan chảy mượt khi hết `15s`.
   - Âm thanh: `SoundManager.PlayFreezeTime()`.

2. **Booster 2 — Magnet (`MagnetBoosterController.cs`)**:
   - Tutorial lần đầu tại **Level 13** (`PrefMagnetTutorialSeenKey = "BMP_MagnetTutorialSeen"`, đảm bảo tối thiểu 3 lượt).
   - Pha `SelectFirst`: Làm tối nền/khối không hợp lệ bằng `MagnetBoardDimOverlay` (`sortingOrder = 40`), nâng `sortingOrder` (+42) cho các khối có thể kéo merge/thoát cổng hoặc đang đóng băng — **vùng tối hoàn toàn không thể ấn**.
   - Nếu lượt ấn đầu tiên chọn **khối đóng băng (`IsFrozen`)** hoặc **cổng đóng băng (`FindFrozenGateAtWorldPos`)**: tiêu tốn 1 lượt Magnet, icon `booster2` bay giáng xuống trừ ngay **`-1` băng** (`DecrementIceCount`) + `CoMagnetCrackIce`.
   - Pha `SelectTarget`: Giữ sáng + nâng badge nam châm trên khối nguồn, làm tối toàn bộ mọi thứ ngoại trừ các **khối cùng dạng/màu/số có thể merge** và **cổng đủ điều kiện thoát (`CanPieceMagnetEscapeGate`)** — vùng tối không thể ấn.
   - Khi chọn khối đích: chạy `ExecuteMagnetJumpMerge` -> `PuzzlePiece.JumpAndSlamMerge`. Khi chọn cổng đích: chạy `ExecuteMagnetJumpEscape` -> `PuzzlePiece.JumpToGate` -> `PlayEscapeAnimation`.
   - Âm thanh: `SoundManager.PlayMagnetPull()`.

3. **Booster 3 — Magic Wand (`WandBoosterController.cs`)**:
   - Tutorial lần đầu tại **Level 16** (`PrefWandTutorialSeenKey = "BMP_WandTutorialSeen"`, đảm bảo tối thiểu 3 lượt).
   - Pha `SelectColor`: Làm tối nền, cổng & khối đá (`WandBoardDimOverlay` ở `sortingOrder = 40`), nâng sáng tất cả khối block hợp lệ (`!IsStone`), hiển thị prompt `"Magic Wand — Choose a Color to Eliminate"`.
   - Khi chọn 1 khối block bất kỳ (theo màu `PieceColor` của khối đó): giữ sáng tất cả các khối cùng màu đó trên bàn cờ, cho icon `booster3` bay cong từ nút booster lên giữa bàn cờ kèm vệt sao lấp lánh, nổ vòng sóng năng lượng + 14 ngôi sao tỏa sáng (`CoMagicShockwave`, `SpawnRadiatingMagicStars`).
   - Tự làm tan băng nếu có khối cùng màu đang đóng băng (`SetIceCount(0)` + `PlayIceCrack`), sắp xếp theo khoảng cách gần cổng nhất và phóng lần lượt (`0.065s` stagger) qua `LevelManager.FindBestGateForColor` + `ExecuteWandJumpEscape` -> `JumpToGate` -> `PlayEscapeAnimation` về cổng cùng màu (fallback sang cổng không đóng băng / cổng bất kỳ nếu cần).
   - Âm thanh: `SoundManager.PlayWandCast()` + `PlayEscape()`.

### c. Loading, Chuyển Cảnh Iris, Feature Intros & Cảnh Báo Độ Khó
- **`StartupLoadingUI.cs` (`Assets/Scenes/LoadingScene.unity`)**: Màn hình splash/loading vũ trụ với vòng xoáy năng lượng (`startup_vortex_ring`), logo `game_logo.png`, thanh tiến trình lục giác (`startup_bar_*`) và chuyển mượt sang `HomeScene`.
- **`LevelLoadingTransition.cs` + `LoadingIrisCurtain.shader`**: Singleton `DontDestroyOnLoad` thực hiện hiệu ứng màn trập iris (`Expand Outward` → `Hold & Load` → `Shrink Inward`) khi chuyển giữa `HomeScene` và các màn chơi, kèm `PlayTransitionIn()` / `PlayTransitionPop()`.
- **`IceBlocksIntroController.cs`**:
  - **Level 6** (`IceBlocksIntroLevel = 6`, key `BMP_IceBlocksIntroSeen`): Hiển thị popup giới thiệu cơ chế **Khối Đóng Băng (`FeatureIntroKind.IceBlocks`)**.
  - **Level 11** (`IceGateIntroLevel = 11`, key `BMP_IceGateIntroSeen`): Hiển thị popup giới thiệu cơ chế **Cổng Đóng Băng (`FeatureIntroKind.IceGate`)**.
- **`DifficultyWarningController.cs`**: Hiển thị banner cảnh báo hoạt họa kèm crest & sparkle cho màn `Hard` (Lv 5, 12, 15) và `SuperHard` (Lv 10, 20), đồng bộ phát `SoundManager.PlayHardWarning(isSuperHard)`.

### d. Màn Hình `HomeScene` & Scene Reset `FreshStart`
- **`HomeUI.cs` (`Assets/Scenes/HomeScene.unity`)**:
  - Đọc/khởi tạo `PlayerPrefs`: `BMP_CurrentLevel` (mặc định `1`), `BMP_Lives` (`5`), `BMP_TotalCoins` (`356`), `BMP_JustWonLevel`, `BMP_FbRewardClaimed`, `BMP_NoAdsPurchased`.
  - **Shop Tab (`RebuildShopPanel`, `ShopUI`)**: Drop Pass, Remove Ads, Cooler Remove Ads, Starter Brick, các gói xu kèm coin bag sprite (`shop_coin_bag.png`).
  - **Add More Lives Popup (`RebuildAddLivesPanel`, `AddLivesUI`)**: Hồi đầy tim bằng xu (`OnRefillLivesCoinsClicked`), xem quảng cáo nhận tim miễn phí (`OnFreeAdLifeClicked`), mua Starter Brick (`OnBuyStarterBrickClicked`), mở từ thanh tim hoặc nút cộng.
  - **Settings Panel nâng cấp (`RebuildSettingsPanel`, `SettingUI`)**: Thẻ **Master Volume** với slider + nút `+/-`, công tắc **Mute** (`ToggleMuteAudio`), và 3 ô **Sound / Music / Vibration**.
  - **Home & Collection**: Thang tiến trình 20 level, nhận thưởng Facebook (`+20` xu), Remove Ads Popup, chọn nhanh các level đã mở.
- **`FreshGameLauncher.cs` (`Assets/Scenes/FreshStart.unity`)**:
  - Mỗi lần scene chạy (`Start()`), đặt `Time.timeScale = 1f`, `CustomLevelRepository.PendingRuntimeLevelNumber = 0`, `SoundManager.Instance?.ResetMergeCombo()`, và xóa sạch toàn bộ 14 key tiến trình + tutorial/intro (`BMP_CurrentLevel`, `BMP_JustWonLevel`, `BMP_TotalCoins`, `BMP_Lives`, `BMP_FbRewardClaimed`, `BMP_NoAdsPurchased`, `BMP_BoosterFreeze`, `BMP_BoosterMagnet`, `BMP_BoosterWand`, `BMP_FreezeTutorialSeen`, `BMP_MagnetTutorialSeen`, `BMP_WandTutorialSeen`, `BMP_IceBlocksIntroSeen`, `BMP_IceGateIntroSeen`, `BlockMerge_BestScore`), tùy chọn `_resetAudioAndVibrationSettings` (`BMP_SoundEnabled`, `BMP_MusicEnabled`, `BMP_MasterVolume`, `BMP_AudioMuted`, `BMP_VibrationEnabled`), rồi `SceneManager.LoadScene("LoadingScene")` (có thể đổi `_startSceneName` sang `"HomeScene"` hoặc `"Level1"` trong Inspector).
  - `GameBootstrapper.AutoBootstrapIfEmpty()` đã thêm guard cho `"FreshStart"`, `"HomeScene"` và `"LoadingScene"` cùng `FindObj<FreshGameLauncher>() != null` để không tự sinh `LevelManager`/`GameUI`.

### e. UI Trong Màn Chơi: Low-Time Warning, Replay/Quit Confirm, Victory & TimeOut (`GameUI.cs`)
- **Low-Time Warning (`UpdateLowTimeWarningEffects`)**: Khi `_timeRemaining <= 15s` (`LowTimeWarningSeconds = 15`), bật viền cảnh báo đỏ nhấp nháy (`EnsureLowTimeWarningOverlay`) và bật vòng lặp `SoundManager.SetLowTimeTickLoop(true, isUrgent)`.
- **Replay / Quit Life-Loss Confirm (`OpenLifeConfirmPanel`, `LifeConfirmMode`, `ReplayUI`)**: Khi bấm nút **Replay** hoặc **Home** (trong Pause/Settings) lúc màn chơi đang diễn ra, mở popup xác nhận trừ 1 tim (`replay_confirm_card`, `replay_confirm_heart`, `replay_confirm_btn`, `quit_confirm_btn`).
- **Pause / Settings (`SettingUI`)**: Nâng cấp giao diện Settings trong màn chơi (nút `btn_home_setting.png` về Home, Volume/Sound/Music/Vibration đồng bộ `SoundManager`).
- **Victory / TimeOut / Revive**: Đồng bộ sprite Figma (`WinUI`, `LoseUI`, `RemoveAdsUI`), thưởng xu bay (`PlayCoinReward`), nhân thưởng quảng cáo, trừ tim (`BMP_Lives`), thêm thời gian / hồi sinh (`PlayHeartBreak`, `PlayRevive`).

### f. Kiến Trúc Âm Thanh FMOD Studio (`SoundManager.cs`, `FMODProject/`, `Assets/Plugins/FMOD/`)
- **FMOD Project & Banks**: `FMODProject/FMODProject.fspro` với `FMODProject/Build/Desktop/Master.bank` và `Master.strings.bank`.
- **BGM**: `event:/music/BGM_Planet` (`StartBackgroundMusic`, `StopBackgroundMusic`).
- **SFX FMOD Events (`TryPlayFmod`)**:
  - `event:/SFX/block_move`, `event:/SFX/merge_block` (combo 4 bậc), `event:/SFX/block_vanish`, `event:/SFX/icecrak`, `event:/SFX/clock_tick` (hỗ trợ loop khi sắp hết giờ), `event:/SFX/collect_coin`, `event:/SFX/coin_single`, `event:/SFX/coin_reward_burst`, `event:/SFX/click`, `event:/SFX/victory`, `event:/SFX/warning`.
  - Fallback đầy đủ sang clip Unity trong `Assets/Resources/Sound/` & `Assets/Sound/` và procedural SFX (`PlayFreezeTime`, `PlayMagnetPull`, `PlayWandCast`, `PlayTransitionIn`, `PlayTransitionPop`, `PlayHeartBreak`, `PlayRevive`).
- **Điều khiển âm lượng toàn cục**: `MasterVolume` (`BMP_MasterVolume`), `IsMuted` (`BMP_AudioMuted`), `SoundEnabled` (`BMP_SoundEnabled`), `MusicEnabled` (`BMP_MusicEnabled`), `EffectiveMasterVolume`.

### g. Custom Level Pipeline, Level Editor & Trailer Studio
- `CustomLevelData` / `CustomLevelRepository`: Đọc/ghi `Assets/Resources/Levels/level_{n}.json`, hỗ trợ `iceCount` trên cổng & Play Test an toàn qua `EditorPrefs`.
- `Tools/LevelEditor.html` & `LevelEditorWindow.cs`: Hỗ trợ thiết kế lưới, khối đa hình, khối đá, khóa trục và **Ice Gate (`setGateIce`)**, bake qua `CustomLevelSceneBaker.cs` + `ProceduralBoardRenderer.cs`.
- `SceneSetupHelper.cs`: Bổ sung các menu `Tools/Block Merge Puzzle/`: `Update Booster Count Badges (All Levels + MainScene)`, `Upgrade Settings Panel (All Levels + MainScene)`, `Upgrade Time Out Screen (All 20 Levels + MainScene)`, `Build & Open Loading Scene`, và các lệnh Preview/Hide trong Edit Mode cho `Add More Lives Popup`, `Shop Tab`, `Level Loading Screen`.
- **Trailer Studio (`TrailerStudioWindow.cs`, `TrailerHotkeysRuntime.cs`, `com.unity.recorder 5.1.8`)**: Quay video MP4 `1080×1920 @ 60fps` sạch UI debug với 8 shot presets (`01_Intro_Loading` → `08_Win_And_TimeOut`), phím tắt `F1`–`F6` nhảy scene/refill, `F9` bật/tắt quay, `F10` chuyển shot kế tiếp, `Shift+S/G/T/V` mở nhanh Shop/Settings/TimeOut/Victory.

### h. Hệ Thống Playtest Telemetry & Google Sheets Dashboard
- **`PlaytestTelemetryManager.cs`** (`Assets/Scripts/Analytics/PlaytestTelemetryManager.cs`): Singleton `DontDestroyOnLoad` tự khởi tạo qua `[RuntimeInitializeOnLoadMethod]`, đọc cấu hình từ **`Assets/Resources/TelemetryConfig.json`** (`enabled`, `webhookUrl`, `logInEditor`, `flushBatchSize = 10`, `flushIntervalSeconds = 15s`).
- **Tích hợp vào luồng gameplay (`LevelManager.cs`, `GameUI.cs`, `HomeUI.cs`)**: Theo dõi `level_start`, `level_win`, `level_lose`, `level_quit`, `revive`, `ad_reward`, `ad_inter`, `booster_in`, `booster_out`, `currency`, `hard_currency` kèm `app_version` (`1.1`), lưu hàng đợi offline an toàn (`bmp_telemetry_queue.jsonl` / `bmp_telemetry_archive.jsonl`) và gửi batch qua `UnityWebRequest` (`com.unity.modules.unitywebrequest`).
- **Google Apps Script (`Tools/GoogleSheetsTelemetry.gs`)**: Nhận `POST` JSON ghi vào tab `RawEvents` và tự động tổng hợp 26 chỉ số (`USERS START LEVEL`, `RETAIN LEVEL`, `%DELTA`, `WIN RATE`, `P-RATE`, booster, revive, playtime, currency...) trên tab **`Detail Metrics by Level`** và Web App Dashboard.

### i. Tối Ưu Hiệu Năng Mobile, Haptics Android & WebGL Build Template (`v1.1`)
- **`MobilePerformanceAndHaptics.cs`** (`Assets/Scripts/Utils/MobilePerformanceAndHaptics.cs`):
  - `MobilePerformanceBootstrap`: Tự tắt `vSyncCount = 0`, đặt `targetFrameRate` thích ứng `60/90/120fps` theo tần số quét màn hình trên Android/iOS (`-1` trên WebGL để trình duyệt quản lý `requestAnimationFrame`), bật `multiTouchEnabled`, giữ màn hình sáng (`NeverSleep`) và tắt shadow/anisotropic filtering trên mobile.
  - `HapticFeedback`: `LightTick()`, `MediumImpact()`, `HeavyImpact()`, `ErrorBump()` với cooldown `0.025s`, tôn trọng cờ mute (`BMP_AudioMuted`), gọi trực tiếp Android `Vibrator` / `VibrationEffect` qua `com.unity.modules.androidjni`.
- **Tối ưu bộ nhớ & cảm giác kéo (`LevelManager.cs`, `PlayerPieceController.cs`, `PuzzlePiece.cs`)**: Dùng các buffer tái sử dụng `_fitCellsBuffer`, `_mergeCellsBuffer`, `_escapeCellsBuffer` giảm GC allocation khi trượt khối và cải thiện độ nhạy kéo chạm.
- **WebGL Template & StreamingAssets**:
  - **`Assets/WebGLTemplates/MergeBlockOut/index.html`** (`PlayerSettings.WebGL.template = "PROJECT:MergeBlockOut"`): Khóa `touch-action: none`, `overscroll-behavior: none`, viewport cover mobile, màn hình `#loading-overlay` riêng và nạp macro `{{{ PRODUCT_VERSION }}}` (`1.1`).
  - **`Assets/StreamingAssets/`**: Chứa `Master.bank` và `Master.strings.bank` cùng các clip fallback `bgm_planet.wav`, `button_click.wav`, `win_jingle.wav` trong `Assets/Resources/Sound/` và sprite runtime trong `Assets/Resources/Sprites/`.

---

## 3. Bản Đồ File Quan Trọng

| Đường dẫn | Vai trò | Trạng thái |
|---|---|---|
| `Assets/Scenes/FreshStart.unity` | Scene reset toàn bộ tiến trình game về mới (`Index 0`, hiện `enabled: 0` trong Build Settings) | Hoàn thiện |
| `Assets/Scenes/LoadingScene.unity` | Màn hình splash/loading khởi động (`Index 1`) | Hoàn thiện |
| `Assets/Scenes/HomeScene.unity` | Màn hình chính (Home / Shop / AddLives / Collection / Settings / Remove Ads) | Hoàn thiện |
| `Assets/Scenes/MainScene.unity` | Scene dự phòng mặc định | Hoàn thiện |
| `Assets/Scenes/Level1.unity` .. `Level20.unity` | 20 scene màn chơi (gồm Lv 6 IceBlocks, Lv 8 Freeze, Lv 11 IceGate, Lv 13 Magnet, Lv 16 Wand, Lv 20 SuperHard) | Hoàn thiện |
| `Assets/Prefabs/Levels/Level1_Board.prefab` .. `Level20_Board.prefab` | Prefab bàn cờ Level 1..20 | Hoàn thiện |
| `Assets/Resources/Levels/level_1.json` .. `level_20.json` | File JSON cấu hình 20 màn chơi | Hoàn thiện |
| `Assets/Resources/Shaders/LoadingIrisCurtain.shader` | Shader hiệu ứng chuyển cảnh iris | Hoàn thiện |
| `Assets/Resources/Shaders/SpritePortalDissolve.shader` | Shader tan biến khối khi thoát cổng | Hoàn thiện |
| `Assets/Resources/TelemetryConfig.json` | Cấu hình webhook Google Apps Script & batching cho playtest telemetry | Hoàn thiện |
| `Assets/StreamingAssets/Master*.bank` & `Assets/Resources/Sound/` | Bank âm thanh FMOD đóng gói sẵn + clip `.wav` fallback runtime | Hoàn thiện |
| `Assets/WebGLTemplates/MergeBlockOut/index.html` | Template WebGL fullscreen & hỗ trợ cảm ứng mobile (`PROJECT:MergeBlockOut`) | Hoàn thiện |
| `Assets/Scripts/Analytics/PlaytestTelemetryManager.cs` | Quản lý queue offline & gửi event playtest lên Google Sheets | Hoàn thiện |
| `Assets/Plugins/FMOD/` & `FMODProject/` | SDK FMOD for Unity & project FMOD Studio (`Master.bank`) | Hoàn thiện |
| `Assets/Scripts/Core/FreshGameLauncher.cs` | Reset `PlayerPrefs` tiến trình/intro & mở `LoadingScene` | Hoàn thiện |
| `Assets/Scripts/Core/GameBootstrapper.cs` | Khởi tạo singleton runtime (guard `HomeScene`, `FreshStart`, `LoadingScene`) | Hoàn thiện |
| `Assets/Scripts/Core/CustomLevelData.cs` & `CustomLevelRepository.cs` | Schema JSON (kèm gate `iceCount`) & kho lưu trữ màn chơi custom | Hoàn thiện |
| `Assets/Scripts/Core/LevelManager.cs` | Quản lý bàn cờ, merge, escape, băng khối/cổng, đá, Magnet/Wand jump | Hoàn thiện |
| `Assets/Scripts/Gameplay/PlayerPieceController.cs` | Kéo thả đa hướng, bàn phím & route tap Magnet/Wand | Hoàn thiện |
| `Assets/Scripts/Gameplay/PuzzlePiece.cs` | Khối đa hình, băng `IceCount`, đá `IsStone`, `JumpAndSlamMerge`, `JumpToGate` | Hoàn thiện |
| `Assets/Scripts/Gameplay/ExitGateView.cs` | Cổng Tech Hologram, khóa ô cổng & lớp băng `IceGate` (`IceCount`) | Hoàn thiện |
| `Assets/Scripts/UI/StartupLoadingUI.cs` | Giao diện & hiệu ứng màn hình `LoadingScene` | Hoàn thiện |
| `Assets/Scripts/UI/LevelLoadingTransition.cs` | Hiệu ứng chuyển cảnh iris `DontDestroyOnLoad` | Hoàn thiện |
| `Assets/Scripts/UI/HomeUI.cs` | Quản lý giao diện & luồng `HomeScene` (Home / Shop / AddLives / Settings / Collection) | Hoàn thiện |
| `Assets/Scripts/UI/GameUI.cs` | Header, Timer, LowTimeWarning, BoosterBar (Lv8/13/16), Pause/Settings, ReplayConfirm, Victory, TimeOut/Revive | Hoàn thiện |
| `Assets/Scripts/UI/DifficultyWarningController.cs` | Banner cảnh báo màn `Hard` / `SuperHard` | Hoàn thiện |
| `Assets/Scripts/UI/IceBlocksIntroController.cs` | Popup giới thiệu Khối Đóng Băng (Lv 6) & Cổng Đóng Băng (Lv 11) | Hoàn thiện |
| `Assets/Scripts/UI/FreezeBoosterEffectController.cs` | Tutorial & VFX Booster 1 (Freeze 15s) | Hoàn thiện |
| `Assets/Scripts/UI/MagnetBoosterController.cs` | Tutorial, Spotlight vùng tối & VFX Booster 2 (Magnet) | Hoàn thiện |
| `Assets/Scripts/UI/WandBoosterController.cs` | Tutorial, Spotlight vùng tối & VFX Booster 3 (Magic Wand) | Hoàn thiện |
| `Assets/Scripts/UI/TutorialHandGuide.cs` | Bàn tay & banner hướng dẫn Level 1 | Hoàn thiện |
| `Assets/Scripts/Audio/SoundManager.cs` | FMOD Studio BGM/SFX + Audio 2D fallback + Master Volume/Mute + procedural SFX | Hoàn thiện |
| `Assets/Scripts/Utils/GemSpriteManager.cs`, `SpriteGenerator.cs`, `ProceduralBoardRenderer.cs`, `MobilePerformanceAndHaptics.cs` | Nạp sprite, sinh texture VFX, vẽ bàn cờ procedural, FPS & Android haptics | Hoàn thiện |
| `Assets/Scripts/Editor/SceneSetupHelper.cs`, `LevelEditorWindow.cs`, `CustomLevelSceneBaker.cs` | Công cụ Editor, nâng cấp UI/Scene, bake & PlayTest Level | Hoàn thiện |
| `Assets/Scripts/Editor/TrailerStudioWindow.cs` & `Assets/Scripts/Debug/TrailerHotkeysRuntime.cs` | Công cụ quay MP4 trailer 1080×1920 @ 60fps & hotkey Play Mode | Hoàn thiện |
| `Tools/GoogleSheetsTelemetry.gs` | Google Apps Script nhận log & tổng hợp bảng `Detail Metrics by Level` | Hoàn thiện |
| `Tools/LevelEditor.html` | Web tool xếp bản đồ JSON cho `Level Editor & Importer` (có `setGateIce`) | Hoàn thiện |

---

## 4. Hướng Dẫn Thao Tác & Kiểm Thử Nhanh

1. **Chơi lại toàn bộ game từ đầu trong Unity Editor**:
   - Trong cửa sổ **Project**, mở `Assets/Scenes/FreshStart.unity` *(double-click để `Hierarchy` hiện `FreshStart`)*.
   - Bấm **Play (▶)** → toàn bộ dữ liệu chơi cũ, tutorial & feature intro sẽ tự xóa, game chạy `LoadingScene` rồi vào `HomeScene` ở Level 1 (`5` tim, `356` xu) để trải nghiệm xuyên suốt qua Level 6 (Ice Blocks), Level 8 (Freeze), Level 10 (Super Hard), Level 11 (Ice Gate), Level 13 (Magnet), Level 16 (Magic Wand) đến Level 20.
2. **Test nhanh từng Booster & Intro trong Edit/Play Mode**:
   - Component `GameUI` trên scene có sẵn các ContextMenu tiện ích: `Reset Freeze Booster Tutorial`, `Reset Magnet Booster Tutorial`, `Reset Wand Booster Tutorial`, `Reset Ice Blocks Intro`, `Reset Ice Gate Intro`.
3. **Preview UI & nâng cấp hàng loạt trong Editor (`Tools/Block Merge Puzzle/`)**:
   - Có sẵn các menu preview Edit Mode cho `Add More Lives Popup`, `Shop Tab`, `Level Loading Screen`, `Build & Open Loading Scene`, và các lệnh đồng bộ `Upgrade Settings Panel`, `Upgrade Time Out Screen`, `Update Booster Count Badges`.
4. **Mở rộng / Thiết kế màn chơi mới (`Level 21+`)**:
   - Dùng `Tools/LevelEditor.html` hoặc cửa sổ **Level Editor & Importer** trong Unity (`LevelEditorWindow.cs`) để tạo/sửa JSON trong `Assets/Resources/Levels/` (hỗ trợ cả `IceGate`) và bake qua `CustomLevelSceneBaker.cs` thành `Level{n}.unity` + `Level{n}_Board.prefab` riêng biệt.
5. **Quay Trailer bằng Trailer Studio**:
   - Mở `TrailerStudioWindow` trong Unity Editor, bật Trailer Mode và dùng `F1`–`F6` để nhảy scene/refill, `F9` ghi hình MP4 `1080×1920 @ 60fps` (qua `Unity Recorder`), `F10` chuyển shot tiếp theo, `Shift+S/G/T/V` để kích hoạt Shop/Settings/TimeOut/Victory.
6. **Kiểm tra Telemetry & Đóng gói WebGL lên itch.io**:
   - Chạy `Tools -> Block Merge Puzzle -> Telemetry -> Send Test Event (Verify Google Sheet)` để kiểm tra kết nối Apps Script; có thể mở `TelemetryConfig.json` hoặc thư mục log local ngay từ cùng menu.
   - Khi build WebGL (`PROJECT:MergeBlockOut`), nén nội dung bên trong thư mục build thành `.zip` bằng đường dẫn chuẩn dấu `/` (dùng `.NET ZipFile`, tránh `Compress-Archive` của PowerShell 5.1 tạo dấu `\` gây 404 trên Linux CDN của itch.io).

---

## 5. Hạng Mục Tiếp Theo (Next Session Roadmap)

1. **Theo dõi dữ liệu Playtest `v1.1` trên Google Sheets**:
   - Thu thập log đợt test mới trên tab `Detail Metrics by Level` (đã tách bản `v1.0` sang `Metrics_v1.0` / `RawEvents_v1.0`) để đánh giá lại Win Rate & Drop Rate của 7 màn vừa cân bằng (`Level 10, 12, 15, 16, 18, 19, 20`).
2. **Đóng gói Android `APK / AAB v1.1` đồng bộ với WebGL**:
   - Chuyển Build Profile sang Android và xuất `MergeBlockOut.apk` mới cập nhật lên itch.io / thiết bị test để đồng bộ dữ liệu `v1.1` giữa người chơi WebGL và Android.
3. **Tích hợp SDK Quảng Cáo & IAP thật**:
   - Nối **Remove Ads / Cooler Remove Ads / Drop Pass / Starter Brick / Coin Packs** trong `ShopUI`, **nhận tim miễn phí** trong `AddLivesUI`, **x2 Coin sau màn thắng**, và **xem quảng cáo thêm thời gian / thêm tim** vào SDK quảng cáo & thanh toán thực tế khi phát hành.
4. **Mở rộng bộ màn chơi `Level 21+` & Merge nhánh lên `main`**:
   - Thiết kế thêm các màn từ Level 21 trở lên bằng `Level Editor & Importer`, kiểm tra cân bằng độ khó và thực hiện merge `feat/level-4-map` về `main` khi chốt bản release.
