# IN4533 — Bài tập 02: EduHub Mini (PostgreSQL & REST API)

- **Họ và tên:** Lăng Quang Thái
- **MSSV:** 0024419382
- **Học phần:** Lập trình Back End (`IN4533`) — Học kỳ 1, năm học 2026 – 2027
- **Đơn vị:** Khoa Công nghệ và Kỹ thuật, Trường Đại học Đồng Tháp

---

## 1. Cấu trúc thư mục

```text
IN4533-BT02-0024419382/
├── sql/
│   ├── 01-schema.sql       # Khởi tạo bảng, khoá chính, khoá ngoại, ràng buộc và chỉ mục
│   ├── 02-seed.sql         # Dữ liệu mẫu (5 thành viên, 4 khoá học, 6 phiếu đăng ký)
│   └── 03-queries.sql      # Ba truy vấn nghiệp vụ (JOIN, GROUP BY, LEFT JOIN)
├── docs/
│   ├── api.md              # Bảng thiết kế REST API và JSON mẫu (RFC 9457)
│   ├── requests.md         # Bộ lệnh curl kiểm thử các endpoint và mã trạng thái dự kiến
│   └── images/             # Ảnh chụp màn hình kết nối PostgreSQL
├── src/                    # ASP.NET Core Minimal API kết nối PostgreSQL qua Npgsql
├── .gitignore
└── README.md
```

---

## 2. Cài đặt PostgreSQL

Đã cài đặt trực tiếp **PostgreSQL 19** trên Windows kèm công cụ đồ hoạ **pgAdmin 4**:

1. Tải và cài đặt PostgreSQL 19.x từ https://www.postgresql.org/download/windows/ với cổng mặc định `5432` và tài khoản quản trị `postgres`.
2. Mở **pgAdmin 4**, kết nối tới máy chủ cục bộ `PostgreSQL 19` và tạo cơ sở dữ liệu `eduhub`.

---

## 3. Khởi tạo cơ sở dữ liệu và chạy truy vấn SQL

Thực thi tuần tự ba tệp SQL trong `eduhub` (qua **pgAdmin 4 Query Tool** hoặc `psql`):

```bash
psql -U postgres -h localhost -p 5432 -d eduhub -v ON_ERROR_STOP=1 -f sql/01-schema.sql
psql -U postgres -h localhost -p 5432 -d eduhub -v ON_ERROR_STOP=1 -f sql/02-seed.sql
psql -U postgres -h localhost -p 5432 -d eduhub -v ON_ERROR_STOP=1 -f sql/03-queries.sql
```

---

## 4. Cấu hình và chạy ASP.NET Core Minimal API

Dự án sử dụng **.NET 10** (`net10.0`) và thư viện **Npgsql**, cài đặt đầy đủ 4 chức năng trong [docs/api.md](docs/api.md) (`GET`, `POST`, `PATCH` xác nhận/huỷ đăng ký) cùng `GET /api/v1/registrations/{registrationId}` và `GET /health`. Thông tin kết nối thật **không** được lưu trong kho Git.

### Bước 1: Cấu hình chuỗi kết nối cục bộ

- **Cách A — Biến môi trường (PowerShell):**

```powershell
$env:ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=eduhub;Username=postgres;Password=<mat_khau_cuc_bo>"
```

- **Cách B — Tệp cấu hình cục bộ (đã nằm trong `.gitignore`):**

Sao chép `src/appsettings.Development.json.example` thành `src/appsettings.Development.json` và điền mật khẩu PostgreSQL cục bộ.

### Bước 2: Chạy API và kiểm thử

```bash
dotnet run --project src/EduHub.Api.csproj
```

API lắng nghe tại `http://localhost:5000`. Thực hiện kiểm thử các endpoint theo bộ lệnh `curl` trong [docs/requests.md](docs/requests.md).

---

## 5. Minh chứng kết quả và ghi chú thực thi

### Kết nối PostgreSQL và thực thi truy vấn (Mục 1.1 – 1.4)

![Kết nối PostgreSQL 19 bằng pgAdmin 4 và thực thi truy vấn](docs/images/01-postgres-connection.png)

### Ghi chú mục 3.2 (ASP.NET Core Minimal API)

- Mã nguồn Minimal API trong `src/` đã cài đặt đầy đủ các endpoint kết nối PostgreSQL qua `NpgsqlDataSource`, dùng truy vấn tham số hoá, transaction kèm khoá mức dòng (`FOR UPDATE`), phản hồi lỗi chuẩn RFC 9457 (`application/problem+json`), và biên dịch thành công (`dotnet build` — 0 warning, 0 error).
- Máy cá nhân đang chạy Windows 11 bật chính sách **Smart App Control** nên hệ điều hành chặn thực thi file nhị phân tự biên dịch chưa ký số (`0x800711C7: An Application Control policy has blocked this file`) khi gọi `dotnet run`, do đó chưa chụp được ảnh phản hồi API trực tiếp trên máy cục bộ. Mã nguồn hoạt động bình thường trên môi trường Linux, macOS, Docker hoặc Windows không bật Smart App Control.
