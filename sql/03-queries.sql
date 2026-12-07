-- (a) Họ tên thành viên và tên khoá học của các phiếu đăng ký ở trạng thái confirmed, sắp xếp theo họ tên
SELECT m.full_name, c.title AS course_title
FROM registrations r
INNER JOIN members m ON m.id = r.member_id
INNER JOIN courses c ON c.id = r.course_id
WHERE r.status = 'confirmed'
ORDER BY m.full_name ASC, c.title ASC;

-- (b) Số phiếu đăng ký của từng khoá học, bao gồm cả khoá học chưa có phiếu đăng ký nào
SELECT c.id AS course_id, c.title AS course_title, COUNT(r.id) AS registration_count
FROM courses c
LEFT JOIN registrations r ON r.course_id = c.id
GROUP BY c.id, c.title
ORDER BY c.id ASC;

-- (c) Danh sách các thành viên chưa đăng ký khoá học nào
SELECT m.id, m.full_name, m.email
FROM members m
LEFT JOIN registrations r ON r.member_id = m.id
WHERE r.id IS NULL
ORDER BY m.id ASC;
