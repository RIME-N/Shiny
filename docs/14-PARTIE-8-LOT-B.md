# Partie 8, lot B — Clients, alertes et journal des stocks : intégration et GitHub

Branche : `feature/p8-clients-stocks`. Migration : `AddStockMovements`, créée **par une seule personne à la fois**, après avoir récupéré `main`.

Ce code a été écrit à partir du dépôt tel qu'il est après le lot A de la partie 8, mais il **n'a pas pu être compilé** avant livraison (pas de SDK .NET dans l'environnement de génération). Si la compilation échoue, envoyez le message d'erreur exact (code `CS…` ou `RZ…` et fichier).

**À faire avant :** le lot A de la partie 8 est fusionné (le lot B réutilise `ClientQuery`) ; les parties 6 et 7 aussi.

## 1. Contenu du lot

| Fichier (dans `Shiny.Web/`) | Rôle |
|---|---|
| `Models/Entities/StockMovement.cs` | Journal : variante, variation (+/−), motif, commande liée, auteur, note, date |
| `Data/Configurations/StockMovementConfiguration.cs` | Index, clés (commande et auteur en `SetNull`) |
| `Services/Stock/IStockMovementRecorder.cs, StockMovementRecorder.cs` | Ajoute une ligne au journal **sans SaveChanges** (écrite avec la modification du stock) |
| `Services/Stock/StockMovementLifecycle.cs` | Deuxième `IOrderLifecycle` : sorties à la commande, remises à l'annulation |
| `Extensions/StockExtensions.cs` | `AddShinyStockJournal()` (après `AddShinyOrders()`) |
| `Services/Customers/ICustomerAdminService.cs, CustomerAdminService.cs` | Liste, fiche, activation / désactivation |
| `ViewModels/Customers/CustomerViewModels.cs, ViewModels/Admin/StockHistoryViewModels.cs` | Modèles |
| `Areas/Admin/Controllers/CustomersController.cs, Areas/Admin/Views/Customers/Index.cshtml, Details.cshtml` | Clients |
| `Areas/Admin/Views/Stock/History.cshtml` | Historique des mouvements |
| `ViewComponents/StockAlertBadgeViewComponent.cs + Areas/Admin/Views/Shared/Components/StockAlertBadge/Default.cshtml` | Pastille d'alertes dans le menu « Stocks » |
| `Extensions/CustomersExtensions.cs` | `AddShinyCustomers()` |

**Fichiers existants modifiés :**

| Fichier | Changement |
|---|---|
| `Program.cs` | `AddShinyCustomers()` et `AddShinyStockJournal()` |
| `Areas/Admin/Controllers/StockController.cs` | Action `History` ; l'ajustement manuel écrit au journal |
| `Areas/Admin/Controllers/VariantsController.cs, ProductsController.cs` | Stock initial et corrections écrits au journal |
| `Areas/Admin/Views/Stock/Index.cshtml` | Liens « Historique » |
| `Services/Orders/OrderStatusService.cs` | Transmet les lignes remises en stock aux `IOrderLifecycle` |
| `Areas/Admin/Views/Shared/_AdminLayout.cshtml` | « Clients » activé, pastille sur « Stocks » |

### Ce que fait le lot

- **Clients** : liste (recherche nom / e-mail / téléphone, filtre actif / désactivé), fiche (coordonnées, activité, 20 dernières commandes). Aucun mot de passe n'est visible.
- **Désactivation contrôlée** : impossible pour un administrateur ou pour soi-même ; le compte désactivé ne peut plus se connecter et ses sessions sont invalidées (nouveau tampon de sécurité) ; ses commandes sont conservées.
- **Journal des stocks** (date, quantité, motif, auteur) : stock initial, correction manuelle (« Stock 12 → 20 »), commande (−), annulation (+ ; une seule fois). Consultable par variante ou en général, filtrable par type.
- **Alertes de stock** : pastille orange sur « Stocks » (variantes actives en rupture ou ≤ seuil), en plus de la carte et du tableau du tableau de bord.
- **Extension propre** : le suivi des commandes (lot B de la partie 6) et le journal des stocks sont deux `IOrderLifecycle` indépendants, tous deux appelés.

Hors de ce lot : messages (partie 9).

## 2. Préparer la branche

Fermez l'application en cours d'exécution. Dans le dossier qui contient `Shiny.slnx` :

```bash
git switch main
git pull
git status
git switch -c feature/p8-clients-stocks
```

`git status` doit afficher `working tree clean`.

## 3. Copier les fichiers

1. Décompressez `shiny-p8-lotB.zip` dans un dossier **temporaire**.
2. Copiez les dossiers `Shiny.Web` et `docs` obtenus dans votre dossier du projet (à côté de `Shiny.slnx`) et acceptez **Remplacer les fichiers** : on fusionne les contenus, ne supprimez pas votre dossier.
3. `git status` doit montrer **6 fichier(s) modifié(s)** (tableau de la section 1) et les nouveaux fichiers.

Si un des fichiers modifiés a changé sur `main` depuis, ne le remplacez pas : reportez à la main les changements décrits en section 1 (repérés par un commentaire « partie N » dans les fichiers du zip).

## 4. Compiler

Visual Studio : **Ctrl+Maj+B**. Aucun nouveau paquet NuGet.

## 5. Créer et appliquer la migration

**Outils > Gestionnaire de package NuGet > Console du Gestionnaire de package** :

```powershell
Add-Migration AddStockMovements -OutputDir Data/Migrations
```

Avant d'appliquer, ouvrez `…_AddStockMovements.cs`. La méthode `Up` doit **seulement** :

- créer `StockMovements` (index `ProductVariantId, CreatedAt` et `CreatedAt`, clé vers `ProductVariants` en cascade, vers `Orders` et `AspNetUsers` en `SetNull`).

Elle ne doit supprimer ni modifier **aucune** table existante. Sinon : `Remove-Migration` et envoyez le contenu de `Up`.

```powershell
Update-Database
```

**Règle :** une seule personne crée une migration à la fois. Après fusion dans `main`, l'autre fait `git pull` avant d'en créer une.

## 6. Tester (F5)

| Test | Action | Résultat attendu |
|---|---|---|
| Clients | Admin > **Clients** | Liste des clients (pas les administrateurs) avec commandes et total livré |
| Recherche | Chercher une partie d'e-mail, un nom, un téléphone | Résultats corrects |
| Fiche | **Fiche** d'un client | Coordonnées, historique de commandes, aucun mot de passe |
| Désactiver | **Désactiver le compte**, puis le client tente de se connecter | Connexion refusée ; ses commandes restent visibles pour l'admin |
| Session ouverte | Client connecté dans un autre navigateur, désactivé par l'admin | Déconnecté à la prochaine vérification |
| Réactiver | **Réactiver le compte** | Connexion de nouveau possible |
| Protection | F12 : envoyer `SetActive` avec l'identifiant d'un administrateur / le sien | Introuvable / refusé |
| Journal : correction | Stocks > modifier 12 en 20 > Enregistrer ; **Historique** | Ligne +8 « Correction manuelle », « Stock 12 → 20 », auteur |
| Journal : commande | Un client commande 2 unités | Ligne −2 « Commande » avec le numéro (lien) |
| Journal : annulation | Annuler cette commande | Ligne +2 « Annulation » ; stock revenu |
| Journal : création | Créer une variante avec un stock de 5 | Ligne +5 « Stock initial » |
| Filtres | Historique > type « Commande » | Seulement ces lignes ; pagination conservée |
| Alertes | Mettre une variante à 0 | Pastille sur « Stocks » ; ligne en rupture dans le dashboard |
| Accès | Client ouvre `/Admin/Customers` | Accès refusé (TC22) |

## 7. Envoyer sur GitHub

```bash
git add .
git status
```

Vérifiez : les fichiers de la section 1, ce guide, les fichiers `…_AddStockMovements.cs`, `…_AddStockMovements.Designer.cs` et `ApplicationDbContextModelSnapshot.cs` ; aucun `bin/`, `obj/`, `secrets.json`, mot de passe ni image de `wwwroot/images/products`.

```bash
git commit -m "P8 lot B : clients, journal des mouvements de stock, alertes de stock"
git push -u origin feature/p8-clients-stocks
```

Sur https://github.com/RIME-N/Shiny : **Compare & pull request** (base `main`), titre `P8 lot B : clients, journal des mouvements de stock, alertes de stock`, **Create pull request**. L'autre teste puis **Merge pull request** ; chacune fait ensuite `git switch main` puis `git pull`.
