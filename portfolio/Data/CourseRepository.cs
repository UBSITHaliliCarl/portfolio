using Npgsql;
using portfolio.Models;

namespace portfolio.Data;

public class CourseRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public CourseRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    private static Course ReadCourse(NpgsqlDataReader reader)
    {
        return new Course
        {
            CourseId = reader.GetInt64(0),
            CourseCode = reader.GetString(1),
            CourseTitle = reader.GetString(2),
            TermTaken = reader.GetString(3),
            Units = reader.GetDecimal(4),
            Description = reader.IsDBNull(5) ? null : reader.GetString(5)
        };
    }

    public async Task<List<Course>> GetAllAsync()
    {
        const string sql = @"
            SELECT course_id, course_code, course_title, term_taken, units, description
            FROM portfolio.course
            ORDER BY course_code;";

        var courses = new List<Course>();
        await using var cmd = _dataSource.CreateCommand(sql);
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            courses.Add(ReadCourse(reader));
        }

        return courses;
    }

    public async Task<Course?> GetByIdAsync(long id)
    {
        const string sql = @"
            SELECT course_id, course_code, course_title, term_taken, units, description
            FROM portfolio.course
            WHERE course_id = @id;";

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadCourse(reader) : null;
    }

    public async Task AddAsync(Course course)
    {
        const string sql = @"
            INSERT INTO portfolio.course (course_code, course_title, term_taken, units, description)
            VALUES (@course_code, @course_title, @term_taken, @units, @description);";

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("course_code", course.CourseCode.Trim().ToUpperInvariant());
        cmd.Parameters.AddWithValue("course_title", course.CourseTitle.Trim());
        cmd.Parameters.AddWithValue("term_taken", course.TermTaken.Trim());
        cmd.Parameters.AddWithValue("units", course.Units);
        cmd.Parameters.AddWithValue("description", (object?)course.Description?.Trim() ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateAsync(Course course)
    {
        const string sql = @"
            UPDATE portfolio.course
            SET course_code = @course_code,
                course_title = @course_title,
                term_taken = @term_taken,
                units = @units,
                description = @description
            WHERE course_id = @id;";

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", course.CourseId);
        cmd.Parameters.AddWithValue("course_code", course.CourseCode.Trim().ToUpperInvariant());
        cmd.Parameters.AddWithValue("course_title", course.CourseTitle.Trim());
        cmd.Parameters.AddWithValue("term_taken", course.TermTaken.Trim());
        cmd.Parameters.AddWithValue("units", course.Units);
        cmd.Parameters.AddWithValue("description", (object?)course.Description?.Trim() ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.course WHERE course_id = @id;";

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", id);

        await cmd.ExecuteNonQueryAsync();
    }
}