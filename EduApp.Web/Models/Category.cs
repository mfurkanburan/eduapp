namespace EduApp.Web.Models;

// Kurs kategorisini tutar.
public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<Course> Courses { get; set; } = new List<Course>();
}