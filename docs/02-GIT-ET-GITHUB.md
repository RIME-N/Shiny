# Pousser le projet sur GitHub et travailler à deux

Les commandes se tapent dans **Affichage > Terminal** de Visual Studio, dans le dossier qui contient `Shiny.slnx`.

## 1. Préparer Git (chacune, une fois)

```bash
git config --global user.name "Votre Nom"
git config --global user.email "adresse-de-votre-compte-github@exemple.com"
```

## 2. Créer le dépôt (A)

1. Sur github.com : **+ > New repository**.
2. Nom : `shiny`, visibilité **Private**.
3. Ne cochez **ni** README, **ni** .gitignore, **ni** licence (le projet les a déjà ou n'en a pas besoin).
4. **Create repository**, puis copiez l'adresse HTTPS.

## 3. Premier envoi (A, après la liste de contrôle de la configuration)

```bash
git init -b main
git add .
git status
```

Lisez la liste : aucun dossier `bin/`, `obj/`, `.vs/`, aucun fichier avec un mot de passe. Les fichiers de `Data/Migrations` doivent y être.

```bash
git commit -m "Partie 1 : initialisation du projet et base de données"
git remote add origin https://github.com/VOTRE-COMPTE/shiny.git
git push -u origin main
```

Au premier `push`, une fenêtre s'ouvre pour vous connecter à GitHub dans le navigateur.

## 4. Ajouter la camarade

- A : dépôt > **Settings > Collaborators > Add people**.
- B : accepter l'invitation, puis :

```bash
cd C:\Projets
git clone https://github.com/VOTRE-COMPTE/shiny.git
cd shiny
```

Ensuite B suit `01-CONFIGURATION.md` (étapes 2 à 6).

## 5. Cycle pour chaque partie suivante

### a) Partir d'un `main` à jour

```bash
git switch main
git pull
git switch -c feature/p2-auth
```

(Le nom de chaque branche est dans `00-REPARTITION-DES-TACHES.md`.)

### b) Ajouter le code, tester, enregistrer

Copiez les fichiers de votre lot, compilez, appliquez la migration, testez, puis :

```bash
git status
git add .
git commit -m "P2 : inscription et connexion"
git push -u origin feature/p2-auth
```

### c) Pull Request

Sur GitHub : **Compare & pull request** > base `main` > décrire ce qui a été fait > **Create pull request**. L'autre teste la branche :

```bash
git fetch
git switch feature/p2-auth
```

Si tout va bien : **Merge pull request**. Puis chacune :

```bash
git switch main
git pull
```

Et dans la console NuGet : `Update-Database`.

### d) Récupérer le travail de l'autre dans sa branche

```bash
git fetch
git merge origin/main
```

## 6. Conflits

- Visual Studio ouvre un éditeur de fusion : gardez ce qui est nécessaire des deux côtés, compilez, puis `git add` et `git commit`.
- **Conflit dans `Data/Migrations`** : ne le corrigez pas à la main. Avant de fusionner, celle qui est en second retire sa migration (`Remove-Migration` ; si elle était déjà appliquée, d'abord `Update-Database NomDeLaMigrationPrecedente`), fait `git commit`, `git merge origin/main`, puis recrée sa migration.

## 7. Si un mot de passe a été poussé

Changez-le immédiatement dans MySQL. Le supprimer du fichier ne suffit pas : il reste dans l'historique.
