using EduHub.Api.Contracts;
using Npgsql;
using NpgsqlTypes;

namespace EduHub.Api.Endpoints;

public static class RegistrationEndpoints
{
    private static readonly HashSet<string> ValidQueryStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "pending",
        "confirmed",
        "cancelled"
    };

    private static readonly HashSet<string> ValidTargetStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "confirmed",
        "cancelled"
    };

    public static IEndpointRouteBuilder MapRegistrationEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1");

        api.MapGet("/courses/{courseId:int}/registrations", GetCourseRegistrationsAsync)
            .WithName("GetCourseRegistrations");

        api.MapPost("/courses/{courseId:int}/registrations", CreateRegistrationAsync)
            .WithName("CreateRegistration");

        api.MapGet("/registrations/{registrationId:int}", GetRegistrationByIdAsync)
            .WithName("GetRegistrationById");

        api.MapPatch("/registrations/{registrationId:int}", UpdateRegistrationStatusAsync)
            .WithName("UpdateRegistrationStatus");

        return app;
    }

    private static async Task<IResult> GetCourseRegistrationsAsync(
        int courseId,
        string? status,
        NpgsqlDataSource dataSource,
        HttpContext httpContext,
        CancellationToken ct)
    {
        if (courseId <= 0)
        {
            return ProblemResult(
                StatusCodes.Status400BadRequest,
                "invalid-course-id",
                "Invalid Course ID",
                "Course ID must be a positive integer.",
                httpContext.Request.Path);
        }

        string? normalizedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            normalizedStatus = status.Trim().ToLowerInvariant();
            if (!ValidQueryStatuses.Contains(normalizedStatus))
            {
                return ProblemResult(
                    StatusCodes.Status400BadRequest,
                    "invalid-status-filter",
                    "Invalid Status Filter",
                    "Status filter must be one of: pending, confirmed, cancelled.",
                    httpContext.Request.Path);
            }
        }

        await using var conn = await dataSource.OpenConnectionAsync(ct);

        await using (var existsCmd = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM courses WHERE id = @courseId);", conn))
        {
            existsCmd.Parameters.AddWithValue("courseId", courseId);
            var exists = (bool)(await existsCmd.ExecuteScalarAsync(ct) ?? false);
            if (!exists)
            {
                return ProblemResult(
                    StatusCodes.Status404NotFound,
                    "course-not-found",
                    "Course Not Found",
                    $"Course {courseId} does not exist.",
                    httpContext.Request.Path);
            }
        }

        const string sql = """
            SELECT r.id, r.course_id, r.member_id, m.full_name, m.email, r.status, r.created_at, r.updated_at
            FROM registrations r
            INNER JOIN members m ON m.id = r.member_id
            WHERE r.course_id = @courseId
              AND (@status IS NULL OR r.status = @status)
            ORDER BY r.id ASC;
            """;

        var items = new List<CourseRegistrationItem>();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("courseId", courseId);
        cmd.Parameters.Add(new NpgsqlParameter("status", NpgsqlDbType.Varchar)
        {
            Value = (object?)normalizedStatus ?? DBNull.Value
        });

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            items.Add(new CourseRegistrationItem(
                Id: reader.GetInt32(0),
                CourseId: reader.GetInt32(1),
                MemberId: reader.GetInt32(2),
                MemberFullName: reader.GetString(3),
                MemberEmail: reader.GetString(4),
                Status: reader.GetString(5),
                CreatedAt: reader.GetFieldValue<DateTimeOffset>(6),
                UpdatedAt: reader.GetFieldValue<DateTimeOffset>(7)));
        }

        return Results.Ok(items);
    }

    private static async Task<IResult> GetRegistrationByIdAsync(
        int registrationId,
        NpgsqlDataSource dataSource,
        HttpContext httpContext,
        CancellationToken ct)
    {
        if (registrationId <= 0)
        {
            return ProblemResult(
                StatusCodes.Status400BadRequest,
                "invalid-registration-id",
                "Invalid Registration ID",
                "Registration ID must be a positive integer.",
                httpContext.Request.Path);
        }

        const string sql = """
            SELECT id, member_id, course_id, status, created_at, updated_at
            FROM registrations
            WHERE id = @registrationId;
            """;

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("registrationId", registrationId);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return ProblemResult(
                StatusCodes.Status404NotFound,
                "registration-not-found",
                "Registration Not Found",
                $"Registration {registrationId} does not exist.",
                httpContext.Request.Path);
        }

        return Results.Ok(ReadRegistration(reader));
    }

    private static async Task<IResult> CreateRegistrationAsync(
        int courseId,
        CreateRegistrationRequest request,
        NpgsqlDataSource dataSource,
        HttpContext httpContext,
        CancellationToken ct)
    {
        if (courseId <= 0)
        {
            return ProblemResult(
                StatusCodes.Status400BadRequest,
                "invalid-course-id",
                "Invalid Course ID",
                "Course ID must be a positive integer.",
                httpContext.Request.Path);
        }

        if (request.MemberId <= 0)
        {
            return ProblemResult(
                StatusCodes.Status400BadRequest,
                "invalid-member-id",
                "Invalid Member ID",
                "Field 'memberId' must be a positive integer.",
                httpContext.Request.Path);
        }

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        try
        {
            int capacity;
            await using (var courseCmd = new NpgsqlCommand(
                "SELECT capacity FROM courses WHERE id = @courseId FOR UPDATE;", conn, tx))
            {
                courseCmd.Parameters.AddWithValue("courseId", courseId);
                var result = await courseCmd.ExecuteScalarAsync(ct);
                if (result is null)
                {
                    return ProblemResult(
                        StatusCodes.Status404NotFound,
                        "course-not-found",
                        "Course Not Found",
                        $"Course {courseId} does not exist.",
                        httpContext.Request.Path);
                }

                capacity = Convert.ToInt32(result);
            }

            await using (var memberCmd = new NpgsqlCommand(
                "SELECT EXISTS (SELECT 1 FROM members WHERE id = @memberId);", conn, tx))
            {
                memberCmd.Parameters.AddWithValue("memberId", request.MemberId);
                var memberExists = (bool)(await memberCmd.ExecuteScalarAsync(ct) ?? false);
                if (!memberExists)
                {
                    return ProblemResult(
                        StatusCodes.Status404NotFound,
                        "member-not-found",
                        "Member Not Found",
                        $"Member {request.MemberId} does not exist.",
                        httpContext.Request.Path);
                }
            }

            await using (var dupCmd = new NpgsqlCommand(
                "SELECT EXISTS (SELECT 1 FROM registrations WHERE member_id = @memberId AND course_id = @courseId);",
                conn, tx))
            {
                dupCmd.Parameters.AddWithValue("memberId", request.MemberId);
                dupCmd.Parameters.AddWithValue("courseId", courseId);
                var duplicate = (bool)(await dupCmd.ExecuteScalarAsync(ct) ?? false);
                if (duplicate)
                {
                    return ProblemResult(
                        StatusCodes.Status409Conflict,
                        "duplicate-registration",
                        "Duplicate Registration",
                        $"Member {request.MemberId} is already registered for course {courseId}.",
                        httpContext.Request.Path);
                }
            }

            await using (var countCmd = new NpgsqlCommand(
                "SELECT COUNT(*) FROM registrations WHERE course_id = @courseId AND status <> 'cancelled';",
                conn, tx))
            {
                countCmd.Parameters.AddWithValue("courseId", courseId);
                var activeCount = Convert.ToInt64(await countCmd.ExecuteScalarAsync(ct) ?? 0L);
                if (activeCount >= capacity)
                {
                    return ProblemResult(
                        StatusCodes.Status409Conflict,
                        "course-capacity-exceeded",
                        "Course Capacity Exceeded",
                        $"Course {courseId} has reached its maximum capacity of {capacity}.",
                        httpContext.Request.Path);
                }
            }

            const string insertSql = """
                INSERT INTO registrations (member_id, course_id, status)
                VALUES (@memberId, @courseId, 'pending')
                RETURNING id, member_id, course_id, status, created_at, updated_at;
                """;

            RegistrationResponse created;
            await using (var insertCmd = new NpgsqlCommand(insertSql, conn, tx))
            {
                insertCmd.Parameters.AddWithValue("memberId", request.MemberId);
                insertCmd.Parameters.AddWithValue("courseId", courseId);

                await using var reader = await insertCmd.ExecuteReaderAsync(ct);
                await reader.ReadAsync(ct);
                created = ReadRegistration(reader);
            }

            await tx.CommitAsync(ct);

            return Results.Created($"/api/v1/registrations/{created.Id}", created);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            await tx.RollbackAsync(ct);
            return ProblemResult(
                StatusCodes.Status409Conflict,
                "duplicate-registration",
                "Duplicate Registration",
                $"Member {request.MemberId} is already registered for course {courseId}.",
                httpContext.Request.Path);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            await tx.RollbackAsync(ct);
            return ProblemResult(
                StatusCodes.Status404NotFound,
                "related-resource-not-found",
                "Related Resource Not Found",
                "The specified course or member does not exist.",
                httpContext.Request.Path);
        }
    }

    private static async Task<IResult> UpdateRegistrationStatusAsync(
        int registrationId,
        UpdateRegistrationStatusRequest request,
        NpgsqlDataSource dataSource,
        HttpContext httpContext,
        CancellationToken ct)
    {
        if (registrationId <= 0)
        {
            return ProblemResult(
                StatusCodes.Status400BadRequest,
                "invalid-registration-id",
                "Invalid Registration ID",
                "Registration ID must be a positive integer.",
                httpContext.Request.Path);
        }

        var targetStatus = request.Status?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(targetStatus) || !ValidTargetStatuses.Contains(targetStatus))
        {
            return ProblemResult(
                StatusCodes.Status400BadRequest,
                "invalid-status",
                "Invalid Status",
                "Target status must be either 'confirmed' or 'cancelled'.",
                httpContext.Request.Path);
        }

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        string currentStatus;
        await using (var selectCmd = new NpgsqlCommand(
            "SELECT status FROM registrations WHERE id = @registrationId FOR UPDATE;", conn, tx))
        {
            selectCmd.Parameters.AddWithValue("registrationId", registrationId);
            var result = await selectCmd.ExecuteScalarAsync(ct);
            if (result is null)
            {
                return ProblemResult(
                    StatusCodes.Status404NotFound,
                    "registration-not-found",
                    "Registration Not Found",
                    $"Registration {registrationId} does not exist.",
                    httpContext.Request.Path);
            }

            currentStatus = (string)result;
        }

        if (!IsAllowedTransition(currentStatus, targetStatus))
        {
            return ProblemResult(
                StatusCodes.Status409Conflict,
                "invalid-status-transition",
                "Invalid Status Transition",
                $"Cannot transition registration {registrationId} from '{currentStatus}' to '{targetStatus}'.",
                httpContext.Request.Path);
        }

        const string updateSql = """
            UPDATE registrations
            SET status = @status, updated_at = CURRENT_TIMESTAMP
            WHERE id = @registrationId
            RETURNING id, member_id, course_id, status, created_at, updated_at;
            """;

        RegistrationResponse updated;
        await using (var updateCmd = new NpgsqlCommand(updateSql, conn, tx))
        {
            updateCmd.Parameters.AddWithValue("status", targetStatus);
            updateCmd.Parameters.AddWithValue("registrationId", registrationId);

            await using var reader = await updateCmd.ExecuteReaderAsync(ct);
            await reader.ReadAsync(ct);
            updated = ReadRegistration(reader);
        }

        await tx.CommitAsync(ct);

        return Results.Ok(updated);
    }

    private static bool IsAllowedTransition(string currentStatus, string targetStatus) =>
        (currentStatus, targetStatus) switch
        {
            ("pending", "confirmed") => true,
            ("pending", "cancelled") => true,
            ("confirmed", "cancelled") => true,
            _ => false
        };

    private static RegistrationResponse ReadRegistration(NpgsqlDataReader reader) =>
        new(
            Id: reader.GetInt32(0),
            MemberId: reader.GetInt32(1),
            CourseId: reader.GetInt32(2),
            Status: reader.GetString(3),
            CreatedAt: reader.GetFieldValue<DateTimeOffset>(4),
            UpdatedAt: reader.GetFieldValue<DateTimeOffset>(5));

    private static IResult ProblemResult(
        int statusCode,
        string problemSlug,
        string title,
        string detail,
        PathString instance) =>
        Results.Problem(
            type: $"https://eduhub.example.com/problems/{problemSlug}",
            title: title,
            statusCode: statusCode,
            detail: detail,
            instance: instance.Value);
}
