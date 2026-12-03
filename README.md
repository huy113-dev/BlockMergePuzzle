# 💎 Block Merge Puzzle — Unity Project

Dự án game giải đố trượt khối đá quý (**Sliding Block Merge & Escape Puzzle**) xây dựng trên **Unity `6000.0.74f1`** (Version **`1.1`**, Target: **Android & WebGL**), tại `D:\BlockMergePuzzle`. Hiện tại dự án đã hoàn thiện và cân bằng lại **20 màn chơi (`Level 1` – `Level 20`)**, màn hình khởi động **`LoadingScene`** (`StartupLoadingUI` — *Merge Block Out - GAME BY HUY*), hiệu ứng chuyển cảnh **`LevelLoadingTransition`** (`LoadingIrisCurtain.shader`), màn hình chính **`HomeScene`**, scene khởi động lại từ đầu **`FreshStart`**, hệ thống **3 Booster hoàn chỉnh (Freeze / Magnet / Magic Wand)** với tutorial từng mốc mở khóa (**Level 8 / 13 / 16**), cơ chế **Khối Đóng Băng (`IceBlocks` — Intro Lv 6)** & **Cổng Đóng Băng (`IceGate` — Intro Lv 11)**, **cảnh báo độ khó (`Hard` / `SuperHard`)**, **cảnh báo sắp hết giờ (`<= 15s`)**, hệ thống **Shop / Add More Lives / Settings nâng cấp / Replay-Quit Confirm**, hệ thống âm thanh **FMOD Studio (BGM + SFX)** kèm **`StreamingAssets` bank**, **Playtest Telemetry (Google Sheets Dashboard)**, **Tối ưu hiệu năng Mobile & Haptics Android native**, **Custom WebGL Template (`PROJECT:MergeBlockOut`)**, **Level Editor** (Unity & Web HTML) và **Trailer Studio (`Unity Recorder 5.1.8`)**.

---

## 🕹️ Cơ Chế Gameplay Chính

1. **Trượt Đa Hướng Linh Hoạt (`Multi-Directional Drag & Snap`)**:
   - Chạm và rê ngón tay/chuột dẫn hướng khối đá quý lướt mượt qua các khúc cua và hành lang mà không cần nhả tay (`_currentOrigin`).
   - Hỗ trợ phím `W/A/S/D` hoặc các phím mũi tên để dịch chuyển từng bước trên bàn cờ.
   - Hỗ trợ khóa trục di chuyển (`MoveAxisConstraint`: `HorizontalOnly`, `VerticalOnly`) và chướng ngại khối đá cố định (`IsStone`).
   - Hiệu ứng **Lift & Tilt**: Nhấc khối nổi lên (`scale 1.075x`, `sortingOrder = 50`), nghiêng nhẹ theo vận tốc kéo ngang (`±3.5°`) và hạ mượt mà khi đặt xuống.

2. **Hợp Nhất Thẳng Hàng & Merge Slam VFX (`Collinear Straight-Line Merge`)**:
   - Hai khối **cùng hình dạng**, **cùng màu sắc**, **cùng giá trị số** và **nằm thẳng hàng/cột** khi va chạm sẽ gộp thành khối mới có giá trị `+1` (`+50 × value` điểm).
   - Hiệu ứng **Merge Slam**: Khối nhấc lơ lửng lao tới, đập squash/stretch, chớp silhouette trắng (`GUI/Text Shader`), bung hào quang sao (`SpawnMergeFlash`) và rung nhẹ camera (`KickCameraImpact`).

3. **Thoát Cổng Chính Xác, Khóa Ô Cổng & Portal Dissolve (`Gate Escape`)**:
   - **Khóa ô cổng (`Gate Cell Blocking`)**: Cổng thoát đóng vai trò tường chắn cứng — khối tuyệt đối không thể dừng hoặc đè lên ô cổng khi chưa đủ điều kiện.
   - **Khớp điều kiện chính xác**: Khối phải **cùng màu**, **đúng hướng cổng**, khớp bề rộng cổng đa ô và có giá trị **bằng đúng `RequiredValue`** (`piece.Value == gate.RequiredValue`).
   - **Portal Dissolve VFX**: Khi thoát cổng, khối trượt vào tâm cổng và tan biến qua shader `Custom/SpritePortalDissolve` kèm hạt vỡ (`+150 × value` điểm). Giải phóng toàn bộ khối (trừ khối đá cố định `IsStone`) để chiến thắng màn chơi.
   - **Không hiện chữ đỏ báo lỗi**: Đã tắt toàn bộ banner cảnh báo chữ đỏ (`FeedbackBanner` / `ShowFeedbackError`) để trải nghiệm chơi mượt mà, sạch sẽ.

