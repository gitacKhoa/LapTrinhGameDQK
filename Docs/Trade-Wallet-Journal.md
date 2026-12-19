# Ví, trao đổi NPC và Sổ của ông

Các tham chiếu dưới đây đã được nối trong project. Dùng danh sách này để thay dữ liệu, sửa giao diện hoặc lắp lại vào prefab mới. Không cần chạy lệnh sinh UI.

## Chạy thử

- Mở [Start_Base](../Assets/Scenes/Start_Base.unity), [Nha_kho](../Assets/Scenes/Nha_kho.unity) hoặc [Khu_ho_nuoc](../Assets/Scenes/Khu_ho_nuoc.unity). Nhấn **Play → Chơi mới**, nhập tên hoặc giữ **An / Vườn Mộc**, rồi nhấn **Bắt đầu**. Số dư ban đầu là 500, lấy từ cấu hình ví. Nếu đã có bản lưu, trò chơi hỏi trước khi ghi đè.
- **Chuột phải** lên NPC trong tầm để mở quầy. Chọn **Mua** hoặc **Bán** từ góc nhìn người chơi, chọn dòng hàng, đổi số lượng bằng **− / +** rồi nhấn nút xác nhận. Dùng mũi tên dưới danh sách để xem phần còn lại. Quầy không thu mua sẽ khóa tab Bán. Số dư, số lượng đang có và tổng tiền cập nhật ngay.
- **J** hoặc nút **Sổ của ông** mở sổ. **← / →** hoặc hai nút mũi tên lật trang. **Việc chưa xong** chuyển đến nhiệm vụ đầu tiên còn thiếu. Sổ nhớ trang đang đọc khi đóng/mở trong phiên. Dấu báo trên nút sổ cho biết tiến độ vừa thay đổi.
- **Esc** hoặc **×** đóng cửa sổ hiện hành. Không thể dùng công cụ, di chuyển, đổi ô hoặc thả đồ khi đang giao dịch / xem sổ. **E** mở túi như trước.
- Trên bản đồ chính, Bếp làng gần nhà đầu tiên, hai quầy còn lại ở phía đông. Ở nhà kho, hai quầy này ở phía dưới điểm xuất phát. NPC có thể đi quanh vị trí gốc.
- Khi không mở cửa sổ khác, **Esc** hoặc nút tạm dừng cạnh sổ mở menu. Chọn **Lưu trò chơi** để lưu tại chỗ, **Chơi tiếp** để đóng, hoặc **Lưu và về menu → Tiếp tục** để mở lại nông trại. Dừng Play Mode không thay thế thao tác lưu.

## Vào nhà, chế tạo và ngủ

- Đến gần rồi **nhấp chuột phải vào cửa** nhà đầu tiên ở [Start_Base](../Assets/Scenes/Start_Base.unity), cửa kho đỏ ở [Nha_kho](../Assets/Scenes/Nha_kho.unity) hoặc nhà mái đỏ ở [Khu_ho_nuoc](../Assets/Scenes/Khu_ho_nuoc.unity). [HomeEntrance](../Assets/Scripts/Home/HomeEntrance.cs) dùng vùng bấm trên cửa; nhà chính đặt sẵn tại [Starter_House](../Assets/Prefabs/Building/Starter_House.prefab). Không cần gán phím mới.
- [PlayerHome](../Assets/Scripts/Home/PlayerHome.cs) trên [Player](../Assets/Prefabs/Player.prefab) nạp thêm [HomeInterior](../Assets/Scenes/HomeInterior.unity) và tạm dừng bản đồ bên ngoài. Chạy Play từ bản đồ có Player, **không** mở riêng scene nội thất để chơi. Scene này dùng chung UI Panel và EventSystem với bản đồ. Giữ HomeInterior trong danh sách scene của [Build Settings](../ProjectSettings/EditorBuildSettings.asset).
- Bấm bàn hoặc **Chế tạo**. Dùng mũi tên để đổi công thức. Cột **Có / Cần** so sánh số lượng trong túi với số tiêu hao cho một lần. Công thức ban đầu: 2 gỗ → 1 ván gỗ, 3 lúa mì → 1 bánh mì, 2 dâu tây → 1 mứt.
- Muốn thêm công thức, chọn [CraftingBook](../Assets/Data/CraftingBook.asset) → **Recipes → +**. Điền **Ingredients** (một hay nhiều dòng) và **Output**. Mỗi dòng chọn **Item** từ [danh mục](../Assets/Resources/InventoryCatalog.asset), **Count** lớn hơn 0. Không cần sửa UI. [CraftingService](../Assets/Scripts/Crafting/CraftingService.cs) thử công thức trên bản sao túi trước khi cập nhật [InventoryModel](../Assets/Scripts/Inventory/InventoryModel.cs), nên không mất nguyên liệu khi thiếu chỗ.
- Bấm giường hoặc **Ngủ qua đêm → Đi ngủ** để sang 06:00 ngày kế tiếp và trở lại cửa. Cây trồng và tự lưu dùng đúng sự kiện đổi ngày của [TimeManager](../Assets/Scripts/Time/TimeManager.cs). **Esc** lùi một bước, ở trang chính sẽ ra ngoài mà không đổi ngày.
- Chỉnh trang nhà trong [HomeInterior.uxml](../Assets/UI/HomeInterior.uxml) và [HomeInterior.uss](../Assets/UI/HomeInterior.uss). [HomeView](../Assets/Scripts/UI/HomeView.cs) quản lý các trang, [CraftingView](../Assets/Scripts/UI/CraftingView.cs) cập nhật công thức, [PlayerMenus](../Assets/Scripts/UI/PlayerMenus.cs) chặn điều khiển ngoài trời. Kiểm tra qua **Tools → Living Farm → Validate Crafting**.

