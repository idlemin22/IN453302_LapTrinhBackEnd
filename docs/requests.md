# Kiểm thử API bằng cURL — EduHub Mini

Các lệnh dưới đây kiểm thử trực tiếp 4 chức năng chính và các tình huống lỗi quan trọng sau khi khởi tạo dữ liệu bằng `sql/01-schema.sql` và `sql/02-seed.sql`.

---

## 1. Bốn chức năng chính (Happy Path)

### 1.1. Xem danh sách đăng ký của khoá học số 2
- **Mã trạng thái dự kiến:** `200 OK`

```bash
curl -i http://localhost:5000/api/v1/courses/2/registrations
```

Lọc theo trạng thái (`confirmed`):
- **Mã trạng thái dự kiến:** `200 OK`

```bash
curl -i "http://localhost:5000/api/v1/courses/2/registrations?status=confirmed"
```

### 1.2. Tạo đăng ký mới (thành viên 3 đăng ký khoá học 2)
- **Mã trạng thái dự kiến:** `201 Created` (kèm header `Location: /api/v1/registrations/7`)

```bash
curl -i -X POST http://localhost:5000/api/v1/courses/2/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 3}'
```

### 1.3. Xác nhận đăng ký (phiếu đăng ký số 7)
- **Mã trạng thái dự kiến:** `200 OK` (`status` chuyển từ `pending` sang `confirmed`)

```bash
curl -i -X PATCH http://localhost:5000/api/v1/registrations/7 \
  -H "Content-Type: application/json" \
  -d '{"status": "confirmed"}'
```

### 1.4. Huỷ đăng ký (phiếu đăng ký số 7)
- **Mã trạng thái dự kiến:** `200 OK` (`status` chuyển từ `confirmed` sang `cancelled`)

```bash
curl -i -X PATCH http://localhost:5000/api/v1/registrations/7 \
  -H "Content-Type: application/json" \
  -d '{"status": "cancelled"}'
```

---

## 2. Các ca kiểm thử lỗi (Error Cases — RFC 9457)

### 2.1. Trùng đăng ký (gọi lại đăng ký thành viên 3 vào khoá học 2)
- **Mã trạng thái dự kiến:** `409 Conflict` (`Content-Type: application/problem+json`)

```bash
curl -i -X POST http://localhost:5000/api/v1/courses/2/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 3}'
```

### 2.2. Khoá học không tồn tại
- **Mã trạng thái dự kiến:** `404 Not Found` (`Content-Type: application/problem+json`)

```bash
curl -i http://localhost:5000/api/v1/courses/999/registrations
```

### 2.3. Chuyển trạng thái không hợp lệ (xác nhận phiếu số 7 đã bị huỷ)
- **Mã trạng thái dự kiến:** `409 Conflict` (`Content-Type: application/problem+json`)

```bash
curl -i -X PATCH http://localhost:5000/api/v1/registrations/7 \
  -H "Content-Type: application/json" \
  -d '{"status": "confirmed"}'
```

### 2.4. Dữ liệu đầu vào không hợp lệ (`memberId <= 0`)
- **Mã trạng thái dự kiến:** `400 Bad Request` (`Content-Type: application/problem+json`)

```bash
curl -i -X POST http://localhost:5000/api/v1/courses/2/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 0}'
```

---

## Lưu ý khi chạy trên Windows PowerShell

Trên PowerShell, sử dụng `curl.exe` thay vì alias `curl` và escape dấu nháy kép trong JSON:

```powershell
curl.exe -i -X POST http://localhost:5000/api/v1/courses/2/registrations -H "Content-Type: application/json" -d '{\"memberId\": 3}'
```
