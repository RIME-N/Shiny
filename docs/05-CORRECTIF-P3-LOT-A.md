# Correctif partie 3, lot A — couleurs SHINY et images .jfif

À appliquer **par-dessus** le lot A de la partie 3. Aucune migration, aucun nouveau paquet.

## 1. Ce qui change

| Demande | Correction |
|---|---|
| Onglets Produits / Catégories / Stocks en bleu | Onglet actif en rose SHINY (`#a3245c`), arrondi |
| Boutons Modifier, Détails, Filtrer, Principale en bleu | Boutons à contour en rose ; Désactiver, Activer, Annuler, Effacer en gris chaud (beige au survol) ; Supprimer reste rouge |
| État « Active » en vert | Pastilles aux couleurs de la charte : **Active** rose clair, **Inactive** beige, **Stock faible** or, **Rupture** encre foncée |
| Liste déroulante bleue (Filtrer par catégorie, par état) | Liste ouverte aux couleurs SHINY : survol rose clair, choix en rose, flèche rose |
| Pagination et filtre « Stock faible » | Même charte (rose, or) |
| Images `.jfif` | Acceptées ; enregistrées en `.jpg` |

Les couleurs sont définies dans `shiny-theme.css`, donc le site public en profite aussi (boutons à contour, pagination, onglets) : la charte reste la même partout.

Limite connue : le style de la **liste ouverte** (survol rose) ne s'applique que sur les navigateurs récents (Chrome et Edge 135 ou plus). Firefox et Safari gardent la liste native du système ; le reste des corrections s'y applique normalement.

## 2. Fichiers (9)

Dans `Shiny.Web/` :

| Fichier | Type |
|---|---|
| `wwwroot/css/shiny-theme.css` | **Remplacé** (votre fichier + une section ajoutée à la fin) |
| `wwwroot/css/shiny-admin.css` | **Remplacé** (votre fichier + une section ajoutée à la fin) |
| `Services/ImageStorageService.cs` | **Remplacé** (`.jfif` accepté) |
| `Areas/Admin/Views/Categories/Index.cshtml` | **Remplacé** (pastilles) |
| `Areas/Admin/Views/Products/Index.cshtml` | **Remplacé** (pastilles) |
| `Areas/Admin/Views/Products/Details.cshtml` | **Remplacé** (pastilles, `.jfif`) |
| `Areas/Admin/Views/Products/_ProductForm.cshtml` | **Remplacé** (`.jfif`) |
| `Areas/Admin/Views/Variants/_VariantForm.cshtml` | **Remplacé** (`.jfif`) |
| `Areas/Admin/Views/Stock/Index.cshtml` | **Remplacé** (pastilles) |

Les deux fichiers CSS reprennent **exactement** ceux de votre `wwwroot.zip`. Si vous les avez modifiés depuis, ajoutez à la main la section finale de chacun (commentaire « Partie 3 ») au lieu de remplacer.

## 3. Intégration

Fermez l'application. Dans le terminal, dans le dossier qui contient `Shiny.slnx` :

**Si la Pull Request du lot A n'est pas encore fusionnée**, restez sur la même branche :

```bash
git switch feature/p3-admin-produits
git status
```

**Si elle est déjà fusionnée dans `main`** :

```bash
git switch main
git pull
git switch -c fix/p3-couleurs-jfif
```

Ensuite :

1. Décompressez `shiny-p3-lotA-correctif.zip` dans un dossier **temporaire**.
2. Copiez le dossier `Shiny.Web` (et `docs`) obtenu dans votre dossier du projet, à côté de `Shiny.slnx`.
3. Acceptez **Remplacer les fichiers**. Ne supprimez pas votre dossier `Shiny.Web`.
4. `git status` doit montrer **9 fichiers modifiés**, plus 1 nouveau (`docs/05-CORRECTIF-P3-LOT-A.md`).
5. Lancez l'application (F5), puis **Ctrl+F5** dans le navigateur pour vider le cache des feuilles de style.

## 4. Tester

| Test | Résultat attendu |
|---|---|
| Barre Produits / Catégories / Stocks | Onglet actif rose, arrondi |
| Boutons Modifier, Détails, Filtrer | Contour rose ; plein au survol |
| Désactiver / Activer | Gris chaud |
| Supprimer | Rouge |
| Pastille « Active » (catégories, produits, variantes, stocks) | Rose clair, plus de vert |
| Pastilles Inactive, Stock faible, Rupture | Beige, or, encre foncée |
| Listes déroulantes (catégorie, état) | Ouvertes : survol rose clair, choix en rose |
| Pagination | Page active en rose |
| Image `.jfif` | Acceptée (produit, galerie, variante) ; visible dans la liste ; fichier enregistré en `.jpg` |
| Fichier `.txt` renommé en `.jfif` | Refusé : « Le contenu du fichier n'est pas une image… » |
| Image `.gif` | Refusée : « Format refusé : utilisez une image JPG, JFIF, PNG ou WEBP. » |

## 5. Envoyer sur GitHub

```bash
git add .
git status
```

Vérifiez : 9 fichiers modifiés, le guide en nouveau fichier, **aucune image** de `wwwroot/images/products` (la règle `.gitignore` du lot A doit être en place), aucun `bin/`, `obj/` ni secret.

```bash
git commit -m "P3 lot A : couleurs SHINY pour l'administration et images .jfif"
git push -u origin fix/p3-couleurs-jfif
```

(Sur la branche `feature/p3-admin-produits` : `git push` suffit.) Puis, sur https://github.com/RIME-N/Shiny : **Compare & pull request**, base `main`, et l'autre personne teste et fusionne.

## 6. Dépannage

| Problème | Solution |
|---|---|
| Les couleurs sont restées bleues | Ctrl+F5 ; vérifier que `shiny-theme.css` est bien remplacé (la section « Partie 3 » est à la fin du fichier) |
| Les pastilles n'ont pas de couleur | `shiny-admin.css` non remplacé |
| Liste déroulante bleue sous Firefox ou Safari | Limite connue du navigateur, voir section 1 |
| `.jfif` toujours refusé | `ImageStorageService.cs` non remplacé, ou application non redémarrée |
