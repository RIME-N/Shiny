# Partie 4, lot A — Panier : intégration et GitHub

Branche : `feature/p4-panier`. Migration : `AddCart`, créée **par A uniquement**, et **avant** celle du lot B (favoris).

Ce code a été écrit à partir du dépôt tel qu'il est sur `main` (parties 1 à 3 fusionnées, commit `acf0ef9`), mais il **n'a pas pu être compilé** avant livraison. Si la compilation échoue, envoyez le message d'erreur exact (code `CS…` ou `RZ…` et fichier).

## 1. Contenu du lot

| Fichier (dans `Shiny.Web/`) | Rôle |
|---|---|
| `Models/Entities/Cart.cs`, `CartItem.cs` | Panier (un par client) et ses lignes (une variante + une quantité) |
| `Data/Configurations/CartConfiguration.cs` | Un seul panier par compte ; supprimé avec le compte |
| `Data/Configurations/CartItemConfiguration.cs` | Une variante une seule fois par panier ; quantité > 0 (contrainte MySQL) |
| `Services/Carts/ICartService.cs`, `CartService.cs` | Ajout, modification, suppression, totaux, contrôle du stock |
| `Services/Carts/CartRules.cs` | Règles communes : achetable ?, quantité maximale (10), prix unitaire |
| `Services/Carts/CartResult.cs` | Résultat d'une opération + message pour le client |
| `ViewModels/Carts/CartViewModels.cs` | Lignes et récapitulatif de la page Panier |
| `Controllers/CartController.cs` | `/Cart` : afficher, ajouter, modifier, retirer (connexion obligatoire, jeton anti-CSRF) |
| `ViewComponents/CartBadgeViewComponent.cs` + `Views/Shared/Components/CartBadge/Default.cshtml` | Lien « Panier » du menu avec le nombre d'articles |
| `Views/Cart/Index.cshtml` | Page Panier |
| `Views/Shared/_CartMessage.cshtml` | Message vert / orange / rouge après une action |
| `Extensions/CartExtensions.cs` | Enregistrement des services (`AddShinyCart`) |
| `wwwroot/css/shiny-cart.css` | Styles du panier aux couleurs SHINY |

**Fichiers existants modifiés (7) :**

| Fichier | Changement |
|---|---|
| `Program.cs` | Une ligne : `builder.Services.AddShinyCart();` |
| `Data/ApplicationDbContext.cs` | Deux lignes : `Carts` et `CartItems` |
| `Views/Shared/_Layout.cshtml` | Feuille `shiny-cart.css` ; lien Panier actif (badge) ; affichage des messages du panier |
| `Views/Catalog/Details.cshtml` | Le bouton **Ajouter au panier** devient actif (formulaire) ; visiteur : « Se connecter pour acheter » |
| `Views/Shared/_ProductCard.cshtml` | Bouton **Ajouter** sur la carte, pour un produit à variante unique en stock |
| `ViewModels/ProductCardViewModel.cs` | Propriété `QuickAddVariantId` |
| `Services/Catalog/ProductMapper.cs` | Remplit `QuickAddVariantId` |

Les 4 derniers appartiennent au lot B de la partie 3 : les changements sont limités aux zones indiquées par un commentaire « partie 4 ». `catalog.js` n'est **pas** modifié : les boutons radio gardent le nom `variant`.

### Ce que fait le lot

- **Ajout** depuis la fiche produit (variante + quantité) ou depuis une carte produit (produit à variante unique). Le serveur vérifie que la variante, le produit **et** la catégorie sont actifs et que le stock suffit.
- **Même variante ajoutée deux fois** : la quantité s'additionne sur la même ligne.
- **Quantité trop grande (TC06)** : elle est **limitée** au stock disponible (au maximum 10 par article) avec un message orange. Si la limite est déjà atteinte, l'ajout est refusé (message rouge).
- **Page Panier** : image, nom, variante (pastille de couleur), prix unitaire, quantité modifiable, sous-total de ligne, bouton Retirer ; récapitulatif sous-total, livraison 7,000 DT (valeur `Shop:DeliveryFee`), total.
- **Totaux** toujours recalculés par le serveur à partir de la base ; le navigateur n'envoie que des identifiants et des quantités. Aucun prix n'est stocké dans le panier.
- **Article devenu indisponible** (désactivé, ou stock à 0) : ligne grisée, exclue du total, message « n'est plus disponible ». **Stock qui a baissé** : message « Stock insuffisant ». Dans les deux cas, le bouton de commande (partie 6) devra rester bloqué : `CartViewModel.CanCheckout` vaut `false`.
- **Sécurité** : une ligne n'est modifiable que par le propriétaire du panier (un autre identifiant donne « Cet article n'est plus dans votre panier ») ; jeton anti-CSRF sur tous les POST ; le retour après ajout n'accepte que des adresses locales.
- **Persistance** : le panier est en base, il est retrouvé après déconnexion et reconnexion, sur n'importe quel ordinateur.

