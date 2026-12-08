# Hero's Adventure

## 📖 Giới thiệu (Introduction)
**Hero's Adventure** là tựa game nhập vai chiến thuật theo lượt (**2D Tactical Match-3 RPG**) được phát triển trên **Unity (`2022.3.62f3`, độ phân giải dọc `1080×1920`)**. Người chơi vào vai chiến binh *Vanguard Knight* lên đường theo Sắc lệnh Hoàng gia qua **4 Chương / 20 Ải Chiến Dịch** để đánh bại **4 Boss lớn** có cơ chế thao túng bàn cờ riêng biệt và lật đổ *Demon King* tại Hắc Thành, thông qua cơ chế **bàn cờ dùng chung 8×8 (Shared-Board Swap & Cascade)** kết hợp kỹ năng chủ động bằng Mana, nâng cấp Thiên phú, 4 Bộ Trang bị và Gacha Rương.

---

## 🎮 Các tính năng nổi bật (Key Features)

- **Chiến dịch 4 Chương / 20 Ải liền mạch (Vertical Scrolling Story Map)**:
  - Bản đồ chiến dịch cuộn dọc liền mạch nối 4 vùng đất với mây chuyển cảnh mở khóa từng Chương và 4 nền chiến đấu pixel-art riêng:
    1. **Chương 1 — Frontier Forest (L01–L05):** *Slime, Skeleton, Orc* → **Boss 1: Ancient Golem** (*Boulder Smash 3×3*).
    2. **Chương 2 — Ancient Desert (L06–L10):** *Desert Slime, Mummy, Sand Gorgon* → **Boss 2: Desert Overlord** (*Curse Lock* khóa xích ô ngọc).
    3. **Chương 3 — Volcanic Peak (L11–L15):** *Hell Hound, Fire Skull, Hell Beast* → **Boss 3: Crimson Dragon** (*Inferno Cross* đốt cháy 4 ô ngọc chữ thập có bộ đếm nổ + thưởng phản công nếu phá kịp).
    4. **Chương 4 — Dark Citadel (L16–L20):** *Citadel Wraith, Shadow Gorgon, Abyssal Nightmare* → **Final Boss: Demon King** (*Soul Dominion* nguyền 4 ô + *Purify* giải nguyền hồi MP/phá khiên + *Soul Siphon* hút máu cuối lượt + **Phase 2 ≤50% HP**).
  - Đánh giá **1–3 Sao** theo mốc HP còn lại (thống nhất `35% / 60%` cho các màn Boss), thưởng vượt ải lần đầu, thưởng cày lại và bù Kim Cương khi nâng số Sao.
- **Endless Mode (Sinh Tồn Vô Tận)**: Độ khó tăng tiến theo từng chỉ số mỗi Round, kèm cơ chế xuyên khiên (*Armor Sunder*) từ Round 11 trở đi và mốc thưởng Kim Cương định kỳ.
- **Hệ thống Cốt truyện & Hướng dẫn nhập môn (Story & Onboarding)**:
  - **Prologue (`THE KING'S DECREE`)** tự phát khi bắt đầu hành trình mới, **thoại đối đầu có chân dung Hero/Boss** trước 4 trận Boss (`L05`, `L10`, `L15`, `L20`), và **Epilogue (`DAWN OVER THE REALM`)** kèm bảng tổng kết hành trình sau khi hạ Boss 20.
  - Nút **`STORY`** trên bản đồ cho phép xem lại toàn bộ phân đoạn đã mở khóa; tất cả đều hỗ trợ chữ chạy typewriter, chạm tua nhanh và nút **`SKIP`**.
  - **Tutorial tương tác 3 bước ở Ải 1** (không khóa bàn cờ, có nút `SKIP`): hoán đổi 2 viên ngọc kề nhau → chọn mục tiêu tấn công → xả Mana Skill `ULT`/`AOE`.
- **Nhịp độ chiến đấu linh hoạt (`1x / 2x / 4x`)**: Chuyển nhanh tốc độ trận đấu ngay trên HUD (tự lưu lựa chọn qua `PlayerPrefs` và tự trả `Time.timeScale = 1f` khi thoát trận), cùng sự kiện ngẫu nhiên giữa các Wave (*Healing Spring, Ancient Shrine, Treasure Chest*).
- **Hệ thống Tiến trình & Meta UI hiện đại (5 Tab Menu)**:
  - **Shop 2 Rương hiện đại:** `IRON CHEST` (Vàng, `x1`/`x5 -10%`) và `DRAGON CHEST` (Kim Cương, `x1`/`x5 -10%`, thanh tiến độ **S-Tier Pity 10**), nút **`? RATES`** xem bảng tỷ lệ, hàng **Supplies** 3 gói tài nguyên, cặp sprite rương pixel-art `256×256` mới và chuỗi hoạt ảnh rung tích lực → nổ flash + tia sáng sao → lật từng món + `ROLL AGAIN` + Skip.
  - **Equipment (24 món / 4 Bộ Set / Túi 24 ô rời):** Cường hóa (`Lv.1 → Lv.5` theo trần Chương), Ghép bậc (Fuse), Khóa đồ, Set Bonus `2/4/6` món và **Quick Clean** dọn túi nhanh bảo vệ đồ đang mặc, đồ đã cường hóa và đồ S-Tier.
  - **Talent (3 nhánh)** & **Rewards (14 mốc thành tựu Sao chiến dịch 3–60 & Endless 3–22)**.

