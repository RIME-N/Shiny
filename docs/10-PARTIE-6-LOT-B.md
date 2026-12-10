# Partie 6, lot B — Suivi des commandes et notifications : intégration et GitHub

Branche : `feature/p6-suivi`. Migration : `AddOrderTracking`, créée **par une seule personne à la fois**, après avoir récupéré `main`.

Ce code a été écrit à partir du dépôt tel qu'il est après le lot A de la partie 6, mais il **n'a pas pu être compilé** avant livraison (pas de SDK .NET dans l'environnement de génération). Si la compilation échoue, envoyez le message d'erreur exact (code `CS…` ou `RZ…` et fichier).

**À faire avant :** le lot A de la partie 6 est fusionné dans `main` (entités de commande et `IOrderLifecycle`).

## 1. Contenu du lot

| Fichier (dans `Shiny.Web/`) | Rôle |
|---|---|
| `Models/Entities/OrderTracking.cs` | `OrderStatusHistory` et `Notification` |
| `Data/Configurations/OrderTrackingConfiguration.cs` | Index, clés étrangères (historique conservé si l'administrateur est supprimé) |
| `Services/Orders/IOrderServices.cs` | Interfaces `IOrderQueryService`, `IOrderStatusService`, `INotificationService` |
| `Services/Orders/OrderQueryService.cs` | Lecture : liste et détail client (jamais celle d'un autre), liste admin filtrée |
| `Services/Orders/OrderStatusService.cs` | Changements de statut : transition contrôlée, stock remis et code promo libéré à l'annulation, paiement « payé à la livraison » à la livraison |
| `Services/Orders/OrderTrackingLifecycle.cs` | Ajoute historique + notification à la création et à chaque changement (même transaction) |
| `Services/Orders/NotificationService.cs` | Compteur, liste, marquer lu |
| `ViewModels/Orders/OrderViewModels.cs` | Listes, détail, notifications |
| `Controllers/OrdersController.cs` | `/Orders`, `/Orders/{numéro}`, annulation par le client |
| `Controllers/NotificationsController.cs` | `/Notifications` : liste, ouvrir, tout marquer comme lu |
| `ViewComponents/NotificationBellViewComponent.cs + Views/Shared/Components/NotificationBell/Default.cshtml` | Cloche du menu avec le nombre de non lues |
| `Views/Orders/Index.cshtml, Details.cshtml, Views/Notifications/Index.cshtml` | Pages client |
| `Areas/Admin/Controllers/OrdersController.cs, Areas/Admin/Views/Orders/Index.cshtml, Details.cshtml` | Gestion admin : recherche, filtres, détail, changement de statut |
| `Views/Shared/_StatusBadge.cshtml, _SimplePager.cshtml` | Pastille de statut et pagination réutilisables |
| `Extensions/OrderTrackingExtensions.cs` | `AddShinyOrderTracking()` |

**Fichiers existants modifiés :**

| Fichier | Changement |
|---|---|
| `Program.cs` | `builder.Services.AddShinyOrderTracking();` **après** `AddShinyOrders()` |
| `Services/Orders/OrderRules.cs` | Heure de Tunisie (`Local`) et classes de pastille |
| `Views/Shared/_Layout.cshtml` | Cloche de notifications |
| `Views/Shared/_LoginPartial.cshtml` | Lien « Mes commandes » |
| `Views/Checkout/Confirmation.cshtml` | Date à l'heure de Tunisie |
| `Areas/Admin/Views/Shared/_AdminLayout.cshtml` | Entrée « Commandes » activée |
| `wwwroot/css/shiny-theme.css` | Pastilles de statut, frise d'historique, notifications |

### Ce que fait le lot

- **Mes commandes** : liste paginée, détail (articles au prix payé, adresse, paiement), frise d'historique.
- **Isolation (TC16)** : la commande d'un autre client donne « accès refusé » (403), un numéro inconnu 404 ; la requête filtre toujours sur le compte connecté.
- **Annulation par le client** uniquement tant que la commande est « En attente » ; le stock est remis, le code promo n'est plus compté, une seule fois même en cas de double clic.
- **Administration** : recherche par numéro, client, e-mail ou téléphone ; filtres statut et dates ; seules les transitions autorisées sont proposées ; chaque changement écrit une ligne d'historique (qui, quand) ; la commande « Livrée » passe le paiement à « Payé à la livraison ».
- **Notifications dans le site** (création, confirmation, préparation, livraison, livrée, annulée), avec lien vers la commande.
- Le bouton **Annuler** utilise le style harmonisé `btn-shiny-remove`.

Hors de ce lot : avis (partie 7), statistiques (partie 8).

## 2. Préparer la branche

Fermez l'application en cours d'exécution. Dans le dossier qui contient `Shiny.slnx` :

```bash
git switch main
git pull
git status
git switch -c feature/p6-suivi
```

`git status` doit afficher `working tree clean`.

## 3. Copier les fichiers

1. Décompressez `shiny-p6-lotB.zip` dans un dossier **temporaire**.
2. Copiez les dossiers `Shiny.Web` et `docs` obtenus dans votre dossier du projet (à côté de `Shiny.slnx`) et acceptez **Remplacer les fichiers** : on fusionne les contenus, ne supprimez pas votre dossier.
3. `git status` doit montrer **7 fichier(s) modifié(s)** (tableau de la section 1) et les nouveaux fichiers.

Si un des fichiers modifiés a changé sur `main` depuis, ne le remplacez pas : reportez à la main les changements décrits en section 1 (repérés par un commentaire « partie N » dans les fichiers du zip).

## 4. Compiler

Visual Studio : **Ctrl+Maj+B**. Aucun nouveau paquet NuGet.

## 5. Créer et appliquer la migration

**Outils > Gestionnaire de package NuGet > Console du Gestionnaire de package** :

```powershell
Add-Migration AddOrderTracking -OutputDir Data/Migrations
```

Avant d'appliquer, ouvrez `…_AddOrderTracking.cs`. La méthode `Up` doit **seulement** :

- créer `OrderStatusHistory` (index `OrderId, ChangedAt`, clé vers `Orders` en cascade, vers `AspNetUsers` en `SetNull`) ;
- créer `Notifications` (index `UserId, IsRead, CreatedAt`, clés vers `AspNetUsers` et `Orders` en cascade).

Elle ne doit supprimer ni modifier **aucune** table existante. Sinon : `Remove-Migration` et envoyez le contenu de `Up`.

```powershell
Update-Database
```

**Règle :** une seule personne crée une migration à la fois. Après fusion dans `main`, l'autre fait `git pull` avant d'en créer une.

## 6. Tester (F5)

| Test | Action | Résultat attendu |
|---|---|---|
| Mes commandes | Connectée, menu **Mes commandes** | Liste des commandes passées à la partie 6 (statut « En attente ») |
| Détail | Ouvrir une commande | Articles, montants, adresse, frise : « En attente » |
| Notification de création | Cloche du menu | Badge 1 « Commande enregistrée » ; la page Notifications l'ouvre et la marque lue |
| **TC16** | Client B ouvre `/Orders/<numéro de A>` | Accès refusé ; aucune donnée de A |
| Numéro inconnu | `/Orders/SH-000000-AAAAAA` | Page 404 |
| **TC19** | Admin > Commandes > ouvrir la commande > Confirmer, puis Préparer, Expédier, Livrer | Statut mis à jour à chaque étape, historique avec le nom de l'administrateur, notification client à chaque fois |
| Transition interdite | F12 : envoyer `newStatus=Delivered` sur une commande « En attente » | Refusé : changement impossible |
| Livrée | Après « Livrée » | Paiement « Payé à la livraison » ; plus de bouton de changement |
| Annulation client | Client : annuler une commande « En attente » | Statut « Annulée », stock remis (vérifier la variante), notification |
| Annulation impossible | Commande « Confirmée » : bouton absent ; envoyer le POST à la main | Message « ne peut plus être annulée » |
| Double annulation | Envoyer deux fois le POST d'annulation | Stock remis **une seule fois** |
| Recherche admin | Filtrer par numéro, statut, dates | Résultats corrects, pagination conservant les filtres |
| Accès admin | Client ouvre `/Admin/Orders` | Accès refusé (TC22) |

## 7. Envoyer sur GitHub

```bash
git add .
git status
```

Vérifiez : les fichiers de la section 1, ce guide, les fichiers `…_AddOrderTracking.cs`, `…_AddOrderTracking.Designer.cs` et `ApplicationDbContextModelSnapshot.cs` ; aucun `bin/`, `obj/`, `secrets.json`, mot de passe ni image de `wwwroot/images/products`.

```bash
git commit -m "P6 lot B : suivi des commandes, annulation, notifications, admin commandes"
git push -u origin feature/p6-suivi
```

Sur https://github.com/RIME-N/Shiny : **Compare & pull request** (base `main`), titre `P6 lot B : suivi des commandes, annulation, notifications, admin commandes`, **Create pull request**. L'autre teste puis **Merge pull request** ; chacune fait ensuite `git switch main` puis `git pull`.