## Tầm tương tác và bản lưu

- [InteractionConfig](../Assets/Data/InteractionConfig.asset) chỉnh bán kính (mặc định 3 đơn vị thế giới), thời gian thao tác và sát thương rìu, cuốc chim, búa. Khoảng cách tính từ chân nhân vật đến **điểm chuột trên mặt phẳng bản đồ**, không làm tròn sang tâm ô. Khung xanh báo trong tầm, đỏ báo ngoài tầm; loại công cụ và trạng thái mục tiêu vẫn quyết định có thể thao tác hay không. Tầm với được kiểm tra lại tại khung hình tác động. [MovementConfig](../Assets/Data/MovementConfig.asset) chỉnh tốc độ và hệ số chạy nhanh.
- Mỗi scene có một bản lưu riêng trong `Application.persistentDataPath/Saves/<tên scene>.json`. **Tiếp tục** bị khóa nếu chưa có tệp. Trò chơi lưu lúc bắt đầu, khi lưu thủ công và mặc định khi sang ngày mới (đợi cất đồ trên con trỏ). **Tùy chọn → Áp dụng** lưu âm lượng, toàn màn hình (bản build) và tự lưu đầu ngày bằng PlayerPrefs.
- [GameSession](../Assets/Scripts/Save/GameSession.cs) khôi phục tên, vị trí, hướng nhìn, máu, thể lực, đồng hồ, ví, 36 ô đồ, ô đang chọn, nhiệm vụ, đất, cây trồng, cây/đá đã tác động và vật phẩm rơi. Không phát lại sự kiện kết thúc ngày, thu hoạch hoặc nhận thưởng. Vị trí đi lang thang của NPC không thuộc bản lưu.
- [GameSaveStore](../Assets/Scripts/Save/GameSaveStore.cs) ghi tệp tạm rồi thay tệp chính, giữ phiên bản trước ở đuôi `.bak`. Nếu kiểm tra toàn vẹn, phiên bản hoặc dữ liệu không đạt, trò chơi thử bản dự phòng trước khi thay đổi thế giới. Giữ ổn định ItemData.id, JournalQuest.saveId, tên và vị trí của cây/đá đã đặt khi chỉnh bản đồ. Thay đổi danh sách nhiệm vụ hoặc xóa tài nguyên đã lưu có thể làm bản cũ không còn tương thích.

## 1. Lắp Player trong Inspector

Mở [Player.prefab](../Assets/Prefabs/Player.prefab) bằng Prefab Mode. Tất cả component trong bảng ở **root Player**, không ở Visual hay TriggerZone. Với slot kiểu component, kéo tiêu đề component cùng tên trên Player vào slot.

