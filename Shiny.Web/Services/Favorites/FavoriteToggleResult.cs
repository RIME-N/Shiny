using Shiny.Web.Services.Carts;

namespace Shiny.Web.Services.Favorites;

public sealed record FavoriteToggleResult(bool Succeeded, bool IsFavorite, int Count, CartMessageType Type, string Message);
