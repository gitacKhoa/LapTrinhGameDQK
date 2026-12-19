# Kỷ vật ở Hoa Mộc Thôn

## 1. Chạy cảnh đã lắp

**Xem trước trong Unity Editor.** Mở `Start_Base`, nhấn Play rồi tạo hoặc vào một nông trại. Đóng các menu và bấm nút xanh **Xem trước kết game** ở góc trên trái, dưới thanh máu và thể lực. Có thể xem lại từ bất kỳ vị trí nào, kể cả khi chưa làm nhiệm vụ, túi đầy hoặc đã nhận quà. Bấm Space hoặc nhấp chuột trái để đọc tiếp. Khi hết cảnh, nhân vật trở lại vị trí và hướng nhìn cũ. Quà chỉ hiện hiệu ứng, sổ và túi đồ giữ nguyên. Chế độ xem trước chặn lưu trong lúc phát. Nút chỉ có trong Editor.

**Chạy kết thúc chính thức.**

Mở `Assets/Scenes/Start_Base.unity`. Trong Hierarchy chọn **Grandpa - Village Welcome** rồi mở **Window → Sequencing → Timeline**. Giữ nguyên `PlayableDirector` với **Play On Awake** tắt, **Wrap Mode** là **None**, **Update Method** là **Game Time**. Dự án dùng Unity 6000.3.27f2, Timeline 1.8.13, Cinemachine 3.1.7 và Input System 1.20.1.

Hoàn thành mọi trang nhiệm vụ trong Sổ của ông, đóng menu rồi đi theo đường đất phía tây vào chợ, qua tọa độ **thế giới** (82, −11). Bản đồ trong game hiển thị **ô Grid** nên hai hệ tọa độ có thể khác nhau. Khi túi chưa đủ chỗ, dọn chỗ rồi đóng túi ngay trong vùng kích hoạt. Cảnh kéo dài 32 giây cộng thời gian đọc 8 đoạn thoại. Bấm Space hoặc nhấp chuột trái một lần cho mỗi đoạn.

## 2. Các file và nơi chỉnh

| Đường dẫn trong Assets | Vai trò |
| --- | --- |
| [Scenes/Start_Base.unity](../Assets/Scenes/Start_Base.unity) | Chứa rig, vùng vào làng, vị trí tập trung, camera, VFX, NPC và các liên kết của Director. |
| [Data/Cutscenes/Grandpa.playable](../Assets/Data/Cutscenes/Grandpa.playable) | Timeline chứa các track, clip chuyển động và Signal Asset. |
| [Scripts/Cutscenes/CutsceneController.cs](../Assets/Scripts/Cutscenes/CutsceneController.cs) | Tạo nút xem trước trong Editor, kiểm tra điều kiện, khóa điều khiển và đồng hồ, chờ đọc thoại, khôi phục trạng thái. |
| [Scripts/Save/GameSession.cs](../Assets/Scripts/Save/GameSession.cs) | Chặn ghi bản lưu trong lúc xem trước và hoãn yêu cầu tự lưu đầu ngày cho đến khi nhân vật trở về. |
| [Scripts/Cutscenes/CutsceneStaging.cs](../Assets/Scripts/Cutscenes/CutsceneStaging.cs) | Đưa NPC tới vị trí hẹn, điều khiển bước đi và căn tọa độ theo pixel. Mục đầu của Villagers là người trao quà. |
| [Scripts/Cutscenes/CutsceneSignalReceiver.cs](../Assets/Scripts/Cutscenes/CutsceneSignalReceiver.cs) | Chỉnh mảng Dialogue, vật phẩm Gift, Count, hiệu ứng và âm nhận quà trong Inspector. |
| [Scripts/Cutscenes/CutsceneDialogueView.cs](../Assets/Scripts/Cutscenes/CutsceneDialogueView.cs), [UI/FarmHUD.uxml](../Assets/UI/FarmHUD.uxml), [UI/Farm.uss](../Assets/UI/Farm.uss) | Lớp cutscene nằm cùng cấp với farm-screen. View gắn tên và lời vào cutscene-speaker và cutscene-line, điều khiển dải đen và lớp ánh sáng ấm. |
| [Scripts/UI/PlayerMenus.cs](../Assets/Scripts/UI/PlayerMenus.cs), [Scripts/Inventory/PlayerInventory.cs](../Assets/Scripts/Inventory/PlayerInventory.cs) | Dùng cơ chế chặn gameplay hiện có, bao gồm phím tắt, kéo thả, chọn công cụ và nhặt vật phẩm. |
| [Scripts/NPC/NPCWander.cs](../Assets/Scripts/NPC/NPCWander.cs) | Dùng cùng tham số Anim và Dir khi NPC quay mặt và bước tới. |
| [Scripts/Journal/PlayerJournal.cs](../Assets/Scripts/Journal/PlayerJournal.cs), [Scripts/UI/JournalView.cs](../Assets/Scripts/UI/JournalView.cs), [Scripts/Save/PlayerSnapshot.cs](../Assets/Scripts/Save/PlayerSnapshot.cs) | Kiểm tra các tuyến, nhận đủ cả lô quà, ghi nhận trên trang thư và lưu cờ cùng túi đồ. |

## 3. Lắp lại nếu chuyển sang scene khác

