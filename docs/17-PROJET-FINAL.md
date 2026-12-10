# SHINY — Projet final (parties 1 à 9) : guide d'implémentation

Ce guide installe le projet complet en **une seule fois** (pas lot par lot). Il remplace les guides 07 à 16 pour l'installation ; ceux-ci restent utiles comme détail d'une partie.

Le code **n'a pas pu être compilé** avant livraison (pas de SDK .NET dans l'environnement de génération). Si la compilation échoue, envoyez le message d'erreur exact (code `CS…` ou `RZ…` et fichier).

## 1. Ce que contient le projet

| Partie | Contenu |
|---|---|
| 1–2 | Base MySQL, Identity, rôles Client / Admin, profil, layouts |
| 3 | Administration des produits, catégories, variantes, stocks ; catalogue public, fiche produit |
| 4 | Panier, favoris, codes promo (CRUD admin) |
| **5** | Soldes (prix barrés, page Promotions, admin), règle de cumul soldes / code promo, **nouveau bouton « Retirer »** |
| **6** | Validation de commande (transaction, stock atomique, paiement à la livraison), Mes commandes, annulation, statuts admin, historique, notifications |
| **7** | Avis après livraison, note moyenne, modération, meilleures ventes, tri par popularité, suggestions |
| **8** | Tableau de bord, clients (activation), journal et alertes de stock |
| **9** | Boîte de réception des messages de contact |

Règles retenues : pas de cumul soldes + code promo sur un même article ; livraison fixe 7,000 DT (`Shop:DeliveryFee`) ; paiement à la livraison seulement ; stock décrémenté à la commande et remis à l'annulation ; le client annule tant que la commande est « En attente » ; notifications dans le site ; un avis par client et produit (modifiable) ; **une vente = une commande livrée** (partout, y compris le tableau de bord).

## 2. Installer

Fermez l'application et Visual Studio, puis :

1. Décompressez `shiny-projet-final.zip` dans un dossier **temporaire** : on obtient un dossier `Shiny` (avec `Shiny.slnx`, `Shiny.Web`, `docs`).
2. Dans votre dépôt (déjà à jour : `git switch main`, `git pull`, `git switch -c feature/projet-final`), copiez le **contenu** du dossier `Shiny` temporaire par-dessus votre dossier du projet, en acceptant **Remplacer les fichiers**. Ne supprimez pas votre dossier : on fusionne.
3. **Ne remplacez pas** vos secrets (`secrets.json` est hors dépôt) ni vos images (`wwwroot/images/products`).
4. `git status` doit montrer des fichiers modifiés et de nombreux nouveaux fichiers (`Services/Orders`, `Services/Reviews`, `Services/Dashboard`, `Areas/Admin/Views/Orders`, etc.).

Aucune modification de la configuration n'est nécessaire (`appsettings.json`, secrets, compte admin : voir `docs/01-CONFIGURATION.md`). Aucun nouveau paquet NuGet.

## 3. Compiler

Visual Studio : **Ctrl+Maj+B**. Corrigez ou envoyez les erreurs éventuelles avant de continuer.

## 4. Créer une seule migration

Les parties 5 à 9 ajoutent 8 tables. Créez **une** migration pour toutes (Outils > Gestionnaire de package NuGet > Console) :

```powershell
Add-Migration AddPartsFiveToNine -OutputDir Data/Migrations
```

Ouvrez `…_AddPartsFiveToNine.cs`. La méthode `Up` doit **seulement** créer ces tables :

- `ProductDiscounts` (contraintes `CK_ProductDiscounts_Value` et `CK_ProductDiscounts_Period`)
- `Orders` (index unique `OrderNumber`, `CK_Orders_Total`), `OrderItems` (`CK_OrderItems_Quantity`), `OrderAddresses`
- `OrderStatusHistory`, `Notifications`
- `Reviews` (index unique `ProductId, UserId`, `CK_Reviews_Rating`)
- `StockMovements`

Elle ne doit supprimer ni modifier **aucune** table existante (Identity, produits, panier, favoris, promo, contact). Sinon : `Remove-Migration` et envoyez le contenu de `Up`.

```powershell
Update-Database
```

Si vous avez déjà appliqué certaines migrations de lots séparés, ne recréez pas celles-ci : la commande `Add-Migration` ne génère que ce qui manque.

## 5. Données de test minimales

Dans l'administration, préparez : un produit **P1** à variante unique (30,000 DT, stock 10) et un produit **P2** à deux variantes (Rose stock 12, Nude stock 0), dans deux catégories. Deux comptes clients **A** et **B** (avec date de naissance et gouvernorats différents) et le compte admin. Un code promo **PROMO10** (10 %, combinable désactivé).

## 6. Parcours de test (F5)

### Parcours client

