using EduApp.Web.Models.Identity;

namespace EduApp.Web.Models;

// Öğrencinin tamamladığı dersi tutar.
public class LessonProgress
{
    public int Id { get; set; }
    public string StudentId { get; set; } = "";
    public ApplicationUser? Student { get; set; }
    public int LessonId { get; set; }
    public Lesson? Lesson { get; set; }
    public DateTime CompletedAt { get; set; }
}