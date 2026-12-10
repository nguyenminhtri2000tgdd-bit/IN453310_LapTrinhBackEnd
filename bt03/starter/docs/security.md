# Phần 2 — Bảo mật

## 2.1 CORS

Policy `spa` trong `Program.cs` chỉ cho phép origin `http://localhost:5173`, method `GET, POST, PATCH`, header `Content-Type` và expose header `X-Cache`.

Preflight từ origin được phép:

```
$ curl -i -X OPTIONS http://localhost:5003/api/v1/courses/1/registrations \
    -H "Origin: http://localhost:5173" -H "Access-Control-Request-Method: POST" \
    -H "Access-Control-Request-Headers: Content-Type"
HTTP/1.1 204 No Content
Access-Control-Allow-Headers: Content-Type
Access-Control-Allow-Methods: GET,POST,PATCH
Access-Control-Allow-Origin: http://localhost:5173
```

Preflight từ origin lạ:

```
$ curl -i -X OPTIONS http://localhost:5003/api/v1/courses/1/registrations \
    -H "Origin: http://evil.example.com" -H "Access-Control-Request-Method: POST" \
    -H "Access-Control-Request-Headers: Content-Type"
HTTP/1.1 204 No Content
```

Origin lạ không nhận được `Access-Control-Allow-Origin` vì middleware CORS chỉ thêm header khi origin nằm trong danh sách `WithOrigins`; trình duyệt thấy thiếu header nên chặn JavaScript đọc response.

Response thật cho origin hợp lệ có thêm expose header:

```
$ curl -i http://localhost:5003/api/v1/courses -H "Origin: http://localhost:5173"
HTTP/1.1 200 OK
Access-Control-Allow-Origin: http://localhost:5173
Access-Control-Expose-Headers: X-Cache
X-Cache: HIT
```

## 2.2 Rate limiting

Cấu hình: fixed window `writes` = **5 request / 60 giây**, áp cho `POST /api/v1/courses/{courseId}/registrations` và `PATCH /api/v1/registrations/{id}` (`RequireRateLimiting("writes")`). `RejectionStatusCode = 429`, `OnRejected` ghi Problem Details.

Khi gửi 8 POST liên tiếp (sau khi đã dùng 1 lượt trước đó):

```
POST 1 -> 409
POST 2 -> 409
POST 3 -> 409
POST 4 -> 409
POST 5 -> 429
POST 6 -> 429
POST 7 -> 429
POST 8 -> 429
```

Response 429 thật:

```
HTTP/1.1 429 Too Many Requests
Content-Type: application/problem+json

{"title":"Too Many Requests","status":429,"detail":"Only 5 write requests per 60 seconds are allowed.","traceId":"00-db316a24e24d90c15228864fbe6d67c1-49a19dd6ab4c5194-02"}
```

## 2.3 Secret và HTTPS

- Mật khẩu không còn nằm trong `appsettings.json` hay `docker-compose.yml`. Docker đọc `${POSTGRES_PASSWORD}` từ `.env` (đã có trong `.gitignore`); repo chỉ chứa `.env.example` với giá trị giả.
- Connection string của API khi phát triển nằm trong user-secrets:
  `dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=eduhub_bt03;Username=postgres;Password=<secret>"`
  Ở môi trường khác dùng biến môi trường `ConnectionStrings__Default`.
- `UseHsts()` và `UseHttpsRedirection()` chỉ bật khi **không** phải Development (`if (!app.Environment.IsDevelopment())`); Development chạy HTTP thường vì Docker local không có chứng chỉ TLS.

## Vì sao truy vấn tham số chống được SQL injection?

Với truy vấn tham số, câu SQL (`SELECT ... WHERE id = @id`) và giá trị (`@id`) được gửi tới PostgreSQL tách biệt, nên giá trị chỉ được hiểu là dữ liệu chứ không bao giờ là cú pháp SQL. Ví dụ nếu người dùng gửi `memberId = "1; DROP TABLE registrations; --"`, Npgsql truyền nguyên chuỗi đó làm giá trị của `@memberId`; phép so sánh chỉ không khớp dòng nào chứ không chạy `DROP TABLE`. Ngược lại, nếu nối chuỗi kiểu `"... WHERE id = " + input`, phần `; DROP TABLE ...` sẽ trở thành một câu lệnh thật. Ngoài ra endpoint còn nhận kiểu `int`, nên chuỗi độc hại bị từ chối ngay ở bước model binding trước khi tới CSDL.
