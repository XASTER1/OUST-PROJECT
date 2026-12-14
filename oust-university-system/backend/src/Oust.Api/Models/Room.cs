namespace Oust.Api.Models;

/// <summary>
/// قاعة امتحان: اسم القاعة، الكلية اللي بتستخدمها (من بيانات الجدول)، وسعتها.
/// السعة حقل مخزّن مش ثابت في الكود، عشان تتحدد لكل قاعة على حدة.
/// </summary>
public class Room
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? FacultyId { get; set; }
    public int Capacity { get; set; } = 50;
}