Choix appliqué (proposition du document de répartition) : **connexion demandée pour ajouter au panier**. Un visiteur voit « Se connecter pour acheter », qui le ramène sur le produit après connexion.

Hors de ce lot : prix soldés et codes promo (partie 5 — les champs `ProductDiscountTotal` et `PromoDiscountTotal` existent déjà, à 0), validation de commande (partie 6 — le bouton « Valider la commande » est affiché mais désactivé).

## 2. Préparer la branche

Fermez l'application en cours d'exécution. Dans le terminal, dans le dossier qui contient `Shiny.slnx` :

```bash
git switch main
git pull
git status
git switch -c feature/p4-panier
```

`git status` doit afficher `working tree clean`. Sinon, enregistrez d'abord vos modifications.

## 3. Copier les fichiers

1. Décompressez `shiny-p4-lotA.zip` dans un dossier **temporaire**.
2. Copiez les dossiers `Shiny.Web` et `docs` obtenus dans votre dossier du projet (à côté de `Shiny.slnx`).
3. Acceptez **Remplacer les fichiers**. Ne supprimez pas votre dossier `Shiny.Web` : on fusionne les contenus.
4. `git status` doit montrer **7 fichiers modifiés** (tableau de la section 1) et de nouveaux fichiers/dossiers (`Services/Carts/`, `ViewModels/Carts/`, `Views/Cart/`, etc.).

Si l'un des 7 fichiers a été modifié sur `main` après le commit `acf0ef9`, ne le remplacez pas : faites à la main les changements décrits en section 1 (ils sont repérés par un commentaire « partie 4 » dans les fichiers du zip).

## 4. Compiler

Dans Visual Studio : **Ctrl+Maj+B**. Il n'y a **aucun nouveau paquet NuGet**.

## 5. Créer et appliquer la migration

**Outils > Gestionnaire de package NuGet > Console du Gestionnaire de package** :

```powershell
Add-Migration AddCart -OutputDir Data/Migrations
```

Avant d'appliquer, ouvrez le fichier `…_AddCart.cs`. La méthode `Up` doit **seulement** :

- créer la table `Carts` (index unique sur `UserId`, clé étrangère vers `AspNetUsers`) ;
- créer la table `CartItems` (index unique sur `CartId` + `ProductVariantId`, clés étrangères vers `Carts` et `ProductVariants`, contrainte `CK_CartItems_Quantity`).

Elle ne doit supprimer ni modifier **aucune** table existante. Si c'est le cas, supprimez la migration (`Remove-Migration`) et envoyez le contenu de `Up`.

```powershell
Update-Database
```

## 6. Tester (F5)

Préparez dans l'administration : un produit **P1** à variante unique avec un stock de 3 ; un produit **P2** avec deux variantes (par exemple Rose stock 12, Nude stock 0).

