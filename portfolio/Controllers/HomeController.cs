
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using portfolio.Data;
using portfolio.Models;

namespace portfolio.Controllers;

public class HomeController : Controller
{
    private readonly CourseRepository _courses;
    private readonly ProjectRepository _projects;

    public HomeController(CourseRepository courses, ProjectRepository projects)
    {
        _courses = courses;
        _projects = projects;
    }

    // Viewer Home: shows courses and projects with search & course filter
    public async Task<IActionResult> Index(long? courseId, string? q)
    {
        var courses = await _courses.GetAllAsync();
        var projects = await _projects.GetAllAsync(courseId, q);

        foreach (var proj in projects)
        {
            var full = await _projects.GetByIdAsync(proj.ProjectId);
            if (full != null)
            {
                proj.Images = full.Images;
            }
        }

        ViewBag.Courses = courses;
        ViewBag.SelectedCourseId = courseId;
        ViewBag.SearchQuery = q ?? "";

        return View(projects);
    }

    // Viewer Project Detail: shows full description, images, repo link, and embedded YouTube video
    public async Task<IActionResult> Project(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project == null)
        {
            return NotFound();
        }

        return View(project);
    }

    [Route("/Home/StatusCode")]
    public IActionResult StatusCode(int code)
    {
        if (code == 404)
        {
            return NotFound();
        }
        ViewBag.StatusCode = code;
        return View("Error");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}