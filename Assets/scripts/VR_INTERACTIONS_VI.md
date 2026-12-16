# Hướng dẫn gắn tương tác VR

Các script `VRWatering` và `VRShutter` dùng XR Interaction Toolkit 3.x có sẵn trong project.

## 1. Tưới cây và dòng nước

1. Tạo hoặc chọn bình tưới trong scene. Thêm `Rigidbody`, collider và `XR Grab Interactable` để có thể cầm bằng tay VR.
2. Tạo một object con ở đầu vòi, thêm `Particle System`. Chỉnh Shape thành Cone, hướng trục Z dọc theo vòi; bật Collision nếu muốn nước va vào chậu/cây. Để `Play On Awake` tắt.
3. Thêm `VRWatering` lên bình tưới và kéo `XR Grab Interactable` cùng Particle System vào Inspector.
4. Khi cầm bình và bóp nút Activate/Trigger của tay đang cầm, hạt nước chạy; nhả nút hoặc thả bình thì dừng.

## 2. Đóng/mở ô che

1. Chọn từng cánh ô che (hoặc object pivot có trục quay đúng bản lề). Đảm bảo collider của nó có thể được XR Ray Interactor chọn.
2. Thêm `XR Simple Interactable` và `VRShutter` lên pivot. Kéo interactable vào trường `Interactable` nếu Unity không tự tìm thấy.
3. Chỉnh `Local Hinge Axis`, `Open Angle`, `Closed Angle` theo hướng bản lề của mô hình. Mỗi lần chọn bằng tia VR, cánh sẽ chuyển trạng thái với easing mượt.

Cả hai tương tác cần XR Interaction Manager và XR Ray/Direct Interactor đã có trong scene. Script không tự thay đổi bố cục hoặc mesh của mô hình.
