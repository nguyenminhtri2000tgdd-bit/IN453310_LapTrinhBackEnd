using Npgsql;

record RegistrationDto(int Id, int MemberId, int CourseId, string Status);
record CreateRegistrationRequest(int MemberId);

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        var connectionString = builder.Configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
        builder.Services.AddNpgsqlDataSource(connectionString);
        builder.Services.AddProblemDetails();
        var app = builder.Build();
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        app.MapGet("/api/v1/courses/{courseId:int}/registrations", async (int courseId, NpgsqlDataSource db) =>
        {
            await using var conn = await db.OpenConnectionAsync();
            await using (var check = new NpgsqlCommand("SELECT 1 FROM courses WHERE id=@courseId", conn))
            {
                check.Parameters.AddWithValue("courseId", courseId);
                if (await check.ExecuteScalarAsync() is null) return Results.Problem(title: "Not Found", detail: "Course not found.", statusCode: 404);
            }
            var list = new List<RegistrationDto>();
            await using (var cmd = new NpgsqlCommand("SELECT id,member_id,course_id,status FROM registrations WHERE course_id=@courseId ORDER BY id", conn))
            {
                cmd.Parameters.AddWithValue("courseId", courseId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync()) list.Add(new RegistrationDto(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetString(3)));
            }
            return Results.Ok(list);
        });

        app.MapPost("/api/v1/courses/{courseId:int}/registrations", async (int courseId, CreateRegistrationRequest req, NpgsqlDataSource db) =>
        {
            await using var conn = await db.OpenConnectionAsync();
            await using (var c1 = new NpgsqlCommand("SELECT 1 FROM courses WHERE id=@courseId", conn))
            {
                c1.Parameters.AddWithValue("courseId", courseId);
                if (await c1.ExecuteScalarAsync() is null) return Results.Problem(title: "Not Found", detail: "Course not found.", statusCode: 404);
            }
            await using (var c2 = new NpgsqlCommand("SELECT 1 FROM members WHERE id=@memberId", conn))
            {
                c2.Parameters.AddWithValue("memberId", req.MemberId);
                if (await c2.ExecuteScalarAsync() is null) return Results.Problem(title: "Not Found", detail: "Member not found.", statusCode: 404);
            }
            try
            {
                await using var cmd = new NpgsqlCommand("INSERT INTO registrations(member_id,course_id,status) VALUES(@memberId,@courseId,'pending') RETURNING id,member_id,course_id,status", conn);
                cmd.Parameters.AddWithValue("memberId", req.MemberId);
                cmd.Parameters.AddWithValue("courseId", courseId);
                await using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                {
                    var dto = new RegistrationDto(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetString(3));
                    return Results.Created("/api/v1/registrations/" + dto.Id, dto);
                }
                return Results.Problem(title: "Internal Server Error", detail: "Could not create.", statusCode: 500);
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                return Results.Problem(title: "Conflict", detail: "Member already registered for this course.", statusCode: 409);
            }
        });

        app.MapPatch("/api/v1/registrations/{id:int}/confirm", async (int id, NpgsqlDataSource db) =>
        {
            await using var conn = await db.OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand("UPDATE registrations SET status='confirmed' WHERE id=@id RETURNING id,member_id,course_id,status", conn);
            cmd.Parameters.AddWithValue("id", id);
            await using var r = await cmd.ExecuteReaderAsync();
            if (await r.ReadAsync()) return Results.Ok(new RegistrationDto(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetString(3)));
            return Results.Problem(title: "Not Found", detail: "Registration not found.", statusCode: 404);
        });

        app.MapPatch("/api/v1/registrations/{id:int}/cancel", async (int id, NpgsqlDataSource db) =>
        {
            await using var conn = await db.OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand("UPDATE registrations SET status='cancelled' WHERE id=@id RETURNING id,member_id,course_id,status", conn);
            cmd.Parameters.AddWithValue("id", id);
            await using var r = await cmd.ExecuteReaderAsync();
            if (await r.ReadAsync()) return Results.Ok(new RegistrationDto(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetString(3)));
            return Results.Problem(title: "Not Found", detail: "Registration not found.", statusCode: 404);
        });

        app.Run();
    }
}