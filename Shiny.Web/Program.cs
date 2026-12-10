using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// --- Base de données MySQL ---
// La chaîne de connexion vient des "User Secrets" en local (voir docs/01-CONFIGURATION.md).
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Chaîne de connexion 'DefaultConnection' absente. Voir docs/01-CONFIGURATION.md, étape 4.");
}

var serverVersion = new MySqlServerVersion(
    Version.Parse(builder.Configuration["Database:ServerVersion"] ?? "8.4.0"));

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(connectionString, serverVersion));

// --- Comptes, rôles et cookie de connexion (partie 2) ---
builder.Services.AddShinyIdentity();


// --- Administration du catalogue : images produits (partie 3, lot A) ---
builder.Services.AddCatalogAdmin();

// --- Catalogue public et contact (partie 3, Étudiant B) ---
builder.Services.AddShinyCatalog(builder.Configuration);
builder.Services.AddShinyPricing();   // partie 5 : soldes (avant le panier et les favoris)

// --- Panier (partie 4, lot A) ---
builder.Services.AddShinyCart();
builder.Services.AddShinyFavoritesAndPromo();

// --- Commande et validation (partie 6, lot A) ---
builder.Services.AddShinyOrders();
builder.Services.AddShinyOrderTracking();

// --- Avis et notes (partie 7, lot A) ---
builder.Services.AddShinyReviews();

// --- Meilleures ventes et suggestions (partie 7, lot B) ---
builder.Services.AddShinyRecommendations();

// --- Tableau de bord (partie 8, lot A) ---
builder.Services.AddShinyDashboard();

// --- Clients, journal des stocks (partie 8, lot B) ---
builder.Services.AddShinyCustomers();
builder.Services.AddShinyStockJournal();

// --- Messagerie administrateur (partie 9, lot A) ---
builder.Services.AddShinyContactAdmin();

// --- Chatbot Shiny Beauty Assistant (Groq) ---
builder.Services.AddShinyChatbot(builder.Configuration);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Pages 404 / 403 aux couleurs du site (partie 3).
app.UseStatusCodePagesWithReExecute("/Home/StatusPage", "?code={0}");

app.UseHttpsRedirection();
// Sert les images téléversées pendant l'exécution (partie 3, lot A) :
// MapStaticAssets ne connaît que les fichiers présents à la compilation.
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication(); // doit précéder UseAuthorization
app.UseRateLimiter();
app.UseAuthorization();

app.MapStaticAssets();
// --- Area Admin (partie 2, Étudiant B) : doit précéder la route par défaut ---
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Crée les rôles et l'administrateur initial s'ils manquent.
await app.SeedIdentityAsync();

// Produits de démonstration (Développement seulement, voir appsettings.Development.json).
await app.SeedDemoCatalogAsync();
await app.SeedDemoPromoCodesAsync();


app.Run();