---

## ⚔️ Cơ chế Chiến đấu & Giải đố (Combat & Match-3 Mechanics)

### 1. Bàn cờ Dùng Chung 8×8, Nổ Đặc Biệt & Cascade
- **Hoán đổi 4 hướng (`1 AP / lượt`)**: Kéo hoặc chạm 2 viên ngọc liền kề để ghép thành hàng/cột từ **3 viên cùng loại trở lên**. Người chơi và AI quái vật dùng chung một bàn cờ nên có thể chủ động phá nước đi hoặc tranh ngọc Mana của địch.
- **Nổ Hàng / Cột (Match-4)** và **Nổ Chữ Thập — Cross Blast (Match-5+ / Hình L, T, +)**: Quét nổ lan các ô trên hàng/cột đi qua tâm.
- **Hệ số Combo & Cascade**: Nhiều cụm trong cùng lượt cộng thêm hiệu lực combo; các nhịp rơi nối tiếp (*Cascade*) giảm dần biên độ **`100% → 65% → 45% → 30%`** để giữ cân bằng chiến thuật.

### 2. Hệ thống 6 Loại Ngọc trên Bàn Cờ (`GemType`)
| Loại ngọc | Vai trò chính | Cơ chế chiến thuật |
| :--- | :--- | :--- |
| 🗡️ **Damage** | Gây sát thương vật lý | Ghép **≥ 2 cụm Damage** hoặc **Match-4+** kích hoạt **Overkill Cleave** truyền sát thương dư sang quái kế tiếp |
| 💖 **Health** | Hồi máu theo công thức phẳng + `% MaxHP` | Duy trì máu thực tế để giữ mốc **2–3 Sao** cuối màn |
| 🛡️ **Shield** | Tạo Khiên **Pure Barrier 1:1** | Hấp thụ sát thương trước khi trừ HP (trần `50% MaxHP`, tự hao hụt nhẹ đầu lượt); phá khiên địch gây sát thương phụ + làm suy yếu (*Weaken*) |
| 🔮 **Mana** | Tích năng lượng cho Hero & Boss (`0–100 MP`) | Đầy `100 MP` cho phép Hero tung **ULT (Đơn mục tiêu + Khiên)** hoặc **AOE (Toàn sân + Khiên)**, hỗ trợ bật/tắt **Auto-Cast** |
| 🎯 **Crit Rate** | Tăng Tỉ lệ Bạo kích & kèm thưởng Crit Damage | Có trần cộng thêm theo lượt; phần vượt trần tự động chuyển hóa thành sát thương phụ |
| 💨 **Dodge** | Tăng Tỉ lệ Né tránh | Có trần cộng thêm theo lượt; phần vượt trần chuyển hóa thành Khiên bảo vệ |

### 3. Cơ chế 4 Boss Chiến Dịch (`BossSkillArchetype`)
| Boss | Ải | Kỹ năng & Hazard đặc trưng | Cách khắc chế |
| :--- | :---: | :--- | :--- |
| **Ancient Golem** | L05 | **Boulder Smash 3×3:** đập vỡ cụm `3×3` ngọc + tự dựng Khiên | Giữ Shield chống dồn sát thương và xả ULT phá giáp |
| **Desert Overlord** | L10 | **Curse Lock:** tung cột phép từ xa & khóa xích các viên ngọc trên bàn cờ | Ghép ngọc liền kề ô bị khóa để đập vỡ xích |
| **Crimson Dragon** | L15 | **Inferno Cross:** phun cầu lửa tầm xa đốt cháy 4 ô ngọc chữ thập (nổ sau 2 lượt) | Phá sạch ngọc cháy trước khi về `0` để dập nổ và nhận phản thưởng |
| **Demon King** | L20 | **Soul Dominion + Phase 2 (`≤50% HP`):** nguyền 4 ô ngọc hút máu/hồi giáp cuối lượt (*Soul Siphon*) và cường hóa Phase 2 | Phá ngọc nguyền để kích hoạt **Purify** (+MP & phá khiên/sát thương phản hồn) |

---

## 📈 Hệ thống Tiến trình & Trang bị (Meta-Progression)

- **Anh hùng (`Player Level`)**: Tự động lên cấp qua EXP từ 20 ải chiến dịch (đạt tự nhiên `Lv.4 / Lv.8 / Lv.12 / Lv.16` qua 4 Boss) và tự trang bị kiếm khởi đầu *Iron Sword* trên save mới.
- **Thiên phú (`Talent` — nâng bằng Vàng, tối đa Lv.10/nhánh)**:
  1. *Attack Mastery*: `+1.5 DMG` & `+0.5% Crit Rate` / cấp.
  2. *Vitality & Guard*: `+14 MaxHP` & `+2 Shield` / cấp.
  3. *Gem Mastery*: `+5%` hiệu lực ngọc *Damage / Health / Shield* / cấp.
