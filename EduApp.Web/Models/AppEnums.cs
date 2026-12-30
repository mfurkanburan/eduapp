using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

namespace EduApp.Web.Models;

// Kullanıcı rollerinin adlarını tutar.
public static class ApplicationRoles
{
    public const string Student = "Student";
    public const string Instructor = "Instructor";
    public const string Admin = "Admin";
    public const string InstructorOrAdmin = Instructor + "," + Admin;
}

// Rozetlerin veri tabanındaki numaralarını tutar.
public static class BadgeIds
{
    public const int FirstLesson = 1;
    public const int TenLessons = 2;
    public const int FirstCourse = 3;
    public const int FiveCourses = 4;
}

// Kurs seviyelerini tanımlar.
public enum CourseLevel
{
    Beginner = 1,
    Intermediate = 2,
    Advanced = 3
}

public static class CourseLevelExtensions
{
    // Kurs seviyesinin Türkçe adını döndürür.
    public static string ToDisplayName(this CourseLevel level)
    {
        return level switch
        {
            CourseLevel.Beginner => "Başlangıç",
            CourseLevel.Intermediate => "Orta",
            CourseLevel.Advanced => "İleri",
            _ => "Bilinmiyor"
        };
    }
}

// Ders türlerini tanımlar.
public enum LessonType
{
    Text = 1,
    Material = 2,
    Video = 3
}

public static class LessonTypeExtensions
{
    // Ders türünün Türkçe adını döndürür.
    public static string ToDisplayName(this LessonType type)
    {
        return type switch
        {
            LessonType.Text => "Ders",
            LessonType.Material => "Materyal",
            LessonType.Video => "Video",
            _ => "Bilinmiyor"
        };
    }
}

// Kayıt olurken seçilebilen rolleri tanımlar.
public enum RegistrationRole
{
    Student = 1,
    Instructor = 2
}

// Kategori silme işleminin sonuçlarını tanımlar.
public enum CategoryDeleteResult
{
    Deleted = 1,
    NotFound = 2,
    HasCourses = 3
}

// Kursa kayıt işleminin sonuçlarını tanımlar.
public enum EnrollmentResult
{
    Enrolled = 1,
    AlreadyEnrolled = 2,
    CourseNotFound = 3
}

// Ders tamamlama işleminin sonuçlarını tanımlar.
public enum LessonProgressResult
{
    Completed = 1,
    AlreadyCompleted = 2,
    LessonNotFound = 3,
    NotEnrolled = 4
}

public static class AppExtensions
{
    // Kullanıcının kursu yönetme yetkisi olup olmadığını kontrol eder.
    public static bool CanManageCourse(this ClaimsPrincipal user, Course course)
    {
        if (user.IsInRole(ApplicationRoles.Admin)) return true;
        if (!user.IsInRole(ApplicationRoles.Instructor)) return false;

        string? currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return !string.IsNullOrWhiteSpace(currentUserId) && course.InstructorId == currentUserId;
    }

    // Identity hata kodunu Türkçe mesaja çevirir.
    public static string ToTurkishMessage(this IdentityError error)
    {
        return error.Code switch
        {
            "PasswordMismatch" => "Mevcut parolanız yanlış.",
            "PasswordTooShort" => "Parola en az 8 karakter olmalıdır.",
            "PasswordRequiresDigit" => "Parola en az bir rakam içermelidir.",
            "PasswordRequiresLower" => "Parola en az bir küçük harf içermelidir.",
            "PasswordRequiresUpper" => "Parola en az bir büyük harf içermelidir.",
            "DuplicateEmail" => "Bu e-posta adresi zaten kayıtlı.",
            "DuplicateUserName" => "Bu e-posta adresi zaten kayıtlı.",
            "InvalidEmail" => "Geçerli bir e-posta adresi giriniz.",
            _ => error.Description
        };
    }
}