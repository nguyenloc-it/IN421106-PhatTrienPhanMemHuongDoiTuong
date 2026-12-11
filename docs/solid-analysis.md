\# Phân tích vi phạm nguyên tắc SOLID trong `ClubManager.cs`



| STT | Vị trí (Dòng) | Nguyên tắc vi phạm | Mô tả vi phạm | Hậu quả |

|---|---|---|---|---|

| 1 | Toàn bộ class `ClubManager` (dòng 28–118) \& `CreateClub` (dòng 35–63) | \*\*SRP\*\* (Single Responsibility Principle) | `ClubManager` là một "God class" ôm đồm quản lý CLB, thành viên, sự kiện, báo cáo, ghi log và gửi thông báo. Riêng `CreateClub` vừa validate dữ liệu, vừa lưu trữ, vừa ghi file log, vừa gửi thông báo. | Class phình to, khó đọc, khó bảo trì và khó viết Unit Test độc lập cho từng nghiệp vụ. Sửa một chức năng (như đổi định dạng log) có nguy cơ làm hỏng nghiệp vụ tạo CLB. |

| 2 | `CreateClub` (dòng 52–62) \& `AddMemberToClub` (dòng 81–82) | \*\*OCP\*\* (Open/Closed Principle) | Dùng chuỗi `if / else if / else` cứng theo tên miền email (`@gmail.com`, `@yahoo.com`) và hardcode `Console.WriteLine` cho Email/Slack. | Mỗi khi muốn thêm kênh thông báo mới (SMS, Push, Zalo...) bắt buộc phải sửa trực tiếp code bên trong `ClubManager`, dễ phát sinh lỗi hồi quy. |

| 3 | `CreateClub` (dòng 48), `AddMemberToClub` (dòng 78), `CreateEvent` (dòng 94), `PrintClubReport` (dòng 111) | \*\*DIP\*\* (Dependency Inversion Principle) | Module nghiệp vụ cấp cao gọi trực tiếp API hạ tầng `File.AppendAllText(\_logFilePath, ...)` và `Console.WriteLine(...)` thay vì phụ thuộc vào interface (`IAppLogger`, `INotificationService`). | Không thể thay đổi cơ chế lưu log (ví dụ chuyển sang Serilog/Database) hay mock khi chạy Unit Test (chạy test sẽ tạo file rác `club-log.txt` trên ổ đĩa). |

| 4 | `CreateEvent` (dòng 88–99) | \*\*SRP \& OCP\*\* | Vừa tạo sự kiện, vừa tự duyệt danh sách thành viên để gửi email thông báo trực tiếp trong cùng một hàm. | Logic tạo sự kiện bị gắn chặt với hành động gửi thông báo. Muốn thêm hành động phụ khi tạo sự kiện (như ghi log audit, gửi thông báo đẩy) phải sửa trực tiếp hàm `CreateEvent`. |

| 5 | `PrintClubReport` (dòng 103–114) | \*\*SRP \& OCP\*\* | Trộn lẫn logic tổng hợp báo cáo với logic nghiệp vụ quản lý CLB, đồng thời hardcode định dạng xuất ra Console. | Không thể mở rộng thêm định dạng báo cáo mới (CSV, JSON, PDF) mà không sửa đổi `ClubManager`. |

