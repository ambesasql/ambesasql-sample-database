using System.Globalization;
using System.Text;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// The e-mail of a person, made from the name without accents, on a domain reserved for examples (example.com, .example), so that no
/// address of the data belongs to anybody; a number follows the name when it is already taken.
/// </summary>
public static class EmailAddresses
{
    public static string Make(string firstName, string lastName, string domain, HashSet<string> usedEmails)
    {
        string localPart = WithoutAccents(firstName) + "." + WithoutAccents(lastName);
        string email = localPart + "@" + domain;
        int suffix = 2;
        while (usedEmails.Contains(email))
        {
            email = localPart + suffix + "@" + domain;
            suffix++;
        }
        usedEmails.Add(email);
        return email;
    }

    private static string WithoutAccents(string name)
    {
        StringBuilder plainName = new StringBuilder();
        foreach (char character in name.Normalize(NormalizationForm.FormD).ToLowerInvariant())
        {
            if (character >= 'a' && character <= 'z')
            {
                plainName.Append(character);
            }
            else if (character == ' ' || character == '-')
            {
                plainName.Append('-');
            }
            else if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                plainName.Append('x');
            }
        }
        string plainNameText = plainName.ToString();
        return plainNameText;
    }
}