- **4 Bộ Trang bị (`24` món chia 6 ô: *Weapon, Armor, Helmet, Boots, Ring, Amulet*)**:
  - **Iron Knight (Common)** → **Frost Vanguard (Rare)** → **Royal Paladin (Epic)** → **Crimson Dragon (S-Tier Legendary, độc quyền Rương Kim Cương)**.
  - Mỗi bộ kích hoạt **Set Bonus** ở mốc `2 / 4 / 6` món; hỗ trợ **Quick Clean** lọc nhanh đồ thừa trong túi `24` ô.

---

## 🛠️ Kiến trúc Kỹ thuật & Công cụ Kiểm thử (Architecture & Tooling)

### Cấu trúc Thư mục Chính (`Assets/Scripts/`)
- `Character/`: `BaseCharacter`, `Player`, `Enemy`, `EnemySelectionManager` — chỉ số, Khiên 1:1, Buff/Debuff, Phase 2 Boss, hoạt ảnh tấn công/tầm xa và chọn mục tiêu.
- `GameGrid/`: `GameGrid`, `GridInput`, `Gem`, `GemSpawner`, `GemType` — thuật toán bàn cờ `8×8`, nổ đặc biệt, cascade và các Boss Hazard (*Lock / Burn / Soul Corrupt*).
- `Manager/`: `BattleManager`, `AudioManager`, `CombatVFXManager`, `GameSceneManager`, `NavigationManager`, `PoolingManager`, `ObserverManager`, `PausePopup`, `SettingsManager`, `IntroSceneManager` & `GameMode/` (`ChapterConfigSO`, `LevelConfig`, `LevelModeStrategy`, `EndlessModeStrategy`).
- `Progression/`: `MetaProgressionSystem`, `BalanceConfigSO`, `CombatSimulator` (mô phỏng Monte-Carlo tốc độ cao cân bằng toàn bộ 20 ải).
- `SaveLoad/`: `DataManager`, `SaveGameManager` — lưu tiến trình, túi đồ rời, Pity, cờ cốt truyện (`SeenStoryFlags`) và hỗ trợ reset sạch (`ResetAllProgress`).
- `Story/`: `StoryDatabase` — kịch bản Prologue, 4 Boss và Epilogue chuẩn ASCII an toàn cho font pixel `m5x7 SDF`.
- `UI/`: `GameplayUIManager`, `StoryMapScrollController`, `StoryDialogueOverlay`, `FirstBattleTutorialOverlay`, `DevTestMenuOverlay`, `CharacterWorldHUD`, `VictoryUI`, `DefeatUI` & `UI/Meta/` (`ShopTabController`, `EquipmentTabController`, `TalentTabController`, `RewardTabController`, `MetaUIHelper`).
- `Editor/`: `BalanceSimulatorWindow`, `CampaignContentGeneratorTool`, `EnemyAnimatorSetupTool`, `DevSaveResetTool`.

### Công cụ Dev & Kiểm thử nhanh (Editor & Development Build)
- **Dev Test Menu trong game (nút nổi `DEV` hoặc phím `F1`, chỉ bật ở Editor / Development Build):** hỗ trợ `INSTANT WIN`, `KILL WAVE`, `FULL MANA`, `FULL HP + SHD`, `GOD MODE`, đặt nhanh `1x/2x/4x`, bơm Gold/Diamond/EXP/S-Tier Set, nhảy thẳng tới bất kỳ ải `1..20` hoặc 4 Boss (`L05/L10/L15/L20`), và `RESET FULL SAVE` để test lại từ đầu.
- **Unity Editor Menus (`Tools > Hero Adventure`):**
  - `Balance Simulator`: chạy mô phỏng **Monte-Carlo** thống kê Win Rate, tỉ lệ 3 Sao, số lượt trung bình.
  - `Generate 4-Chapter Campaign Assets`: đồng bộ 20 `LevelConfig`, 4 `ChapterConfigSO` và 16 `CharacterInfoSO`.
  - `Build Downloaded Enemy Animators`: dựng Animator & retiming FPS cho các gói sprite quái/boss.
  - `Reset Save Data (Fresh Run)`: xóa trắng file save `.dat` cục bộ trước khi vào Play Mode.

### Công nghệ & Design Patterns
- **Engine**: Unity `2022.3.62f3` (C#, Built-in Render Pipeline 2D, uGUI `1080×1920`, TextMeshPro, UI Toolkit, DOTween).
- **Design Patterns**: Singleton, Observer (`EventID`), Object Pooling (`PoolingManager`), Strategy (`IGameModeStrategy`), Data-Driven ScriptableObjects.