| Test | Action | Résultat attendu |
|---|---|---|
| Visiteur | Déconnectée, ouvrir P1 | Bouton « Se connecter pour acheter » ; après connexion, retour sur P1 |
| Lien du menu | Connectée, regarder le menu | Lien **Panier** actif (plus grisé) |
| **TC05** | Sur P2, choisir Rose, quantité 2, **Ajouter au panier** | Message vert « … a été ajouté au panier » + lien **Voir le panier** ; badge **2** |
| Même variante | Ajouter encore 1 Rose | Une seule ligne, quantité 3 |
| Variante épuisée | Sur P2 | Nude grisée « (épuisé) », non sélectionnable |
| **TC06** | Sur P1 (stock 3), saisir 3, ajouter ; puis ajouter encore 1 | 1er : ajouté ; 2e : refus rouge « Il ne reste que 3 … et votre panier en contient déjà 3 » |
| **TC06 (bis)** | Panier vide, P1 : modifier le champ quantité à 8 avec les outils du navigateur (F12, attribut `max`), ajouter | Message orange « Stock limité : 3 … ajoutés » |
| Carte produit | Au catalogue, bouton **Ajouter** sur la carte de P1 | On reste sur la page du catalogue (mêmes filtres) ; message vert |
| Pas de bouton | Carte de P2 (plusieurs variantes) | Pas de bouton Ajouter : le choix se fait sur la fiche |
| **TC07** | Page Panier : passer Rose de 3 à 5, **Mettre à jour** | « Quantité mise à jour, total recalculé » ; sous-total de ligne, sous-total et total corrects |
| Calcul | Vérifier à la main | Total = somme des lignes + 7,000 DT |
| Retrait | **Retirer** une ligne | Ligne supprimée, badge mis à jour |
| Quantité 0 | Mettre une quantité à 0 (F12, retirer `min`) | La ligne est retirée |
| Stock en baisse | Panier : 3 × P1 ; dans l'admin, stock de P1 à 1 | Ligne en orange « Stock insuffisant : 1 disponible au maximum » ; message en haut du récapitulatif |
| Indisponible | Dans l'admin, désactiver P1 | Ligne grisée « n'est plus disponible », exclue du total ; Retirer fonctionne |
| Panier vide | Tout retirer | « Votre panier est vide », livraison non comptée |
| Persistance | Se déconnecter, se reconnecter | Le panier est intact |
| Propriété | Cliente A : F12 sur un bouton Retirer, noter `itemId` ; cliente B : modifier son propre formulaire avec cet `itemId` | « Cet article n'est plus dans votre panier » ; le panier de A est intact |
| Anti-CSRF | F12 : supprimer le champ `__RequestVerificationToken` d'un formulaire, envoyer | Erreur 400 |
| Base | `SELECT * FROM Carts; SELECT * FROM CartItems;` | Un panier par cliente ; aucune colonne de prix |
| Partie 3 | Catalogue, fiche produit, administration | Inchangés (hormis les boutons du panier) |

## 7. Envoyer sur GitHub

```bash
git add .
git status
```

Vérifiez :

- 7 fichiers modifiés et les nouveaux fichiers de la section 1, plus ce guide ;
- les fichiers `…_AddCart.cs`, `…_AddCart.Designer.cs` et `ApplicationDbContextModelSnapshot.cs` (modifié) sont présents ;
- aucun `bin/`, `obj/`, `secrets.json`, mot de passe, ni image de `wwwroot/images/products`.

```bash
git commit -m "P4 lot A : panier (ajout, modification, suppression, totaux serveur, contrôle du stock)"
git push -u origin feature/p4-panier
```

Sur https://github.com/RIME-N/Shiny :

1. **Compare & pull request** (base : `main`, compare : `feature/p4-panier`).
2. Titre : `P4 lot A : panier`, puis **Create pull request**.
3. B teste (section 8 a), puis **Merge pull request**.
4. Chacune ensuite : `git switch main` puis `git pull`.

## 8. Consignes pour B

### a) Relire et tester la branche de A

Enregistrez d'abord votre travail en cours (`git add .` puis `git commit`), puis :

```bash
git fetch
git switch feature/p4-panier
```

Lancez `Update-Database` (**sans** `Add-Migration`), puis les tests de la section 6.

### b) Travailler sur le lot B (favoris)

**Ordre important (règle des migrations) :** attendez que la Pull Request du panier soit **fusionnée** avant de créer votre migration `AddFavorites`.

Vous pouvez préparer l'entité `Favorite`, le service et la page Mes favoris tout de suite :

```bash
git switch main
git pull
git switch -c feature/p4-favoris
```

Après la fusion du lot A, dans votre branche (travail enregistré) : `git fetch`, `git merge origin/main`, `Update-Database`, **puis seulement** `Add-Migration AddFavorites -OutputDir Data/Migrations`.

