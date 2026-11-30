# Configuration du projet (Windows + Visual Studio)

À faire par **chacune de vous**, une seule fois.

## Étape 1 — Installer les outils

| Outil | Version | Remarque |
|---|---|---|
| Visual Studio | **2026** (Community, gratuit) | Visual Studio 2022 ne gère pas .NET 10 |
| Charge de travail | **Développement web et ASP.NET** | À cocher dans *Visual Studio Installer* ; inclut le SDK .NET 10 |
| MySQL Server | **8.4** (ou 8.0 déjà installé) | Via l'installateur officiel de dev.mysql.com |
| MySQL Workbench | récent | Pour exécuter le SQL et voir les tables |
| Git | récent | git-scm.com |

Pendant l'installation de MySQL, notez le mot de passe `root` et gardez le port `3306`.

### Les versions du projet

| Élément | Version | Pourquoi |
|---|---|---|
| .NET | 10 (LTS) | Version à support long actuelle |
| EF Core | 9.0.x | Version prise en charge par Pomelo 9 |
| Pomelo.EntityFrameworkCore.MySql | 9.0.0 | Fournisseur demandé par le cahier des charges |

**À savoir :** EF Core 9 n'est plus maintenu depuis novembre 2026, et Pomelo ne propose pas de version pour EF Core 10. Ce choix respecte le cahier des charges et convient à un projet d'étude. Pour une mise en production, il faudrait changer de fournisseur (par exemple `Microting.EntityFrameworkCore.MySql`). **Ne mettez pas à jour les paquets EF Core vers 10.x** dans l'interface NuGet.

De même, MySQL 8.0 n'est plus maintenu depuis avril 2026 : préférez la 8.4.

## Étape 2 — Créer la base et l'utilisateur

Dans MySQL Workbench, connectée en `root`, exécutez (remplacez le mot de passe) :

```sql
CREATE DATABASE shiny_db CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
CREATE USER 'shiny_user'@'localhost' IDENTIFIED BY 'ChoisissezUnMotDePasse';
GRANT ALL PRIVILEGES ON shiny_db.* TO 'shiny_user'@'localhost';
FLUSH PRIVILEGES;
SELECT VERSION();
```

Notez le résultat de `SELECT VERSION();`.

## Étape 3 — Ouvrir le projet

1. Décompressez l'archive dans un chemin court, par exemple `C:\Projets\shiny` (évitez OneDrive).
2. Ouvrez **`Shiny.slnx`** avec Visual Studio.
3. Attendez la restauration des paquets NuGet (connexion Internet nécessaire). Sinon : clic droit sur la solution > **Restaurer les packages NuGet**.
4. Clic droit sur `Shiny.Web` > **Définir comme projet de démarrage**.

> Vous n'avez pas à créer un nouveau projet : il est déjà créé à partir du modèle *ASP.NET Core MVC*.

## Étape 4 — Enregistrer la chaîne de connexion (secret)

Clic droit sur `Shiny.Web` > **Gérer les secrets utilisateur**. Un fichier `secrets.json` s'ouvre. Collez :

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "server=localhost;port=3306;database=shiny_db;user=shiny_user;password=ChoisissezUnMotDePasse"
  },
  "Database": {
    "ServerVersion": "8.4.0"
  }
}
```

- Mettez **votre** mot de passe, et dans `ServerVersion` **votre** version (ex. `8.0.40`).
- Ce fichier reste sur votre ordinateur, hors du projet : il n'est jamais poussé.
- **N'écrivez jamais le mot de passe dans `appsettings.json`.**

## Étape 5 — Créer les tables

Menu **Outils > Gestionnaire de package NuGet > Console du Gestionnaire de package**.

### A (la première fois seulement)

```powershell
Add-Migration InitialCreate -OutputDir Data/Migrations
Update-Database
```

Le dossier `Data/Migrations` apparaît : il **doit** être poussé sur GitHub.

### B (après avoir cloné)

```powershell
Update-Database
```

B ne lance **pas** `Add-Migration InitialCreate` : la migration vient du dépôt.

## Étape 6 — Lancer et vérifier

1. Choisissez le profil **https** et appuyez sur **F5**.
2. Acceptez le certificat de développement si Visual Studio le propose.
3. La page d'accueil SHINY s'affiche.
4. Ajoutez `/Diagnostic` à l'adresse : `https://localhost:7171/Diagnostic`.

### Liste de contrôle avant de pousser

- [ ] La génération réussit (**Ctrl+Maj+B**).
- [ ] `/Diagnostic` affiche « Connexion à MySQL réussie » et 7 catégories, accents corrects.
- [ ] Workbench montre `categories`, `products`, `productimages`, `productvariants` et `__efmigrationshistory` (la casse peut varier).
- [ ] `appsettings.json` ne contient aucun mot de passe.

## Dépannage

| Message | Solution |
|---|---|
| `Chaîne de connexion 'DefaultConnection' absente` | Refaire l'étape 4 ; vérifier que le profil lancé est en environnement *Development* |
| `Access denied for user` | Utilisateur ou mot de passe incorrect (étapes 2 et 4) |
| `Unable to connect to any of the specified MySQL hosts` | Démarrer le service MySQL (`services.msc`) et vérifier le port |
| `Unknown database 'shiny_db'` | Refaire l'étape 2 |
| `Table ... doesn't exist` | Exécuter `Update-Database` |
| `Add-Migration` non reconnu | Restaurer les paquets, puis redémarrer Visual Studio |
| NETSDK1045 (.NET 10 non pris en charge) | Utiliser Visual Studio 2026 à jour |
| Conflit de versions `Microsoft.EntityFrameworkCore` | Revenir aux versions 9.0.x |
