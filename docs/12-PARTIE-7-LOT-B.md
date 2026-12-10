# Partie 7, lot B — Meilleures ventes et suggestions : intégration et GitHub

Branche : `feature/p7-recommandations`. Migration : **aucune** (pas de nouvelle table : ne lancez pas `Add-Migration`).

Ce code a été écrit à partir du dépôt tel qu'il est après le lot A de la partie 7, mais il **n'a pas pu être compilé** avant livraison (pas de SDK .NET dans l'environnement de génération). Si la compilation échoue, envoyez le message d'erreur exact (code `CS…` ou `RZ…` et fichier).

**À faire avant :** les parties 5, 6 et le lot A de la partie 7 sont fusionnés dans `main`.

## 1. Contenu du lot

| Fichier (dans `Shiny.Web/`) | Rôle |
|---|---|
| `Services/Recommendations/IRecommendationService.cs, RecommendationService.cs` | Suggestions d'un client et leur base (achats, achats + best-sellers, best-sellers, nouveautés) |
| `Extensions/RecommendationsExtensions.cs` | `AddShinyRecommendations()` |

**Fichiers existants modifiés :**

| Fichier | Changement |
|---|---|
| `Program.cs` | `builder.Services.AddShinyRecommendations();` |
| `Services/Catalog/CatalogFilter.cs, CatalogQuery.cs` | Tri `Popular` : unités **livrées**, puis nouveauté |
| `Services/Catalog/CatalogService.cs, ICatalogService.cs` | `GetBestSellersAsync` |
| `ViewModels/CatalogIndexViewModel.cs, Views/Catalog/Index.cshtml` | Option de tri « Popularité » (`sort=popular`) |
| `Controllers/HomeController.cs, ViewModels/HomeIndexViewModel.cs, Views/Home/Index.cshtml` | Sections « Meilleures ventes » et « Suggestions » |

### Ce que fait le lot

- **Meilleures ventes** : unités des commandes **livrées** uniquement (même définition d'une vente que le tableau de bord) ; les commandes annulées ou en cours ne comptent pas. Sans aucune vente, la section n'est pas affichée : rien n'est inventé.
- **Tri par popularité** dans le catalogue, combinable avec les filtres et la pagination.
- **Suggestions** (client connecté) : produits actifs, en stock, des catégories déjà achetées, **jamais un produit déjà acheté** ; complétés par les meilleures ventes puis les nouveautés.
- **Titre honnête** : « Suggestions d'après vos achats » seulement si elles viennent de l'historique ; « Pour vous : vos achats et nos meilleures ventes » si mixte ; « Nos meilleures ventes » ou « À découvrir » sinon.

Hors de ce lot : avis (lot A).

## 2. Préparer la branche

Fermez l'application en cours d'exécution. Dans le dossier qui contient `Shiny.slnx` :

```bash
git switch main
git pull
git status
git switch -c feature/p7-recommandations
```

`git status` doit afficher `working tree clean`.

## 3. Copier les fichiers

1. Décompressez `shiny-p7-lotB.zip` dans un dossier **temporaire**.
2. Copiez les dossiers `Shiny.Web` et `docs` obtenus dans votre dossier du projet (à côté de `Shiny.slnx`) et acceptez **Remplacer les fichiers** : on fusionne les contenus, ne supprimez pas votre dossier.
3. `git status` doit montrer **5 fichier(s) modifié(s)** (tableau de la section 1) et les nouveaux fichiers.

Si un des fichiers modifiés a changé sur `main` depuis, ne le remplacez pas : reportez à la main les changements décrits en section 1 (repérés par un commentaire « partie N » dans les fichiers du zip).

## 4. Compiler

Visual Studio : **Ctrl+Maj+B**. Aucun nouveau paquet NuGet.

## 5. Tester (F5)

| Test | Action | Résultat attendu |
|---|---|---|
| Sans vente | Aucune commande livrée : accueil | Pas de « Meilleures ventes » ; visiteur : pas de suggestions |
| Préparation | Faire livrer des commandes (P1 × 3, P2 × 1) via l'administration |  |
| Meilleures ventes | Accueil | P1 avant P2 |
| Annulée ≠ vendue | Annuler une commande contenant P3 | P3 ne monte pas dans les ventes |
| Tri | Catalogue > tri **Popularité** | Produits les plus vendus d'abord ; combinable avec filtre de catégorie et pagination |
| Suggestions (historique) | Client ayant acheté P1 (catégorie Lèvres) | « Suggestions d'après vos achats » : produits de Lèvres sauf P1 |
| Suggestions (sans achat) | Nouveau client | « Nos meilleures ventes » (ou « À découvrir » sans ventes) |
| Rupture | Mettre un produit suggéré à stock 0 | Il disparaît des suggestions |
| Visiteur | Déconnectée, accueil | Pas de section Suggestions, best-sellers visibles |

## 6. Envoyer sur GitHub

```bash
git add .
git status
```

Vérifiez : les fichiers de la section 1, ce guide ; aucun `bin/`, `obj/`, `secrets.json`, mot de passe ni image de `wwwroot/images/products`.

```bash
git commit -m "P7 lot B : meilleures ventes, tri par popularite, suggestions"
git push -u origin feature/p7-recommandations
```

Sur https://github.com/RIME-N/Shiny : **Compare & pull request** (base `main`), titre `P7 lot B : meilleures ventes, tri par popularite, suggestions`, **Create pull request**. L'autre teste puis **Merge pull request** ; chacune fait ensuite `git switch main` puis `git pull`.