- **`ApplicationDbContext.cs`** : ajoutez votre `DbSet<Favorite>` **sous** les deux lignes du panier. En cas de conflit, gardez les trois lignes.
- **Bouton cœur** sur `_ProductCard.cshtml` et `Details.cshtml` : ces fichiers ont été modifiés par le lot A (bouton Ajouter). Faites le `git merge origin/main` **avant** d'y toucher pour éviter les conflits. Sur la carte, le cœur doit avoir la classe `shiny-card-action` (définie dans `shiny-cart.css`) pour rester cliquable au-dessus du lien qui couvre la carte.

### c) Ce que le lot A met à votre disposition

**Transfert d'un favori vers le panier** — injectez `ICartService` (espace de noms `Shiny.Web.Services.Carts`) :

```csharp
var userId = userManager.GetUserId(User)!;          // jamais un identifiant venu du formulaire
var result = await cart.AddAsync(userId, variantId, quantity, ct);

TempData["CartMessage"] = result.Message;            // affiché automatiquement par _Layout
TempData["CartMessageType"] = result.Type.ToString(); // Success, Warning ou Error
```

- `AddAsync` fait déjà tous les contrôles : variante/produit/catégorie inactif, rupture, stock insuffisant. **TC09** (favori indisponible) : `result.Succeeded == false` et `result.Message` contient l'explication, à afficher tel quel.
- Plusieurs favoris : appelez `AddAsync` pour chacun et regroupez les messages (`Succeeded` indique lesquels ont été ajoutés).
- Un favori référence un **produit** ; le panier une **variante**. Produit à variante unique : prenez cette variante. Plusieurs variantes : demandez le choix (liste déroulante sur la page Mes favoris, ou lien vers la fiche produit).
- Règles réutilisables : `CartRules.IsPurchasable(variant)` (charger `Product` et `Product.Category`), `CartRules.MaxQuantity(stock)`, `CartRules.UnitPrice(variantPrice, basePrice)`.
- L'ajout ne retire pas le favori (cahier des charges, 6.3).
- Ne créez pas d'autre panier ni de table de panier : tout passe par `ICartService`.

### d) À retenir pour les parties suivantes

- **Partie 5 (soldes, A)** : remplacer le contenu de `CartRules.UnitPrice` par l'appel au `PriceService`, et remplir `ProductDiscountTotal` dans `CartService.GetCartAsync` (les lignes sont déjà affichées par la vue dès que la valeur dépasse 0).
- **Partie 5 (codes promo, B)** : remplir `PromoDiscountTotal` ; le total ne descend jamais sous 0 (déjà géré).
- **Partie 6 (commande)** : `GetCartAsync` pour le récapitulatif, `CanCheckout` pour autoriser la validation, `ClearAsync` après la création de la commande (fonctionne dans la même transaction). Le stock doit être **revérifié** à la confirmation : le panier ne réserve rien.

## 9. Dépannage

| Problème | Solution |
|---|---|
| `Unable to resolve service for type 'ICartService'` | `builder.Services.AddShinyCart();` absent de `Program.cs` |
| `Table 'shiny_db.carts' doesn't exist` | `Update-Database` |
| Lien Panier toujours grisé | `_Layout.cshtml` non remplacé (section 3) |
| Le panier n'a pas les couleurs SHINY | `shiny-cart.css` absent, ou lien manquant dans `_Layout.cshtml` ; Ctrl+F5 |
| Clic sur Ajouter de la carte ouvre la fiche produit | Classe `shiny-card-action` absente ou `shiny-cart.css` non chargé |
| Erreur 400 en cliquant sur un bouton du panier | Le formulaire a perdu son jeton : vérifier qu'il utilise `asp-controller` / `asp-action` (tag helper) |
| Message « Choisissez une option » sur un produit à variantes | Aucune variante cochée ; vérifier que les radios ont `name="variant"` |
| Après connexion depuis « Ajouter », arrivée sur un panier vide | Normal si la connexion est passée par `/Cart/Add` : le produit n'est pas ajouté automatiquement ; retourner sur la fiche |
| `CS0118 'Cart' is a namespace but is used like a type` | Ne pas renommer `Services/Carts` en `Services/Cart` (conflit avec l'entité `Cart`) |
| La migration supprime ou modifie d'autres tables | `Remove-Migration`, `git pull` sur `main`, recommencer ; sinon envoyer le contenu de `Up` |
