using EduApp.Web.Data;
using EduApp.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EduApp.Web.Services;

public class CurriculumService
{
    private readonly ApplicationDbContext _context;

    public CurriculumService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Bölüm işlemleri

    // Bölümü kursu ve dersleriyle birlikte getirir.
    public async Task<CourseSection?> GetCourseSectionByIdAsync(int id)
    {
        return await _context.CourseSections
            .Include(section => section.Course)
            .Include(section => section.Lessons)
            .AsNoTracking()
            .FirstOrDefaultAsync(section => section.Id == id);
    }

    // Kursa eklenecek yeni bölümün sıra numarasını bulur.
    public async Task<int> GetNextSectionOrderAsync(int courseId)
    {
        int? maximumOrder = await _context.CourseSections
            .Where(section => section.CourseId == courseId)
            .MaxAsync(section => (int?)section.Order);

        return (maximumOrder ?? 0) + 1;
    }

    // Yeni bölümü veri tabanına ekler.
    public async Task CreateCourseSectionAsync(CourseSection courseSection)
    {
        _context.CourseSections.Add(courseSection);
        await _context.SaveChangesAsync();
    }

    // Bölümün başlığını ve sırasını günceller.
    public async Task UpdateCourseSectionAsync(CourseSection courseSection)
    {
        List<CourseSection> sections = await _context.CourseSections
            .Where(section => section.CourseId == courseSection.CourseId)
            .OrderBy(section => section.Order)
            .ThenBy(section => section.Id)
            .ToListAsync();

        CourseSection? existingSection = sections.FirstOrDefault(section => section.Id == courseSection.Id);

        if (existingSection is null) return;

        existingSection.Title = courseSection.Title;

        if (existingSection.Order == courseSection.Order)
        {
            await _context.SaveChangesAsync();
            return;
        }

        sections.Remove(existingSection);

        int targetIndex = Math.Clamp(courseSection.Order - 1, 0, sections.Count);
        sections.Insert(targetIndex, existingSection);

        await SaveSectionOrderAsync(sections);
    }

    // Bölümü siler ve kalan bölümleri yeniden sıralar.
    public async Task<bool> DeleteCourseSectionAsync(int id)
    {
        CourseSection? section = await _context.CourseSections
            .FirstOrDefaultAsync(s => s.Id == id);

        if (section is null) return false;

        int courseId = section.CourseId;

        _context.CourseSections.Remove(section);
        await _context.SaveChangesAsync();

        await ReorderCourseSectionsAsync(courseId);

        return true;
    }

    // Kursun bölümlerini 1'den başlayarak yeniden sıralar.
    public async Task ReorderCourseSectionsAsync(int courseId)
    {
        List<CourseSection> sections = await _context.CourseSections
            .Where(section => section.CourseId == courseId)
            .OrderBy(section => section.Order)
            .ThenBy(section => section.Id)
            .ToListAsync();

        if (sections.Count == 0) return;

        await SaveSectionOrderAsync(sections);
    }

    // Bölüm sırasını, numaralar çakışmadan iki adımda kaydeder.
    private async Task SaveSectionOrderAsync(List<CourseSection> sections)
    {
        await using IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync();

        for (int i = 0; i < sections.Count; i++)
        {
            sections[i].Order = -(i + 1);
        }

        await _context.SaveChangesAsync();

        for (int i = 0; i < sections.Count; i++)
        {
            sections[i].Order = i + 1;
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    // Ders işlemleri

    // Dersi bölümü ve kursuyla birlikte getirir.
    public async Task<Lesson?> GetLessonByIdAsync(int lessonId)
    {
        return await _context.Lessons
            .Include(lesson => lesson.CourseSection)
            .ThenInclude(section => section!.Course)
            .AsNoTracking()
            .FirstOrDefaultAsync(lesson => lesson.Id == lessonId);
    }

    // Bölüme eklenecek yeni dersin sıra numarasını bulur.
    public async Task<int> GetNextOrderAsync(int sectionId)
    {
        int? maximumOrder = await _context.Lessons
            .Where(lesson => lesson.CourseSectionId == sectionId)
            .MaxAsync(lesson => (int?)lesson.Order);

        return (maximumOrder ?? 0) + 1;
    }

    // Yeni dersi veri tabanına ekler.
    public async Task CreateLessonAsync(Lesson lesson)
    {
        _context.Lessons.Add(lesson);
        await _context.SaveChangesAsync();
    }

    // Dersin bilgilerini ve sırasını günceller.
    public async Task UpdateLessonAsync(Lesson lesson)
    {
        List<Lesson> lessons = await _context.Lessons
            .Where(l => l.CourseSectionId == lesson.CourseSectionId)
            .OrderBy(l => l.Order)
            .ThenBy(l => l.Id)
            .ToListAsync();

        Lesson? existingLesson = lessons.FirstOrDefault(l => l.Id == lesson.Id);

        if (existingLesson is null) return;

        existingLesson.Title = lesson.Title;
        existingLesson.Content = lesson.Content;
        existingLesson.MaterialPath = lesson.MaterialPath;
        existingLesson.VideoUrl = lesson.VideoUrl;

        if (existingLesson.Order == lesson.Order)
        {
            await _context.SaveChangesAsync();
            return;
        }

        lessons.Remove(existingLesson);

        int targetIndex = Math.Clamp(lesson.Order - 1, 0, lessons.Count);
        lessons.Insert(targetIndex, existingLesson);

        await SaveLessonOrderAsync(lessons);
    }

    // Dersi siler ve kalan dersleri yeniden sıralar.
    public async Task<bool> DeleteLessonAsync(int id)
    {
        Lesson? lesson = await _context.Lessons
            .FirstOrDefaultAsync(l => l.Id == id);

        if (lesson is null) return false;

        int sectionId = lesson.CourseSectionId;

        _context.Lessons.Remove(lesson);
        await _context.SaveChangesAsync();

        await ReorderLessonsAsync(sectionId);

        return true;
    }

    // Bölümün derslerini 1'den başlayarak yeniden sıralar.
    public async Task ReorderLessonsAsync(int sectionId)
    {
        List<Lesson> lessons = await _context.Lessons
            .Where(lesson => lesson.CourseSectionId == sectionId)
            .OrderBy(lesson => lesson.Order)
            .ThenBy(lesson => lesson.Id)
            .ToListAsync();

        if (lessons.Count == 0) return;

        await SaveLessonOrderAsync(lessons);
    }

    // Ders sırasını, numaralar çakışmadan iki adımda kaydeder.
    private async Task SaveLessonOrderAsync(List<Lesson> lessons)
    {
        await using IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync();

        for (int i = 0; i < lessons.Count; i++)
        {
            lessons[i].Order = -(i + 1);
        }

        await _context.SaveChangesAsync();

        for (int i = 0; i < lessons.Count; i++)
        {
            lessons[i].Order = i + 1;
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}