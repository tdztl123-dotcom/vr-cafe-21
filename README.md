# VR Cafe 21 — Quán cà phê thực tế ảo (Unity VR)

Dự án nhóm (Nhóm 4): mô phỏng một quán cà phê **"Cafe 21"** trong thực tế ảo. Người chơi đeo kính VR, đi lại trong quán, sân sau và khu vệ sinh, rồi tương tác với hầu hết đồ vật: pha espresso, bật tắt đèn, quạt, TV, mua nước ở máy bán hàng tự động…

## Tính năng chính

| Nhóm | Tương tác |
|---|---|
| Quầy pha chế | Máy espresso hai họng pha độc lập, dùng chung nồi hơi và vòi hơi; đặt ly, pha, mang ra phục vụ |
| Thiết bị điện | Biển hiệu "Cafe 21" bật/tắt, hai dãy đèn lối vào bật/tắt và đổi màu, đèn, quạt trần, điều hòa, TV, radio chỉnh âm lượng |
| Nội thất | Mở cửa ra vào, cửa sổ, rèm và cửa chớp; ghế xếp, ô che nắng gấp/mở; cầm nắm đồ vật |
| Khu vực khác | Máy bán hàng tự động, bình tưới cây có tia nước, vòi nước, hồ cá koi có cá bơi, bồn cầu xả rồi đầy nước lại |
| NPC | Khách đi lại ngẫu nhiên trên NavMesh, NPC tuần tra rồi quay về chỗ cũ |
| Hiệu ứng | Gương phản chiếu thời gian thực, đồng hồ treo tường chạy theo giờ thật |

## Công nghệ

- **Unity 6000.3.25f1** (Unity 6.3 LTS), Universal Render Pipeline 17.3
- **XR Interaction Toolkit 3.3**, OpenXR, Oculus XR Plugin (Meta Quest)
- Input System, AI Navigation (NavMesh), ProBuilder, TextMeshPro, Timeline
- C#: hơn 60 script gameplay và công cụ Editor do nhóm tự viết

## Cấu trúc thư mục chính

| Thư mục | Nội dung |
|---|---|
| `Assets/Scenes/Nhóm 4.unity` | **Scene chính** (scene duy nhất trong Build Settings) |
| `Assets/GianChinh_DaSua/` | Gian chính của quán đã chỉnh vật liệu, kèm scene `Dat.unity` |
| `Assets/VRD_Interaction_Kit/` | Máy espresso, ly, ghế xếp, ô gấp, cầm nắm đồ nội thất |
| `Assets/scripts/` | Rèm, cửa chớp, quạt, vòi nước, đồng hồ, TV, hồ cá koi, bồn cầu, biển hiệu |
| `Assets/TuanVR/` | Đèn, quạt, TV, radio, dịch chuyển, NPC, máy bán hàng tự động |
| `Assets/Ha/` | Cửa ra vào, cửa sổ, đèn lối vào, điều khiển bằng bàn phím và chuột |
| `Assets/NPCChien/` | NPC đi lại ngẫu nhiên trên NavMesh |
| `Assets/Sansau/`, `Assets/BackyardBathroom/`, `Assets/KoiPond/`, `Assets/ToiletWaterTrial/` | Sân sau, khu vệ sinh, hồ cá, hiệu ứng nước |
| `Assets/Phache/`, `Assets/trà/`, `Assets/Models VR/` | Quầy bar, prefab đồ dùng (TV, điều hòa, rèm, remote, đồng hồ), khung nhà |
| `Assets/Editor/` | Công cụ Editor dựng và kiểm tra các tương tác |

## Hiện trạng repo

Repo chứa code, scene, model và vật liệu của nhóm. Các phần sau **không** được đưa lên:

- **Create with VR – Course Library** (`Assets/_Course Library`): gói miễn phí của Unity trên Asset Store, giấy phép không cho phát tán lại. Scene chính dùng một số model, vật liệu và prefab trong gói này. 4 vật liệu do nhóm tự tạo trong thư mục đó vẫn được giữ lại.
- **NPC Casual Set** (`Assets/npc_casual_set_00`) và các bản sao model nhân vật `npc_csl_*.fbx` của gói này trong `FBX CONVERT/` và `npc_Dat/`: gói Asset Store, nên các NPC dùng model này sẽ thiếu hình khi mở project.
- **`Assets/GianChinh.blend`**: file Blender gốc 1.6 GB. Unity dùng bản đã xuất ra FBX nên không cần file này.

File `Assets/Models VR/partable/Part 1/Khung nha.fbx` (119 MB) được lưu bằng **Git LFS**.

## Mở project

1. Cài [Git LFS](https://git-lfs.com), chạy `git lfs install` rồi clone repo (hoặc chạy `git lfs pull` sau khi clone).
2. Mở bằng Unity Hub với **Unity 6000.3.25f1**. Các package sẽ tự tải theo `Packages/manifest.json`.
3. Tải gói miễn phí **Create with VR – Course Library** của Unity từ Asset Store và import vào `Assets/_Course Library`.
4. Mở scene `Assets/Scenes/Nhóm 4.unity` rồi bấm Play:
   - **Kính VR**: Meta Quest qua Link/Air Link (OpenXR). Chĩa tay cầm để chọn, bóp trigger để kích hoạt, bóp grip để cầm.
   - **Không có kính**: dùng XR Device Simulator (có sẵn trong `Assets/Samples/XR Interaction Toolkit`). Phím tắt: `I`/`O` bật/tắt biển hiệu, `G` cầm/thả đồ vật hoặc gập ô, chuột phải bật/tắt đồ vật đang nhìn vào.
