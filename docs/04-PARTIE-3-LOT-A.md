# Partie 3, lot A — Administration des catégories, produits, images, variantes et stocks : intégration et GitHub

Branche : `feature/p3-admin-produits`. **Aucune migration** : les entités de la partie 1 contiennent déjà tous les champs nécessaires. Ne lancez ni `Add-Migration` ni `Update-Database` pour ce lot.

Ce code a été écrit à partir du dépôt tel qu'il est sur `main` (parties 1 et 2 fusionnées), mais il **n'a pas pu être compilé** avant livraison. Si la compilation échoue, envoyez le message d'erreur exact (code `CS…` et fichier).

## 1. Contenu du lot

| Fichier (dans `Shiny.Web/`) | Rôle |
|---|---|
| `Areas/Admin/Controllers/CatalogAdminControllerBase.cs` | Base commune : zone Admin, rôle `Admin` obligatoire, jeton anti-CSRF sur tous les POST |
| `Areas/Admin/Controllers/CategoriesController.cs` | Liste, création, modification, activation, suppression des catégories |
| `Areas/Admin/Controllers/ProductsController.cs` | Liste (recherche, filtres, pagination), fiche, création, modification, activation, suppression, galerie d'images |
| `Areas/Admin/Controllers/VariantsController.cs` | Création, modification, activation, suppression des variantes |
| `Areas/Admin/Controllers/StockController.cs` | Vue des stocks par variante, alertes, mise à jour rapide |
| `Areas/Admin/Helpers/AdminFormat.cs` | Affichage des prix (« 12,500 DT ») et des dates |
| `Areas/Admin/Views/Categories/`, `Products/`, `Variants/`, `Stock/` | Vues Razor (listes, formulaires, fiche produit) |
| `Areas/Admin/Views/Shared/_CatalogNav.cshtml`, `_Pager.cshtml` | Barre Produits / Catégories / Stocks, messages, pagination |
| `Services/IImageStorageService.cs`, `ImageStorageService.cs` | Enregistrement sécurisé des images |
| `Binding/InvariantDecimalModelBinder.cs` | Lecture des prix saisis avec un point ou une virgule |
| `Extensions/CatalogAdminExtensions.cs` | Enregistrement des services (`AddCatalogAdmin`) |
| `ViewModels/Admin/` | ViewModels des formulaires et des listes |

**Fichiers existants remplacés (2) :**

| Fichier | Changement |
|---|---|
| `Program.cs` | Deux ajouts : `builder.Services.AddCatalogAdmin();` et `app.UseStaticFiles();` |
| `Areas/Admin/Views/Shared/_AdminLayout.cshtml` | Les liens Produits, Catégories et Stocks de la barre latérale deviennent actifs |

Rien d'autre n'est modifié. Les 31 autres fichiers de code, plus ce guide, sont nouveaux.

### Ce que fait le lot

- **Catégories** : CRUD ; nom unique ; suppression refusée si la catégorie contient des produits (on propose de la désactiver).
- **Produits** : CRUD ; création avec une première variante obligatoire (le stock est géré par variante) ; désactivation ; suppression qui retire aussi les images du disque. Si le produit est utilisé ailleurs (commandes, partie 6), la base refuse la suppression et un message propose de le désactiver.
- **Images** : JPG, PNG ou WEBP, 2 Mo maximum, 8 images par produit. Le contrôle porte sur la taille, l'extension **et** le contenu réel du fichier. Le nom enregistré est généré par le serveur.
- **Variantes** : nom, couleur, code couleur, SKU unique, prix propre facultatif (vide = prix de base), stock, seuil de stock faible, image facultative. On ne peut pas supprimer la dernière variante d'un produit.
- **Stocks** : page `/Admin/Stock` avec filtres « Stock faible » et « Ruptures », compteurs, recherche, modification de la quantité et du seuil sur la ligne.

Choix appliqués (propositions du document de répartition) : prix de base avec prix de variante facultatif ; images en local dans `wwwroot/images/products`.

Hors de ce lot : l'historique des mouvements de stock et les alertes avancées (partie 8, lot B, qui pourra s'appuyer sur la page Stocks fournie ici), la réaffectation automatique des produits d'une catégorie supprimée.

## 2. Préparer la branche

Fermez l'application en cours d'exécution. Dans le terminal, dans le dossier qui contient `Shiny.slnx` :

```bash
git switch main
git pull
git status
git switch -c feature/p3-admin-produits
```

`git status` doit afficher `working tree clean`. Sinon, enregistrez d'abord vos modifications.

## 3. Copier les fichiers

