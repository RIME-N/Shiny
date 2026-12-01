# Partie 2, lot A — Authentification et rôles : intégration et GitHub

Branche : `feature/p2-auth`. Migration : `AddIdentity`, créée **par A uniquement**.

## 1. Contenu du lot

| Fichier (dans `Shiny.Web/`) | Rôle |
|---|---|
| `Models/Entities/ApplicationUser.cs`, `Gender.cs` | Compte utilisateur et ses informations |
| `Models/Roles.cs`, `Governorates.cs` | Rôles `Admin` / `Client`, liste des 24 gouvernorats |
| `Data/Configurations/ApplicationUserConfiguration.cs` | E-mail unique, longueur du téléphone |
| `Data/Seed/IdentitySeeder.cs` | Création des rôles et du premier administrateur |
| `Extensions/IdentityExtensions.cs` | Politique de mot de passe, blocage, cookie |
| `Services/` | Inscription, comptes désactivés, prénom affiché, messages en français |
| `Validation/` | Date de naissance et gouvernorat |
| `ViewModels/Account/`, `Views/Account/` | Inscription, connexion, accès refusé |
| `Controllers/AccountController.cs` | Actions d'inscription, connexion, déconnexion |
| `Views/Shared/_LoginPartial.cshtml` | Liens du menu selon la connexion |

**Fichiers existants remplacés :** `Program.cs`, `Data/ApplicationDbContext.cs`, `Shiny.Web.csproj`, `Views/Shared/_Layout.cshtml`.

Choix appliqués (propositions du document de répartition, à confirmer ensemble) : date de naissance et sexe facultatifs, compte obligatoire pour acheter. La « région » est un gouvernorat choisi dans une liste. La réinitialisation du mot de passe, facultative dans le cahier des charges, n'est pas incluse.

## 2. Préparer la branche

Fermez l'application en cours d'exécution. Dans le terminal, dans le dossier qui contient `Shiny.slnx` :

```bash
git switch main
git status
git pull
git switch -c feature/p2-auth
```

`git status` doit afficher `working tree clean`. Sinon, enregistrez d'abord vos modifications : les quatre fichiers ci-dessus vont être remplacés.

## 3. Copier les fichiers

1. Décompressez `shiny-p2-lotA.zip` dans un dossier **temporaire**.
2. Copiez les dossiers `Shiny.Web` et `docs` obtenus dans votre dossier du projet (à côté de `Shiny.slnx`).
3. Acceptez **Remplacer les fichiers**. Ne supprimez pas votre dossier `Shiny.Web` : on fusionne les contenus.
4. `git status` doit montrer 4 fichiers modifiés et de nouveaux fichiers.

## 4. Compiler

Dans Visual Studio : clic droit sur la solution > **Restaurer les packages NuGet**, puis **Ctrl+Maj+B**.

Le nouveau paquet est `Microsoft.AspNetCore.Identity.EntityFrameworkCore` **9.0.x** (ne pas passer en 10.x).

## 5. Ajouter le compte administrateur aux secrets