| Component | Slot | Kéo / chọn |
|---|---|---|
| Player Wallet | Config | [WalletConfig](../Assets/Data/Trade/WalletConfig.asset) → Starting Balance |
| Player Journal | Definition | [GrandpaJournal](../Assets/Data/Journal/GrandpaJournal.asset) |
| Player Trade | Wallet · Inventory · Journal | Player Wallet · Player Inventory · Player Journal |
| UI Document | Panel Settings · Source Asset | [FarmPanel](../Assets/UI/FarmPanel.asset) · [FarmHUD](../Assets/UI/FarmHUD.uxml) |
| Player Menus | Document · Wallet · Trade · Journal | UI Document · Player Wallet · Player Trade · Player Journal |
| Player Menus | Inventory · Animations · Copy | Player Inventory · Player Animation Controller · [MenuText](../Assets/UI/MenuText.asset) |
| Player Menus | Journal Key | J (Unity Input System); nhãn phím tự cập nhật khi khởi tạo |
| Player Menus | Session | Game Session trên cùng Player |
| Player Movement | Config | [MovementConfig](../Assets/Data/MovementConfig.asset) |
| Player Interaction | Config · Selector Prefab | [InteractionConfig](../Assets/Data/InteractionConfig.asset) · [Target Selector](../Assets/Prefabs/UI/Target%20Selector.prefab) |
| Player Inventory | Document · Menus | Cùng UI Document · Player Menus |
| Player Inventory | Starting Items | Mỗi dòng: Item = asset gốc, Count = số ban đầu, In Backpack = đưa vào túi thay vì thanh nhanh |

Giữ Player Controller, Player Interaction, Player Tool Controller và Player Animation Controller. Hai action chuột của Player Controller vẫn trỏ vào [InputSystem_Actions](../Assets/Settings/InputSystem_Actions.inputactions). Mỗi scene chơi đơn cần đúng một **EventSystem** đang hoạt động với **Input System UI Input Module**. Các scene [Start_Base](../Assets/Scenes/Start_Base.unity), [Nha_kho](../Assets/Scenes/Nha_kho.unity) và [Khu_ho_nuoc](../Assets/Scenes/Khu_ho_nuoc.unity) đã có cấu hình này. Bản đồ hồ không có ba quầy như hai bản đồ kia.

## 2. Danh mục, shop và NPC

Chỉ có một [InventoryCatalog](../Assets/Resources/InventoryCatalog.asset) trong Resources. Kéo tham chiếu đến asset hiện có, không sao chép asset vào Resources.

- **Items**: [ItemData](../Assets/Data/Items/), bao gồm hạt và phân. **Crops**: [CropData](../Assets/Data/Crops/) trỏ đúng Seed Item và Harvest Item. **Tools**: cặp Item / Action cho từng công cụ. **Tree Drop**, **Rock Drop**: vật phẩm rơi mặc định.
- **Shops**: cả ba ShopDefinition bên dưới. Tạo thêm bằng **Create → Living Farm → Shop**, thêm shop mới vào mảng này. Shop ngoài danh mục không mở được.
- Trong shop: **Display Name**, **Greeting**, **Offers**. Mỗi dòng gồm **Item**, **Direction** (Buy = người chơi mua, Sell = người chơi bán), **Price Override**. Giá ghi đè bằng 0 dùng Buy Price / Sell Price trên ItemData. Đơn giá cuối phải dương. Ba món chế biến có giá mua riêng do giá mua gốc bằng 0.
- Trên mỗi root NPC, giữ Box Collider 2D, Rigidbody 2D, Sprite Renderer, Animator và NPC Wander. Ở **Npc Vendor** kéo **Wander** = NPC Wander, **Portrait** = Sprite Renderer của chính NPC. Gán **Shop** và **Target** theo bảng. Không dùng tên GameObject để nhận diện NPC.

| Prefab | Shop | Target | Hàng hóa |
|---|---|---|---|
| [npc_1](../Assets/Prefabs/npc_1.prefab) | [Shop_npc_1](../Assets/Data/Trade/Shop_npc_1.asset) | [Npc1](../Assets/Data/Journal/Npc1.asset) | Bán bánh mì, mứt, phô mai; thu mua 7 nông sản và gỗ |
| [npc_2](../Assets/Prefabs/npc_2.prefab) | [Shop_npc_2](../Assets/Data/Trade/Shop_npc_2.asset) | [Npc2](../Assets/Data/Journal/Npc2.asset) | Hạt lúa mì, cà rốt, khoai tây, cà chua, bắp |
| [npc_4](../Assets/Prefabs/npc_4.prefab) | [Shop_npc_4](../Assets/Data/Trade/Shop_npc_4.asset) | [Npc4](../Assets/Data/Journal/Npc4.asset) | Phân bón, ván gỗ, sợi cỏ, đá |

**Lịch NPC:** [NpcSchedule](../Assets/Scripts/NPC/NpcSchedule.cs) trên 6 prefab NPC ẩn dân làng lúc 20:00, đóng quầy đang mở và hiển thị lại lúc 06:00. [NPCWander](../Assets/Scripts/NPC/NPCWander.cs) tiếp tục cho NPC đi lại quanh tâm ban đầu. Vật nuôi không có lịch này.

