namespace Shiny.Web.ViewModels.Chatbot;

/// <summary>Un message de l'historique tel que le navigateur l'envoie. Jamais cru : revalidé côté serveur.</summary>
public sealed class ChatTurn
{
    public string? Role { get; set; }
    public string? Content { get; set; }
}

public sealed class ChatRequestViewModel
{
    public string? Message { get; set; }
    public List<ChatTurn>? History { get; set; }
}

/// <summary>Carte produit affichée sous la réponse : toutes les valeurs viennent de la base, jamais du modèle.</summary>
public sealed class ChatProductCard
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Price { get; set; } = string.Empty;
    public string? OldPrice { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public bool InStock { get; set; }
}

public sealed class ChatResponseViewModel
{
    public bool Ok { get; set; }
    public string? Reply { get; set; }
    public string? Error { get; set; }
    public List<ChatProductCard> Products { get; set; } = [];

    public static ChatResponseViewModel Success(string reply, List<ChatProductCard> products)
        => new() { Ok = true, Reply = reply, Products = products };

    public static ChatResponseViewModel Failure(string error) => new() { Ok = false, Error = error };
}
