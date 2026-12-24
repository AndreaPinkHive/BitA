using MockReceiptGenerator.Models;
using System.Text.RegularExpressions;

namespace MockReceiptGenerator.Services;

public class ReceiptParser
{

    public ReceiptData Parse(string text)
    {
        return new ReceiptData
        {
            FullName = ExtractValue(text, "Nombre:"),
            Identification = ExtractValue(text, "Cédula:"),
            Email = ExtractValue(text, "Correo electrónico:"),
            Cryptocurrency = ExtractValue(text, "Cripto:"),
            UnitPrice = ExtractValue(text, "Valor Unitario en pesos:"),
            Quantity = ExtractValue(text, "Cantidad:"),
            Total = ExtractValue(text, "Total a pagar en pesos:")
        };
    }

    public bool HasRequiredData(ReceiptData data)
    {
        return
            !string.IsNullOrWhiteSpace(data.FullName) &&
            !string.IsNullOrWhiteSpace(data.Identification) &&
            !string.IsNullOrWhiteSpace(data.Email) &&
            !string.IsNullOrWhiteSpace(data.Cryptocurrency) &&
            !string.IsNullOrWhiteSpace(data.UnitPrice) &&
            !string.IsNullOrWhiteSpace(data.Quantity) &&
            !string.IsNullOrWhiteSpace(data.Total);
    }
    private string ExtractValue(string text, string label)
    {
        var pattern = $@"{Regex.Escape(label)}\s*(.*)";
        var match = Regex.Match(text, pattern);

        return match.Success ? match.Groups[1].Value.Trim() : string.Empty;
    }
}