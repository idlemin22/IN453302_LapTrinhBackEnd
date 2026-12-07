BEGIN;

TRUNCATE TABLE registrations, courses, members RESTART IDENTITY CASCADE;

INSERT INTO members (full_name, email) VALUES
    ('Nguyễn Minh Anh', 'minhanh.nguyen@eduhub.vn'),
    ('Trần Quốc Bảo', 'quocbao.tran@eduhub.vn'),
    ('Lê Thu Hà', 'thuha.le@eduhub.vn'),
    ('Phạm Đức Huy', 'duchuy.pham@eduhub.vn'),
    ('Võ Thị Lan', 'thilan.vo@eduhub.vn');

INSERT INTO courses (title, capacity) VALUES
    ('Lập trình Back End với ASP.NET Core', 30),
    ('Thiết kế Cơ sở dữ liệu PostgreSQL', 25),
    ('Kiến trúc RESTful API thực chiến', 20),
    ('Triển khai ứng dụng với Docker', 15);

INSERT INTO registrations (member_id, course_id, status) VALUES
    (1, 1, 'confirmed'),
    (2, 1, 'confirmed'),
    (3, 1, 'pending'),
    (1, 2, 'confirmed'),
    (2, 2, 'cancelled'),
    (4, 3, 'pending');

COMMIT;
