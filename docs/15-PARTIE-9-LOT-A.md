# Partie 9, lot A — Messagerie administrateur : intégration et GitHub

Branche : `feature/p9-messages-admin`. Migration : **aucune** (pas de nouvelle table : ne lancez pas `Add-Migration`).

Ce code a été écrit à partir du dépôt tel qu'il est après la partie 8, mais il **n'a pas pu être compilé** avant livraison (pas de SDK .NET dans l'environnement de génération). Si la compilation échoue, envoyez le message d'erreur exact (code `CS…` ou `RZ…` et fichier).

**À faire avant :** le formulaire Contact et l'entité `ContactMessage` (partie 3 / lot B de la partie 9) sont déjà dans `main` ; la table existe (migration `AddContactMessage`).

## 1. Contenu du lot

| Fichier (dans `Shiny.Web/`) | Rôle |
|---|---|
| `Services/Contact/IContactAdminService.cs, ContactAdminService.cs` | Liste, détail, changement de statut, compteur de nouveaux |
| `ViewModels/Contact/ContactAdminViewModels.cs` | Modèles et libellés de statut |
| `Areas/Admin/Controllers/MessagesController.cs` | Boîte de réception (réservée au rôle Admin) |
| `Areas/Admin/Views/Messages/Index.cshtml, Details.cshtml` | Liste avec onglets et détail |
| `ViewComponents/NewMessagesBadgeViewComponent.cs + Areas/Admin/Views/Shared/Components/NewMessagesBadge/Default.cshtml` | Pastille « nouveaux » du menu |
| `Extensions/ContactAdminExtensions.cs` | `AddShinyContactAdmin()` |

**Fichiers existants modifiés :**

| Fichier | Changement |
|---|---|
| `Program.cs` | `builder.Services.AddShinyContactAdmin();` |
| `Areas/Admin/Views/Shared/_AdminLayout.cshtml` | Entrée « Messages » activée avec pastille |

### Ce que fait le lot

- **Boîte de réception** : onglets Tous / Nouveaux / En cours / Traités avec compteurs, recherche (nom, e-mail, sujet, texte), pagination ; les messages « Nouveau » sont en gras.
- **Détail** : sujet, message, coordonnées (lien `mailto:` avec « Re: sujet »), téléphone, date à l'heure de Tunisie, lien vers la fiche cliente si le message a été envoyé connecté.
- **Statuts** Nouveau / En cours / Traité (valeurs `New`, `InProgress`, `Handled` déjà en base) : ouvrir un message ne change pas son statut, l'administrateur choisit.
- **Sécurité** : réservé au rôle Admin (TC22), jeton anti-CSRF, texte du message **encodé** à l'affichage (aucun HTML ni script d'un visiteur n'est exécuté).

Hors de ce lot : formulaire, anti-spam et pages d'information (déjà livrés, voir le lot B).

## 2. Préparer la branche

Fermez l'application en cours d'exécution. Dans le dossier qui contient `Shiny.slnx` :

```bash
git switch main
git pull
git status
git switch -c feature/p9-messages-admin
```

`git status` doit afficher `working tree clean`.

## 3. Copier les fichiers

1. Décompressez `shiny-p9-lotA.zip` dans un dossier **temporaire**.
2. Copiez les dossiers `Shiny.Web` et `docs` obtenus dans votre dossier du projet (à côté de `Shiny.slnx`) et acceptez **Remplacer les fichiers** : on fusionne les contenus, ne supprimez pas votre dossier.
3. `git status` doit montrer **2 fichier(s) modifié(s)** (tableau de la section 1) et les nouveaux fichiers.

Si un des fichiers modifiés a changé sur `main` depuis, ne le remplacez pas : reportez à la main les changements décrits en section 1 (repérés par un commentaire « partie N » dans les fichiers du zip).

## 4. Compiler

Visual Studio : **Ctrl+Maj+B**. Aucun nouveau paquet NuGet.

## 5. Tester (F5)

| Test | Action | Résultat attendu |
|---|---|---|
| **TC21** | Déconnectée : Contact > envoyer un message | Confirmation affichée |
| Réception | Admin > **Messages** | Le message apparaît dans « Nouveaux », pastille +1 dans le menu |
| Détail | **Ouvrir** | Coordonnées, texte, `mailto:` fonctionnel |
| Statut | **Marquer « En cours »** puis **« Traité »** | Badge mis à jour, compteurs des onglets corrects, pastille du menu −1 |
| Recherche | Chercher un mot du message | Message retrouvé |
| Injection | Envoyer un message contenant `<script>alert(1)</script>` | Affiché tel quel en texte, aucun script exécuté |
| Cliente connectée | Envoyer un message connectée | Lien « Voir la fiche cliente » dans le détail |
| Statut falsifié | F12 : `status=9` | Refusé (404) |
| Accès | Client ou visiteur ouvre `/Admin/Messages` | Accès refusé / connexion (TC22) |

## 6. Envoyer sur GitHub

```bash
git add .
git status
```

Vérifiez : les fichiers de la section 1, ce guide ; aucun `bin/`, `obj/`, `secrets.json`, mot de passe ni image de `wwwroot/images/products`.

```bash
git commit -m "P9 lot A : boite de reception des messages de contact"
git push -u origin feature/p9-messages-admin
```

Sur https://github.com/RIME-N/Shiny : **Compare & pull request** (base `main`), titre `P9 lot A : boite de reception des messages de contact`, **Create pull request**. L'autre teste puis **Merge pull request** ; chacune fait ensuite `git switch main` puis `git pull`.