1. Décompressez `shiny-p3-lotA.zip` dans un dossier **temporaire**.
2. Copiez les dossiers `Shiny.Web` et `docs` obtenus dans votre dossier du projet (à côté de `Shiny.slnx`).
3. Acceptez **Remplacer les fichiers** : seuls `Program.cs` et `_AdminLayout.cshtml` sont remplacés. Ne supprimez pas votre dossier `Shiny.Web` : on fusionne les contenus.
4. `git status` doit montrer **2 fichiers modifiés** (`Program.cs`, `_AdminLayout.cshtml`) et **32 nouveaux fichiers**.

Si vous avez modifié `Program.cs` ou `_AdminLayout.cshtml` depuis la fusion de la partie 2, ne les remplacez pas : ajoutez à la main les lignes décrites en section 1 (deux lignes dans `Program.cs`, trois liens dans la barre latérale).

## 4. Ne pas versionner les images téléversées

Chacune de vous a sa propre base MySQL : les images envoyées par l'une n'ont aucun sens pour l'autre. Ouvrez le fichier `.gitignore` à la racine (à côté de `Shiny.slnx`) et ajoutez à la fin :

```gitignore
# Images téléversées depuis l'administration (le dossier reste grâce à .gitkeep)
Shiny.Web/wwwroot/images/products/*
!Shiny.Web/wwwroot/images/products/.gitkeep
```

Le fichier `.gitkeep` de ce dossier est déjà dans le dépôt.

## 5. Compiler

Dans Visual Studio : **Ctrl+Maj+B**. Il n'y a aucun nouveau paquet NuGet. **Pas de migration.**

## 6. Tester (F5)

Connectez-vous avec le compte administrateur, puis ouvrez `/Admin/Categories` (ou le lien **Catégories** de la barre latérale).

| Test | Action | Résultat attendu |
|---|---|---|
| Catégories | Ouvrir `/Admin/Categories` | 7 catégories, 0 produit chacune |
| Création | Ajouter « Ongles » | Message vert, la catégorie apparaît |
| Doublon | Ajouter « ongles » | « Une catégorie porte déjà ce nom. » |
| Activation | Désactiver puis réactiver « Ongles » | Badge Désactivée puis Active |
| Suppression | Supprimer « Ongles » | Catégorie supprimée |
| Produit | **Produits > Ajouter un produit** : nom, catégorie Lèvres, prix 24.5, variante « Standard », SKU `LEVRES-01`, stock 10, une image JPG | Redirection vers la fiche, image visible |
| SKU unique | Créer un second produit avec le SKU `LEVRES-01` | « Ce SKU est déjà utilisé » |
| Image refusée | Envoyer un fichier `.txt` renommé en `.jpg`, puis une image de plus de 2 Mo, puis un `.gif` | Trois refus avec un message clair |
| Variante | Sur la fiche, **Ajouter une variante** : « Rose », `#E75480`, SKU `LEVRES-02`, stock 3, prix propre 26 | Ligne ajoutée, stock « Faible : 3 », prix 26,000 DT |
| Dernière variante | Supprimer la seule variante d'un produit | Refus avec message |
| Sans variante active | Désactiver toutes les variantes d'un produit | Bandeau « Aucune variante active » |
| Galerie | Téléverser 2 images, cliquer **Principale** sur l'une, supprimer la principale | La principale change, une autre est promue, la miniature de la liste suit |
| Limite d'images | Dépasser 8 images | Refus avec message |
| Stocks | Ouvrir `/Admin/Stock`, filtrer **Stock faible** puis **Ruptures** | Compteurs et filtres corrects |
| Mise à jour du stock | Mettre la quantité de « Rose » à 0, enregistrer | Badge Rupture ; le filtre et la page sont conservés |
| Liste | Rechercher par nom puis par SKU ; filtrer par catégorie et par état | Résultats cohérents |
| Pagination | Créer 11 produits, passer à la page 2 | Les filtres restent dans les liens |
| Désactivation | Désactiver un produit depuis la liste | Retour sur la même page et le même filtre |
| Suppression | Supprimer un produit avec images | Il disparaît ; ses fichiers sont retirés de `wwwroot/images/products` |
| **TC22** | Déconnectée, ouvrir `/Admin/Products` ; puis connectée en cliente | Redirection vers la connexion ; « Accès refusé » |
| Base | `SELECT Id, Name, MainImageUrl FROM Products;` | URL de la forme `/images/products/<32 caractères>.jpg` |
| Partie 1 | Ouvrir `/Diagnostic` | Toujours 7 catégories |

