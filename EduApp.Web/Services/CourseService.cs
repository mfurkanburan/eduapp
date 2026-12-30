using System.Globalization;
using EduApp.Web.Data;
using EduApp.Web.Models;
using EduApp.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EduApp.Web.Services;

public class CourseService
{
    private readonly ApplicationDbContext _context;

    public CourseService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Yeni kursu veri tabanına ekler.
    public async Task CreateCourseAsync(Course course)
    {
        _context.Courses.Add(course);
        await _context.SaveChangesAsync();
    }

    // Kursu bölümleri, dersleri ve gereksinimleriyle birlikte getirir.
    public async Task<Course?> GetCourseByIdAsync(int id)
    {
        return await _context.Courses
            .Include(c => c.Category)
            .Include(c => c.Instructor)
            .Include(c => c.Requirements)
            .Include(c => c.Sections)
            .ThenInclude(s => s.Lessons)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    // Kurs bilgilerini ve gereksinimlerini günceller.
    public async Task<bool> UpdateCourseAsync(Course course)
    {
        Course? existingCourse = await _context.Courses
            .Include(c => c.Requirements)
            .FirstOrDefaultAsync(c => c.Id == course.Id);

        if (existingCourse is null) return false;

        existingCourse.Title = course.Title;
        existingCourse.Description = course.Description;
        existingCourse.CategoryId = course.CategoryId;
        existingCourse.Level = course.Level;
        existingCourse.CoverImagePath = course.CoverImagePath;

        _context.CourseRequirements.RemoveRange(existingCourse.Requirements);

        existingCourse.Requirements = course.Requirements;

        await _context.SaveChangesAsync();
        
        return true;
    }

    // Kursu veri tabanından siler.
    public async Task<bool> DeleteCourseAsync(int id)
    {
        Course? course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == id);
        
        if (course is null) return false;

        _context.Courses.Remove(course);

        await _context.SaveChangesAsync();

        return true;
    }

    // Kursları arama ve filtrelere göre sayfalayarak getirir.
    public async Task<PagedCoursesResult> GetAllCoursesAsync(
        string? search,
        int? categoryId,
        CourseLevel? level,
        int page,
        int pageSize)
    {
        IQueryable<Course> query = _context.Courses
            .Include(c => c.Category)
            .Include(c => c.Instructor)
            .AsNoTracking();

        if (categoryId.HasValue)
        {
            query = query.Where(c => c.CategoryId == categoryId.Value);
        }

        if (level.HasValue)
        {
            query = query.Where(c => c.Level == level.Value);
        }

        query = query.OrderByDescending(c => c.CreatedAt);

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();

            List<Course> filteredCourses = (await query.ToListAsync())
                .Where(c =>
                    ContainsTurkish(c.Title, term) ||
                    ContainsTurkish(c.Category?.Name, term) ||
                    ContainsTurkish(c.Instructor?.FullName, term))
                .ToList();

            int totalPages = (int)Math.Ceiling(filteredCourses.Count / (double)pageSize);

            return new PagedCoursesResult
            {
                TotalPages = totalPages,
                Courses = filteredCourses
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList()
            };
        }

        int totalCourses = await query.CountAsync();
        int pages = (int)Math.Ceiling(totalCourses / (double)pageSize);

        List<Course> courses = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedCoursesResult
        {
            TotalPages = pages,
            Courses = courses
        };
    }

    private static readonly CompareInfo TurkishCompare = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;

    // Türkçe büyük-küçük harf farkını gözetmeden metin içinde arama yapar.
    private static bool ContainsTurkish(string? source, string term)
    {
        return !string.IsNullOrWhiteSpace(source)
            && TurkishCompare.IndexOf(source, term, CompareOptions.IgnoreCase) >= 0;
    }

    // Silinecek kursu bölümleri ve dersleriyle birlikte getirir.
    public async Task<Course?> GetCourseForDeleteAsync(int id)
    {
        return await _context.Courses
            .Include(c => c.Sections)
            .ThenInclude(s => s.Lessons)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    // Eğitmenin kurslarını bölüm, ders ve öğrenci sayılarıyla getirir.
    public async Task<List<InstructorCourseViewModel>> GetInstructorCoursesAsync(string instructorId)
    {
        return await _context.Courses
            .AsNoTracking()
            .Where(c => c.InstructorId == instructorId)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new InstructorCourseViewModel
            {
                Id = c.Id,
                Title = c.Title,
                CategoryName = c.Category != null ? c.Category.Name : "Kategori bulunamadı",
                Level = c.Level,
                CoverImagePath = c.CoverImagePath,
                CreatedAt = c.CreatedAt,
                SectionCount = c.Sections.Count,
                LessonCount = c.Sections.SelectMany(s => s.Lessons).Count(),
                StudentCount = c.Enrollments.Count
            })
            .ToListAsync();
    }

    // Yönetici paneli için toplam sayıları ve tüm kursları getirir.
    public async Task<AdminDashboardViewModel> GetAdminDashboardAsync()
    {
        List<AdminCourseItemViewModel> courses = await _context.Courses
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new AdminCourseItemViewModel
            {
                Id = c.Id,
                Title = c.Title,
                CategoryName = c.Category != null ? c.Category.Name : "Kategori bulunamadı",
                InstructorName = c.Instructor != null
                    ? c.Instructor.FirstName + " " + c.Instructor.LastName
                    : "Eğitmen atanmamış",
                Level = c.Level,
                SectionCount = c.Sections.Count,
                LessonCount = c.Sections.SelectMany(s => s.Lessons).Count(),
                StudentCount = c.Enrollments.Count,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync();

        return new AdminDashboardViewModel
        {
            TotalCourseCount = courses.Count,
            TotalCategoryCount = await _context.Categories.AsNoTracking().CountAsync(),
            TotalUserCount = await _context.Users.AsNoTracking().CountAsync(),
            TotalEnrollmentCount = await _context.Enrollments.AsNoTracking().CountAsync(),
            Courses = courses
        };
    }

    // Ana sayfa için son kursları, kategorileri ve toplam sayıları getirir.
    public async Task<HomeViewModel> GetHomePageDataAsync()
    {
        List<CourseListItemViewModel> latestCourses = await _context.Courses
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .Take(6)
            .Select(c => new CourseListItemViewModel
            {
                Id = c.Id,
                Name = c.Title,
                Description = c.Description,
                CategoryName = c.Category != null ? c.Category.Name : "Kategori bulunamadı",
                Level = c.Level,
                CoverImagePath = c.CoverImagePath,
                CreatedAt = c.CreatedAt,
                InstructorName = c.Instructor != null
                    ? c.Instructor.FirstName + " " + c.Instructor.LastName
                    : "Eğitmen atanmamış",
                InstructorProfileImagePath = c.Instructor != null ? c.Instructor.ProfileImagePath : null
            })
            .ToListAsync();

        List<CategoryListItemViewModel> categories = await _context.Categories
            .AsNoTracking()
            .OrderByDescending(c => c.Courses.Count)
            .ThenBy(c => c.Name)
            .Take(8)
            .Select(c => new CategoryListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                CourseCount = c.Courses.Count
            })
            .ToListAsync();

        return new HomeViewModel
        {
            TotalCourseCount = await _context.Courses.AsNoTracking().CountAsync(),
            TotalCategoryCount = await _context.Categories.AsNoTracking().CountAsync(),
            TotalLessonCount = await _context.Lessons.AsNoTracking().CountAsync(),
            Categories = categories,
            LatestCourses = latestCourses
        };
    }
}