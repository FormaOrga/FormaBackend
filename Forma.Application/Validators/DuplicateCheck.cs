namespace Forma.Application.Validators;

internal static class DuplicateCheck
{
    public static bool HasDuplicates<T>(IEnumerable<T> values) =>
        values.GroupBy(v => v).Any(g => g.Count() > 1);

    // The repeated values as text, so an error message can name them.
    public static string Repeated<T>(IEnumerable<T> values) =>
        string.Join(", ", values.GroupBy(v => v).Where(g => g.Count() > 1).Select(g => g.Key));
}