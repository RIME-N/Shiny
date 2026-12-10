# Partie 5, lot A — Soldes : intégration et GitHub

Branche : `feature/p5-soldes`. Migration : `AddProductDiscounts`, créée **par une seule personne à la fois**, après avoir récupéré `main`.

Ce code a été écrit à partir du dépôt tel qu'il est après la partie 4 (lots A et B, commit `dddf03f`), mais il **n'a pas pu être compilé** avant livraison (pas de SDK .NET dans l'environnement de génération). Si la compilation échoue, envoyez le message d'erreur exact (code `CS…` ou `RZ…` et fichier).

**À faire avant :** les parties 1 à 4 sont fusionnées dans `main`.

## 1. Contenu du lot

| Fichier (dans `Shiny.Web/`) | Rôle |
|---|---|
| `Models/Entities/ProductDiscount.cs` | Solde d'un produit : type (pourcentage / montant), valeur, période, actif |
| `Data/Configurations/ProductDiscountConfiguration.cs` | Précision des montants, index, contraintes valeur > 0 et fin ≥ début |
| `Services/Pricing/PriceRules.cs` | Règles pures : application de la réduction, % affiché, chevauchement, statut (à venir / en cours / expirée), plafond 90 % |
| `Services/Pricing/IPriceService.cs, PriceService.cs` | Solde actif d'un lot de produits (prix recalculé côté serveur) |
| `Services/Pricing/IDiscountAdminService.cs, DiscountAdminService.cs` | Liste, création, modification, activation, suppression des soldes (refus des chevauchements et des prix négatifs) |
| `Extensions/PricingExtensions.cs` | `AddShinyPricing()` |
| `Services/Catalog/ProductViewFactory.cs` | Fabrique des cartes et de la fiche avec prix soldés |
| `ViewModels/Pricing/DiscountViewModels.cs` | Formulaires et listes d'administration |
| `Areas/Admin/Controllers/DiscountsController.cs, Areas/Admin/Views/Discounts/*` | Gestion admin des soldes |
| `Views/Shared/_RemoveIcon.cshtml` | Icône corbeille du nouveau bouton Retirer |

**Fichiers existants modifiés :**

| Fichier | Changement |
|---|---|
| `Program.cs` | `builder.Services.AddShinyPricing();` |
| `Models/Entities/Product.cs` | Collection `Discounts` |
| `Services/Catalog/ProductMapper.cs, CatalogFilter.cs, CatalogQuery.cs, CatalogService.cs, ICatalogService.cs` | Prix barré, % de réduction, filtre « en promotion », tri/filtre sur le prix réellement affiché |
| `Controllers/CatalogController.cs, HomeController.cs` | Action `Sales` (page Soldes) ; accueil avec soldes |
| `ViewModels/CatalogIndexViewModel.cs, HomeIndexViewModel.cs, ProductCardViewModel.cs` | Champs de soldes |
| `Views/Catalog/Index.cshtml, Details.cshtml, Views/Home/Index.cshtml, Views/Shared/_Layout.cshtml, _Pager.cshtml, _ProductCard.cshtml` | Prix barré, badge, page Soldes, lien « Promotions », section « Soldes du moment » |
| `wwwroot/js/catalog.js` | Le prix barré suit la variante choisie |
| `Services/Carts/CartService.cs, ViewModels/Carts/CartViewModels.cs, Views/Cart/Index.cshtml` | Panier au prix soldé (prix barré, badge « Soldé », ligne « Soldes ») |
| `Services/Favorites/FavoriteService.cs` | Favoris au prix soldé |
| `Services/Carts/CartRules.cs, ViewModels/Promo/PromoCodeViewModels.cs` | Ajustements de prix unitaire et du formulaire de code promo |
| `Areas/Admin/Views/Shared/_AdminLayout.cshtml` | Lien « Soldes » |
| `wwwroot/css/shiny-theme.css` | Styles `.btn-shiny-remove`, `.shiny-sale-*` |
| `Views/Shared/Components/PromoBox/Default.cshtml, Views/Favorites/Index.cshtml` | Nouveau bouton Retirer |

### Ce que fait le lot

- **Prix soldé** calculé par le serveur à partir de la période et de la valeur de la solde ; un prix négatif ou un % > 90 est refusé.
- **Page Soldes** (`/Catalog/Sales`), filtre « En promotion » et tri/filtre de prix sur le prix réellement affiché ; section « Soldes du moment » sur l'accueil.
- **Panier et favoris** montrent le prix barré, le badge « Soldé » et le total des économies ; le sous-total est calculé au prix normal puis la ligne « Soldes » est déduite.
- **Administration** : créer / modifier / activer-désactiver / supprimer une solde ; deux soldes d'un même produit ne peuvent pas se chevaucher.
- **Jour de Tunisie** (UTC+1) pour les dates de début et de fin : une solde expirée ne s'applique plus, même si la page est restée ouverte.
- **Bouton « Retirer » harmonisé** : le lien rouge souligné est remplacé par un bouton en pastille (contour rose pâle, texte rose SHINY, remplissage rose au survol, anneau de focus visible, icône corbeille). Appliqué dans le panier, le code promo du panier, les favoris et la suppression d'une solde en administration. Classe réutilisable : `btn-shiny-remove` (et `btn-shiny-remove-sm`).

Hors de ce lot : codes promo et règle de cumul (lot B), validation de commande (partie 6).

## 2. Préparer la branche

Fermez l'application en cours d'exécution. Dans le dossier qui contient `Shiny.slnx` :

```bash
git switch main
git pull
git status
git switch -c feature/p5-soldes
```

`git status` doit afficher `working tree clean`.

## 3. Copier les fichiers

1. Décompressez `shiny-p5-lotA.zip` dans un dossier **temporaire**.
2. Copiez les dossiers `Shiny.Web` et `docs` obtenus dans votre dossier du projet (à côté de `Shiny.slnx`) et acceptez **Remplacer les fichiers** : on fusionne les contenus, ne supprimez pas votre dossier.
3. `git status` doit montrer **13 fichier(s) modifié(s)** (tableau de la section 1) et les nouveaux fichiers.

Si un des fichiers modifiés a changé sur `main` depuis, ne le remplacez pas : reportez à la main les changements décrits en section 1 (repérés par un commentaire « partie N » dans les fichiers du zip).

## 4. Compiler

Visual Studio : **Ctrl+Maj+B**. Aucun nouveau paquet NuGet.

## 5. Créer et appliquer la migration

**Outils > Gestionnaire de package NuGet > Console du Gestionnaire de package** :

```powershell
Add-Migration AddProductDiscounts -OutputDir Data/Migrations
```

Avant d'appliquer, ouvrez `…_AddProductDiscounts.cs`. La méthode `Up` doit **seulement** :

- créer la table `ProductDiscounts` (clé étrangère vers `Products` en cascade, index sur `ProductId, IsActive, StartDate, EndDate`, contraintes `CK_ProductDiscounts_Value` et `CK_ProductDiscounts_Period`).

Elle ne doit supprimer ni modifier **aucune** table existante. Sinon : `Remove-Migration` et envoyez le contenu de `Up`.

```powershell
Update-Database
```

**Règle :** une seule personne crée une migration à la fois. Après fusion dans `main`, l'autre fait `git pull` avant d'en créer une.

## 6. Tester (F5)

| Test | Action | Résultat attendu |
|---|---|---|
| Création d'une solde | Admin > **Soldes** > Nouvelle : P1 à 30,000 DT, 20 %, de aujourd'hui à +7 jours | Solde enregistrée, statut « En cours » |
| Affichage | Ouvrir la carte et la fiche de P1 | Prix normal barré, 24,000 DT, badge « -20 % », mention de fin de solde |
| Variante | Fiche d'un produit à variantes : changer de variante | Le prix et le prix barré suivent la variante |
| Page Soldes | Menu **Promotions** | Seuls les produits soldés ; pagination qui conserve les filtres |
| Accueil | Ouvrir l'accueil | Section « Soldes du moment » |
| Filtre de prix | Catalogue : prix max 25 dt | P1 apparaît (24,000 DT) ; sans solde il n'apparaissait pas |
| Panier | Ajouter 3 × P1 | Prix barré, « Soldé », ligne « Soldes » = économie, total recalculé |
| Chevauchement | Créer une 2e solde de P1 sur la même période | Refusée avec un message |
| Prix négatif | Solde de 50 DT (montant fixe) sur un produit à 30 DT | Refusée |
| Expiration | Mettre la date de fin à hier | Plus de prix barré ni dans la page Soldes |
| Désactivation | Désactiver la solde | Prix normal partout |
| **Bouton Retirer** | Panier, bloc code promo, Mes favoris | Bouton en pastille rose avec icône, plus de lien rouge souligné ; clavier : anneau de focus visible |
| Accès | Se connecter en Client puis ouvrir `/Admin/Discounts` | Accès refusé (TC22) |

## 7. Envoyer sur GitHub

```bash
git add .
git status
```

Vérifiez : les fichiers de la section 1, ce guide, les fichiers `…_AddProductDiscounts.cs`, `…_AddProductDiscounts.Designer.cs` et `ApplicationDbContextModelSnapshot.cs` ; aucun `bin/`, `obj/`, `secrets.json`, mot de passe ni image de `wwwroot/images/products`.

```bash
git commit -m "P5 lot A : soldes, prix barres et bouton Retirer harmonise"
git push -u origin feature/p5-soldes
```

Sur https://github.com/RIME-N/Shiny : **Compare & pull request** (base `main`), titre `P5 lot A : soldes, prix barres et bouton Retirer harmonise`, **Create pull request**. L'autre teste puis **Merge pull request** ; chacune fait ensuite `git switch main` puis `git pull`.