**Phá bụi:** ở Start_Base, cầm bất kỳ công cụ nào, nhấp trái hoặc phải trong tầm và giữ nguyên công cụ đến lúc chạm bụi. Không thể phá bằng hạt, phân bón, vật phẩm khác hay tay không. [PlayerInteraction](../Assets/Scripts/Interaction/PlayerInteraction.cs) và [BushHandler](../Assets/Scripts/World/Bushes/BushHandler.cs) kiểm tra thao tác. [BushController](../Assets/Scripts/World/Bushes/BushController.cs) lưu trạng thái đã phá, không rơi hạt lần nữa khi tải lại.

| [Prefab](../Assets/Prefabs/Bush/) | [BushData](../Assets/Scripts/World/Bushes/BushData.cs) | Kết quả mặc định |
|---|---|---|
| Bush_1, Bush_2 | [Bush_Field](../Assets/Data/Bush/Bush_Field.asset) | 1 hạt lúa mì hoặc bắp |
| Bush_3, Bush_4 | [Bush_Rare](../Assets/Data/Bush/Bush_Rare.asset) | 1 hạt dâu tây hoặc bí ngô, không bán tại quầy |
| Bush_5, Bush_6 | [Bush_NoSeeds](../Assets/Data/Bush/Bush_NoSeeds.asset) | Không rơi hạt |

Chỉnh **Drop Chance** từ 0 đến 1 cho xác suất rơi hạt. Nếu rơi, chọn ngẫu nhiên một phần tử trong **Seeds**. Kiểm tra qua **Tools → Living Farm → Validate Bushes** và **Validate Trade**.

## 3. Chỉnh sổ và vùng khám phá

Trong [GrandpaJournal](../Assets/Data/Journal/GrandpaJournal.asset) chỉnh **Title**, **Letter Title**, **Letter** cho trang 1. Kéo các asset nhiệm vụ vào **Quests** theo thứ tự hiển thị (phần tử 0 là trang 2). Mọi nhiệm vụ theo dõi ngay từ đầu, không cần mở trang trước khi thực hiện.

Tạo qua **Create → Living Farm → Journal**. Mỗi nhiệm vụ có **Category** (nhãn), **Title**, **Description**, **Objective**, **Required Count** (số lần thành công). Lớp asset quyết định cách so khớp, không phải nhãn.

| Loại | Slot còn lại | Khi nào tăng |
|---|---|---|
| Interaction Quest | Target = cùng JournalTarget trên NPC | Mở đúng quầy, không bắt buộc mua |
| Farm Quest | Action = Till, Sow, Water, Fertilize hoặc Harvest; Item có thể bỏ trống | Chỉ sau thao tác thành công. Sow/Water lọc theo hạt, Fertilize theo phân, Harvest theo nông sản. Mỗi lần hái tính một lần, không tính theo sản lượng |
| Exploration Quest | Target = cùng JournalTarget trên Journal Area | Collider thân người chơi đi vào trigger |

Để thêm địa điểm, tạo **Journal → Target**, đặt một object trong scene với **Box Collider 2D → Is Trigger** và **Journal Area → Target**. Kéo đúng asset đó vào Exploration Quest. Không cần Rigidbody thứ hai vì Player đã có Rigidbody 2D.

Hai vùng **Journal Area - Village Market** cùng trỏ [Landmark](../Assets/Data/Journal/Landmark.asset): Start_Base có tâm (95, −2), kích thước 22 × 16; Nha_kho có tâm (−0,5; −3,5), kích thước 8 × 6. Chúng không chặn di chuyển hoặc cuốc đất. Di chuyển NPC xa vị trí cũ thì chỉnh vùng này theo.

## 4. Chỉnh UI bằng Unity UI Builder

Mở **Window → UI Toolkit → UI Builder**, chọn tài liệu trong [Assets/UI](../Assets/UI/). Không có Canvas hoặc danh sách nút được dựng bằng script. UI Document là reference Inspector; các phần tử con được tìm trong tài liệu theo thuộc tính **Name**, không phải GameObject riêng để kéo vào Inspector.