1. Giữ cùng cấu trúc player của `Start_Base`. Gán PlayerController, GameSession, PlayerMenus, UIDocument dùng FarmHUD và Canvas riêng của đồng hồ cho CutsceneController. Đặt BoxCollider2D ở đầu đường, bật **Is Trigger**. Nhân vật tiếp cận bằng collider thân người.
2. Gán **Plaza** là BoxCollider2D trigger tại đích (95, −9.5), **Handover** là điểm trao quà, **Brain** là CinemachineBrain của Main Camera. Gán 3–5 cặp NPCWander và Transform đánh dấu chỗ đứng. Trong bản dựng này có Học giả, Bác thợ rèn và hai chủ quầy. Chọn đoạn đường thông thoáng vì thân vật lý tạm ngừng khi diễn. Script đưa NPC về vị trí cũ khi kết thúc.
3. Đặt **Village Camera** ở giữa nhóm, chiếu trực giao, Priority thấp hơn camera đi theo người chơi. Dùng cùng PPU với sprite, mặc định 16. Rig căn XY của nhân vật và vị trí xuất của Brain vào lưới pixel. Zoom nội suy có thể làm kích thước pixel thay đổi giữa hai khung hình. Tránh gắn thêm bộ điều khiển ghi đè Transform hay Orthographic Size trong lúc phát.
4. Gán SpriteRenderer của **Gift** ở trên đầu người chơi tại đích, tắt renderer ban đầu. Gán ParticleSystem **Golden seeds** với Play On Awake và Loop tắt. Chọn AudioSource 2D và clip nhận quà. Để đổi quà, chọn ItemData có icon và mã đã đăng ký trong InventoryCatalog. Mặc định tặng 5 hạt giống dâu tây.
5. Liên kết các track bên dưới. Không bật Play On Awake trên AudioSource. Dùng GameObject riêng cho các trái tim để Activation Track không vô hiệu hóa cả rig.

## 4. Track và mốc thời gian

| Track | Liên kết và diễn biến |
| --- | --- |
| Animation | Animator trên rig. Clip Village entrance điều khiển walk từ 0 đến 1 trong 0–4 giây, approach theo hai bước ở 6,6–7,5 và 25–26,6 giây. bars mờ ở hai đầu, shade làm dịu ánh sáng trong đoạn 15–25 giây. |
| Audio | AudioSource Footsteps, các clip bước chân trên đất trong 4 giây đầu. |
| Activation | Welcome Hearts từ giây 4 tới 6,5. Post Playback State là Inactive. |
| Cinemachine | Gán CinemachineBrain. Các shot lần lượt tham chiếu camera người chơi (0–6,8), Village Camera (4–31,9) và camera người chơi (30–32). Chồng clip để tạo blend. |
| Signal | Gán SignalReceiver chuẩn của Unity trên rig. Nối các marker với các hàm trên CutsceneSignalReceiver theo bảng sau. |

| Giây | Phản ứng |
| --- | --- |
| 7,6 và 11 | ShowLine với chỉ số 0 và 1. Học giả công nhận người chơi là chủ nông trại. |
| 15, 18, 21, 24 | ShowLine từ 2 đến 5. Bác thợ rèn chuyển lời của ông. |
| 26,8 | ShowLine(6) giới thiệu quà. |
| 27,2 | PresentGift thêm vật phẩm đúng một lần, cập nhật sổ, hiện icon, phát hạt sáng và âm thanh. |
| 29 | ShowLine(7) là lời đáp của người chơi. |
| 30,8 | ClearGift dọn hiệu ứng trước khi trả camera. |

Mỗi marker lời thoại dùng một Signal Asset riêng, bật Emit Once, tắt Retroactive. Chỉ số trong UnityEvent bắt đầu từ 0. Khi thêm dòng, thêm marker, tạo Signal Asset và gán lại chỉ số nếu đổi thứ tự. Hỗ trợ `{player}` ở tên người nói, cùng `{player}`, `{farm}`, `{gift}`, `{count}` trong nội dung. Director tạm dừng ở từng câu. Animator môi trường vẫn hoạt động, đồng hồ trong game đứng yên.

## 5. Kiểm thử và lưu

- Chạy **Tools → Living Farm → Validate Journal** và **Tools → Living Farm → Validate Save** ngoài Play Mode. Bộ kiểm tra lưu bao gồm trường hợp bản lưu cũ thiếu cờ, khôi phục sau khi nhận quà và đổi lại nông trại chưa xem.
- Thử khi còn thiếu một nhiệm vụ, khi mở menu và khi túi đầy. Không được phát cảnh hay cộng quà.
- Xem lần đầu bằng Space và chuột xen kẽ. Kiểm tra biểu tượng tim, bước chân, tên nông trại, quà, ánh sáng và chuyển camera ở độ phân giải đích.
- Ngắt Director trước khi nhận quà để kiểm tra hoàn tác và cho phép thử lại. Mốc xác nhận là lúc nhận quà. Nếu ngắt sau mốc đó, người chơi vẫn giữ quà.
- Cờ `hasWatchedGrandpaCutscene` ở trong PlayerSnapshot. Bản lưu cũ mặc định chưa xem. Khi bật tự lưu, game lưu sau khi khôi phục trạng thái. Nếu tắt tự lưu, dùng chức năng lưu thủ công trước khi thoát. Nạp lại và qua vùng kích hoạt lần nữa để kiểm tra không phát lặp.
