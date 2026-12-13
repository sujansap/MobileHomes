using MobileHomes.Domain.Residents;

namespace MobileHomes.Application.Import;

/// <summary>A problem in one cell. <see cref="Code"/> is translated by the UI.</summary>
public sealed record ImportRowError(int Row, string Column, string Code);

/// <summary>A lot that is left unchanged, with the reason as a code.</summary>
public sealed record ImportSkippedLot(int LotNumber, string Code);

/// <summary>A value found in "Facturen ontvangen" and what it becomes.</summary>
public sealed record ImportBillingValue(string Value, BillingPreference Preference, int Count);

/// <summary>What an import will do (preview) or has done.</summary>
/// <param name="LotCount">Lots that get occupants, including <paramref name="NewLotCount"/>.</param>
/// <param name="RepeatedNames">Names on more than one row; each row becomes its own resident.</param>
/// <param name="IgnoredColumns">Columns in the file the import does not know.</param>
public sealed record ImportResult(
    int ResidentCount,
    int LotCount,
    int NewLotCount,
    IReadOnlyList<ImportRowError> Errors,
    IReadOnlyList<ImportSkippedLot> SkippedLots,
    IReadOnlyList<ImportBillingValue> BillingValues,
    IReadOnlyList<string> RepeatedNames,
    IReadOnlyList<string> IgnoredColumns);
