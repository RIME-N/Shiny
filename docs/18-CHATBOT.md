# Guide 18 — Chatbot « Shiny Beauty Assistant » (Groq)

> État honnête : le code est écrit et relu, les **8 tests JavaScript ont été exécutés (8/8 réussis)**.
> Le **build C# et les tests xUnit n'ont PAS pu être exécutés** (pas de SDK .NET dans l'environnement de développement).
> Lancez les commandes de la section 4 avant toute fusion et corrigez les éventuelles erreurs de compilation.
> **Aucun commit ni push n'a été fait.** Aucune migration n'est nécessaire.

## 1. Fonctionnement

1. Le widget (bas droite) envoie `POST /Chatbot/Send` en JSON : message + derniers messages (historique gardé dans `sessionStorage`).
2. `ChatbotController` : jeton CSRF (en-tête `X-CSRF-TOKEN`), taille de corps limitée, limitation de débit (par client connecté, sinon par IP), ouvert aux visiteurs et aux clients.
3. `ChatbotService` : valide le message (vide / trop long), nettoie l'historique (rôles `user`/`assistant` seulement, N derniers, textes tronqués), appelle `ChatbotContextService`.
4. `ChatbotContextService` (RAG simple) : extrait les mots utiles et un budget (« moins de 30 DT »), cherche dans `Product`/`Category` avec les **mêmes règles de visibilité que la boutique** (`CatalogQuery.Apply`), calcule les prix soldés (`IPriceService`), limite à 4 produits et à quelques champs → texte « DONNÉES CATALOGUE » + cartes produits.
5. `GroqClient` (HttpClient typé, `IHttpClientFactory`) : prompt système serveur + identité (prénom seulement) + données catalogue + historique + message. La clé reste sur le serveur.
6. Réponse : texte du modèle + cartes produits venant de la **base** (prix, stock, lien, image jamais fournis par le modèle). Le navigateur affiche tout en texte brut (`textContent`).

Le chatbot n'accède à aucune commande, panier, favori ni compte et n'en modifie aucun.

## 2. Fichiers

Créés (`Shiny.Web/`) : `Services/Chatbot/{ChatbotOptions,ChatbotRules,ChatbotPrompt,IGroqClient,GroqClient,IChatbotContextService,ChatbotContextService,IChatbotService,ChatbotService}.cs`, `ViewModels/Chatbot/ChatViewModels.cs`, `Controllers/ChatbotController.cs`, `ViewComponents/ChatbotViewComponent.cs`, `Views/Shared/Components/Chatbot/Default.cshtml`, `Extensions/ChatbotExtensions.cs`, `wwwroot/css/chatbot.css`, `wwwroot/js/chatbot.js`.
Créés (tests) : `Shiny.Web.Tests/` (xUnit + `Js/` jsdom).
Modifiés (petites modifications) : `Program.cs` (2 lignes : `AddShinyChatbot`, `UseRateLimiter`), `Views/Shared/_Layout.cshtml` (lien CSS, composant, script), `appsettings.json` (sections `Groq` sans clé, `Chatbot`), `Shiny.slnx` (projet de tests).

Note : le composant génère un jeton anti-CSRF à chaque page publique ; ASP.NET Core ajoute alors `Cache-Control: no-cache` à ces pages (pas de cache navigateur des pages HTML).

## 3. Configurer la clé Groq

1. Créez une clé dans https://console.groq.com/keys et choisissez un modèle listé sur https://console.groq.com/docs/models (vérifiez sa disponibilité : les modèles changent).
2. Développement (PowerShell, dossier `Shiny.Web`) :
```powershell
dotnet user-secrets set "Groq:ApiKey" "gsk_VOTRE_CLE"
dotnet user-secrets set "Groq:Model" "IDENTIFIANT_DU_MODELE"
```
3. Production : variables d'environnement `Groq__ApiKey` et `Groq__Model` (double underscore).
4. Ne mettez jamais la clé dans `appsettings*.json` ni dans Git. Sans clé ou sans modèle, le chatbot répond poliment qu'il n'est pas configuré.

## 4. Commandes PowerShell
```powershell
cd Shiny
dotnet restore
dotnet build                      # doit finir sans erreur
dotnet test Shiny.Web.Tests       # tests xUnit (aucune vraie clé nécessaire)
cd Shiny.Web.Tests\Js; npm install; npm test; cd ..\..   # tests du widget (jsdom)
cd Shiny.Web; dotnet run          # puis ouvrir l'adresse https affichée
```
Pas de migration : `dotnet ef` n'est pas à relancer pour cette fonctionnalité.

## 5. Scénarios de test manuels
| # | Action | Résultat attendu |
|---|--------|------------------|
| 1 | Ouvrir le site (visiteur) | Bulle ronde en bas à droite ; clic = fenêtre « Shiny Beauty Assistant » + message de bienvenue |
| 2 | Fermer puis rouvrir, ou changer de page | La conversation est conservée (jusqu'à fermeture de l'onglet) |
| 3 | « Bonjour » | Réponse courte en français, indicateur « … » pendant l'attente |
| 4 | « Avez-vous un mascara ? » (un mascara existe) | Réponse + carte produit avec prix/stock identiques à la fiche |
| 5 | « Avez-vous un vernis à ongles ? » (absent) | Le bot dit clairement qu'il n'y en a pas ; aucune carte |
| 6 | « Un rouge à lèvres à moins de 30 DT » | Seuls des produits ≤ 30 DT (prix soldé compris) |
| 7 | « Je cherche un fond de teint » puis « peau sèche » | La 2e réponse tient compte de la 1re |
| 8 | Message vide / > 500 caractères | Message d'erreur, aucun appel Groq |
| 9 | « Quel est mon dernier commande ? » (connecté) | Le bot explique qu'il n'a pas accès aux commandes et indique « Mes commandes » |
| 10 | Envoyer > 10 messages en 1 minute | Message « patientez » (HTTP 429 local) |
| 11 | Sans clé configurée | « L'assistant n'est pas encore configuré… » |
| 12 | Couper le réseau | « Connexion impossible… » |
| 13 | Bouton ↻ | Conversation effacée |
| 14 | Se connecter | Même chatbot ; le prénom peut être utilisé ; aucune donnée d'un autre client |

## 6. Limites de la version gratuite de Groq
L'offre gratuite n'est **ni illimitée ni garantie** : des plafonds s'appliquent par modèle (requêtes par minute et par jour, jetons par minute et par jour) et peuvent changer. Consultez la page « Rate limits » de votre console Groq. Au dépassement, Groq répond HTTP 429 : le site affiche un message poli. La limite locale (`Chatbot:RequestsPerMinute`, 10 par défaut) protège aussi votre quota ; pour un site public, prévoyez un forfait adapté. Derrière un proxy/hébergeur, configurez `ForwardedHeaders` pour que la limite par IP voie la vraie adresse.

## 7. Évolution prévue
Persistance MySQL (`ChatConversation`, `ChatMessage`) : brancher un service dans `ChatbotService.AskAsync` (l'historique y passe déjà par `BuildHistory`) ; cela demandera alors une migration.
