using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Shiny.Web.ViewModels.Chatbot;

namespace Shiny.Web.Services.Chatbot;

public enum MessageCheck
{
    Ok,
    Empty,
    TooLong
}

/// <summary>Règles pures du chatbot (validation, historique, extraction de mots-clés) : testables sans base ni réseau.</summary>
public static partial class ChatbotRules
{
    private const int MaxTerms = 5;

    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        // français
        "le","la","les","un","une","des","du","de","et","ou","mais","donc","pour","par","sur","avec","sans","dans","que","qui",
        "quoi","quel","quels","quelle","quelles","est","sont","suis","ai","as","avez","avoir","etre","être","fait","faire",
        "je","tu","il","elle","on","nous","vous","ils","elles","me","te","se","mon","ma","mes","ton","ta","tes","son","sa","ses",
        "ce","cet","cette","ces","au","aux","en","ne","pas","plus","moins","très","tres","bien","peux","peut","veux","voudrais",
        "cherche","chercher","recherche","besoin","aimerais","propose","proposer","conseille","conseiller","montre","montrer",
        "avez-vous","existe","y","a","il","ya","quelque","quelques","chose","produit","produits","article","articles","boutique",
        "site","prix","dt","tnd","dinar","dinars","budget","max","maximum","stock","disponible","promo","promos","promotion",
        "bonjour","bonsoir","salut","coucou","merci","svp","stp","please","hello","hi","hey","ok","oui","non","comment","combien",
        "quand","où","ou","aussi","encore","autre","autres","tout","tous","toute","toutes","comme","si","car","alors","afin",
        // anglais
        "the","and","for","with","you","your","are","have","has","what","which","how","much","can","could","would","want","need",
        "looking","show","any","some","this","that","from","about","price","cheap","best","good"
    };

    public static MessageCheck CheckMessage(string? message, int maxLength)
    {
        var text = Clean(message);
        if (text.Length == 0)
        {
            return MessageCheck.Empty;
        }

        return text.Length > maxLength ? MessageCheck.TooLong : MessageCheck.Ok;
    }

    /// <summary>Retire les caractères de contrôle et espaces superflus ; ne fait aucun encodage HTML (la vue affiche en texte).</summary>
    public static string Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (c is '\n' or '\r' or '\t')
            {
                sb.Append(' ');
            }
            else if (!char.IsControl(c))
            {
                sb.Append(c);
            }
        }

        return Spaces().Replace(sb.ToString(), " ").Trim();
    }

    /// <summary>
    /// Historique à envoyer au modèle : rôles user/assistant uniquement (jamais « system » venant du navigateur),
    /// textes nettoyés et tronqués, derniers messages seulement.
    /// </summary>
    public static List<GroqMessage> BuildHistory(IEnumerable<ChatTurn>? history, ChatbotOptions options)
    {
        var result = new List<GroqMessage>();
        if (history is null)
        {
            return result;
        }

        foreach (var turn in history)
        {
            var role = turn.Role?.Trim().ToLowerInvariant();
            if (role is not ("user" or "assistant"))
            {
                continue;
            }

            var content = Clean(turn.Content);
            if (content.Length == 0)
            {
                continue;
            }

            if (content.Length > options.MaxHistoryMessageLength)
            {
                content = content[..options.MaxHistoryMessageLength];
            }

            result.Add(new GroqMessage(role, content));
        }

        var skip = Math.Max(0, result.Count - Math.Max(0, options.MaxHistoryMessages));
        return result.Skip(skip).ToList();
    }

    /// <summary>Mots utiles de la demande (sans mots vides), au singulier approximatif, pour chercher dans le catalogue.</summary>
    public static IReadOnlyList<string> ExtractTerms(string? message)
    {
        var terms = new List<string>();
        foreach (var raw in NonWord().Split((message ?? string.Empty).ToLowerInvariant()))
        {
            if (raw.Length < 3 || raw.All(char.IsDigit))
            {
                continue;
            }

            var word = raw;
            if (StopWords.Contains(word))
            {
                continue;
            }

            if (word.Length > 4 && (word.EndsWith('s') || word.EndsWith('x')) && !word.EndsWith("ss"))
            {
                word = word[..^1];
            }

            if (!StopWords.Contains(word) && !terms.Contains(word))
            {
                terms.Add(word);
            }

            if (terms.Count == MaxTerms)
            {
                break;
            }
        }

        return terms;
    }

    /// <summary>Budget maximal cité (« moins de 30 dt », « max 25 »), sinon null.</summary>
    public static decimal? ExtractMaxPrice(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return null;
        }

        var match = MaxPrice().Match(message);
        if (!match.Success)
        {
            return null;
        }

        var number = match.Groups["n"].Value.Replace(',', '.');
        return decimal.TryParse(number, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) && value is > 0 and < 100000
            ? value
            : null;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex NonWord();

    [GeneratedRegex(@"(?:moins\s+de|maximum|max|jusqu'?à|under|below|<=?)\s*(?<n>\d+(?:[.,]\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex MaxPrice();
}
