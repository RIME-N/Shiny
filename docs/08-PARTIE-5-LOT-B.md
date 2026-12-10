# Partie 5, lot B — Codes promo et règle de cumul : intégration et GitHub

Branche : `feature/p5-codes-promo`. Migration : **aucune** (pas de nouvelle table : ne lancez pas `Add-Migration`).

Ce code a été écrit à partir du dépôt tel qu'il est après le lot A de la partie 5, mais il **n'a pas pu être compilé** avant livraison (pas de SDK .NET dans l'environnement de génération). Si la compilation échoue, envoyez le message d'erreur exact (code `CS…` ou `RZ…` et fichier).

**À faire avant :** le lot A de la partie 5 est fusionné dans `main` (le lot B s'appuie sur `PriceService`).

## 1. Contenu du lot

| Fichier (dans `Shiny.Web/`) | Rôle |
|---|---|

**Fichiers existants modifiés :**

| Fichier | Changement |
|---|---|
| `Services/Promo/PromoRules.cs` | `Evaluate` reçoit le sous-total **hors articles soldés** : un code non cumulable ne réduit que les articles au prix normal et est refusé (« non cumulable ») s'il n'y en a aucun |
| `Services/Promo/IPromoCodeService.cs, PromoCodeService.cs, PromoCartService.cs` | Nouveau paramètre optionnel `nonDiscounted` |
| `Controllers/PromoController.cs` | Transmet le montant hors soldes |
| `ViewComponents/PromoBoxViewComponent.cs` | Idem |
| `Views/Cart/Index.cshtml` | `nonDiscounted` passé au bloc code promo |

### Ce que fait le lot

- **Règle de cumul retenue** : pas de cumul soldes + code promo **sur un même article**. Un code marqué « non combinable » s'applique aux seuls articles non soldés ; un code combinable s'applique à tout le panier.
- Le montant minimum de commande, les dates, les limites globale et par client, et le pourcentage plafonné restent contrôlés côté serveur.
- Le code et la réduction appliquée sont enregistrés dans la commande à la partie 6.

Hors de ce lot : enregistrement de l'utilisation à la commande (partie 6, lot A).

## 2. Préparer la branche

Fermez l'application en cours d'exécution. Dans le dossier qui contient `Shiny.slnx` :

```bash
git switch main
git pull
git status
git switch -c feature/p5-codes-promo
```

`git status` doit afficher `working tree clean`.

## 3. Copier les fichiers

1. Décompressez `shiny-p5-lotB.zip` dans un dossier **temporaire**.
2. Copiez les dossiers `Shiny.Web` et `docs` obtenus dans votre dossier du projet (à côté de `Shiny.slnx`) et acceptez **Remplacer les fichiers** : on fusionne les contenus, ne supprimez pas votre dossier.
3. `git status` doit montrer **5 fichier(s) modifié(s)** (tableau de la section 1) et les nouveaux fichiers.

Si un des fichiers modifiés a changé sur `main` depuis, ne le remplacez pas : reportez à la main les changements décrits en section 1 (repérés par un commentaire « partie N » dans les fichiers du zip).

## 4. Compiler

Visual Studio : **Ctrl+Maj+B**. Aucun nouveau paquet NuGet.

## 5. Tester (F5)

| Test | Action | Résultat attendu |
|---|---|---|
| **TC10** Code valide | Panier de 90,000 DT (articles non soldés), code 10 % | Réduction -9,000 DT, total recalculé (+7,000 DT livraison) |
| **TC11** Code expiré | Saisir un code dont la date de fin est passée | Refusé avec la raison |
| Code inconnu / inactif | Saisir « XXXX », puis un code désactivé | Refusé |
| Montant minimum | Code à minimum 100 DT sur un panier de 90 DT | Refusé, minimum indiqué |
| Cumul interdit | Code non combinable, panier avec un article soldé et un article normal | Réduction calculée sur l'article normal seulement |
| Cumul interdit (tout soldé) | Même code, panier 100 % soldé | Refusé : non cumulable avec les soldes |
| Code combinable | Code combinable sur panier avec solde | Réduction sur tout le panier |
| Retirer le code | Bouton **Retirer** du bloc code promo | Code retiré, total recalculé ; bouton au nouveau style |

## 6. Envoyer sur GitHub

```bash
git add .
git status
```

Vérifiez : les fichiers de la section 1, ce guide ; aucun `bin/`, `obj/`, `secrets.json`, mot de passe ni image de `wwwroot/images/products`.

```bash
git commit -m "P5 lot B : regle de cumul des codes promo avec les soldes"
git push -u origin feature/p5-codes-promo
```

Sur https://github.com/RIME-N/Shiny : **Compare & pull request** (base `main`), titre `P5 lot B : regle de cumul des codes promo avec les soldes`, **Create pull request**. L'autre teste puis **Merge pull request** ; chacune fait ensuite `git switch main` puis `git pull`.
