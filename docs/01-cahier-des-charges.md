# Phase 1 — Cahier des charges retenu

**Produit** : UltimateTalent — *Discover Talent. Create Opportunities. Shape Football.*

## Rôles
Joueur, Recruteur/Scout, Entraîneur, Agent sportif, Club/Académie, Administrateur.

## Modules
Authentification + vérification e-mail (code à 6 chiffres), profils, médias (photos/vidéos), recherche de talents,
favoris/listes/notes privées, messagerie, offres et candidatures, propositions (recrutement, essai, représentation),
notifications, administration et modération, journal d'audit.

## Décisions de conception
| Sujet | Décision |
|---|---|
| Comptes pro | Activés dès la vérification e-mail ; badge « certifié » optionnel (`Users.IsCertified`). |
| Mineurs | Profil non public par défaut ; visible des pros seulement avec consentement parental enregistré (`PlayerProfile.CanBeListedPublicly`). Le contact d'un joueur mineur sera réservé aux comptes certifiés (Phase 10). |
| Jetons | JWT d'accès court (15 min) + refresh token à rotation, stocké haché. |
| Codes e-mail / jetons reset | Jamais stockés en clair (empreinte uniquement). |
| Médias | Fichiers hors base (interface `IMediaStorage` prévue en Phase 7), métadonnées en PostgreSQL. |
| Suppression | Cascade pour les données personnelles du propriétaire ; `Restrict` pour les données partagées (messages, offres) ; `SetNull` pour audit et signalements. |
| Dates | Toutes en UTC (`timestamptz`). |
