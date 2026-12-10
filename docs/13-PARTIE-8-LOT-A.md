# Partie 8, lot A — Tableau de bord : intégration et GitHub

Branche : `feature/p8-dashboard`. Migration : **aucune** (pas de nouvelle table : ne lancez pas `Add-Migration`).

Ce code a été écrit à partir du dépôt tel qu'il est après la partie 7 (lots A et B), mais il **n'a pas pu être compilé** avant livraison (pas de SDK .NET dans l'environnement de génération). Si la compilation échoue, envoyez le message d'erreur exact (code `CS…` ou `RZ…` et fichier).

**À faire avant :** les parties 6 et 7 sont fusionnées (le tableau de bord lit les commandes livrées et utilise `OrderRules.Local`).

## 1. Contenu du lot

| Fichier (dans `Shiny.Web/`) | Rôle |
|---|---|
| `Services/Dashboard/DashboardRules.cs` | Tranches d'âge, période (raccourcis 7 / 30 / 90 jours / depuis janvier, ou dates libres, 366 jours maximum), jours de Tunisie |
| `Services/Dashboard/ClientQuery.cs` | Requête des comptes clients (non administrateurs), réutilisée par le lot B |
| `Services/Dashboard/IDashboardService.cs, DashboardService.cs` | Toutes les statistiques |
| `ViewModels/Dashboard/DashboardViewModels.cs` | Modèle du tableau de bord |
| `Views/Shared/_BarList.cshtml, _ColumnChart.cshtml` | Barres et histogramme SVG **sans bibliothèque**, valeurs toujours écrites en texte |
| `Extensions/DashboardExtensions.cs` | `AddShinyDashboard()` |

**Fichiers existants modifiés :**

| Fichier | Changement |
|---|---|
| `Program.cs` | `builder.Services.AddShinyDashboard();` |
| `Areas/Admin/Controllers/DashboardController.cs` | Période demandée → service |
| `Areas/Admin/Views/Dashboard/Index.cshtml` | Page complète (remplace l'ancien tableau provisoire) |
| `wwwroot/css/shiny-theme.css` | Barres et graphique |

### Ce que fait le lot

- **Définition d'une vente (cohérente partout)** : commande **livrée**. Chiffre d'affaires = total des commandes livrées de la période (livraison comprise, code promo déduit), selon la date de la commande.
- **Cartes** : chiffre d'affaires, panier moyen, commandes (dont en attente), alertes de stock (rupture + stock faible), produits actifs, clients (+ nouveaux sur la période).
- **Graphiques** : ventes par jour (par mois au-delà de 62 jours), commandes par statut, 5 produits les plus vendus, gouvernorats de **livraison**, tranches d'âge.
- **Confidentialité** : les âges sont **agrégés** (une cliente compte une fois par tranche ; « Non renseigné » ; jamais de date de naissance affichée).
- **Alertes de stock** : les 8 variantes actives les plus basses (≤ seuil), avec état « Rupture » ou « Stock faible ».
- Accès réservé au rôle Admin (TC22).

Hors de ce lot : clients, journal et alertes dans le menu (lot B).

## 2. Préparer la branche

Fermez l'application en cours d'exécution. Dans le dossier qui contient `Shiny.slnx` :

```bash
git switch main
git pull
git status
git switch -c feature/p8-dashboard
```

`git status` doit afficher `working tree clean`.

## 3. Copier les fichiers

1. Décompressez `shiny-p8-lotA.zip` dans un dossier **temporaire**.
2. Copiez les dossiers `Shiny.Web` et `docs` obtenus dans votre dossier du projet (à côté de `Shiny.slnx`) et acceptez **Remplacer les fichiers** : on fusionne les contenus, ne supprimez pas votre dossier.
3. `git status` doit montrer **4 fichier(s) modifié(s)** (tableau de la section 1) et les nouveaux fichiers.

Si un des fichiers modifiés a changé sur `main` depuis, ne le remplacez pas : reportez à la main les changements décrits en section 1 (repérés par un commentaire « partie N » dans les fichiers du zip).

## 4. Compiler

Visual Studio : **Ctrl+Maj+B**. Aucun nouveau paquet NuGet.

## 5. Tester (F5)

| Test | Action | Résultat attendu |
|---|---|---|
| **TC20** Cohérence | Dashboard > 30 jours ; comparer avec `SELECT COUNT(*), SUM(TotalAmount) FROM Orders WHERE Status=4 AND OrderDate >= <début>;` | Chiffre d'affaires et nombre de commandes livrées identiques |
| Statuts | Comparer « Commandes par statut » à `SELECT Status, COUNT(*) FROM Orders GROUP BY Status;` | Mêmes nombres |
| Annulée ≠ vente | Annuler une commande | Le chiffre d'affaires ne change pas |
| Livrer | Livrer une commande | Chiffre d'affaires et top produits augmentent |
| Périodes | Boutons 7 / 30 / 90 jours / Depuis janvier | Période affichée et chiffres changent |
| Dates libres | Du/Au personnalisés ; inverser les deux dates | Corrigé sans erreur ; > 1 an ramené à 366 jours |
| Régions | Commandes livrées vers plusieurs gouvernorats | Barres cohérentes avec les adresses de LIVRAISON |
| Âges | Clientes de dates de naissance variées | Tranches agrégées, aucune date individuelle visible |
| Stock | Mettre une variante à 0 et une à son seuil | Apparaissent dans « Alertes de stock » avec le bon état |
| Sans données | Période sans vente | « Aucune donnée sur cette période », pas d'erreur |
| Accès | Client ouvre `/Admin` | Accès refusé (TC22) |

## 6. Envoyer sur GitHub

```bash
git add .
git status
```

Vérifiez : les fichiers de la section 1, ce guide ; aucun `bin/`, `obj/`, `secrets.json`, mot de passe ni image de `wwwroot/images/products`.

```bash
git commit -m "P8 lot A : tableau de bord (ventes livrees, statuts, produits, regions, ages, alertes)"
git push -u origin feature/p8-dashboard
```

Sur https://github.com/RIME-N/Shiny : **Compare & pull request** (base `main`), titre `P8 lot A : tableau de bord`, **Create pull request**. L'autre teste puis **Merge pull request** ; chacune fait ensuite `git switch main` puis `git pull`.