4. **Cơ Chế Khối Đóng Băng (`IceCount` — Intro tại Level 6)**:
   - Một số khối bị bọc trong lớp băng (`ice_block_overlay.png`) kèm chữ số đếm ngược 3D, ẩn hoàn toàn khối bên trong và không thể di chuyển hay gộp.
   - Ở **Level 6**, game hiển thị màn hình giới thiệu cơ chế **Ice Blocks** (`IceBlocksIntroController`).
   - Mỗi lần một khối khác thoát cổng thành công, giá trị băng giảm đi `1`. Khi về `0`, lớp băng phát nổ thành mảnh băng kèm âm thanh `icecrak` và giải phóng khối bên trong.

5. **Cơ Chế Cổng Đóng Băng (`IceGate` — Intro tại Level 11)**:
   - Một số cổng thoát có `iceCount > 0` (`ExitGateView.cs`, `CustomLevelData.cs`), bị bọc lớp băng kèm đếm ngược và chặn toàn bộ khối đi qua cho đến khi phá hết băng.
   - Ở **Level 11**, game hiển thị màn hình giới thiệu cơ chế **Ice Gate** (`IceBlocksIntroController`).
   - Mỗi lần có một khối thoát thành công qua một cổng khác, toàn bộ khối băng & cổng băng đang hoạt động sẽ đồng loạt giảm `-1` băng (`LevelManager.DecrementAllFrozenIce`), kèm VFX mảnh băng (`GateIceShatterVfxRunner`) và âm thanh `icecrak`.

6. **Độ Khó Màn Chơi & Cảnh Báo Sắp Hết Giờ (`DifficultyWarning` & `LowTimeWarning`)**:
   - Các màn chơi được phân loại độ khó `Easy`, `Hard` (**Level 5, 12, 15**) và `SuperHard` (**Level 10, 20**). Khi bắt đầu màn `Hard` / `SuperHard`, `DifficultyWarningController` tự chạy banner cảnh báo + âm thanh `warning`.
   - Khi đồng hồ còn **`<= 15s`** (`LowTimeWarningSeconds = 15`), màn hình bật viền cảnh báo đỏ nhấp nháy ở các cạnh và phát lặp âm thanh `clock_tick` cho tới khi hết giờ, qua màn hoặc đóng băng thời gian.

---

## ⚡ Hệ Thống 3 Booster Hoàn Chỉnh (Mở Khóa Level 8 / 13 / 16)

Giữ nguyên toàn bộ hình dáng icon & khung nút booster gốc (`BG booster.png`, `booster1.png`, `booster2.png`, `booster3.png`), đồng thời nâng cấp badge hiển thị số lượt (`booster_count_badge.png`, `booster_count_badge_empty.png`).

