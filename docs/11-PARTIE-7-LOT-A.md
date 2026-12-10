# Partie 7, lot A — Avis et notes : intégration et GitHub

Branche : `feature/p7-avis`. Migration : `AddReviews`, créée **par une seule personne à la fois**, après avoir récupéré `main`.

Ce code a été écrit à partir du dépôt tel qu'il est après la partie 6 (lots A et B), mais il **n'a pas pu être compilé** avant livraison (pas de SDK .NET dans l'environnement de génération). Si la compilation échoue, envoyez le message d'erreur exact (code `CS…` ou `RZ…` et fichier).

**À faire avant :** la partie 6 (A et B) est fusionnée dans `main`. Ce lot modifie `Views/Orders/Details.cshtml` (créé par le lot B de la partie 6) : appliquez-le **après** la fusion de ce lot.

## 1. Contenu du lot

| Fichier (dans `Shiny.Web/`) | Rôle |
|---|---|
| `Models/Entities/Review.cs` | Avis : note 1–5, commentaire facultatif, visible / masqué, dates |
| `Data/Configurations/ReviewConfiguration.cs` | **Un avis par client et par produit** garanti par un index unique ; contrainte `CK_Reviews_Rating` |
| `Services/Reviews/ReviewRules.cs` | Note valide, nettoyage du commentaire, moyenne arrondie, nom affiché « Sarra B. » |
| `Services/Reviews/IReviewService.cs, ReviewService.cs` | Moyennes (en une requête), liste, éligibilité, enregistrement, modération |
| `ViewModels/Reviews/ReviewViewModels.cs` | Formulaire, liste, modération |
| `Controllers/ReviewsController.cs` | Enregistrer / modifier son avis (connexion obligatoire, jeton anti-CSRF) |
| `ViewComponents/ProductReviewsViewComponent.cs + Views/Shared/Components/ProductReviews/Default.cshtml` | Section « Avis des clientes » de la fiche produit |
| `Views/Shared/_Stars.cshtml` | Étoiles accessibles (étiquette « Note : 4,5 sur 5 ») |
| `Areas/Admin/Controllers/ReviewsController.cs, Areas/Admin/Views/Reviews/Index.cshtml` | Modération : masquer / rétablir |
| `Extensions/ReviewsExtensions.cs` | `AddShinyReviews()` |

**Fichiers existants modifiés :**

| Fichier | Changement |
|---|---|
| `Program.cs` | `builder.Services.AddShinyReviews();` |
| `Services/Catalog/ProductViewFactory.cs` | Ajoute note moyenne et nombre d'avis aux cartes et à la fiche |
| `ViewModels/ProductCardViewModel.cs, ProductDetailsViewModel.cs` | `AverageRating`, `ReviewCount` |
| `Views/Shared/_ProductCard.cshtml` | Étoiles sur la carte |
| `Views/Catalog/Details.cshtml` | Étoiles sous le titre + section Avis |
| `Views/Orders/Details.cshtml` | Lien « Donner ou modifier mon avis » sur une commande livrée |
| `Areas/Admin/Views/Shared/_AdminLayout.cshtml` | Entrée « Avis » |
| `wwwroot/css/shiny-theme.css` | Étoiles et sélecteur de note |

### Ce que fait le lot

- **Éligibilité (TC17/TC18)** vérifiée côté serveur : une commande **livrée** du client contient le produit. Ajouter au panier ou commander ne suffit pas.
- **Un seul avis par client et produit, modifiable** ; en cas de double envoi simultané, l'index unique empêche le doublon.
- **Moyenne** calculée sur les seuls avis visibles ; un avis masqué ne compte plus ; carte et fiche affichent « — » tant qu'il n'y a aucun avis.
- **Confidentialité** : l'auteur est affiché « Prénom + initiale », jamais l'e-mail ni le nom complet. Le commentaire est encodé à l'affichage.
- **Modération** : l'administrateur masque ou rétablit un avis, sans pouvoir modifier la note. Le client voit que son avis est masqué et peut le corriger.

Hors de ce lot : meilleures ventes et suggestions (lot B).

## 2. Préparer la branche

Fermez l'application en cours d'exécution. Dans le dossier qui contient `Shiny.slnx` :

```bash
git switch main
git pull
git status
git switch -c feature/p7-avis
```

`git status` doit afficher `working tree clean`.

## 3. Copier les fichiers

1. Décompressez `shiny-p7-lotA.zip` dans un dossier **temporaire**.
2. Copiez les dossiers `Shiny.Web` et `docs` obtenus dans votre dossier du projet (à côté de `Shiny.slnx`) et acceptez **Remplacer les fichiers** : on fusionne les contenus, ne supprimez pas votre dossier.
3. `git status` doit montrer **8 fichier(s) modifié(s)** (tableau de la section 1) et les nouveaux fichiers.

Si un des fichiers modifiés a changé sur `main` depuis, ne le remplacez pas : reportez à la main les changements décrits en section 1 (repérés par un commentaire « partie N » dans les fichiers du zip).

## 4. Compiler

Visual Studio : **Ctrl+Maj+B**. Aucun nouveau paquet NuGet.

## 5. Créer et appliquer la migration

**Outils > Gestionnaire de package NuGet > Console du Gestionnaire de package** :

```powershell
Add-Migration AddReviews -OutputDir Data/Migrations
```

Avant d'appliquer, ouvrez `…_AddReviews.cs`. La méthode `Up` doit **seulement** :

- créer `Reviews` (index unique `ProductId, UserId`, index `ProductId, IsVisible, CreatedAt`, contrainte `CK_Reviews_Rating`, clés vers `Products` et `AspNetUsers` en cascade).

Elle ne doit supprimer ni modifier **aucune** table existante. Sinon : `Remove-Migration` et envoyez le contenu de `Up`.

```powershell
Update-Database
```

**Règle :** une seule personne crée une migration à la fois. Après fusion dans `main`, l'autre fait `git pull` avant d'en créer une.

## 6. Tester (F5)

| Test | Action | Résultat attendu |
|---|---|---|
| **TC17** | Client sans commande livrée : fiche d'un produit | Pas de formulaire, message « après une commande livrée » |
| **TC17 (POST)** | F12 : envoyer le formulaire d'avis à la main | Refusé : « Vous pourrez donner votre avis… » |
| Préparation | Admin : faire livrer une commande contenant P1 (partie 6 lot B) |  |
| **TC18** | Même client, fiche de P1 | Formulaire visible ; note 4 + commentaire > **Publier** |
| Affichage | Fiche et carte de P1 | Étoiles, « 4,0 · 1 avis », commentaire avec « Prénom I. » et date |
| Modification | Changer la note à 5 | Avis modifié (pas de doublon), moyenne 5,0 |
| Note invalide | F12 : `Rating=9` ou 0 | Refusé |
| Commentaire long | Plus de 1000 caractères | Refusé |
| Un seul avis | `SELECT ProductId, UserId, COUNT(*) FROM Reviews GROUP BY 1,2 HAVING COUNT(*)>1;` | Aucune ligne |
| Modération | Admin > Avis > **Masquer** | Avis disparu de la fiche, moyenne recalculée ; le client le voit « masqué » sur sa propre fiche |
| Rétablir | **Rétablir** | Avis de nouveau visible |
| Lien depuis la commande | Mes commandes > commande livrée | Lien « Donner ou modifier mon avis » vers la section Avis |
| Accès admin | Client ouvre `/Admin/Reviews` | Accès refusé (TC22) |

## 7. Envoyer sur GitHub

```bash
git add .
git status
```

Vérifiez : les fichiers de la section 1, ce guide, les fichiers `…_AddReviews.cs`, `…_AddReviews.Designer.cs` et `ApplicationDbContextModelSnapshot.cs` ; aucun `bin/`, `obj/`, `secrets.json`, mot de passe ni image de `wwwroot/images/products`.

```bash
git commit -m "P7 lot A : avis clients, note moyenne, moderation"
git push -u origin feature/p7-avis
```

Sur https://github.com/RIME-N/Shiny : **Compare & pull request** (base `main`), titre `P7 lot A : avis clients, note moyenne, moderation`, **Create pull request**. L'autre teste puis **Merge pull request** ; chacune fait ensuite `git switch main` puis `git pull`.
