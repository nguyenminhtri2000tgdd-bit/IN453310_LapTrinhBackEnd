# Lệnh kiểm thử API (curl)

<!-- TODO(bt02-3.1): tối thiểu 4 lệnh curl tương ứng 4 chức năng ở docs/api.md, kèm mã trạng thái dự kiến. -->

```bash
# 1) Xem danh sách đăng ký của một khóa học
curl -i http://localhost:5000/api/v1/courses/2/registrations   # 200 OK

# 2) Tạo đăng ký mới (pending)
curl -i -X POST http://localhost:5000/api/v1/courses/2/registrations \
  -H "Content-Type: application/json" \
  -d "{\"memberId\": 4}"   # 201 Created (409 nếu đã đăng ký)

# 3) Xác nhận đăng ký (id=1)
curl -i -X PATCH http://localhost:5000/api/v1/registrations/1/confirm   # 200 OK

# 4) Hủy đăng ký (id=2)
curl -i -X PATCH http://localhost:5000/api/v1/registrations/2/cancel   # 200 OK
```