| Booster | Mở Khóa | Lượt Mặc Định | Controller | Cơ Chế & Hiệu Ứng |
|---|---|---|---|---|
| **1. Freeze (Đóng Băng)** | **Level 8** | `x3` | `FreezeBoosterEffectController` | Ở Level 8 lần đầu bật tutorial spotlight nút `Booster_Freeze` + bàn tay chỉ dẫn (`UI_hand`). Khi dùng: icon `booster1` bay lên đập vào đồng hồ `Banner_Time`, đóng băng thời gian **`15s`**, phủ viền băng sương toàn màn hình & tuyết rơi xung quanh viền màn hình. |
| **2. Magnet (Nam Châm)** | **Level 13** | `x2` *(3 ở tutorial)* | `MagnetBoosterController` | Ở Level 13 lần đầu bật tutorial spotlight nút `Booster_Magnet` + bàn tay chỉ dẫn. Chế độ ngắm làm tối vùng không hợp lệ (`MagnetBoardDimOverlay`, **vùng tối không thể ấn**). Chạm **khối băng** hoặc **cổng đóng băng** (`FindFrozenGateAtWorldPos`) sẽ giáng xuống trừ ngay **`-1` băng**; nếu chạm khối thường, chạm tiếp khối hợp lệ cùng dạng/màu/số để **nhảy đập merge (`JumpAndSlamMerge`)**, hoặc chạm thẳng **cổng hợp lệ** để **nhảy thoát cổng (`JumpToGate`)**. |
| **3. Magic Wand (Đũa Thần)** | **Level 16** | `x1` *(3 ở tutorial)* | `WandBoosterController` | Ở Level 16 lần đầu bật tutorial spotlight nút `Booster_Wand` + bàn tay chỉ dẫn. Khi chọn 1 khối block bất kỳ (vùng ngoài và khối đá làm tối không thể ấn), đũa phép `booster3` bay lên giữa bàn cờ tung sóng năng lượng + mưa sao và làm **tất cả khối cùng màu đó — bất kể hình dạng, giá trị số hay đang đóng băng — tự động bay thoát vào cổng cùng màu**. |

---

## 🗺️ Hệ Thống 20 Màn Chơi (`Level 1` – `Level 20`), `LoadingScene`, `HomeScene` & `FreshStart`

