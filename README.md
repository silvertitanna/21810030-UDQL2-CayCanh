# Cửa hàng cây cảnh văn phòng
Phùng Hữu Duy Quang · 21810030 · Lập trình ứng dụng quản lý 2

VideoDemo: https://www.youtube.com/watch?v=2wT139uHpdQ

Cửa hàng nhỏ bán cây theo chậu. Người quản trị nhập cây, phân loại, theo dõi khách và tạo đơn nhiều dòng. Giá và số lượng tính theo đồng và chậu.

## Run
    dotnet run --project Desktop

## Nghiệp vụ và thiết kế
- Categories 1–n Plants. Sản phẩm có ký hiệu hình cây, tên duy nhất, vốn, giá bán, tồn và trạng thái. Thêm, tìm, sửa, xóa. Chọn ngừng bán nếu đã có lịch sử.
- Customers 1–n Sales. Số điện thoại duy nhất. Sales 1–n Details n–1 Plants. Khóa ghép ngăn trùng cây trong đơn. Khóa ngoại bảo vệ lịch sử.
- Bán hàng → chọn khách → bấm + Giỏ nhiều lần → tạo đơn. Hệ thống giữ hàng trong giao dịch SQL, lưu tên và giá tại thời điểm đặt. Hết hàng thì hủy giao dịch. Đơn chờ có thể hoàn tất hoặc hủy để trả kho một lần.
- Thống kê theo 7/30/90 ngày chỉ tính đơn hoàn tất theo ngày đặt. Doanh thu bằng tổng số lượng nhân giá bán. Lãi gộp trừ giá vốn. Biểu đồ bánh theo nhóm hiện tại, thanh ngang theo số cây, đường theo ngày.
- Dữ liệu mẫu gồm 5 nhóm, 20 cây, 10 khách và 24 đơn. Tồn đầu demo là tồn hiện tại sau khi đã giữ hàng.

## Final version
    $env:LA_ADMIN = Read-Host "Mat khau admin"
    $env:LA_STAFF = Read-Host "Mat khau staff"
    dotnet run --project Shop

## Open another shop

    dotnet run --project Desktop -c Release -p:Final=true