Clic droit sur `Shiny.Web` > **Gérer les secrets utilisateur**. Gardez ce qui existe et ajoutez la section `AdminAccount` (attention à la virgule) :

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "…votre chaîne actuelle…"
  },
  "Database": {
    "ServerVersion": "…votre version…"
  },
  "AdminAccount": {
    "Email": "admin@shiny.tn",
    "Password": "À-remplacer-par-votre-mot-de-passe1!"
  }
}
```

Le mot de passe doit avoir au moins 8 caractères, une majuscule, une minuscule, un chiffre et un caractère spécial.

## 6. Créer et appliquer la migration

**Outils > Gestionnaire de package NuGet > Console du Gestionnaire de package** :

```powershell
Add-Migration AddIdentity -OutputDir Data/Migrations
Update-Database
```

Avant `Update-Database`, ouvrez le fichier `…_AddIdentity.cs` : la méthode `Up` doit créer 7 tables `AspNet…` et ne supprimer aucune table de la partie 1.

## 7. Tester (F5)

Au premier lancement, la fenêtre de sortie affiche `Compte administrateur initial créé`.

| Test | Action | Résultat attendu |
|---|---|---|
| Inscription | **Inscription**, remplir le formulaire | Connexion automatique, « Bonjour, prénom » |
| TC01 | S'inscrire de nouveau avec la même adresse | « Un compte existe déjà avec cette adresse e-mail. » |
| TC02 | Se connecter avec un mauvais mot de passe | « Adresse e-mail ou mot de passe incorrect. » |
| Déconnexion | Cliquer sur **Déconnexion** | Les liens Inscription et Connexion réapparaissent |
| Rôle Admin | Se connecter avec le compte des secrets | Badge **Admin** dans le menu |
| Blocage | 5 mauvais mots de passe sur un compte client | « Trop de tentatives » pendant 5 minutes |
| Base | `SELECT Email, PasswordHash FROM AspNetUsers;` | Mot de passe illisible (haché) |
| Partie 1 | Ouvrir `/Diagnostic` | Toujours 7 catégories |

**TC22** (un client ne peut pas ouvrir l'administration) se teste après la fusion du lot B, qui crée l'espace Admin.

## 8. Envoyer sur GitHub

```bash
git add .
git status
```

Vérifiez : les fichiers `…_AddIdentity.cs`, `…_AddIdentity.Designer.cs` et le *snapshot* sont présents ; aucun `bin/`, `obj/`, `secrets.json` ni mot de passe.

```bash
git commit -m "P2 lot A : Identity, inscription, connexion et rôles"
git push -u origin feature/p2-auth
```

Sur https://github.com/RIME-N/Shiny :

1. **Compare & pull request** (base : `main`, compare : `feature/p2-auth`).
2. Titre : `P2 lot A : authentification et rôles`, puis **Create pull request**.
3. B teste (section 9), puis **Merge pull request**.
4. Chacune ensuite : `git switch main` puis `git pull`.

## 9. Consignes pour B

### a) Relire et tester la branche de A

Enregistrez d'abord votre travail en cours (`git add .` puis `git commit`), puis :

```bash
git fetch
git switch feature/p2-auth
```

Ajoutez **votre** section `AdminAccount` dans vos secrets (section 5), lancez `Update-Database` (**sans** `Add-Migration`), puis les tests de la section 7.

### b) Travailler sur le lot B en parallèle

Vous pouvez commencer le layout tout de suite :

```bash
git switch main
git pull
git switch -c feature/p2-layout-profil
```

Après la fusion du lot A, dans votre branche (travail enregistré) :

```bash
git fetch
git merge origin/main
```

puis `Update-Database`.

- En cas de conflit dans `_Layout.cshtml`, gardez votre design **et** conservez `<partial name="_LoginPartial" />` ainsi que le bloc `TempData["AccountMessage"]`. Vous pouvez restyler `_LoginPartial.cshtml`.
- Ne créez pas de migration dans ce lot.

### c) Ce que le lot A met à votre disposition

**Protéger l'espace Admin** :

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models;

namespace Shiny.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class DashboardController : Controller
{
    public IActionResult Index() => View();
}
```

Dans `Program.cs`, **avant** la route `default` :

```csharp
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();
```

L'espace `Areas/Admin/Views` a besoin de ses propres `_ViewImports.cshtml` et `_ViewStart.cshtml`.

**Pages profil** (`[Authorize]`) :

- utilisateur connecté : `await userManager.GetUserAsync(User)` (`UserManager<ApplicationUser>`) ; ne jamais prendre son identifiant dans l'URL ou le formulaire ;
- champs : `FirstName`, `LastName`, `PhoneNumber`, `ProfileAddress`, `City`, `Region`, `DateOfBirth`, `Gender` ;
- le formulaire passe par un ViewModel, jamais directement par `ApplicationUser` ;
- validations réutilisables : `[Governorate]`, `[BirthDate]`, liste `Governorates.All` ;
- mot de passe : `userManager.ChangePasswordAsync(user, ancien, nouveau)` ;
- après modification du profil ou du mot de passe : `await signInManager.RefreshSignInAsync(user)` ;
- l'administrateur initial n'a ni adresse, ni ville, ni région : prévoir ces valeurs vides.

Test final **TC22** : connectée en cliente, ouvrir `/Admin` doit afficher « Accès refusé ».

## 10. Dépannage

| Problème | Solution |
|---|---|
| `Compte administrateur non créé` | Ajouter la section `AdminAccount` (section 5), relancer |
| `Rôles et administrateur non initialisés` | `Update-Database`, puis relancer l'application |
| Erreur `Initialisation Identity : …` | Le mot de passe admin ne respecte pas la politique |
| `L'adresse administrateur est déjà utilisée` | Mettre une autre adresse dans les secrets |
| `Table 'shiny_db.aspnetusers' doesn't exist` | `Update-Database` |
| Erreur de version `Microsoft.EntityFrameworkCore` | Garder tous les paquets EF et Identity.EntityFrameworkCore en 9.0.x |
