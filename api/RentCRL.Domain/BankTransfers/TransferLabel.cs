using System.Globalization;
using System.Text;

namespace RentCRL.Domain.BankTransfers
{
    // Banks change the case of labels and drop accents and hyphens: names are compared without them
    public static class TransferLabel
    {
        // Whole words only: "Martin" is not in "MARTINEZ"
        public static bool ContainsName(string label, string name)
        {
            var normalizedName = Normalize(name);
            return normalizedName.Length > 0 && $" {Normalize(label)} ".Contains($" {normalizedName} ", StringComparison.Ordinal);
        }

        private static string Normalize(string value)
        {
            var words = new StringBuilder();
            foreach (var character in (value ?? string.Empty).Normalize(NormalizationForm.FormD))
            {
                if (char.IsLetterOrDigit(character))
                    words.Append(char.ToUpperInvariant(character));
                else if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                    words.Append(' ');
            }

            return string.Join(' ', words.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