**TC03 et TC04** (catalogue public) se valident après la fusion du lot B : un produit créé ici doit apparaître au catalogue.

## 7. Envoyer sur GitHub

```bash
git add .
git status
```

Vérifiez :

- 2 fichiers modifiés (`Program.cs`, `_AdminLayout.cshtml`), plus `.gitignore` et 32 nouveaux fichiers ;
- **aucune** image `.jpg`, `.png` ou `.webp` dans `wwwroot/images/products` ;
- aucun `bin/`, `obj/`, `secrets.json` ni mot de passe ;
- **aucun** fichier de migration ni modification de `Data/Migrations/`.

```bash
git commit -m "P3 lot A : administration des catégories, produits, images, variantes et stocks"
git push -u origin feature/p3-admin-produits
```

Sur https://github.com/RIME-N/Shiny :

1. **Compare & pull request** (base : `main`, compare : `feature/p3-admin-produits`).
2. Titre : `P3 lot A : administration des produits`, puis **Create pull request**.
3. L'autre personne teste (section 8), puis **Merge pull request**.
4. Chacune ensuite : `git switch main` puis `git pull`.

## 8. Consignes pour B (relecture et lot B)

### a) Relire et tester la branche de A

Enregistrez d'abord votre travail en cours (`git add .` puis `git commit`), puis :

```bash
git fetch
git switch feature/p3-admin-produits
```

Pas de `Update-Database` : ce lot n'a pas de migration. Lancez les tests de la section 6. Les images téléversées restent sur votre ordinateur (le dossier est ignoré par Git) : c'est normal.

### b) Travailler sur le lot B (catalogue) en parallèle

```bash
git switch main
git pull
git switch -c feature/p3-catalogue
```

Après la fusion du lot A, dans votre branche (travail enregistré) : `git fetch` puis `git merge origin/main`. Pour des produits de test, le plus simple est de les créer avec l'administration.

- **Produit visible au catalogue** : `Product.IsActive` **et** `Category.IsActive`, avec au moins une variante active.
- **Prix d'une variante** : `VariantPrice ?? Product.BasePrice`.
- **Rupture** : somme du `StockQuantity` des variantes actives égale à 0.
- **Images** : `Product.MainImageUrl` pour la carte produit ; `Product.Images`, triées par `DisplayOrder`, pour la page détail ; `ProductVariant.ImageUrl` (facultatif) pour une teinte précise. Les adresses commencent par `/images/products/`.
- **Pagination** : n'utilisez pas `AdminPagedResult` ni `_Pager`, propres à l'administration.
- Ne créez pas de migration dans ce lot.

### c) À retenir pour les parties suivantes

- **Partie 4 (panier)** : une ligne de panier référence une **variante**. Chaque produit a toujours au moins une variante.
- **Partie 6 (commandes)** : les clés étrangères de `OrderItem` vers `Product` et `ProductVariant` doivent être en `DeleteBehavior.Restrict`. C'est ce qui permet à l'administration de refuser la suppression d'un produit déjà commandé (le message « Désactivez-le à la place » s'affiche alors automatiquement).
- **Partie 8, lot B (stocks)** : la page `/Admin/Stock` existe déjà. Le lot B de la partie 8 peut l'étendre (alertes, historique des mouvements). Toute modification du stock passe par `StockController.Update` et par le formulaire d'une variante : ce sont les deux points à brancher.

## 9. Dépannage

| Problème | Solution |
|---|---|
| Les images s'enregistrent mais ne s'affichent pas (404) | `app.UseStaticFiles();` absent de `Program.cs` |
| `Unable to resolve service for type 'IImageStorageService'` | `builder.Services.AddCatalogAdmin();` absent de `Program.cs` |
| `/Admin/Products` donne une erreur 404 | Route `areas` absente de `Program.cs`, ou contrôleur renommé |
| Liens Produits, Catégories, Stocks grisés dans la barre latérale | `_AdminLayout.cshtml` non remplacé (section 3) |
| Accès refusé avec le compte administrateur | Reconnectez-vous ; vérifiez le rôle `Admin` |
| `Add-Migration` proposé par réflexe | Ne pas le lancer : ce lot n'a pas de migration |
| « Image refusée » sur un fichier valide | Le fichier dépasse 2 Mo, ou son extension ne correspond pas à son contenu réel (fichier renommé) |
| Le prix n'est pas enregistré | Utiliser un point ou une virgule, 3 décimales au maximum |
| Suppression d'un produit refusée | Il est utilisé ailleurs : désactivez-le, c'est le comportement prévu |
