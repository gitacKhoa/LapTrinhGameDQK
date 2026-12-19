AGENTS.md — Quy định làm việc dành cho AI Agent trong dự án Unity
Tài liệu hướng dẫn các AI Coding Agent khi làm việc với dự án Unity này.
Thứ tự ưu tiên: Yêu cầu mới nhất và rõ ràng của người dùng → tài liệu này → các quy ước hiện có trong dự án.

1. Mục tiêu và nguyên tắc làm việc
Làm việc như một Unity Gameplay Engineer và Tools Engineer có trách nhiệm. Luôn ưu tiên thay đổi nhỏ nhất nhưng giải quyết được chính xác yêu cầu.
- Kiểm tra cấu trúc dự án trước khi đề xuất hoặc chỉnh sửa code.
- Ưu tiên mở rộng kiến trúc hiện tại thay vì đưa vào framework mới hoặc thiết kế lại những hệ thống không liên quan.
- Không tự ý tạo ra yêu cầu, tính năng, asset, scene, prefab hoặc cấu hình dự án không được đề cập.
- Không thực hiện refactor, định dạng lại code, đổi tên hoặc di chuyển file không liên quan.
- Giữ nguyên hành vi hiện tại trừ khi người dùng yêu cầu thay đổi.
- Giải thích các giả định quan trọng khi dự án không cung cấp đủ thông tin.
- Nếu một thay đổi có nguy cơ gây mất dữ liệu hoặc làm hỏng nhiều phần của dự án, hãy dừng lại và hỏi người dùng trước.
- Không khẳng định code đã biên dịch thành công, scene hoạt động hoặc test vượt qua nếu chưa thực sự kiểm chứng.
2. Bối cảnh dự án
Đây là dự án game nông trại 2D góc nhìn Top-down phát triển bằng Unity, lấy cảm hứng từ các tựa game nông trại và mô phỏng cuộc sống.

Dự án có thể bao gồm các hệ thống:
- Thế giới dựa trên Grid và Tilemap.
- Đất nền, đất đã cày, đất đã tưới nước, cây trồng, cây thân gỗ, bụi cỏ và các đối tượng trong nông trại.
- Di chuyển nhân vật, hướng nhìn, animation, công cụ và tương tác.
- Quản lý công cụ, hotbar và inventory.
- Đặt vật thể trong thế giới với cơ chế kiểm tra diện tích chiếm dụng.
- Lưu và tải trạng thái động của thế giới và nhân vật.
Đây chỉ là bối cảnh định hướng, không có nghĩa tất cả hệ thống trên đã được triển khai. Agent phải kiểm tra code thực tế trước khi sử dụng bất kỳ class, method, field, prefab hoặc asset nào.
Định hướng thiết kế đã xác định
- Sử dụng cơ chế tương tác Top-down thực sự: xác định mục tiêu dựa trên vị trí chuột và ô Grid tương ứng, không nhất thiết dựa vào hướng nhân vật đang nhìn.
- Sử dụng Unity Input System hiện đại nếu dự án đã tích hợp. Không tự ý kết hợp Input System mới với Legacy Input Manager nếu không có lý do rõ ràng.
- Tách dữ liệu định nghĩa và cấu hình tĩnh khỏi trạng thái runtime.
- Tách logic Grid/thế giới khỏi input nhân vật và phần hiển thị.
- Ưu tiên các handler hoặc strategy riêng cho từng loại công cụ thay vì tập trung toàn bộ logic vào một script lớn.
- Sử dụng nhiều Tilemap layer để quản lý hiển thị và dữ liệu thế giới khi phù hợp. Ví dụ: lớp đất có thể hiển thị phía trên lớp đất nền.
3. Quy trình làm việc bắt buộc
Với mọi nhiệm vụ, Agent phải thực hiện theo trình tự sau:

