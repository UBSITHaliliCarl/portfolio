using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Npgsql;
using portfolio.Data;
using portfolio.Models;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;

namespace portfolio.Controllers;

[Authorize]
public class EditorController : Controller
{
    private static readonly Regex ImageUrlRegex = new(@"^https?://[^\s]+$", RegexOptions.Compiled);
    private static readonly Regex VideoUrlRegex = new(
        @"^(https?://(www\.)?(youtube\.com/(watch\?v=|shorts/)|youtu\.be/)[A-Za-z0-9_-]{11}([?&].*)?)?$",
        RegexOptions.Compiled);
    private static readonly Regex CourseCodeRegex = new(@"^[A-Z]{2,6}[0-9]{1,4}[A-Z0-9-]*$", RegexOptions.Compiled);

    private readonly CourseRepository _courses;
    private readonly ProjectRepository _projects;
    private readonly ProjectImageRepository _images;

    public EditorController(CourseRepository courses, ProjectRepository projects, ProjectImageRepository images)
    {
        _courses = courses;
        _projects = projects;
        _images = images;
    }

    // Editor Dashboard
    public async Task<IActionResult> Index()
    {
        ViewBag.Courses = await _courses.GetAllAsync();
        ViewBag.Projects = await _projects.GetAllAsync();
        return View();
    }

    // ---------------- COURSES ----------------

    public IActionResult CreateCourse() => View(new Course());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCourse(Course course)
    {
        ValidateCourseServerSide(course);
        if (!ModelState.IsValid)
        {
            return View(course);
        }

        try
        {
            await _courses.AddAsync(course);
            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex)
        {
            ModelState.AddModelError("", MapPostgresError(ex, "course"));
            return View(course);
        }
    }

