namespace EduApp.Web.Models;

// Hata sayfasında gösterilecek bilgiyi tutar.
public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
