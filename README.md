# Hướng Dẫn Chạy Project WebBanDoCongNghe

## 1. Sau khi tải folder này về, trong folder có gì quan trọng?

Các thứ quan trọng nhất là:

- `WebBanDoCongNghe.sln`: file mở bằng Visual Studio
- `WebBanDoCongNghe/`: thư mục chứa code chính
- `SQLQuery1.sql`: file tạo database và dữ liệu mẫu
- `WebBanDoCongNghe/appsettings.json`: file chứa chuỗi kết nối database

## 2. Bước quan trọng nhất: tạo database

1. Mở `SQL Server Management Studio (SSMS)`.
2. Kết nối vào SQL Server trên máy.
3. Mở file `SQLQuery1.sql`.
4. Bấm `Execute`.

Sau khi chạy xong, file này sẽ:

- tạo database tên `WebBanDoCongNgheDb` nếu chưa có
- tạo lại các bảng dữ liệu
- thêm dữ liệu mẫu
- thêm sẵn tài khoản admin

## 3. Cách chạy bằng Visual Studio

1. Mở file `WebBanDoCongNghe.sln`
2. Chờ Visual Studio tải project xong
3. Nếu nó hỏi restore package thì bấm đồng ý
4. Bấm nút chạy màu xanh hoặc nhấn `F5`

Project hiện có cấu hình chạy ở các địa chỉ:

- `https://localhost:7173`
- `http://localhost:5003`

Thường Visual Studio sẽ tự mở trình duyệt.

## 8. Tài khoản đăng nhập sẵn

Sau khi chạy `SQLQuery1.sql`, có sẵn tài khoản admin:

- Tên đăng nhập: `admin`
- Mật khẩu: `admin123`

Hoặc tk khách:
- Tên đăng nhập: `user2`
- Mật khẩu: `user2123`
