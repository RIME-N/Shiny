# SHINY — Découpage du projet et répartition à deux

**A** = toi · **B** = ta camarade (les rôles sont échangeables, mais décidez avant de commencer).

## 1. Méthode de travail

Pour chaque partie :

1. Le code de la partie est généré.
2. Chacune prend son lot, sur sa propre branche.
3. Test en local (compilation, migration, parcours).
4. Push, puis *Pull Request* sur GitHub.
5. L'autre relit, teste et fusionne dans `main`.
6. Les deux font `git pull` avant de passer à la suite.

**Règle des migrations :** une seule personne à la fois crée une migration. Celle marquée 🗄️ la crée, la fusionne dans `main`, puis l'autre met à jour sa branche avant d'en créer une nouvelle.

## 2. Vue d'ensemble

| Partie | Sujet | Dépend de | Lot A | Lot B |
|---|---|---|---|---|
| 1 | Initialisation et base | — | Projet, base, push | Installation, clonage, relecture |
| 2 | Comptes et structure | 1 | Authentification, rôles | Layouts, profil, espace admin |
| 3 | Catalogue et produits | 2 | Administration produits | Catalogue public |
| 4 | Panier et favoris | 3 | Panier | Favoris |
| 5 | Promotions | 4 | Soldes | Codes promo |
| 6 | Commandes | 5 | Validation de commande | Suivi et notifications |
| 7 | Avis et recommandations | 6 | Avis | Meilleures ventes, suggestions |
| 8 | Tableau de bord | 7 | Statistiques | Clients et stocks |
| 9 | Contact et pages d'information | 2 | Messagerie admin | Formulaire et pages |
| 10 | Tests et livrables | 1 à 9 | Tests métier, schémas | Tests d'accès, présentation |

La partie 9 ne dépend que de la partie 2 : elle peut être avancée si l'une de vous attend.

## 3. Détail des parties

### Partie 1 — Initialisation et base de données
Branche : `main` (premier envoi).

- **A** : créer le dépôt GitHub, configurer MySQL, créer la migration `InitialCreate` 🗄️, pousser.
- **B** : installer les outils, cloner, créer ses secrets, appliquer la migration, signaler les problèmes.
- **Contenu :** `Category`, `Product`, `ProductImage`, `ProductVariant`, `ApplicationDbContext`, catégories initiales, page `/Diagnostic`.
- **Terminé quand :** `/Diagnostic` affiche les 7 catégories sur les deux ordinateurs.

### Partie 2 — Authentification et structure
- **A** (`feature/p2-auth`) 🗄️ : ASP.NET Core Identity, `ApplicationUser`, inscription, connexion, déconnexion, rôles Client et Admin, compte admin initial (mot de passe dans les secrets).
- **B** (`feature/p2-layout-profil`) : layout et navigation, `Areas/Admin` protégé, pages profil, changement de mot de passe.
- **Ordre :** A fusionne `ApplicationUser` en premier ; B peut préparer le layout pendant ce temps.
- **Terminé quand :** TC01, TC02 et TC22 réussissent.

### Partie 3 — Catalogue et administration des produits
- **A** (`feature/p3-admin-produits`) 🗄️ si le modèle change : CRUD catégories et produits, images (type et taille contrôlés), variantes, stocks, désactivation.
- **B** (`feature/p3-catalogue`) : catalogue, recherche, filtres, tri, pagination, page détail, nouveautés sur l'accueil.
- **Ordre :** parallèle ; B utilise des données de démonstration.
- **Terminé quand :** TC03 et TC04 réussissent et un produit créé par l'admin apparaît au catalogue.

### Partie 4 — Panier et favoris
- **A** (`feature/p4-panier`) 🗄️ en premier : `Cart`, `CartItem`, `CartService`, ajout, modification, suppression, totaux côté serveur, contrôle du stock.
- **B** (`feature/p4-favoris`) 🗄️ ensuite : `Favorite`, bouton cœur, page Mes favoris, transfert vers le panier.
- **Ordre :** A publie d'abord l'interface `ICartService`, utilisée par le transfert de B.
- **Terminé quand :** TC05 à TC09 réussissent.

