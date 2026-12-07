# Thiết kế REST API — registrations

<!-- TODO(bt02-2.1): hoàn thiện bảng. URI dùng danh từ số nhiều, không chứa động từ. -->

| Chức năng | Method | URI | Mã thành công | Mã lỗi có thể gặp |
|---|---|---|---|---|
| Xem danh sách đăng ký của một khoá học | GET | `/api/v1/courses/{courseId}/registrations` | 200 OK | 404 Not Found (không tồn tại course) |
| Tạo đăng ký | POST | `/api/v1/courses/{courseId}/registrations` | 201 Created | 400 Bad Request, 404 Not Found, 409 Conflict |
| Xác nhận đăng ký | PATCH | `/api/v1/registrations/{id}/confirm` | 200 OK | 404 Not Found, 409 Conflict (trạng thái không hợp lệ) |
| Huỷ đăng ký | PATCH | `/api/v1/registrations/{id}/cancel` | 200 OK | 404 Not Found, 409 Conflict (trạng thái không hợp lệ) |

## JSON mẫu cho chức năng tạo đăng ký

<!-- TODO(bt02-2.2): request, response thành công (201) và response lỗi trùng đăng ký (409, Problem Details RFC 9457). -->

### Request

```json
{
  "memberId": 1
}
```

### Response thành công (201 Created)

`Location: /api/v1/registrations/{id}` (tùy triển khai) hoặc `Location: /api/v1/courses/{courseId}/registrations/{id}`. Ví dụ body:

```json
{
  "id": 7,
  "memberId": 1,
  "courseId": 2,
  "status": "pending"
}
```

### Response lỗi trùng đăng ký (409 Conflict, RFC 9457 Problem Details)

```json
{
  "type": "https://httpstatuses.io/409",
  "title": "Conflict",
  "status": 409,
  "detail": "Member already registered for this course."
}
```