- [FarmHUD.uxml](../Assets/UI/FarmHUD.uxml) ghép HUD, túi, quầy và sổ. [FarmPanel](../Assets/UI/FarmPanel.asset) dùng Scale With Screen Size, Expand 1280 × 720. [Farm.uss](../Assets/UI/Farm.uss) dùng hình trong [Art/UI](../Assets/Art/UI/). [MenuText](../Assets/UI/MenuText.asset) chứa thông báo giao dịch và trạng thái sổ.
- [Session.uxml](../Assets/UI/Session.uxml) và [Session.uss](../Assets/UI/Session.uss) chứa menu chính, tạo nông trại, xác nhận ghi đè, tùy chọn và tạm dừng. Trong UI Builder, chuyển class **is-hidden** giữa các trang để xem trước. Nền là ảnh làng có sẵn, nhân vật là sprite đứng yên hướng xuống. [SessionView](../Assets/Scripts/UI/SessionView.cs) chỉ liên kết sự kiện và dữ liệu.
- Chỉnh [Trade.uxml](../Assets/UI/Trade.uxml) trực tiếp để xem quầy. Mỗi con của **offers** là một [Offer.uxml](../Assets/UI/Offer.uxml). Muốn đổi số dòng mỗi trang, kéo thêm hoặc bớt instance ở đây, giữ ít nhất một dòng và chỉnh chiều cao cho phù hợp. Không cần nhân bản theo số món trong từng shop.
- [Journal.uxml](../Assets/UI/Journal.uxml) là một quyển sổ dùng lại cho tất cả trang. Nội dung thay đổi từ asset sách, không cần tạo panel riêng cho mỗi nhiệm vụ.
- [Inventory.uxml](../Assets/UI/Inventory.uxml), [Slot.uxml](../Assets/UI/Slot.uxml) và [Inventory.uss](../Assets/UI/Inventory.uss): 36 ô được đặt sẵn. Thêm tạm class **inv-open** vào **inv-main** trong UI Builder để xem túi, gỡ trước khi lưu. Giữ nguyên Name của control và các ô **inv-slot-0** đến **inv-slot-35** khi chỉnh layout.
- Màu, vị trí, ảnh nền và nhãn tĩnh chỉnh trong UXML/USS. Không cần nối OnClick trong Inspector: các presenter đăng ký callback khi bật và gỡ khi tắt.

## 5. Luồng code và kiểm thử

- [NpcVendor](../Assets/Scripts/Trade/NpcVendor.cs) nhận IInteractable từ [PlayerInteraction](../Assets/Scripts/Interaction/PlayerInteraction.cs). [PlayerTrade](../Assets/Scripts/Trade/PlayerTrade.cs) mở phiên, tạm dừng NPC, phát tương tác và VendorChanged. [TradeService](../Assets/Scripts/Trade/TradeService.cs) dùng hai strategy mua/bán. Giao dịch kiểm tra lại giá, số lượng, số dư, con trỏ, sức chứa và quyền bán trước khi chuyển nguyên lô. Bán ưu tiên từ cuối túi để hạn chế xáo trộn thanh nhanh.
- [PlayerWallet](../Assets/Scripts/Trade/PlayerWallet.cs) là nguồn số dư duy nhất. Dùng CanAfford, TrySpend, TryCredit; không ghi lại WalletConfig. [InventoryModel](../Assets/Scripts/Inventory/InventoryModel.cs) và ví phát Changed khi số liệu đã nhất quán.
- [PlayerJournal](../Assets/Scripts/Journal/PlayerJournal.cs) nhận [JournalEvents](../Assets/Scripts/Journal/JournalEvents.cs) của từng người chơi. Các handler trong [Farming](../Assets/Scripts/Farming/) phát sự kiện tại thời điểm công cụ thực sự tác động. Mỗi asset nhiệm vụ chỉ chứa dữ liệu và phương thức Matches, không chứa tiến độ.
- [PlayerMenus](../Assets/Scripts/UI/PlayerMenus.cs) điều phối input và ba presenter trong [UI](../Assets/Scripts/UI/). Đóng menu không chuyển cú nhấp xuống thế giới trong cùng frame.
- Ngoài Play Mode, chạy **Tools → Living Farm → Validate Save** để kiểm tra giao diện, lưu/tải và phục hồi khi tệp hỏng trong thư mục tạm. Chạy thêm **Validate Trade**, **Validate Journal**, **Validate Inventory**, **Validate Farming** và **Validate Phase 0** để kiểm tra hồi quy.
- Kiểm tra tay: bán gỗ ở Bếp làng, mua hạt và phân, cuốc → gieo → tưới → bón. Mở sổ xem tiến độ. Trong Play Mode, dùng menu **Sang ngày mới (Play Mode)** trên Time Manager và tưới giữa các ngày để thử thu hoạch. Mở sổ trước lúc công cụ chạm đất để kiểm tra hành động bị hủy không tăng tiến độ.
