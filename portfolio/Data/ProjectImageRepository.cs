using Microsoft.AspNetCore.Mvc;
using Npgsql;
using portfolio.Models;
using System.Diagnostics;

namespace portfolio.Data;

public class ProjectImageRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ProjectImageRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<List<ProjectImage>> GetByProjectIdAsync(long projectId)
    {
        const string sql = @"
            SELECT image_id, project_id, image_url, caption
            FROM portfolio.project_image
            WHERE project_id = @project_id
            ORDER BY image_id;";

        var list = new List<ProjectImage>();
        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("project_id", projectId);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new ProjectImage
            {
                ImageId = reader.GetInt64(0),
                ProjectId = reader.GetInt64(1),
                ImageUrl = reader.GetString(2),
                Caption = reader.IsDBNull(3) ? null : reader.GetString(3)
            });
        }

        return list;
    }

    public async Task<ProjectImage?> GetByIdAsync(long id)
    {
        const string sql = @"
            SELECT image_id, project_id, image_url, caption
            FROM portfolio.project_image
            WHERE image_id = @id;";

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new ProjectImage
        {
            ImageId = reader.GetInt64(0),
            ProjectId = reader.GetInt64(1),
            ImageUrl = reader.GetString(2),
            Caption = reader.IsDBNull(3) ? null : reader.GetString(3)
        };
    }

    public async Task AddAsync(ProjectImage image)
    {
        const string sql = @"
            INSERT INTO portfolio.project_image (project_id, image_url, caption)
            VALUES (@project_id, @image_url, @caption);";

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("project_id", image.ProjectId);
        cmd.Parameters.AddWithValue("image_url", image.ImageUrl.Trim());
        cmd.Parameters.AddWithValue("caption", (object?)image.Caption?.Trim() ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateAsync(ProjectImage image)
    {
        const string sql = @"
            UPDATE portfolio.project_image
            SET image_url = @image_url,
                caption = @caption
            WHERE image_id = @id;";

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", image.ImageId);
        cmd.Parameters.AddWithValue("image_url", image.ImageUrl.Trim());
        cmd.Parameters.AddWithValue("caption", (object?)image.Caption?.Trim() ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.project_image WHERE image_id = @id;";

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", id);

        await cmd.ExecuteNonQueryAsync();
    }
}