| Réf. | Action | Résultat attendu |
|---|---|---|
| Soldes | Admin > Soldes : P1, 20 %, aujourd'hui → +7 jours | Prix barré 30,000, prix 24,000 et « -20 % » sur la carte, la fiche, la page **Promotions**, l'accueil |
| Soldes | Créer une 2e solde de P1 sur la même période ; une solde donnant un prix négatif | Refusées |
| **TC10** | A : panier de P2 (Rose × 3), code PROMO10 | Réduction de 10 % ; total = sous-total − réduction + 7,000 |
| Cumul | A : panier avec P1 soldé + article normal, PROMO10 non combinable | Réduction sur l'article normal seulement |
| **TC11** | Code expiré ou inconnu | Refusé avec la raison |
| **Retirer** | Panier, bloc code promo, favoris | Bouton en pastille rose avec icône (plus de lien rouge) ; focus clavier visible |
| **TC12** | A : Valider la commande avec une adresse différente de celle du profil | Adresse de commande conservée ; profil inchangé |
| **TC13** | F12 : activer « Carte » / changer le mode de paiement, envoyer | Refusé |
| **TC14** | A confirme une commande valide | Confirmation avec numéro `SH-…` ; panier vide ; stock diminué |
| **TC15** | Variante à stock 1 dans les paniers de A et B ; A confirme puis B | B refusé ; stock 0, jamais négatif |
| Prix falsifié | F12 : champ `Total` ajouté au formulaire | Ignoré, total recalculé |
| **TC16** | B ouvre `/Orders/<numéro de A>` et l'URL de confirmation de A | Accès refusé, aucune donnée |
| Annulation | A annule une commande « En attente » | Annulée ; stock remis ; code promo libéré ; notification |
| Annulation (limite) | Commande « Confirmée » | Pas de bouton ; POST manuel refusé |
| Double annulation | Envoyer deux fois le POST | Stock remis une seule fois |
| Notifications | Cloche du menu | Compteur ; ouvrir marque lue et mène à la commande |

### Parcours administrateur

| Réf. | Action | Résultat attendu |
|---|---|---|
| **TC19** | Admin > Commandes > Confirmer, Préparer, Expédier, Livrer | Statut et historique (avec le nom de l'admin) mis à jour ; notification client à chaque étape ; paiement « Payé à la livraison » à la fin |
| Transition | F12 : `newStatus=Delivered` sur une commande « En attente » | Refusé |
| Recherche | Filtrer par numéro, statut, dates, client | Résultats et pagination corrects |
| **TC17** | Client sans commande livrée : fiche de P1 ; POST d'avis forcé | Pas de formulaire ; POST refusé |
| **TC18** | Après livraison de P1 : note 4 + commentaire | Avis publié, étoiles et moyenne sur la carte et la fiche ; modifiable sans doublon |
| Modération | Admin > Avis > Masquer | Avis et moyenne retirés ; Rétablir |
| Ventes | Livrer des commandes (P1 × 3, P2 × 1) | « Meilleures ventes » (accueil), tri **Popularité** : P1 avant P2 ; une annulée ne compte pas |
| Suggestions | A connecté, accueil | « Suggestions d'après vos achats » (jamais un produit déjà acheté) ; nouveau client : « Nos meilleures ventes » ou « À découvrir » |
| **TC20** | Dashboard 30 jours | CA = somme des commandes livrées (comparer avec `SELECT COUNT(*), SUM(TotalAmount) FROM Orders WHERE Status=4 …`) ; statuts, top produits, gouvernorats de livraison, tranches d'âge agrégées cohérents |
| Périodes | 7 / 30 / 90 jours, depuis janvier, dates libres | Chiffres et graphique mis à jour ; période inversée ou > 1 an corrigée |
| Clients | Admin > Clients : recherche, fiche, **Désactiver** | Le client ne peut plus se connecter ; commandes conservées ; **Réactiver** ; impossible de désactiver un admin ou soi-même |
| Journal | Stocks > modifier 12 → 20 ; commande ; annulation ; **Historique** | Lignes +8 (correction), −n (commande), +n (annulation), avec auteur |
| Alertes | Variante à 0 | Pastille sur « Stocks » ; ligne dans le dashboard |
| **TC21** | Contact : envoyer un message | Visible dans Admin > Messages (pastille « nouveaux ») |
| Messages | Marquer En cours puis Traité ; envoyer `<script>…` | Statuts et compteurs corrects ; script affiché comme texte |
| **TC22** | Client ouvre `/Admin`, `/Admin/Orders`, `/Admin/Customers`, `/Admin/Messages`… | Accès refusé |

## 7. Envoyer sur GitHub

```bash
git add .
git status
```

Vérifiez : le code, `docs/`, les fichiers `…_AddPartsFiveToNine.cs`, `…_AddPartsFiveToNine.Designer.cs` et `ApplicationDbContextModelSnapshot.cs` (modifié) ; aucun `bin/`, `obj/`, `secrets.json`, mot de passe ni image de `wwwroot/images/products`.

```bash
git commit -m "Projet final : parties 5 a 9 (soldes, commandes, avis, dashboard, clients, messages)"
git push -u origin feature/projet-final
```

Sur https://github.com/RIME-N/Shiny : **Compare & pull request** (base `main`), **Create pull request**. L'autre teste le parcours de la section 6 puis fait **Merge pull request** ; chacune fait ensuite `git switch main` puis `git pull`.

## 8. Limites connues

- Code non compilé : la première compilation peut révéler des erreurs à corriger.
- Pas de paiement en ligne, pas d'e-mail (notifications dans le site), pas de retours ni remboursements (hors périmètre).
- La partie 10 (tests automatisés, diagramme de classes, schéma de base, README final, présentation) reste à faire.
