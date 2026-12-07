namespace SiberVarlik.Core.Exceptions;

/// <summary>
/// İş kuralları veya girdi doğrulaması başarısız olduğunda fırlatılan özel istisna.
/// </summary>
public class DogrulamaException : Exception
{
    public DogrulamaException(string message) : base(message) { }
}

/// <summary>
/// İstenen kayıt veritabanında bulunamadığında fırlatılan özel istisna.
/// </summary>
public class KayitBulunamadiException : Exception
{
    public KayitBulunamadiException(string entityName, int id)
        : base($"{entityName} (ID: {id}) bulunamadı.") { }
}

/// <summary>
/// Alan veya güvenlik iş kuralları ihlal edildiğinde fırlatılan özel istisna.
/// </summary>
public class IsKuraliException : Exception
{
    public IsKuraliException(string message) : base(message) { }
}