### 1. Màn hình Khởi Động, Chuyển Cảnh, Home & Scene Reset
- **`FreshStart.unity` (`FreshGameLauncher.cs`)**: Scene reset toàn bộ game về trạng thái mới hoàn toàn (`Index 0` trong `EditorBuildSettings`, hiện đang đặt **`enabled: 0`** để các bản build WebGL/Android mở thẳng `LoadingScene` và giữ nguyên tiến trình chơi của người test). Khi mở chạy trực tiếp, script tự xóa các key tiến trình & intro/tutorial (`BMP_CurrentLevel`, `BMP_JustWonLevel`, `BMP_TotalCoins`, `BMP_Lives`, `BMP_FbRewardClaimed`, `BMP_NoAdsPurchased`, `BMP_BoosterFreeze/Magnet/Wand`, `BMP_Freeze/Magnet/WandTutorialSeen`, `BMP_IceBlocksIntroSeen`, `BMP_IceGateIntroSeen`, `BlockMerge_BestScore`) rồi nạp sang **`LoadingScene`** (có thể đổi `_startSceneName` sang `HomeScene` hoặc `Level1` trong Inspector; tùy chọn `_resetAudioAndVibrationSettings` để đặt lại `BMP_SoundEnabled`, `BMP_MusicEnabled`, `BMP_MasterVolume`, `BMP_AudioMuted`, `BMP_VibrationEnabled`).
  - *Lưu ý khi kiểm thử trên Unity Editor*: Hãy mở [FreshStart.unity](file:///D:/BlockMergePuzzle/Assets/Scenes/FreshStart.unity) rồi bấm **Play (▶)** khi muốn xóa sạch `PlayerPrefs` chơi lại từ đầu.
- **`LoadingScene.unity` (`StartupLoadingUI.cs`)**: Màn hình splash/loading vũ trụ với vòng xoáy năng lượng, logo *Merge Block Out - GAME BY HUY*, thanh tiến trình lục giác và chuyển mượt sang `HomeScene`.
- **`LevelLoadingTransition.cs` + `LoadingIrisCurtain.shader`**: Hệ thống chuyển cảnh `DontDestroyOnLoad` dạng màn trập iris tỏa ra → giữ nạp → thu vào giữa `HomeScene` và các màn chơi.
- **`HomeScene.unity` (`HomeUI.cs`)**: Thang tiến trình 20 màn chơi, hiển thị Tim (`5/5`), Xu (`356` mặc định), nút Play vào thẳng level hiện tại, nhận thưởng Facebook (`+20` xu), **Shop Tab** (`ShopUI`: Drop Pass, Remove Ads, Cooler Remove Ads, Starter Brick, các gói Coin), **Add More Lives Popup** (`AddLivesUI`: hồi đầy tim bằng xu, xem quảng cáo nhận tim miễn phí, Starter Brick), **Collection / Levels**, **Remove Ads Popup**, và **Settings Panel nâng cấp** (`SettingUI`: thanh trượt Master Volume + nút `+/-`, Mute, Sound, Music, Vibration).

### 2. Tổng Quan 20 Level (`Assets/Resources/Levels/level_1.json` – `level_20.json`)

| Level | Lưới | Cổng (Cổng Băng) | Khối (Khối Băng) | Thời Gian | Độ Khó | Ghi Chú / Mốc Tính Năng |
|---|---|---|---|---|---|---|
| **Level 1** | `5×3` | 1 (`0`) | 2 (`0`) | `300s` | `Easy` | Tutorial `TutorialHandGuide` 2 pha (`Merge` → `ExitGate`) |
| **Level 2** | `6×6` | 2 (`0`) | 5 (`0`) | `300s` | `Easy` | Bản đồ chữ thập bất đối xứng |
| **Level 3** | `5×7` | 2 (`0`) | 8 (`0`) | `240s` | `Easy` | Bản đồ phân nhánh 3 hướng |
| **Level 4** | `8×11` | 2 (`0`) | 17 (`0`) | `180s` | `Easy` | Bản đồ đa hình (`2x1`, `1x2`, `L`, `2x2`) |
| **Level 5** | `7×8` | 4 (`0`) | 10 (`0`) | `105s` | `Hard` | Cảnh báo **Hard Level**, có khối chữ thập `Cross_3x3` |
| **Level 6** | `10×12` | 4 (`0`) | 13 (`5`) | `120s` | `Easy` | **Intro Khối Đóng Băng (`IceBlocks`)** |
| **Level 7** | `10×12` | 3 (`0`) | 11 (`2`) | `120s` | `Easy` | Kết hợp 3 cổng và 2 khối băng |
| **Level 8** | `8×9` | 5 (`0`) | 15 (`2`) | `100s` | `Easy` | **Mở khóa Booster #1 (Freeze)** + Tutorial + 2 lỗ chướng ngại |
| **Level 9** | `8×11` | 5 (`0`) | 12 (`1`) | `120s` | `Easy` | 5 cổng xung quanh kết hợp 1 khối băng |
| **Level 10** | `8×11` | 7 (`0`) | 16 (`1`) | `150s` | `SuperHard` | Cảnh báo **Super Hard Level**, 7 cổng + 1 khối băng (`iceCount=9`) |
| **Level 11** | `4×5` | 3 (`2`) | 7 (`0`) | `120s` | `Easy` | **Intro Cổng Đóng Băng (`IceGate`)** |
| **Level 12** | `8×10` | 4 (`3`) | 12 (`0`) | `115s` | `Hard` | Cảnh báo **Hard Level**, 3 cổng đóng băng |
| **Level 13** | `10×12` | 2 (`1`) | 4 (`0`) | `120s` | `Easy` | **Mở khóa Booster #2 (Magnet)** + Tutorial + 1 cổng băng |
| **Level 14** | `10×12` | 4 (`0`) | 18 (`0`) | `120s` | `Easy` | Mật độ 18 khối đa hình dạng |
| **Level 15** | `10×11` | 4 (`0`) | 15 (`2`) | `125s` | `Hard` | Cảnh báo **Hard Level**, 2 khối băng |
| **Level 16** | `10×12` | 4 (`0`) | 12 (`0`) | `100s` | `Easy` | **Mở khóa Booster #3 (Magic Wand)** + Tutorial |
| **Level 17** | `10×12` | 5 (`0`) | 19 (`1`) | `120s` | `Easy` | 19 khối đa hình + 1 khối băng |
| **Level 18** | `10×12` | 5 (`4`) | 18 (`0`) | `130s` | `Easy` | 4/5 cổng thoát bị đóng băng |
| **Level 19** | `10×12` | 2 (`1`) | 17 (`0`) | `130s` | `Easy` | 2 cổng (1 cổng băng), 17 khối |
| **Level 20** | `9×11` | 4 (`0`) | 26 (`0`) | `170s` | `SuperHard` | Bản đồ cây thông, cảnh báo **Super Hard Level** |

---

## 📱 Giao Diện, Âm Thanh FMOD & Công Cụ Hỗ Trợ

- **Win / Lose / TimeOut / Revive & Replay Confirm (`GameUI.cs`)**:
  - Đồng bộ sprite Figma (`WinUI`, `LoseUI`, `RemoveAdsUI`, `ReplayUI`): ruy-băng `WELL DONE`, 3 ngôi sao vàng, xu bay động (`PlayCoinReward`), màn hình `TimeOutPanel` thêm thời gian / hồi sinh tim, và popup xác nhận mất 1 tim khi **Replay** hoặc **Về Home** giữa màn (`OpenLifeConfirmPanel`).
- **Pause / Settings Panel (`SettingUI` / `PausePanel`)**:
  - Giao diện Settings nâng cấp với nút **Home**, thanh trượt **Master Volume** (`+`/`-`), công tắc **Mute**, **Sound**, **Music**, **Vibration** lưu qua `PlayerPrefs`.
- **Hệ Thống Âm Thanh FMOD Studio + Unity Fallback (`SoundManager.cs`, `FMODProject/`, `Assets/Plugins/FMOD/`)**:
  - Tích hợp **FMOD Studio** (`Assets/Plugins/FMOD`) với project `FMODProject/FMODProject.fspro` và bank `Master.bank` / `Master.strings.bank`.
  - Nhạc nền: `event:/music/BGM_Planet` (`StartBackgroundMusic` / `StopBackgroundMusic`).
  - Các event SFX FMOD: `block_move`, `merge_block` (combo 4 bậc trong `1.5s`), `block_vanish`, `icecrak`, `clock_tick` (hỗ trợ loop cảnh báo `<= 15s`), `collect_coin`, `coin_single`, `coin_reward_burst`, `click`, `victory`, `warning` — tự động fallback sang Unity Audio / procedural SFX (`FreezeTimeTone`, `MagnetPullTone`, `WandCastTone`, `HeartBreakTone`, `ReviveTone`, v.v.) nếu chưa nạp event/bank.
- **Playtest Telemetry & Google Sheets Dashboard (`PlaytestTelemetryManager.cs`, `TelemetryConfig.json`, `Tools/GoogleSheetsTelemetry.gs`)**:
  - Tự động ghi nhận sự kiện playtest (`level_start`, `level_win`, `level_lose`, `level_quit`, `revive`, `ad_reward`, `ad_inter`, `booster_in`, `booster_out`, `currency`, `hard_currency`) kèm `app_version`, lưu hàng đợi offline `.jsonl` và gửi batch qua `UnityWebRequest` lên Google Apps Script để tổng hợp tab `RawEvents` & `Detail Metrics by Level`.
- **Hiệu Năng Mobile & Rung Phản Hồi Android (`MobilePerformanceAndHaptics.cs`, `LevelManager.cs`, `PlayerPieceController.cs`)**:
  - `MobilePerformanceBootstrap` tự cấu hình FPS mục tiêu theo tần số quét thiết bị (`60/90/120fps`), bật multi-touch và tối ưu đồ họa mobile; `LevelManager` dùng buffer cố định zero-allocation khi kiểm tra lưới; `HapticFeedback` gọi Android `Vibrator` / `VibrationEffect` native (Light/Medium/Heavy/ErrorBump) đồng bộ theo cài đặt âm thanh/mute.
- **WebGL Template Mobile & FMOD StreamingAssets (`Assets/WebGLTemplates/MergeBlockOut/index.html`, `Assets/StreamingAssets/`)**:
  - Template WebGL `PROJECT:MergeBlockOut` tối ưu màn hình cảm ứng di động (`touch-action: none`, fullscreen canvas, progress overlay riêng) cùng `Master.bank` / `Master.strings.bank` đặt sẵn trong `Assets/StreamingAssets/` cho build WebGL & Android.
- **Level Editor & Web Tool (`LevelEditorWindow.cs`, `CustomLevelSceneBaker.cs`, `Tools/LevelEditor.html`)**:
  - Cho phép xếp bàn cờ trực quan trong Unity Editor hoặc import JSON từ `Tools/LevelEditor.html` (đã hỗ trợ cấu hình **Ice Gate** qua `setGateIce`), tự render bàn cờ (`ProceduralBoardRenderer.cs`), bake thành `.unity` + `_Board.prefab` và Play Test ngay mà không ghi đè tiến trình người chơi (`EditorPrefs`).
- **Trailer Studio (`TrailerStudioWindow.cs`, `TrailerHotkeysRuntime.cs`, `com.unity.recorder 5.1.8`)**:
  - Công cụ quay clip trailer sạch `1080×1920 @ 60fps` MP4 không dính UI debug, có 8 shot presets (`01_Intro_Loading` → `08_Win_And_TimeOut`) và phím tắt `F1`–`F10`, `Shift+S/G/T/V` trong Play Mode.

---

## 📁 Cấu Trúc Thư Mục Quan Trọng

```text
D:\BlockMergePuzzle\
├── Assets\
│   ├── Plugins\FMOD\                                      # SDK & thư viện đa nền tảng FMOD for Unity
│   ├── Prefabs\Levels\
│   │   └── Level1_Board.prefab .. Level20_Board.prefab  # Prefab bàn cờ 20 level
│   ├── Resources\
│   │   ├── Levels\level_1.json .. level_20.json           # Dữ liệu JSON 20 level
│   │   ├── Shaders\
│   │   │   ├── LoadingIrisCurtain.shader                  # Shader chuyển cảnh iris
│   │   │   └── SpritePortalDissolve.shader                # Shader tan biến khi thoát cổng
│   │   ├── Sound\                                         # block_move, merge_block, block_vanish, icecrak, clock_tick, coin_*, bgm_planet, button_click, win_jingle
│   │   ├── Sprites\                                       # AddLivesUI, Blocks, BoosterUI, CustomMaps, HomeUI, LoadingUI, LoseUI, RemoveAdsUI, ReplayUI, SettingUI, ShopUI, WinUI & asset runtime
│   │   └── TelemetryConfig.json                           # Cấu hình webhook Google Apps Script & batching telemetry
│   ├── Scenes\
│   │   ├── FreshStart.unity                               # Scene reset toàn bộ game về mới (Index 0, disabled khi build)
│   │   ├── LoadingScene.unity                             # Màn hình splash/loading khởi động (Index 1)
│   │   ├── HomeScene.unity                                # Màn hình Home / Shop / Collection (Index 2)
│   │   ├── MainScene.unity                                # Scene mặc định dự phòng (Index 3)
│   │   └── Level1.unity .. Level20.unity                  # 20 scene màn chơi
│   ├── Screenshots\                                       # Ảnh kiểm chứng UI, chuyển cảnh & các level
│   ├── Scripts\
│   │   ├── Analytics\PlaytestTelemetryManager.cs          # Thu thập & đồng bộ event playtest lên Google Sheets
│   │   ├── Audio\SoundManager.cs                          # FMOD Studio + Audio 2D + combo + procedural SFX
│   │   ├── Core\
│   │   │   ├── CustomLevelData.cs                         # Schema JSON level, gate (kèm iceCount), piece, moveAxis, isStone
│   │   │   ├── CustomLevelRepository.cs                   # Nạp/lưu JSON & PlayTest backup
│   │   │   ├── FreshGameLauncher.cs                       # Reset toàn bộ tiến trình & mở LoadingScene
│   │   │   ├── GameBootstrapper.cs                        # Tự khởi tạo hệ thống (guard HomeScene, FreshStart & LoadingScene)
│   │   │   ├── GameConfig.cs                              # Enum màu, hình khối, gate side, tên TV
│   │   │   └── LevelManager.cs                            # Grid 1..20, merge, escape, băng khối/cổng, Magnet/Wand jump, zero-alloc buffers
│   │   ├── Debug\TrailerHotkeysRuntime.cs                 # Phím tắt Play Mode quay trailer (Editor-only)
│   │   ├── Editor\
│   │   │   ├── CustomLevelSceneBaker.cs                   # Bake CustomLevelData ra Scene & Prefab
│   │   │   ├── LevelEditorWindow.cs                       # Cửa sổ Level Editor & Importer trong Unity
│   │   │   ├── SceneSetupHelper.cs                        # Menu nâng cấp UI/Scene, preview & AutoMcpStarter
│   │   │   └── TrailerStudioWindow.cs                     # Cửa sổ quay MP4 trailer 1080x1920 @ 60fps
│   │   ├── Gameplay\
│   │   │   ├── ExitGateView.cs                            # Cổng Tech Hologram, khóa ô cổng & lớp băng IceGate
│   │   │   ├── PlayerPieceController.cs                   # Kéo thả đa hướng, bàn phím & điều phối tap Magnet/Wand
│   │   │   └── PuzzlePiece.cs                             # Khối đa hình, băng IceCount, đá IsStone, Jump Merge/Gate
│   │   ├── UI\
│   │   │   ├── DifficultyWarningController.cs             # Banner cảnh báo màn Hard / Super Hard
│   │   │   ├── FreezeBoosterEffectController.cs           # Tutorial & VFX Booster 1 (Freeze 15s)
│   │   │   ├── GameUI.cs                                  # Header, Timer, LowTime, BoosterBar, Pause/Settings, ReplayConfirm, Victory/TimeOut
│   │   │   ├── HomeUI.cs                                  # Màn hình Home, Shop, AddLives, Collection, Settings, Remove Ads
│   │   │   ├── IceBlocksIntroController.cs                # Màn hình intro Khối Đóng Băng (Lv6) & Cổng Đóng Băng (Lv11)
│   │   │   ├── LevelLoadingTransition.cs                  # Chuyển cảnh DontDestroyOnLoad kiểu iris
│   │   │   ├── MagnetBoosterController.cs                 # Tutorial, Spotlight vùng tối & VFX Booster 2 (Magnet)
│   │   │   ├── StartupLoadingUI.cs                        # Giao diện & hiệu ứng màn hình LoadingScene
│   │   │   ├── TutorialHandGuide.cs                       # Tay & banner hướng dẫn Level 1
│   │   │   └── WandBoosterController.cs                   # Tutorial, Spotlight & VFX Booster 3 (Magic Wand)
│   │   └── Utils\
│   │       ├── GemSpriteManager.cs                        # Nạp sprite từ Resources / AssetDatabase / disk
│   │       ├── MobilePerformanceAndHaptics.cs             # FPS mục tiêu 60/90/120Hz & Android native Vibrator haptics
│   │       ├── ProceduralBoardRenderer.cs                 # Vẽ bàn cờ & viền tường procedural cho Level Editor
│   │       └── SpriteGenerator.cs                         # Tạo sprite procedural cho UI, băng, tuyết & VFX
│   ├── Sound\                                             # Clip âm thanh gốc dự phòng
│   ├── Sprites\                                           # Asset gốc (Background, Home scene, Main Scene, shop scene, Win&Lose scene)
│   ├── StreamingAssets\                                   # Master.bank & Master.strings.bank cho bản build WebGL/Android
│   └── WebGLTemplates\MergeBlockOut\index.html            # Template WebGL fullscreen & hỗ trợ cảm ứng mobile
├── FMODProject\                                           # Project FMOD Studio (FMODProject.fspro, Assets, Build, Metadata)
├── Packages\manifest.json                                 # Unity MCP, Recorder 5.1.8, uGUI, 2D Sprite, UnityWebRequest, AndroidJNI
├── ProjectSettings\EditorBuildSettings.asset              # 24 scenes (0..23): FreshStart (disabled), LoadingScene, HomeScene, MainScene, Level 1..20
├── Tools\
│   ├── GoogleSheetsTelemetry.gs                           # Google Apps Script nhận event & dựng dashboard Detail Metrics by Level
│   └── LevelEditor.html                                   # Web tool thiết kế JSON màn chơi (có Ice Gate)
├── PROJECT_HANDOVER.md                                    # Báo cáo bàn giao kỹ thuật chi tiết
└── README.md                                              # Tài liệu tổng quan dự án
```
