namespace FoodEmolite.Application.DTOs.Email;

public class EmailAttachment
{
    public string FileName { get; set; } = string.Empty;

    public byte[] Content { get; set; } = Array.Empty<byte>();
}