### Partie 5 — Soldes et codes promo
- **A** (`feature/p5-soldes`) 🗄️ en premier : `ProductDiscount`, `PriceService`, prix barré, page Soldes, filtre promotion.
- **B** (`feature/p5-codes-promo`) 🗄️ ensuite : `PromoCode`, CRUD admin, validation, limites, règles de cumul dans le panier.
- **Ordre :** B s'appuie sur `PriceService`.
- **Terminé quand :** TC10 et TC11 réussissent.

### Partie 6 — Commandes et livraison
- **A** (`feature/p6-commande`) 🗄️ : `Order`, `OrderItem`, `OrderAddress`, utilisation des codes promo, validation, transaction, stock, paiement à la livraison, confirmation.
- **B** (`feature/p6-suivi`) 🗄️ ensuite : Mes commandes, détail, gestion admin des statuts, `OrderStatusHistory`, `Notification`.
- **Ordre :** A fusionne les entités de commande avant que B commence l'accès aux données.
- **Terminé quand :** TC12 à TC16 et TC19 réussissent.

### Partie 7 — Avis et recommandations
- **A** (`feature/p7-avis`) 🗄️ : `Review`, éligibilité après livraison, note moyenne, modération.
- **B** (`feature/p7-recommandations`) : meilleures ventes, tri par popularité, suggestions personnalisées, accueil complet.
- **Terminé quand :** TC17 et TC18 réussissent.

### Partie 8 — Tableau de bord et gestion avancée
- **A** (`feature/p8-dashboard`) : indicateurs, graphiques, filtres de période, régions, tranches d'âge.
- **B** (`feature/p8-clients-stocks`) 🗄️ : gestion des clients, activation des comptes, alertes de stock, historique des mouvements.
- **Terminé quand :** TC20 réussit.

### Partie 9 — Contact et pages d'information
- **A** (`feature/p9-messages-admin`) : boîte de réception, détail, statut (nouveau, en cours, traité).
- **B** (`feature/p9-contact`) 🗄️ : `ContactMessage`, formulaire, validation, anti-spam, pages livraison, conditions, confidentialité.
- **Ordre :** B fusionne l'entité en premier.
- **Terminé quand :** TC21 réussit.

### Partie 10 — Tests, finition et livrables
- **A** (`feature/p10-tests-metier`) : tests des prix, promotions, commandes, stocks ; diagramme de classes ; schéma de base.
- **B** (`feature/p10-finition`) : tests des permissions, affichage mobile, README final, présentation ou vidéo.
- **Ensemble :** répétition d'un scénario d'achat et d'un scénario administrateur.

## 4. Décisions à prendre ensemble

Le cahier des charges les laisse ouvertes. Voici des **propositions** à valider ou corriger.

| Question | Proposition | Avant la partie | Décision |
|---|---|---|---|
| Âge et sexe | Date de naissance et sexe facultatifs | 2 | |
| Achat invité | Compte obligatoire | 2 | |
| Prix des variantes | Prix de base, prix propre facultatif | 3 | |
| Stockage des images | Local, `wwwroot/images/products` | 3 | |
| Panier visiteur | Connexion demandée pour ajouter | 4 | |
| Cumul soldes et code promo | Pas de cumul sur un même article | 5 | |
| Frais de livraison | Fixes : 7,000 DT | 6 | |
| Décrément du stock | À la confirmation par le client, restitué si annulation | 6 | |
| Annulation par le client | Tant que la commande est « En attente » | 6 | |
| Notifications | Dans le site seulement | 6 | |
| Retours et remboursements | Hors périmètre | 6 | |
| Avis | Un par client et par produit, modifiable | 7 | |

La partie 1 suit déjà la proposition sur le prix des variantes (`VariantPrice` facultatif).

## 5. Définition de « terminé » (pour chaque lot)

- [ ] La solution compile sans erreur.
- [ ] La migration s'applique sur la base de l'autre.
- [ ] Les données saisies sont validées côté serveur.
- [ ] Les pages privées sont protégées (à partir de la partie 2).
- [ ] Aucun mot de passe n'est dans Git.
- [ ] L'autre a relu et testé la Pull Request.
