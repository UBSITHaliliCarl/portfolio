using Npgsql;
using NpgsqlTypes;
using portfolio.Models;

namespace portfolio.Data;

public class ProjectRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ProjectRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    private static Project ReadProject(NpgsqlDataReader reader)
    {
        return new Project
        {
            ProjectId = reader.GetInt64(0),
            CourseId = reader.GetInt64(1),
            ProjectTitle = reader.GetString(2),
            Summary = reader.GetString(3),
            RepoUrl = reader.IsDBNull(4) ? null : reader.GetString(4),
            VideoUrl = reader.IsDBNull(5) ? null : reader.GetString(5),
            CreatedAt = DateOnly.FromDateTime(reader.GetDateTime(6)),
            CourseCode = reader.FieldCount > 7 && !reader.IsDBNull(7) ? reader.GetString(7) : null,
            CourseTitle = reader.FieldCount > 8 && !reader.IsDBNull(8) ? reader.GetString(8) : null
        };
    }

    public static List<string> ParseImageUrls(string? rawLines)
    {
        if (string.IsNullOrWhiteSpace(rawLines))
        {
            return new List<string>();
        }

        return rawLines
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
            .Select(line => line.Trim())
            .Where(line => !string.IsNullOrEmpty(line))
            .ToList();
    }

    public async Task<List<Project>> GetAllAsync(long? courseId = null, string? search = null)
    {
        const string sql = @"
            SELECT p.project_id, p.course_id, p.project_title, p.summary,
                   p.repo_url, p.video_url, p.created_at,
                   c.course_code, c.course_title
            FROM portfolio.project p
            INNER JOIN portfolio.course c ON c.course_id = p.course_id
            WHERE (@course_id IS NULL OR p.course_id = @course_id)
              AND (@search IS NULL OR @search = ''
                   OR p.project_title ILIKE @pattern
                   OR p.summary ILIKE @pattern
                   OR c.course_code ILIKE @pattern
                   OR c.course_title ILIKE @pattern)
            ORDER BY c.course_code, p.project_title;";

        var projects = new List<Project>();
        await using var cmd = _dataSource.CreateCommand(sql);

        var trimmedSearch = search?.Trim();
        cmd.Parameters.Add(new NpgsqlParameter("course_id", NpgsqlDbType.Bigint)
        {
            Value = (object?)courseId ?? DBNull.Value
        });
        cmd.Parameters.Add(new NpgsqlParameter("search", NpgsqlDbType.Text)
        {
            Value = (object?)trimmedSearch ?? DBNull.Value
        });
        cmd.Parameters.Add(new NpgsqlParameter("pattern", NpgsqlDbType.Text)
        {
            Value = $"%{trimmedSearch ?? ""}%"
        });

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            projects.Add(ReadProject(reader));
        }

        return projects;
    }

    public async Task<Project?> GetByIdAsync(long id)
    {
        const string sql = @"
            SELECT p.project_id, p.course_id, p.project_title, p.summary,
                   p.repo_url, p.video_url, p.created_at,
                   c.course_code, c.course_title
            FROM portfolio.project p
            INNER JOIN portfolio.course c ON c.course_id = p.course_id
            WHERE p.project_id = @id;";

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        var project = ReadProject(reader);
        await reader.CloseAsync();

        const string imgSql = @"
            SELECT image_id, project_id, image_url, caption
            FROM portfolio.project_image
            WHERE project_id = @id
            ORDER BY image_id;";

        await using var imgCmd = _dataSource.CreateCommand(imgSql);
        imgCmd.Parameters.AddWithValue("id", id);
        await using var imgReader = await imgCmd.ExecuteReaderAsync();

        while (await imgReader.ReadAsync())
        {
            project.Images.Add(new ProjectImage
            {
                ImageId = imgReader.GetInt64(0),
                ProjectId = imgReader.GetInt64(1),
                ImageUrl = imgReader.GetString(2),
                Caption = imgReader.IsDBNull(3) ? null : imgReader.GetString(3)
            });
        }

        project.ImageUrlsText = string.Join(Environment.NewLine, project.Images.Select(i => i.ImageUrl));
        return project;
    }

    // Runs inside one transaction: if any image fails (e.g., duplicate URL -> 23505), everything rolls back.
    public async Task AddWithImagesAsync(Project project)
    {
        var urls = ParseImageUrls(project.ImageUrlsText);

        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        try
        {
            const string insertProjectSql = @"
                INSERT INTO portfolio.project (course_id, project_title, summary, repo_url, video_url)
                VALUES (@course_id, @project_title, @summary, @repo_url, @video_url)
                RETURNING project_id;";

            long newProjectId;
            await using (var cmd = new NpgsqlCommand(insertProjectSql, conn, tx))
            {
                cmd.Parameters.AddWithValue("course_id", project.CourseId);
                cmd.Parameters.AddWithValue("project_title", project.ProjectTitle.Trim());
                cmd.Parameters.AddWithValue("summary", project.Summary.Trim());
                cmd.Parameters.AddWithValue("repo_url", (object?)NullIfEmpty(project.RepoUrl) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("video_url", (object?)NullIfEmpty(project.VideoUrl) ?? DBNull.Value);

                var result = await cmd.ExecuteScalarAsync();
                newProjectId = Convert.ToInt64(result);
            }

            const string insertImgSql = @"
                INSERT INTO portfolio.project_image (project_id, image_url, caption)
                VALUES (@project_id, @image_url, @caption);";

            foreach (var url in urls)
            {
                await using var imgCmd = new NpgsqlCommand(insertImgSql, conn, tx);
                imgCmd.Parameters.AddWithValue("project_id", newProjectId);
                imgCmd.Parameters.AddWithValue("image_url", url);
                imgCmd.Parameters.AddWithValue("caption", DBNull.Value);
                await imgCmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // Updates project fields and replaces its image set inside a single transaction.
    public async Task UpdateWithImagesAsync(Project project)
    {
        var urls = ParseImageUrls(project.ImageUrlsText);

        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        try
        {
            const string updateProjectSql = @"
                UPDATE portfolio.project
                SET course_id = @course_id,
                    project_title = @project_title,
                    summary = @summary,
                    repo_url = @repo_url,
                    video_url = @video_url
                WHERE project_id = @id;";

            await using (var cmd = new NpgsqlCommand(updateProjectSql, conn, tx))
            {
                cmd.Parameters.AddWithValue("id", project.ProjectId);
                cmd.Parameters.AddWithValue("course_id", project.CourseId);
                cmd.Parameters.AddWithValue("project_title", project.ProjectTitle.Trim());
                cmd.Parameters.AddWithValue("summary", project.Summary.Trim());
                cmd.Parameters.AddWithValue("repo_url", (object?)NullIfEmpty(project.RepoUrl) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("video_url", (object?)NullIfEmpty(project.VideoUrl) ?? DBNull.Value);
                await cmd.ExecuteNonQueryAsync();
            }

            const string deleteImgsSql = "DELETE FROM portfolio.project_image WHERE project_id = @id;";
            await using (var delCmd = new NpgsqlCommand(deleteImgsSql, conn, tx))
            {
                delCmd.Parameters.AddWithValue("id", project.ProjectId);
                await delCmd.ExecuteNonQueryAsync();
            }

            const string insertImgSql = @"
                INSERT INTO portfolio.project_image (project_id, image_url, caption)
                VALUES (@project_id, @image_url, @caption);";

            foreach (var url in urls)
            {
                await using var imgCmd = new NpgsqlCommand(insertImgSql, conn, tx);
                imgCmd.Parameters.AddWithValue("project_id", project.ProjectId);
                imgCmd.Parameters.AddWithValue("image_url", url);
                imgCmd.Parameters.AddWithValue("caption", DBNull.Value);
                await imgCmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.project WHERE project_id = @id;";

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", id);

        await cmd.ExecuteNonQueryAsync();
    }

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}