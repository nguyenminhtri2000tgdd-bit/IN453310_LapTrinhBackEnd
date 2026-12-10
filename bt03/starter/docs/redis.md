# Phần 1.1 — Redis bằng Docker và redis-cli

Cách dựng: `docker compose up -d redis` (image `redis:7`, cổng `6379`). Trên máy mình cổng 5432 đã có PostgreSQL local nên chỉ chạy Redis qua compose; PostgreSQL của bài chạy ở cổng 5433.

## Lệnh đã chạy và kết quả

Chạy trong `redis-cli` (qua `docker exec eduhub-bt03-redis-1 redis-cli`):

| Lệnh | Kết quả | Ý nghĩa |
|---|---|---|
| `PING` | `PONG` | Server Redis còn sống |
| `SET demo:key hello` | `OK` | Ghi một key chuỗi |
| `GET demo:key` | `hello` | Đọc lại đúng giá trị |
| `EXPIRE demo:key 100` | `1` | Đặt hạn sống 100 giây (1 = đặt được) |
| `TTL demo:key` | `100` | Còn đúng 100 giây |
| `TTL demo:key` (sau 3 giây) | `97` | TTL tự đếm ngược |
| `SET demo:short value EX 5` | `OK` | Ghi key có hạn 5 giây |
| `TTL demo:short` | `5` | Còn 5 giây |
| `GET demo:short` (sau 6 giây) | *(nil)* | Key đã hết hạn, không còn giá trị |
| `TTL demo:short` (sau 6 giây) | `-2` | Key không còn tồn tại |
| `INCR counter` | `1` | Tạo counter = 1 |
| `INCR counter` | `2` | Tăng lên 2 |
| `DEL counter` | `1` | Xoá 1 key |
| `GET counter` | *(nil)* | Key đã bị xoá |
| `TTL counter` | `-2` | Key không tồn tại |

Ghi chú: `TTL` trả `-1` khi key còn nhưng không có hạn, `-2` khi key không tồn tại.

## Key của API trong Redis

Sau khi gọi `GET /api/v1/courses` (lần đầu trả `X-Cache: MISS`):

```
> SCAN 0 MATCH eduhub:*
1) "0"
2) 1) "eduhub:courses:list"
> TYPE eduhub:courses:list
hash
> TTL eduhub:courses:list
60
> HGETALL eduhub:courses:list
1) "data"
2) "[{\"Id\":1,\"Title\":\"L\\u1EADp tr\\u00ECnh Web\",\"Capacity\":40,\"Registered\":4}, ...]"
3) "sldexp"
4) "-1"
5) "absexp"
6) "639322132127351506"
```

`IDistributedCache` của ASP.NET Core lưu mỗi entry dưới dạng hash: field `data` chứa JSON của danh sách khoá học, `absexp` là hạn tuyệt đối (ticks), `sldexp` là hạn trượt (-1 = không dùng). Tiền tố `eduhub:` nhờ `InstanceName` trong `Program.cs`, nên key thật là `eduhub:courses:list`; TTL 60 giây do `CourseService` đặt.

Sau một `POST` thành công:

```
> EXISTS eduhub:courses:list
0
```

Key đã bị xoá (`InvalidateAsync`), nên `GET` kế tiếp trả `X-Cache: MISS` và key được tạo lại.

Ảnh chụp: `docs/images/redis-cli.png`, `docs/images/x-cache.png`.
