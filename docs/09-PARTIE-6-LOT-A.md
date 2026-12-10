# Partie 6, lot A — Validation de commande : intégration et GitHub

Branche : `feature/p6-commande`. Migration : `AddOrders`, créée **par une seule personne à la fois**, après avoir récupéré `main`.

Ce code a été écrit à partir du dépôt tel qu'il est après la partie 5 (lots A et B), mais il **n'a pas pu être compilé** avant livraison (pas de SDK .NET dans l'environnement de génération). Si la compilation échoue, envoyez le message d'erreur exact (code `CS…` ou `RZ…` et fichier).

**À faire avant :** la partie 5 (A et B) est fusionnée dans `main`.

## 1. Contenu du lot

| Fichier (dans `Shiny.Web/`) | Rôle |
|---|---|
| `Models/Entities/Order.cs` | `Order`, `OrderItem`, `OrderAddress` et les énumérations de statut et de paiement |
| `Data/Configurations/OrderConfiguration.cs` | Numéro unique, clés étrangères en `Restrict` (une commande n'est jamais supprimée avec le client ou le produit), index |
| `Services/Orders/OrderRules.cs` | Numéro `SH-yyMMdd-XXXXXX`, libellés, transitions de statut, annulation client, restitution de stock, définition d'une vente |
| `Services/Orders/IOrderLifecycle.cs` | Point d'extension appelé à la création et au changement de statut (utilisé par les lots B de la partie 6 et de la partie 8) |
| `Services/Orders/ICheckoutService.cs, CheckoutService.cs` | Validation de la commande dans **une transaction** (stock atomique, promo, adresse, panier vidé) |
| `ViewModels/Orders/CheckoutViewModels.cs` | Formulaire, page, résultat, confirmation |
| `Controllers/CheckoutController.cs` | `/Checkout` (formulaire, confirmation) — connexion obligatoire |
| `Views/Checkout/Index.cshtml, Confirmation.cshtml` | Page de validation et page de confirmation |
| `Views/Shared/_Amounts.cshtml` | Récapitulatif des montants partagé |
| `Extensions/OrdersExtensions.cs` | `AddShinyOrders()` |

**Fichiers existants modifiés :**

| Fichier | Changement |
|---|---|
| `Program.cs` | `builder.Services.AddShinyOrders();` |
| `Views/Cart/Index.cshtml` | « Valider la commande » devient un lien vers `/Checkout` lorsque `CanCheckout` |

### Ce que fait le lot

- **Adresse de livraison indépendante du profil** (TC12) : préremplie depuis le profil, modifiable, enregistrée comme instantané dans la commande ; le profil n'est pas modifié.
- **Paiement à la livraison uniquement** (TC13) : carte et chèque sont affichés désactivés ET refusés par le serveur si le formulaire est falsifié.
- **Revérification complète côté serveur** (TC14/TC15) : variantes, prix, soldes, stock, code promo sont recalculés ; le total du navigateur n'est jamais utilisé.
- **Stock sûr** : décrément atomique `StockQuantity >= quantité` dans une transaction, variantes traitées dans l'ordre de leur identifiant (pas d'interblocage) ; deux commandes simultanées ne peuvent pas rendre le stock négatif.
- **Instantanés** : nom, variante, prix normal, prix payé, réduction et code promo sont copiés dans la commande.
- **Frais de livraison** fixes (`Shop:DeliveryFee`, 7,000 DT), commande créée « En attente », paiement « À payer à la livraison », panier vidé.
- **Confirmation** réservée au propriétaire de la commande (un autre client reçoit « accès refusé »).

Hors de ce lot : Mes commandes, détail, annulation, statuts, notifications (lot B) : le lien « Voir ma commande » de la confirmation devient valide quand le lot B est fusionné.

## 2. Préparer la branche

Fermez l'application en cours d'exécution. Dans le dossier qui contient `Shiny.slnx` :

```bash
git switch main
git pull
git status
git switch -c feature/p6-commande
```

`git status` doit afficher `working tree clean`.

## 3. Copier les fichiers

1. Décompressez `shiny-p6-lotA.zip` dans un dossier **temporaire**.
2. Copiez les dossiers `Shiny.Web` et `docs` obtenus dans votre dossier du projet (à côté de `Shiny.slnx`) et acceptez **Remplacer les fichiers** : on fusionne les contenus, ne supprimez pas votre dossier.
3. `git status` doit montrer **2 fichier(s) modifié(s)** (tableau de la section 1) et les nouveaux fichiers.

Si un des fichiers modifiés a changé sur `main` depuis, ne le remplacez pas : reportez à la main les changements décrits en section 1 (repérés par un commentaire « partie N » dans les fichiers du zip).

## 4. Compiler

Visual Studio : **Ctrl+Maj+B**. Aucun nouveau paquet NuGet.

## 5. Créer et appliquer la migration

**Outils > Gestionnaire de package NuGet > Console du Gestionnaire de package** :

```powershell
Add-Migration AddOrders -OutputDir Data/Migrations
```

Avant d'appliquer, ouvrez `…_AddOrders.cs`. La méthode `Up` doit **seulement** :

- créer `Orders` (index unique sur `OrderNumber`, contrainte `CK_Orders_Total`), `OrderItems` (contrainte `CK_OrderItems_Quantity`) et `OrderAddresses` (index unique sur `OrderId`) ;
- les clés étrangères vers `AspNetUsers`, `Products` et `ProductVariants` sont en `Restrict`, celle vers `PromoCodes` en `SetNull`.

Elle ne doit supprimer ni modifier **aucune** table existante. Sinon : `Remove-Migration` et envoyez le contenu de `Up`.

```powershell
Update-Database
```

**Règle :** une seule personne crée une migration à la fois. Après fusion dans `main`, l'autre fait `git pull` avant d'en créer une.

## 6. Tester (F5)

| Test | Action | Résultat attendu |
|---|---|---|
| Accès | Panier vide, ouvrir `/Checkout` | Redirection vers le panier |
| Visiteur | Déconnectée, ouvrir `/Checkout` | Redirection vers la connexion |
| Préremplissage | Panier non vide > Valider la commande | Adresse du profil préremplie |
| **TC12** | Saisir une autre adresse, confirmer ; ouvrir Profil | Adresse de la commande conservée ; adresse du profil inchangée |
| **TC13** | F12 : activer le bouton « Carte » ou changer la valeur du mode de paiement, envoyer | Refusé : paiement indisponible |
| **TC14** | Confirmer une commande valide | Page de confirmation avec numéro `SH-…`, total, adresse, mode de paiement ; panier vide |
| Base | `SELECT * FROM Orders; SELECT * FROM OrderItems; SELECT * FROM OrderAddresses;` | Une commande « En attente », lignes avec noms et prix figés |
| Stock | Variante à stock 10, commander 3 | Stock 7 |
| **TC15** | Variante à stock 1 dans le panier de A et de B ; A confirme, puis B | B refusée : stock insuffisant ; stock = 0, jamais négatif |
| Prix falsifié | F12 : ajouter un champ `Total` au formulaire | Ignoré : total recalculé |
| Code promo | Commander avec un code valide | Réduction et code enregistrés ; utilisation du code +1 |
| Soldes | Commander un article soldé | Prix barré et prix payé enregistrés |
| Article désactivé | Désactiver un produit du panier puis valider | Validation bloquée avec message |
| **TC16 (début)** | Client B ouvre l'URL de confirmation de la commande de A | Accès refusé |

## 7. Envoyer sur GitHub

```bash
git add .
git status
```

Vérifiez : les fichiers de la section 1, ce guide, les fichiers `…_AddOrders.cs`, `…_AddOrders.Designer.cs` et `ApplicationDbContextModelSnapshot.cs` ; aucun `bin/`, `obj/`, `secrets.json`, mot de passe ni image de `wwwroot/images/products`.

```bash
git commit -m "P6 lot A : validation de commande, transaction stock, paiement a la livraison"
git push -u origin feature/p6-commande
```

Sur https://github.com/RIME-N/Shiny : **Compare & pull request** (base `main`), titre `P6 lot A : validation de commande, transaction stock, paiement a la livraison`, **Create pull request**. L'autre teste puis **Merge pull request** ; chacune fait ensuite `git switch main` puis `git pull`.
