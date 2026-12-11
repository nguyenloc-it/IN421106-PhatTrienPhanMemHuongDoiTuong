\# User Stories — Hệ thống Quản lý Câu lạc bộ EduHub



\*\*Các vai trò (Roles):\*\*

\- \*\*Sinh viên (Member):\*\* Thành viên tham gia CLB và đăng ký sự kiện.

\- \*\*Chủ nhiệm CLB (Club President):\*\* Người quản lý CLB, duyệt thành viên và tổ chức sự kiện.

\- \*\*Quản trị viên (Admin):\*\* Người quản lý toàn bộ hệ thống EduHub và phê duyệt CLB.



\---



\## US-01: Tạo Câu lạc bộ mới

\*\*Là một\*\* Quản trị viên (Admin),  

\*\*Tôi muốn\*\* tạo mới một Câu lạc bộ với tên, mô tả và sức chứa thành viên,  

\*\*Để\*\* sinh viên có thể tìm kiếm và tham gia sinh hoạt.



\*\*Tiêu chí nghiệm thu (Acceptance Criteria):\*\*

\- Không cho phép tạo CLB nếu tên rỗng, chỉ chứa khoảng trắng hoặc dài quá 100 ký tự.

\- Sức chứa tối đa (`MaxMembers`) phải lớn hơn 0; mặc định CLB ở trạng thái hoạt động (`IsActive = true`) sau khi tạo.

\- Mỗi CLB được cấp một `Id` duy nhất (`Guid`).



\---



\## US-02: Đăng ký tài khoản Thành viên

\*\*Là một\*\* Sinh viên (Member),  

\*\*Tôi muốn\*\* tạo hồ sơ thành viên với họ tên, mã số sinh viên và email trường,  

\*\*Để\*\* có thể tham gia các Câu lạc bộ và sự kiện trong hệ thống.



\*\*Tiêu chí nghiệm thu (Acceptance Criteria):\*\*

\- Họ tên và email không được để trống; email phải đúng định dạng hợp lệ (chứa `@`).

\- Mã số sinh viên (MSSV) không được để trống và được chuẩn hóa bỏ khoảng trắng thừa.

\- Hệ thống lưu lại ngày tham gia (`JoinedAt`) tự động theo thời điểm tạo.



\---



\## US-03: Tổ chức Sự kiện cho Câu lạc bộ

\*\*Là một\*\* Chủ nhiệm CLB (Club President),  

\*\*Tôi muốn\*\* tạo sự kiện mới gắn với CLB kèm tiêu đề, thời gian, địa điểm và sức chứa tối đa,  

\*\*Để\*\* thành viên nắm bắt lịch trình và đăng ký tham dự.



\*\*Tiêu chí nghiệm thu (Acceptance Criteria):\*\*

\- Tiêu đề sự kiện không được rỗng; sức chứa (`Capacity`) phải lớn hơn 0.

\- Sự kiện bắt buộc phải liên kết với một `ClubId` hợp lệ.

\- Không cho phép tạo sự kiện có thời gian diễn ra trong quá khứ (hoặc phải ghi nhận đúng thời gian dự kiến).



\---



\## US-04: Đăng ký tham dự Sự kiện

\*\*Là một\*\* Sinh viên (Member),  

\*\*Tôi muốn\*\* đăng ký tham dự một sự kiện của CLB,  

\*\*Để\*\* giữ chỗ trước khi sự kiện đạt giới hạn người tham gia.



\*\*Tiêu chí nghiệm thu (Acceptance Criteria):\*\*

\- Mỗi thành viên chỉ được đăng ký 1 lần cho cùng một sự kiện (không trùng lặp).

\- Không cho phép đăng ký nếu số lượng đăng ký đã đạt sức chứa tối đa (`Capacity`) của sự kiện.

\- Đơn đăng ký mới tạo có trạng thái mặc định là `Pending` (Chờ xác nhận) và có thể chuyển sang `Confirmed` hoặc `Cancelled`.



\---



\## US-05: Xác nhận đăng ký và Check-in tại Sự kiện

\*\*Là một\*\* Chủ nhiệm CLB (Club President),  

\*\*Tôi muốn\*\* xác nhận đơn đăng ký và thực hiện check-in cho thành viên khi họ đến tham dự,  

\*\*Để\*\* điểm danh chính xác và ghi nhận thời gian tham gia thực tế.



\*\*Tiêu chí nghiệm thu (Acceptance Criteria):\*\*

\- Chỉ những đơn đăng ký đã ở trạng thái `Confirmed` mới được phép check-in.

\- Mỗi đơn đăng ký chỉ được check-in một lần duy nhất; hệ thống tự động lưu thời điểm `CheckedInAt`.

\- Có thể ghi nhận thêm ghi chú (`Note`) nếu cần khi check-in.



\---



\## US-06: Xem báo cáo tham dự Sự kiện

\*\*Là một\*\* Chủ nhiệm CLB (Club President),  

\*\*Tôi muốn\*\* xem báo cáo tổng hợp số lượng đã đăng ký, đã xác nhận, đã check-in và tỷ lệ tham dự của sự kiện,  

\*\*Để\*\* đánh giá mức độ hiệu quả của hoạt động CLB.



\*\*Tiêu chí nghiệm thu (Acceptance Criteria):\*\*

\- Báo cáo hiển thị rõ: tên sự kiện, sức chứa, số người đăng ký, số người check-in thực tế và tỷ lệ phần trăm tham dự.

\- Danh sách chi tiết thể hiện trạng thái của từng thành viên (đã check-in kèm giờ check-in hoặc vắng mặt).