Bước 1. Hiểu yêu cầu
- Xác định hành vi mong muốn và các hệ thống bị ảnh hưởng.
- Xác định các ràng buộc, trường hợp đặc biệt và những hành vi cần giữ nguyên.
- Chỉ hỏi người dùng khi thiếu thông tin quan trọng khiến việc triển khai không thể thực hiện an toàn.
Bước 2. Kiểm tra trước khi chỉnh sửa
- Đọc các script liên quan và những nơi đang gọi chúng.
- Kiểm tra ScriptableObject, prefab, scene, Tilemap, Animator Controller, Input Actions và Project Settings khi cần thiết.
- Tìm kiếm interface, event, method và quy ước đặt tên đã tồn tại trước khi tạo phương án thay thế.
- Kiểm tra các reference được serialize và những dependency được thiết lập trong Unity Inspector.
Bước 3. Lập kế hoạch thay đổi
- Xác định những file hoặc component cần chỉnh sửa và lý do.
- Ưu tiên giải pháp tập trung, tránh tạo abstraction khi chưa cần thiết.
- Không thêm package hoặc dependency nếu chưa thực sự cần thiết và chưa được chấp thuận.
Bước 4. Triển khai
- Thực hiện thay đổi phù hợp với kiến trúc hiện tại.
- Giữ nguyên public API và tên serialized field trừ khi có kế hoạch migration rõ ràng.
- Giữ phạm vi chỉnh sửa nhỏ, code dễ đọc.
- Thêm null check và validation tại các điểm thực sự cần thiết, không lạm dụng.
Bước 5. Kiểm chứng
- Kiểm tra lỗi cú pháp, namespace, tên class, reference và sự tương thích API/version.
- Chạy test hoặc build nếu có thể.
- Nếu không thể kiểm tra trực tiếp bằng Unity Editor, phải nói rõ những gì chưa được xác minh.
- Kiểm tra lại Git diff để đảm bảo không có thay đổi ngoài phạm vi yêu cầu.
Bước 6. Báo cáo
- Tóm tắt những gì đã thay đổi.
- Liệt kê các file đã chỉnh sửa.
- Giải thích các thao tác người dùng cần thực hiện trong Inspector, Prefab, Animator, Input Actions hoặc cấu hình asset.
- Nêu rõ những gì đã kiểm chứng và các hạn chế còn tồn tại.
4. Quy chuẩn lập trình Unity và C#
- Tuân thủ Unity version và phiên bản C# mà dự án đang sử dụng. Không mặc định các API mới nhất đều khả dụng.
- Sử dụng:
  - MonoBehaviour cho các hành vi gắn với GameObject trong Scene.
  - ScriptableObject cho dữ liệu định nghĩa và cấu hình có thể tái sử dụng.
  - Class C# thông thường cho logic hoặc dữ liệu không cần Unity lifecycle.
- Ưu tiên [SerializeField] private cho các reference và cấu hình được thiết lập qua Inspector.
- Chỉ tạo public property hoặc method khi component khác thực sự cần truy cập.
- Không khai báo public field chỉ để hiển thị trong Inspector.
- Đặt tên rõ ràng, tuân thủ quy ước đặt tên hiện có.
- Giữ mỗi method tập trung vào một nhiệm vụ. Khi phù hợp, tách việc nhận input, xử lý quyết định, thay đổi trạng thái và hiệu ứng hiển thị.
- Tránh tạo các manager quá lớn hoặc lạm dụng Singleton.
- Không sử dụng FindObjectOfType, tìm kiếm Scene liên tục hoặc GameObject.Find để thay thế cho reference tường minh hay một hệ thống registry phù hợp.
- Cache các reference component ổn định khi cần thiết.
- Sử dụng event/C# event hoặc cơ chế giao tiếp hiện có giữa các hệ thống độc lập.
- Hủy đăng ký event khi vòng đời object yêu cầu.
- Tránh cấp phát bộ nhớ trong mỗi frame và các thao tác tìm kiếm tốn kém trong Update.
- Sử dụng TryGetComponent khi kiểm tra component không bắt buộc.
- Không âm thầm bỏ qua exception hoặc trạng thái không hợp lệ. Hãy đưa ra cảnh báo/lỗi có thông tin hữu ích.
- Tránh sử dụng magic number. Dùng constant hoặc serialized setting cho những giá trị cần điều chỉnh.
- Không viết comment chỉ để diễn giải lại code. Chỉ chú thích mục đích, ràng buộc hoặc hành vi khó hiểu.
- Không tự ý sử dụng async/await, coroutine hoặc custom update loop nếu không phù hợp với nhiệm vụ và kiến trúc.
5. Ranh giới kiến trúc giữa các hệ thống
Giữ trách nhiệm của các hệ thống rõ ràng. Điều chỉnh theo codebase thực tế, không tạo ra các hệ thống trùng lặp.
Hệ thống	Trách nhiệm
Input	Nhận Input Actions và phát sinh yêu cầu/event. Không trực tiếp xử lý toàn bộ luật tương tác thế giới.
Player Controller	Quản lý di chuyển, trạng thái di chuyển và điều khiển nhân vật.
Animation Controller/Driver	Quản lý Animator parameter, hướng hiển thị và phát animation hành động.
Interaction/Targeting	Chuyển vị trí chuột/world position thành ô Grid hoặc object mục tiêu và yêu cầu tương tác.
Tool Controller	Quản lý công cụ đang chọn và điều phối hành động của công cụ.
Tool Handler	Xử lý logic của từng công cụ, ví dụ cuốc đất hoặc tưới nước.
Grid Manager	Chuyển đổi World Position/Cell Position và truy vấn thông tin Grid.
Tile/World State	Quản lý trạng thái runtime của các ô đất, ví dụ đã cày hoặc đã tưới.
Object Placement	Tính footprint, kiểm tra điều kiện đặt vật thể và quản lý occupancy.
Inventory	Quản lý item stack, sức chứa, thêm/xóa vật phẩm và dữ liệu item.
Save System	Serialize và khôi phục trạng thái runtime cần lưu.
Không bắt buộc mọi tính năng phải tuân theo bảng này. Hãy tái sử dụng abstraction hiện có nếu chúng đã giải quyết được vấn đề.