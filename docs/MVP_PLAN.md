# RentCRL — Plan de développement MVP

> Document de pilotage. Une phase = une branche `feature/*` = une PR vers `main` (workflow actuel).
> Chaque phase se termine par : tests unitaires verts, build front `tsc -b` OK, revue PR.

---

## Définition du MVP

Un propriétaire peut, de bout en bout :

1. S'inscrire, créer ses biens et ses baux.
2. Inviter son locataire par email ; le locataire crée son compte et est rattaché au bail.
3. Suivre les loyers mois par mois (payé / en retard) et générer / envoyer les **quittances PDF**.
4. Le locataire consulte son bail et télécharge ses quittances.

Tout le reste (révision IRL, charges détaillées, état des lieux, signature électronique, multi-propriétaires, paiement en ligne) est **post-MVP**.

---

## État des lieux (déc. 2026)

| Domaine | État |
|---|---|
| Auth0 + `UserContext` + parcours `/select-role` → `/registration` → `/dashboard` | ✅ |
| Propriétés : CRUD API + UI table | ✅ (dette IDOR, voir Phase 0) |
| Contrats : CRUD API + UI table | ✅ (pas d'édition) |
| Invitation locataire | 🚧 Phase 1 (cette branche) |
| Espace locataire | ❌ stub `TenantDashboard` |
| Loyers / quittances | ❌ (pourtant promis sur la page d'accueil) |
| Design | ⚠️ couleurs en dur, `Header` + `DashboardLayout` répétés dans chaque page, non responsive |

---

## Phase 0 — Assainissement (petite PR, avant ou en parallèle de la Phase 1)

Sécurité / bugs constatés pendant l'analyse :

- [ ] **IDOR** `PatchProperty` : ne vérifie pas que `propertyModel.Id` appartient à `ownerId`.
- [ ] **IDOR** `GetProperty` : ne vérifie pas `property.OwnerId == ownerId`.
- [ ] `GetProperties` / `GetProperty` renvoient l'entité domaine au lieu de `PropertyModel` (`.ToModel()`).
- [ ] `GET /owners/{id}/contracts` et `/properties` : renvoyer `200 []` plutôt que `404` pour une liste vide (simplifie SWR et les empty states).
- [ ] `appsettings.Staging.json` : clé `DatabaseName` alors que `CosmosDbSettings` attend `DatabaseId`.
- [ ] Supprimer `PropertyEndpoint.cs.orig` et les `Console.WriteLine` résiduels.
- [ ] `Result.Failure<T>(object)` lève `NotImplementedException` → supprimer.
- [ ] Front : `PropertyActions` navigue vers `/properties/:id` qui n'existe pas (route à créer ou bouton à retirer).
- [ ] Front : `api.ts` importe `@auth0/auth0-spa-js` (dépendance transitive non déclarée) et instancie un second `Auth0Client` → exposer `getAccessTokenSilently` du provider à l'intercepteur axios.
- [ ] Secrets : aucune clé dans `appsettings*.json` → `dotnet user-secrets` en dev, secrets Container Apps (ou Key Vault) en staging/prod.

## Phase 1 — Invitation locataire (`feature/tenant-invitation`) 🚧

Backend
- [x] `IEmailService` (Domain, comme les interfaces de repository) + `BrevoEmailService` (Infrastructure, `HttpClient` typé, API v3 `smtp/email`).
- [x] `BrevoSettings` + `InvitationSettings` (URL du front) bindés dans `DependencyInjection`.
- [x] `IContractRepository.AssignTenantAsync` (patch ciblé `/TenantId`, même pattern que `UpdatePropertyAsync`) + `ITenantRepository`.
- [x] Règle « pas de réassignation » portée par `InvitationService` (409 si le bail a déjà un locataire).
- [x] `POST /owners/{ownerId}/contracts/{contractId}/invite` — vérif propriétaire (claims) + appartenance du contrat + bail non déjà accepté.
- [x] `GET /invitations/{contractId}` — détails de l'invitation, **uniquement si l'email du token = `TenantEmail` du bail**.
- [x] `POST /invitations/{contractId}/accept` — crée le `Tenant` si besoin, rattache `TenantId` au bail (idempotent).
- [x] Tests unitaires `InvitationService` et validateur.

Frontend
- [x] Action « Inviter / Renvoyer l'invitation » dans `ContractsTable` (contrats en attente).
- [x] Route publique `/invite?contractId=…` : inscription/connexion Auth0 (`appState.returnTo`), complétion de profil, acceptation.
- [x] `onRedirectCallback` Auth0 → retour sur la page d'origine après login.

À faire manuellement
- [ ] Créer la clé API Brevo et **vérifier l'expéditeur** `contact@mickaelceraline.com` (authentifier le domaine `mickaelceraline.com` : DKIM/DMARC). À remplacer quand le domaine RentCRL existera.
- [ ] `dotnet user-secrets set "BrevoSettings:ApiKey" "<clé>"` (projet `RentCRL.Web`), et `BrevoSettings__ApiKey` en secret sur l'environnement staging.
- [ ] Auth0 : imposer `email_verified` (Action post-login) — la sécurité de l'acceptation repose sur l'email du token.

Améliorations post-MVP : jeton d'invitation signé à usage unique avec expiration, historique des envois (`InvitationSentAt`), template Brevo (`templateId`) au lieu du HTML inline.

## Phase 2 — Design system & refonte UI (`feature/design-system`)

Voir l'analyse détaillée plus bas. Livrables :

- [ ] `src/theme.ts` : `createTheme` MUI (palette, typo Inter, densité, overrides `MuiTableCell`, `MuiButton`, `MuiChip`, `MuiPaper`).
- [ ] `AppShell` : barre supérieure 48 px + navigation latérale repliable (240 px / 56 px), drawer en mobile. Monté **une seule fois** dans `Layout` (fin du `Header` + `DashboardLayout` copié dans chaque page).
- [ ] Navigation selon le rôle (Owner : Accueil, Biens, Baux, Loyers ; Tenant : Mon logement, Quittances).
- [ ] Composants partagés : `PageHeader` (titre + fil d'Ariane + barre de commandes), `DataTable` (tri, densité, état vide, skeleton), `StatusChip`, `EmptyState`, `ConfirmDialog`, `Notification` (succès/erreur, remplace `SuccessNotification`).
- [ ] Formulaires : `FormSection` + largeur max 720 px, boutons d'action alignés à droite, validation inline.
- [ ] Responsive : tables → liste de cartes sous `md`.
- [ ] Pages publiques (`/`, `/select-role`, `/registration`, `/invite`) : layout centré `AuthLayout`.

## Phase 3 — Espace locataire (`feature/tenant-space`)

- [ ] API `GET /tenants/{tenantId}/contracts` (vérif claims = tenant) + détail du bien (nom, adresse) et du propriétaire (nom, adresse légale).
- [ ] `TenantDashboard` : carte « Mon logement » (adresse, loyer, CAF, reste à charge, dates), coordonnées du propriétaire.
- [ ] Côté propriétaire : afficher le nom du locataire dans `ContractsTable` une fois l'invitation acceptée.
- [ ] `/select-role` → « Je suis locataire » : expliquer qu'il faut utiliser le lien reçu par email.

## Phase 4 — Loyers & quittances (`feature/rent-receipts`) — cœur de valeur

Domaine
- [ ] Entité `RentPayment` (ContractId, OwnerId, TenantId, Period `yyyy-MM`, Rent, FamilyAllowanceFundAmount, AmountDue, PaidAt?, Status `Pending | Paid | Late`).
- [ ] Génération des échéances : à la demande (lazy) à l'ouverture d'un bail/mois, pas de job planifié pour le MVP.

API
- [ ] `GET /owners/{ownerId}/rent-payments?period=` , `POST …/{id}/mark-paid`.
- [ ] `GET …/{id}/receipt` → PDF quittance (QuestPDF, mentions légales loi 89-462 art. 21 : bailleur, locataire, adresse, période, loyer, charges, date de paiement).
- [ ] Envoi de la quittance par email (Brevo, pièce jointe base64) — réutilise `IEmailService`.

Front
- [ ] Page `Loyers` propriétaire : table par mois, action « Marquer payé », « Télécharger / Envoyer la quittance ».
- [ ] Locataire : liste des quittances téléchargeables.

## Phase 5 — Pilotage propriétaire (`feature/owner-dashboard`)

- [ ] KPIs `OwnerDashboard` : biens loués / vacants, loyers attendus vs encaissés du mois, impayés.
- [ ] Contrats : édition (`PATCH`), clôture du bail (EndDate), suppression bloquée si locataire rattaché.
- [ ] Page détail d'un bien (bail actif, historique).
- [ ] Profil utilisateur (modifier téléphone / adresse légale).

## Phase 6 — Mise en production (`feature/production-readiness`)

- [ ] CI GitHub Actions : `dotnet test` (hors intégration), `npm run lint && npm run build` sur chaque PR.
- [ ] Secrets en Container Apps / Key Vault, `ValidateOnStart` sur les settings critiques.
- [ ] Observabilité : Serilog → Application Insights, health check `/health`.
- [ ] RGPD : mentions légales, politique de confidentialité, suppression de compte.
- [ ] Page d'accueil publique (proposition de valeur + CTA inscription).

---

## Analyse design : quel style pour RentCRL ?

### Le constat
L'UI actuelle est du MUI par défaut avec des couleurs en dur (`#1A237E`, `#EEEEEE`, `#f9f9f9`) dispersées dans les composants, une sidebar grise sans hiérarchie, des tables en `boxShadow` + `borderRadius: 2`, et aucune adaptation mobile.

### Deux publics, deux besoins
| | Propriétaire | Locataire |
|---|---|---|
| Fréquence | Hebdo / mensuelle | Quelques fois par an |
| Tâche | Gérer N biens, baux, loyers → **données tabulaires** | Consulter son bail, récupérer une quittance |
| Appareil | Desktop majoritaire | **Mobile** majoritaire (lien email) |

### Recommandation : « back-office Fluent » pour le propriétaire, cartes simples pour le locataire
Le style Azure DevOps (Fluent UI) est **le bon choix pour l'espace propriétaire** : c'est un outil de gestion où la densité d'information, la lisibilité des tables et la prévisibilité de la navigation priment. On en reprend les principes, pas la complexité :

- **Neutres d'abord, couleur pour le sens.** Fond `#FAF9F8`, surfaces blanches, bordures 1 px `#EDEBE9` au lieu d'ombres. La couleur primaire ne sert qu'aux actions principales et à l'élément de navigation actif ; les statuts ont leur propre code (succès / attention / erreur / neutre).
- **Shell fixe.** Top bar 48 px (logo, recherche plus tard, avatar), nav latérale repliable avec icônes outlined et indicateur actif (barre 3 px à gauche), contenu avec `PageHeader` : titre 20 px semibold + barre de commandes à droite.
- **Tables denses et plates.** Lignes 40–44 px, en-têtes 12 px semibold couleur secondaire, pas de fond gris sur l'en-tête, séparateurs fins, hover subtil, actions en icônes à droite révélées au survol, chiffres alignés à droite en `tabular-nums`.
- **Typo.** Inter (proche de Segoe UI, open source, excellents chiffres tabulaires) : 14 px corps, 13 px tables.
- **Rayon 4 px**, élévation quasi nulle, boutons `textTransform: none`.

Là où il faut **s'écarter** d'Azure DevOps :
- ADO est froid et « outil d'ingé ». Un SaaS immobilier grand public doit rassurer : garder une primaire de marque (on conserve l'indigo actuel `#1A237E` en le passant en `#283593` / hover `#1A237E`) plutôt que le bleu Microsoft, et un ton chaleureux dans les empty states.
- **Espace locataire** : pas de tables. Cartes larges, gros chiffres (loyer, reste à charge), boutons pleine largeur, mobile-first. Même thème, autre mise en page.
- **Dashboard propriétaire** : quelques cartes KPI au-dessus des tables (à la Stripe/Linear), pas des widgets ADO.

### Mise en œuvre technique
- Rester sur **MUI** (déjà en place, pas de migration Fluent UI React) et tout passer par `createTheme` + `components.styleOverrides` → zéro couleur en dur dans les composants (`sx={{ color: "text.secondary" }}`, `borderColor: "divider"`).
- Tokens proposés :

```ts
palette: {
  primary:   { main: "#283593", dark: "#1A237E", light: "#E8EAF6" },
  background:{ default: "#FAF9F8", paper: "#FFFFFF" },
  divider:   "#EDEBE9",
  text:      { primary: "#201F1E", secondary: "#605E5C" },
  success:   { main: "#107C10" }, warning: { main: "#C19C00" },
  error:     { main: "#D13438" },
},
shape: { borderRadius: 4 },
typography: { fontFamily: "Inter, 'Segoe UI', Roboto, sans-serif", fontSize: 14,
              button: { textTransform: "none", fontWeight: 600 } },
```
