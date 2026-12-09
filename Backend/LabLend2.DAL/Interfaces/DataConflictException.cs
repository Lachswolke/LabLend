namespace LabLend2.DAL.Interfaces;

/// <summary>Providerunabhängiger Konflikt bei einer Datenbankoperation.</summary>
public sealed class DataConflictException(Exception innerException, string message = "Datenbankkonflikt: Geschäftsregel, Referenz oder parallele Änderung.")
    : Exception(message, innerException)
{
}
