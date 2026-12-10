# Partie 9, lot B — Formulaire de contact et pages d'information : vérification

Branche : `feature/p9-contact` (inutile si tout est déjà vérifié). Migration : **aucune**.

Ce lot est **déjà dans `main`** : le formulaire, l'entité `ContactMessage` (migration `AddContactMessage`), l'anti-spam et les trois pages ont été livrés avec la partie 3 (`a4d4c3f`). Il n'y a **aucun code à ajouter** ; ce guide est la liste de vérification à faire avant la partie 10, une fois le lot A de la partie 9 fusionné.

## 1. Ce qui existe

| Élément | Où |
|---|---|
| Formulaire Contact (nom, e-mail, téléphone facultatif, sujet, message) | `Controllers/ContactController.cs`, `Views/Contact/Index.cshtml` |
| Entité et statut (`New`, `InProgress`, `Handled`) | `Models/Entities/ContactMessage.cs`, `ContactStatus.cs` |
| Anti-spam sans service externe | champ piège caché, jeton signé avec délai minimal de 3 s et maximal de 2 h (`ContactSpamGuard`), 3 messages par heure et par e-mail |
| Pages d'information | `Controllers/InfoController.cs` : `Info/Delivery`, `Info/Terms`, `Info/Privacy` (liens dans le pied de page) |

## 2. Vérifier

| Test | Action | Résultat attendu |
|---|---|---|
| **TC21** | Envoyer un message valide (déconnectée) | Confirmation, message visible dans Admin > Messages |
| Validation | Champs vides, e-mail invalide, message > 4000 caractères | Erreurs près des champs, rien d'enregistré |
| Envoi trop rapide | Envoyer en moins de 3 s (F12 : réafficher et poster aussitôt) | Refusé : « Envoi trop rapide » |
| Piège à robots | F12 : remplir le champ caché `Website` | Faux succès, **aucun** message enregistré |
| Limite | 4 messages avec le même e-mail en une heure | Le 4e est refusé |
| Cliente connectée | Ouvrir Contact | Nom et e-mail préremplis ; `UserId` renseigné en base |
| Pages | Pied de page : Livraison et paiement, Conditions générales, Confidentialité | Pages affichées ; la livraison indique 7,000 DT et le paiement à la livraison |
| Cohérence | Comparer la page Livraison avec la partie 6 | Mêmes règles (frais fixes, paiement à la livraison, suivi dans l'espace client) |

Si l'un de ces points échoue, envoyez le comportement observé : la correction sera faite dans un petit correctif (`feature/p9-contact-correctif`).
