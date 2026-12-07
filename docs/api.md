# Thiết kế REST API — EduHub Mini

Base URL (môi trường phát triển): `http://localhost:5000`
Định dạng dữ liệu: `application/json` (phản hồi lỗi tuân theo chuẩn **Problem Details — RFC 9457** với `Content-Type: application/problem+json`).

---

## 1. Bảng thiết kế các endpoint cho `registrations`

| STT | Chức năng | Method | URI | Payload / Query | Mã thành công | Các mã lỗi có thể gặp |
| :-: | --- | :---: | --- | --- | :---: | --- |
| 1 | Xem danh sách đăng ký của một khoá học | `GET` | `/api/v1/courses/{courseId}/registrations` | Query tuỳ chọn: `?status=pending\|confirmed\|cancelled` | `200 OK` | `400 Bad Request` (tham số lọc không hợp lệ), `404 Not Found` (khoá học không tồn tại), `500 Internal Server Error` |
| 2 | Tạo đăng ký | `POST` | `/api/v1/courses/{courseId}/registrations` | Body JSON: `{"memberId": 3}` | `201 Created` (kèm header `Location`) | `400 Bad Request` (dữ liệu đầu vào sai định dạng), `404 Not Found` (khoá học hoặc thành viên không tồn tại), `409 Conflict` (trùng đăng ký hoặc khoá học đã đủ sĩ số), `415 Unsupported Media Type`, `500 Internal Server Error` |
| 3 | Xác nhận đăng ký | `PATCH` | `/api/v1/registrations/{registrationId}` | Body JSON: `{"status": "confirmed"}` | `200 OK` | `400 Bad Request` (trạng thái không hợp lệ), `404 Not Found` (phiếu đăng ký không tồn tại), `409 Conflict` (chuyển trạng thái không hợp lệ, ví dụ phiếu đã `confirmed` hoặc đã `cancelled`), `415 Unsupported Media Type`, `500 Internal Server Error` |
| 4 | Huỷ đăng ký | `PATCH` | `/api/v1/registrations/{registrationId}` | Body JSON: `{"status": "cancelled"}` | `200 OK` | `400 Bad Request` (trạng thái không hợp lệ), `404 Not Found` (phiếu đăng ký không tồn tại), `409 Conflict` (phiếu đã ở trạng thái `cancelled`), `415 Unsupported Media Type`, `500 Internal Server Error` |

### Quy ước thiết kế URI và chuyển trạng thái

- Tất cả tài nguyên trong URI sử dụng **danh từ số nhiều** (`courses`, `registrations`), không chứa động từ.
- Thao tác xác nhận và huỷ đăng ký thay đổi thuộc tính `status` của tài nguyên phiếu đăng ký nên sử dụng phương thức `PATCH` thay vì đưa động từ `/confirm` hay `/cancel` vào URI.
- Luồng chuyển trạng thái hợp lệ:
  - `pending` -> `confirmed`
  - `pending` -> `cancelled`
  - `confirmed` -> `cancelled`
  - Các chuyển đổi khác (như `cancelled` -> `confirmed` hoặc cập nhật lại cùng trạng thái hiện tại) trả về `409 Conflict`.
- Ngoài 4 chức năng chính trên, hệ thống hỗ trợ `GET /api/v1/registrations/{registrationId}` để truy xuất chi tiết tài nguyên theo header `Location` trả về từ `201 Created`.

---

## 2. JSON Request và Response mẫu cho chức năng Tạo đăng ký

### Request mẫu

```http
POST /api/v1/courses/2/registrations HTTP/1.1
Host: localhost:5000
Content-Type: application/json
Accept: application/json

{
  "memberId": 3
}
```

### Response thành công (`201 Created`)

```http
HTTP/1.1 201 Created
Content-Type: application/json; charset=utf-8
Location: /api/v1/registrations/7

{
  "id": 7,
  "memberId": 3,
  "courseId": 2,
  "status": "pending",
  "createdAt": "2026-12-07T13:00:00Z",
  "updatedAt": "2026-12-07T13:00:00Z"
}
```

### Response lỗi trùng đăng ký (`409 Conflict` — RFC 9457 Problem Details)

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json; charset=utf-8

{
  "type": "https://eduhub.example.com/problems/duplicate-registration",
  "title": "Duplicate Registration",
  "status": 409,
  "detail": "Member 3 is already registered for course 2.",
  "instance": "/api/v1/courses/2/registrations"
}
```

---

## 3. Ví dụ Response cho các chức năng còn lại

### Xem danh sách đăng ký của khoá học (`200 OK`)

```http
GET /api/v1/courses/2/registrations HTTP/1.1
Host: localhost:5000
Accept: application/json
```

```json
[
  {
    "id": 4,
    "courseId": 2,
    "memberId": 1,
    "memberFullName": "Nguyễn Minh Anh",
    "memberEmail": "minhanh.nguyen@eduhub.vn",
    "status": "confirmed",
    "createdAt": "2026-12-07T12:00:00Z",
    "updatedAt": "2026-12-07T12:00:00Z"
  },
  {
    "id": 5,
    "courseId": 2,
    "memberId": 2,
    "memberFullName": "Trần Quốc Bảo",
    "memberEmail": "quocbao.tran@eduhub.vn",
    "status": "cancelled",
    "createdAt": "2026-12-07T12:00:00Z",
    "updatedAt": "2026-12-07T12:00:00Z"
  }
]
```

### Xác nhận đăng ký (`200 OK`)

```http
PATCH /api/v1/registrations/7 HTTP/1.1
Host: localhost:5000
Content-Type: application/json

{
  "status": "confirmed"
}
```

```json
{
  "id": 7,
  "memberId": 3,
  "courseId": 2,
  "status": "confirmed",
  "createdAt": "2026-12-07T13:00:00Z",
  "updatedAt": "2026-12-07T13:05:00Z"
}
```

### Huỷ đăng ký (`200 OK`)

```http
PATCH /api/v1/registrations/7 HTTP/1.1
Host: localhost:5000
Content-Type: application/json

{
  "status": "cancelled"
}
```

```json
{
  "id": 7,
  "memberId": 3,
  "courseId": 2,
  "status": "cancelled",
  "createdAt": "2026-12-07T13:00:00Z",
  "updatedAt": "2026-12-07T13:10:00Z"
}
```