    public async Task<IActionResult> EditCourse(long id)
    {
        var course = await _courses.GetByIdAsync(id);
        if (course == null)
        {
            return NotFound();
        }
        return View(course);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCourse(Course course)
    {
        ValidateCourseServerSide(course);
        if (!ModelState.IsValid)
        {
            return View(course);
        }

        try
        {
            await _courses.UpdateAsync(course);
            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex)
        {
            ModelState.AddModelError("", MapPostgresError(ex, "course"));
            return View(course);
        }
    }

    public async Task<IActionResult> DeleteCourse(long id)
    {
        var course = await _courses.GetByIdAsync(id);
        if (course == null)
        {
            return NotFound();
        }
        return View(course);
    }

    [HttpPost, ActionName("DeleteCourse")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCourseConfirmed(long id)
    {
        try
        {
            await _courses.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex)
        {
            var course = await _courses.GetByIdAsync(id);
            if (course == null)
            {
                return NotFound();
            }
            ModelState.AddModelError("", MapPostgresError(ex, "course"));
            return View("DeleteCourse", course);
        }
    }

    // ---------------- PROJECTS (TRANSACTIONAL WITH IMAGES) ----------------

    public async Task<IActionResult> CreateProject()
    {
        await PopulateCoursesDropdownAsync();
        return View(new Project());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProject(Project project)
    {
        ValidateProjectServerSide(project);
        if (!ModelState.IsValid)
        {
            await PopulateCoursesDropdownAsync();
            return View(project);
        }

        try
        {
            await _projects.AddWithImagesAsync(project);
            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex)
        {
            ModelState.AddModelError(nameof(project.ImageUrlsText), MapPostgresError(ex, "project"));
            await PopulateCoursesDropdownAsync();
            return View(project);
        }
    }

    public async Task<IActionResult> EditProject(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project == null)
        {
            return NotFound();
        }

        await PopulateCoursesDropdownAsync();
        return View(project);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProject(Project project)
    {
        ValidateProjectServerSide(project);
        if (!ModelState.IsValid)
        {
            await PopulateCoursesDropdownAsync();
            return View(project);
        }

        try
        {
            await _projects.UpdateWithImagesAsync(project);
            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex)
        {
            ModelState.AddModelError(nameof(project.ImageUrlsText), MapPostgresError(ex, "project"));
            await PopulateCoursesDropdownAsync();
            return View(project);
        }
    }

    public async Task<IActionResult> DeleteProject(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project == null)
        {
            return NotFound();
        }
        return View(project);
    }

    [HttpPost, ActionName("DeleteProject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProjectConfirmed(long id)
    {
        try
        {
            await _projects.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex)
        {
            var project = await _projects.GetByIdAsync(id);
            if (project == null)
            {
                return NotFound();
            }
            ModelState.AddModelError("", MapPostgresError(ex, "project"));
            return View("DeleteProject", project);
        }
    }

    // ---------------- INDIVIDUAL PROJECT IMAGES ----------------

    public async Task<IActionResult> ManageImages(long projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);
        if (project == null)
        {
            return NotFound();
        }

        ViewBag.Project = project;
        var imgs = await _images.GetByProjectIdAsync(projectId);
        return View(imgs);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddImage(ProjectImage image)
    {
        if (!ImageUrlRegex.IsMatch(image.ImageUrl?.Trim() ?? ""))
        {
            ModelState.AddModelError(nameof(image.ImageUrl), "Each image URL must start with http:// or https:// without spaces.");
        }

        if (!ModelState.IsValid)
        {
            var project = await _projects.GetByIdAsync(image.ProjectId);
            if (project == null) return NotFound();
            ViewBag.Project = project;
            return View("ManageImages", await _images.GetByProjectIdAsync(image.ProjectId));
        }

        try
        {
            await _images.AddAsync(image);
            return RedirectToAction(nameof(ManageImages), new { projectId = image.ProjectId });
        }
        catch (PostgresException ex)
        {
            var project = await _projects.GetByIdAsync(image.ProjectId);
            if (project == null) return NotFound();
            ViewBag.Project = project;
            ModelState.AddModelError("", MapPostgresError(ex, "image"));
            return View("ManageImages", await _images.GetByProjectIdAsync(image.ProjectId));
        }
    }

    public async Task<IActionResult> EditImage(long id)
    {
        var img = await _images.GetByIdAsync(id);
        if (img == null)
        {
            return NotFound();
        }
        return View(img);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditImage(ProjectImage image)
    {
        if (!ImageUrlRegex.IsMatch(image.ImageUrl?.Trim() ?? ""))
        {
            ModelState.AddModelError(nameof(image.ImageUrl), "Image URL must start with http:// or https:// without spaces.");
        }

        if (!ModelState.IsValid)
        {
            return View(image);
        }

        try
        {
            await _images.UpdateAsync(image);
            return RedirectToAction(nameof(ManageImages), new { projectId = image.ProjectId });
        }
        catch (PostgresException ex)
        {
            ModelState.AddModelError("", MapPostgresError(ex, "image"));
            return View(image);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteImage(long id, long projectId)
    {
        try
        {
            await _images.DeleteAsync(id);
            return RedirectToAction(nameof(ManageImages), new { projectId });
        }
        catch (PostgresException ex)
        {
            TempData["Error"] = MapPostgresError(ex, "image");
            return RedirectToAction(nameof(ManageImages), new { projectId });
        }
    }

    // ---------------- HELPERS ----------------

    private async Task PopulateCoursesDropdownAsync()
    {
        var courses = await _courses.GetAllAsync();
        ViewBag.CourseOptions = courses
            .Select(c => new SelectListItem($"{c.CourseCode} — {c.CourseTitle}", c.CourseId.ToString()))
            .ToList();
    }

    private void ValidateCourseServerSide(Course course)
    {
        var normalizedCode = (course.CourseCode ?? "").Trim().ToUpperInvariant();
        if (!string.IsNullOrEmpty(normalizedCode) && !CourseCodeRegex.IsMatch(normalizedCode))
        {
            ModelState.AddModelError(nameof(course.CourseCode), "Course code must match pattern like DBMWEB1.");
        }
    }

    private void ValidateProjectServerSide(Project project)
    {
        var video = (project.VideoUrl ?? "").Trim();
        if (!string.IsNullOrEmpty(video) && !VideoUrlRegex.IsMatch(video))
        {
            ModelState.AddModelError(nameof(project.VideoUrl), "Video URL must be a valid YouTube link.");
        }

        var lines = ProjectRepository.ParseImageUrls(project.ImageUrlsText);
        for (var i = 0; i < lines.Count; i++)
        {
            if (!ImageUrlRegex.IsMatch(lines[i]))
            {
                ModelState.AddModelError(nameof(project.ImageUrlsText),
                    $"Line {i + 1} is not a valid image URL: '{lines[i]}'.");
            }
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var url in lines)
        {
            if (!seen.Add(url))
            {
                ModelState.AddModelError(nameof(project.ImageUrlsText),
                    $"Duplicate image URL detected ('{url}'). Nothing was saved.");
                break;
            }
        }
    }

    private static string MapPostgresError(PostgresException ex, string context)
    {
        return ex.SqlState switch
        {
            "23503" => context == "course"
                ? "Cannot delete this course because one or more projects still reference it (foreign key constraint)."
                : "Referenced record does not exist or cannot be removed due to related records.",
            "23505" => context == "course"
                ? "A course with that course code already exists."
                : "Duplicate value detected (such as a repeated image URL or duplicate project title in the same course). Transaction rolled back.",
            "23514" => "One or more values failed a database check rule (such as units range, course code format, or URL format).",
            _ => $"Database error ({ex.SqlState}): {ex.MessageText}"
        };
    }
}

