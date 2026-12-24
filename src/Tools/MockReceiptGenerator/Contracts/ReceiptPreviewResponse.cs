namespace MockReceiptGenerator.Contracts;
using MockReceiptGenerator.Models;
public class ReceiptPreviewResponse
{
    public ReceiptData? Data { get; set; }
    public bool IsValid { get; set; }

    public string Message { get; set; } = string.Empty;
}