using System.Security.Cryptography; // Produit les mêmes identifiants déterministes que le serveur.
using System.Text; // Convertit les clés de démonstration en octets UTF-8.
using UltimateTalent.Application.Classement; // Réutilise l'unique calculateur C# de classement hors ligne.
using UltimateTalent.Domain.Common; // Utilise DomainException pour valider les saisies hors ligne.
using UltimateTalent.Domain.Enums; // Convertit les postes sportifs vers l'énumération métier.
using UltimateTalent.Shared.Contracts; // Partage les mêmes contrats que le client HTTP.

namespace UltimateTalent.Desktop.Services; // Regroupe les sources de données de l'interface.

/// <summary>Source de secours hors ligne : mêmes données fictives et même CalculateurClassement que le serveur.</summary>
public sealed class EffectifsLocalService : IEffectifsService
{
    private static readonly string[] NomsPostes = // Postes des onze titulaires dans l'ordre commun aux trois clubs.
    {
        "Goalkeeper", "RightBack", "CenterBack", "CenterBack", "LeftBack", // Gardien et ligne défensive.
        "DefensiveMidfielder", "CentralMidfielder", "AttackingMidfielder", // Triangle du milieu.
        "RightWinger", "LeftWinger", "Striker", // Ligne d'attaque.
    };

    private static readonly string[] EffectifsParEquipe = // Onze joueurs fictifs par équipe.
    {
        "Samy Dovrel;Arthur Menval;Isaac Varnet;Gaël Sorvel;Téo Marven;Joël Denari;Léon Vessan;Elias Rovain;Nolan Avelis;Milo Carven;Abel Morlan", // Étoile de Mavelle FC.
        "Ruben Selnor;Axel Damrel;Ilyas Vernac;Noé Lormain;Kenzo Palven;Yanis Derval;Eden Torvel;Nils Arven;Rayan Solven;Malik Tervan;Sacha Norell", // Racing de Noria.
        "Milan Orsel;Oscar Ravelin;Jules Ardel;Nino Calven;Louis Bréval;Idris Valler;David Neral;Adam Vorel;Enzo Marval;Naël Corvel;Hugo Lervan", // Union de Belrive.
    };

    private static readonly (int Domicile, int Exterieur, int ButsDomicile, int ButsExterieur)[] Calendrier = // Six rencontres aller-retour.
    {
        (0, 1, 2, 1), (1, 2, 0, 0), (2, 0, 1, 2), // Phase aller.
        (1, 0, 2, 0), (2, 1, 1, 1), (0, 2, 1, 0), // Phase retour.
    };

    private readonly List<EquipeResume> _equipes = new(); // Liste des trois équipes en mémoire.
    private readonly List<JoueurResume> _joueurs = new(); // Liste des 33 profils adultes publics.
    private readonly Dictionary<Guid, (string Pied, int Taille, Guid EquipeId)> _metaJoueurs = new(); // Détails physiques par joueur.
    private readonly List<MatchInterne> _matchs = new(); // Rencontres modifiables en mémoire hors ligne.
    private readonly List<ParticipationInterne> _participations = new(); // Participations modifiables en mémoire hors ligne.
    private readonly List<ClipInterne> _clips = new(); // Trois clips de démonstration hors ligne.
    private readonly Dictionary<Guid, RequeteSauvegardeJoueur> _sauvegardes = new(); // Profils créés ou modifiés hors ligne, avec tous les champs éditables.
    private readonly Dictionary<Guid, List<MediaResume>> _photosGalerie = new(); // Photos de galerie par joueur hors ligne.

    private sealed class MatchInterne // État interne d'une rencontre hors ligne.
    {
        public required Guid Id { get; init; } // Identifiant stable de la rencontre.
        public required Guid DomicileId { get; init; } // Équipe qui reçoit.
        public required Guid ExterieurId { get; init; } // Équipe qui se déplace.
        public required DateTime DateUtc { get; init; } // Date UTC du coup d'envoi.
        public required string Saison { get; init; } // Saison sportive.
        public required string Competition { get; init; } // Nom du championnat fictif.
        public int? ButsDomicile { get; set; } // Score domicile modifiable.
        public int? ButsExterieur { get; set; } // Score extérieur modifiable.
        public string Statut { get; set; } = "Termine"; // Statut de la rencontre.
    }

    private sealed class ParticipationInterne // État interne d'une fiche de match hors ligne.
    {
        public required Guid MatchId { get; init; } // Rencontre concernée.
        public required Guid JoueurId { get; init; } // Joueur concerné.
        public Guid EquipeId { get; set; } // Équipe représentée.
        public string PosteJoue { get; set; } = "RightWinger"; // Poste occupé.
        public int MinutesJouees { get; set; } // Minutes disputées.
        public int? Buts { get; set; } // Buts inscrits.
        public int? PassesDecisives { get; set; } // Passes décisives.
        public int? Tirs { get; set; } // Tirs tentés.
        public int? TirsCadres { get; set; } // Tirs cadrés.
        public int? DuelsTentes { get; set; } // Duels disputés.
        public int? DuelsGagnes { get; set; } // Duels gagnés.
        public int? PassesTentees { get; set; } // Passes tentées.
        public int? PassesReussies { get; set; } // Passes réussies.
        public int? ArretsEffectues { get; set; } // Arrêts du gardien.
        public int? TirsCadresSubis { get; set; } // Tirs cadrés subis.
        public string Provenance { get; set; } = "démonstration"; // Origine de la saisie.
    }

    private sealed class ClipInterne // État interne d'un clip vidéo en mode hors ligne.
    {
        public required Guid Id { get; init; } // Identifiant du clip.
        public required Guid JoueurId { get; init; } // Joueur filmé.
        public Guid? MatchId { get; init; } // Match rattaché.
        public required string Titre { get; init; } // Titre affiché.
        public required string Description { get; init; } // Description visuelle.
        public required string NomFichierAttendu { get; init; } // Nom du MP4 attendu.
        public string? CheminLocal { get; set; } // Chemin local éventuel si déposé hors ligne.
        public string Origine { get; init; } = "Démonstration — vidéo générée"; // Provenance affichée du clip.
        public bool EstSynthetique { get; init; } = true; // Caractère synthétique de l'extrait.
        public List<AnnotationVideoResume> Annotations { get; } = new(); // Annotations minutées du clip.
    }

    public EffectifsLocalService() // Initialise une copie locale identique au peuplement PostgreSQL.
    {
        InitialiserDonnees(); // Construit les équipes, joueurs, matchs, indicateurs et clips.
    }

    public bool EstHorsLigne => true; // Indique qu'il s'agit de la source locale.
    public string AdresseApi => "source-locale"; // Identifie le mode sans serveur.
    public event Action? EtatSourceChange { add { } remove { } } // Aucun changement d'état interne.

    public Task<IReadOnlyList<EquipeResume>> LireEquipesAsync(CancellationToken annulation = default) // Retourne les trois équipes triées.
        => Task.FromResult<IReadOnlyList<EquipeResume>>(_equipes.OrderBy(e => e.Nom).ToList()); // Même ordre que l'API.

    public Task<IReadOnlyList<JoueurResume>> LireJoueursAsync(Guid? equipeId, string? poste, CancellationToken annulation = default) // Filtre les joueurs localement.
    {
        IEnumerable<JoueurResume> requete = _joueurs; // Part des 33 joueurs fictifs.
        if (!string.IsNullOrWhiteSpace(poste)) requete = requete.Where(j => j.PostePrincipal == poste); // Filtre sur le poste principal.
        if (equipeId.HasValue) requete = requete.Where(j => _participations.Any(p => p.JoueurId == j.Id && p.EquipeId == equipeId.Value)); // Filtre sur l'équipe jouée.
        return Task.FromResult<IReadOnlyList<JoueurResume>>(requete.OrderBy(j => j.Nom).ThenBy(j => j.Prenom).ToList()); // Trie par nom puis prénom.
    }

    public Task<FicheJoueur?> LireFicheAsync(Guid joueurId, CancellationToken annulation = default) // Assemble une fiche complète hors ligne.
    {
        var joueur = _joueurs.FirstOrDefault(j => j.Id == joueurId); // Cherche le profil demandé.
        if (joueur is null) return Task.FromResult<FicheJoueur?>(null); // Renvoie null si inconnu.
        var meta = _metaJoueurs[joueurId]; // Récupère le pied fort et la taille.
        var nomsEquipes = _equipes.ToDictionary(e => e.Id, e => e.Nom); // Indexe les noms d'équipes.
        var matchsParId = _matchs.ToDictionary(m => m.Id); // Indexe les rencontres.
        var historique = _participations.Where(p => p.JoueurId == joueurId) // Sélectionne les matchs du joueur.
            .OrderByDescending(p => matchsParId[p.MatchId].DateUtc) // Place le plus récent en tête.
            .Select(p => // Construit chaque ligne d'historique détaillée.
            {
                var m = matchsParId[p.MatchId]; // Rencontre correspondante.
                var idAdversaire = p.EquipeId == m.DomicileId ? m.ExterieurId : m.DomicileId; // Identifie l'adversaire.
                return new ParticipationResume(m.Id, m.DateUtc, m.Competition, m.Saison, nomsEquipes[p.EquipeId], nomsEquipes[idAdversaire], p.PosteJoue, p.MinutesJouees, p.Buts, p.PassesDecisives, p.Tirs, p.TirsCadres, p.DuelsTentes, p.DuelsGagnes, p.PassesTentees, p.PassesReussies, p.ArretsEffectues, p.TirsCadresSubis, p.Provenance); // Conserve tous les indicateurs.
            }).ToList(); // Matérialise l'historique.

        var clips = _clips.Where(c => c.JoueurId == joueurId).Select(ConstruireClipResume).ToList(); // Construit les clips éventuels.
        var supplementee = _sauvegardes.TryGetValue(joueurId, out var sauvegarde); // Cherche les champs complets d'un joueur créé ou modifié hors ligne.
        var demande = supplementee ? sauvegarde : null; // Requête complète si le joueur a été créé ou modifié.
        var pied = demande is not null ? demande.PiedFort : meta.Pied; // Pied fort (requête ou valeur fictive).
        var taille = demande is not null ? demande.TailleCm : (int?)meta.Taille; // Taille, null si jamais renseignée.
        var bio = demande is not null ? (string.IsNullOrWhiteSpace(demande.Biographie) ? "Profil saisi manuellement." : demande.Biographie) : "Profil fictif pour la démonstration UltimateTalent."; // Biographie adaptée.
        var photos = _photosGalerie.TryGetValue(joueurId, out var galerie) ? galerie : new List<MediaResume>(); // Galerie photos éventuelle.
        return Task.FromResult<FicheJoueur?>(new FicheJoueur(joueur, pied, taille, bio, historique, clips, demande?.DateNaissance, demande?.PoidsKg, demande?.Nationalite, demande?.Ville, demande?.CategorieAge, demande?.NiveauCompetition, photos)); // Retourne la fiche complète.
    }

    public Task<ReponseClassement> LireClassementAsync(Guid? equipeId, string? poste, string? saison = null, string? competition = null, CancellationToken annulation = default) // Calcule le classement avec CalculateurClassement.
    {
        var nomsEquipes = _equipes.ToDictionary(e => e.Id, e => e.Nom); // Associe chaque équipe à son libellé.
        var joueursParId = _joueurs.ToDictionary(j => j.Id); // Indexe les joueurs par identifiant.
        var matchsParId = _matchs.ToDictionary(m => m.Id); // Indexe les rencontres par identifiant.
        var releves = _participations.Select(p => // Transforme chaque participation en ReleveMatch pour CalculateurClassement.
        {
            var j = joueursParId[p.JoueurId]; // Joueur correspondant.
            var m = matchsParId[p.MatchId]; // Match correspondant.
            var posteEnum = Enum.TryParse<PlayerPosition>(p.PosteJoue, out var val) ? val : PlayerPosition.RightWinger; // Convertit le poste.
            return new ReleveMatch(j.Id, j.Prenom, j.Nom, "Seniors", p.EquipeId, nomsEquipes[p.EquipeId], posteEnum, m.Id, m.DateUtc, m.Saison, m.Competition, p.MinutesJouees, p.Buts, p.PassesDecisives, p.Tirs, p.TirsCadres, p.DuelsTentes, p.DuelsGagnes, p.PassesTentees, p.PassesReussies, p.ArretsEffectues, p.TirsCadresSubis); // Crée le relevé métier.
        });
        PlayerPosition? filtrePoste = !string.IsNullOrWhiteSpace(poste) && Enum.TryParse<PlayerPosition>(poste, out var pFiltre) ? pFiltre : null; // Parse le filtre de poste.
        var calcul = CalculateurClassement.Calculer(releves, new FiltreClassement(equipeId, filtrePoste, saison, competition)); // Applique exactement la même formule C# que l'API.
        var lignes = calcul.Select(l => new LigneClassementResume(l.Rang, l.JoueurId, l.Prenom, l.Nom, l.EquipeId, l.NomEquipe, l.Poste.ToString(), l.Matchs, l.Minutes, l.Score, l.Statut, l.Couverture, l.Details.Select(d => new DetailCritereResume(d.Code, d.Libelle, d.Poids, d.Valeur, d.SousScore)).ToList(), joueursParId[l.JoueurId].Numero, null)).ToList(); // Projette vers le contrat partagé.
        return Task.FromResult(new ReponseClassement(equipeId.HasValue ? "Interne" : "Interclubs", poste, saison, competition, 270, lignes)); // Retourne le classement hors ligne.
    }

    public Task<IReadOnlyList<MatchResume>> LireMatchsAsync(CancellationToken annulation = default) // Liste les rencontres hors ligne.
    {
        var noms = _equipes.ToDictionary(e => e.Id, e => e.Nom); // Noms des équipes.
        var liste = _matchs.OrderByDescending(m => m.DateUtc).Select(m => new MatchResume(m.Id, m.DateUtc, m.Saison, m.Competition, m.Statut, m.DomicileId, noms[m.DomicileId], m.ExterieurId, noms[m.ExterieurId], m.ButsDomicile, m.ButsExterieur, _participations.Count(p => p.MatchId == m.Id))).ToList(); // Résume chaque match.
        return Task.FromResult<IReadOnlyList<MatchResume>>(liste); // Retourne la liste.
    }

    public Task<DetailMatchSaisie?> LireDetailMatchAsync(Guid matchId, CancellationToken annulation = default) // Charge les fiches d'un match hors ligne.
    {
        var m = _matchs.FirstOrDefault(x => x.Id == matchId); // Cherche le match.
        if (m is null) return Task.FromResult<DetailMatchSaisie?>(null); // Renvoie null si absent.
        var noms = _equipes.ToDictionary(e => e.Id, e => e.Nom); // Noms d'équipes.
        var joueursParId = _joueurs.ToDictionary(j => j.Id); // Profils joueurs.
        var existantes = _participations.Where(p => p.MatchId == matchId).ToDictionary(p => p.JoueurId); // Participations existantes.
        var fiches = _joueurs.Where(j => j.Club == noms[m.DomicileId] || j.Club == noms[m.ExterieurId]) // Joueurs des deux clubs.
            .OrderBy(j => j.Club == noms[m.DomicileId] ? 0 : 1).ThenBy(j => j.Numero) // Trie domicile puis extérieur.
            .Select(j => existantes.TryGetValue(j.Id, out var p) // Reprend la fiche ou prépare 0 minute.
                ? new ParticipationMatchEditable(j.Id, j.Prenom, j.Nom, j.Numero, p.EquipeId, noms[p.EquipeId], p.PosteJoue, p.MinutesJouees, p.Buts, p.PassesDecisives, p.Tirs, p.TirsCadres, p.DuelsTentes, p.DuelsGagnes, p.PassesTentees, p.PassesReussies, p.ArretsEffectues, p.TirsCadresSubis, p.Provenance) // Fiche existante.
                : new ParticipationMatchEditable(j.Id, j.Prenom, j.Nom, j.Numero, _metaJoueurs[j.Id].EquipeId, j.Club, j.PostePrincipal, 0, null, null, null, null, null, null, null, null, null, null, "non saisi")).ToList(); // Fiche vierge.
        var resume = new MatchResume(m.Id, m.DateUtc, m.Saison, m.Competition, m.Statut, m.DomicileId, noms[m.DomicileId], m.ExterieurId, noms[m.ExterieurId], m.ButsDomicile, m.ButsExterieur, existantes.Count); // En-tête du match.
        return Task.FromResult<DetailMatchSaisie?>(new DetailMatchSaisie(resume, fiches)); // Retourne le détail.
    }

    public Task<MatchResume> CreerMatchAsync(RequeteCreationMatch requete, CancellationToken annulation = default) // Crée un match en mémoire hors ligne.
    {
        if (requete.EquipeDomicileId == requete.EquipeExterieureId) throw new InvalidOperationException("Une équipe ne peut pas jouer contre elle-même."); // Vérifie les adversaires.
        var m = new MatchInterne { Id = Guid.NewGuid(), DomicileId = requete.EquipeDomicileId, ExterieurId = requete.EquipeExterieureId, DateUtc = requete.DateUtc.ToUniversalTime(), Saison = requete.Saison, Competition = requete.Competition, ButsDomicile = requete.ButsDomicile, ButsExterieur = requete.ButsExterieur, Statut = requete.Statut }; // Instancie la rencontre.
        _matchs.Add(m); // Mémorise la rencontre.
        var noms = _equipes.ToDictionary(e => e.Id, e => e.Nom); // Noms des équipes.
        return Task.FromResult(new MatchResume(m.Id, m.DateUtc, m.Saison, m.Competition, m.Statut, m.DomicileId, noms[m.DomicileId], m.ExterieurId, noms[m.ExterieurId], m.ButsDomicile, m.ButsExterieur, 0)); // Retourne le résumé.
    }

    public Task<MatchResume> MettreAJourMatchAsync(Guid matchId, RequeteMiseAJourMatch requete, CancellationToken annulation = default) // Corrige un score hors ligne.
    {
        var m = _matchs.First(x => x.Id == matchId); // Trouve la rencontre.
        m.ButsDomicile = requete.ButsDomicile; m.ButsExterieur = requete.ButsExterieur; m.Statut = requete.Statut; // Met à jour le score.
        var noms = _equipes.ToDictionary(e => e.Id, e => e.Nom); // Noms des équipes.
        return Task.FromResult(new MatchResume(m.Id, m.DateUtc, m.Saison, m.Competition, m.Statut, m.DomicileId, noms[m.DomicileId], m.ExterieurId, noms[m.ExterieurId], m.ButsDomicile, m.ButsExterieur, _participations.Count(p => p.MatchId == m.Id))); // Retourne le match corrigé.
    }

    public Task<ParticipationMatchEditable> EnregistrerParticipationAsync(Guid matchId, RequeteSaisieParticipation r, CancellationToken annulation = default) // Corrige une participation hors ligne.
    {
        if (r.MinutesJouees < 0) throw new DomainException("Les minutes jouées doivent être positives ou nulles."); // Même contrôle que le domaine.
        if (r.TirsCadres > r.Tirs || r.DuelsGagnes > r.DuelsTentes || r.PassesReussies > r.PassesTentees || r.ArretsEffectues > r.TirsCadresSubis) throw new DomainException("Les réussites ne peuvent pas dépasser les tentatives."); // Vérifie les cohérences.
        var p = _participations.FirstOrDefault(x => x.MatchId == matchId && x.JoueurId == r.JoueurId); // Cherche la fiche existante.
        if (p is null) { p = new ParticipationInterne { MatchId = matchId, JoueurId = r.JoueurId }; _participations.Add(p); } // Crée si absente.
        p.EquipeId = r.EquipeId; p.PosteJoue = r.PosteJoue; p.MinutesJouees = r.MinutesJouees; // Met à jour le contexte.
        p.Buts = r.Buts; p.PassesDecisives = r.PassesDecisives; p.Tirs = r.Tirs; p.TirsCadres = r.TirsCadres; // Met à jour l'attaque.
        p.DuelsTentes = r.DuelsTentes; p.DuelsGagnes = r.DuelsGagnes; p.PassesTentees = r.PassesTentees; p.PassesReussies = r.PassesReussies; // Met à jour le jeu.
        p.ArretsEffectues = r.ArretsEffectues; p.TirsCadresSubis = r.TirsCadresSubis; p.Provenance = r.Provenance ?? "saisie entraîneur (hors ligne)"; // Met à jour le gardien.
        var j = _joueurs.First(x => x.Id == r.JoueurId); // Profil joueur.
        var nomEquipe = _equipes.First(e => e.Id == r.EquipeId).Nom; // Nom de l'équipe.
        return Task.FromResult(new ParticipationMatchEditable(j.Id, j.Prenom, j.Nom, j.Numero, p.EquipeId, nomEquipe, p.PosteJoue, p.MinutesJouees, p.Buts, p.PassesDecisives, p.Tirs, p.TirsCadres, p.DuelsTentes, p.DuelsGagnes, p.PassesTentees, p.PassesReussies, p.ArretsEffectues, p.TirsCadresSubis, p.Provenance)); // Retourne la fiche mise à jour.
    }

    public Task<ClipVideoResume> DeposerFichierClipAsync(Guid clipId, string cheminLocalMp4, CancellationToken annulation = default) // Référence un MP4 local hors ligne.
    {
        var clip = _clips.First(c => c.Id == clipId); // Trouve le clip.
        clip.CheminLocal = cheminLocalMp4; // Mémorise le fichier local.
        return Task.FromResult(ConstruireClipResume(clip)); // Retourne le clip disponible.
    }

    public Task<AnnotationVideoResume> AjouterAnnotationAsync(Guid clipId, RequeteAjoutAnnotation requete, CancellationToken annulation = default) // Ajoute une annotation hors ligne.
    {
        var clip = _clips.First(c => c.Id == clipId); // Trouve le clip.
        var a = new AnnotationVideoResume(Guid.NewGuid(), clipId, requete.InstantSecondes, requete.ActionObservee, "Humaine", "Validee", requete.IdentiteIncertaine, null); // Crée l'annotation.
        clip.Annotations.Add(a); // L'ajoute au clip.
        return Task.FromResult(a); // Retourne l'annotation.
    }

    public Task<AnnotationVideoResume> StatuerSurAnnotationAsync(Guid annotationId, RequeteDecisionAnnotation requete, CancellationToken annulation = default) // Valide ou rejette hors ligne.
    {
        foreach (var clip in _clips) // Cherche le clip porteur de l'annotation.
        {
            var idx = clip.Annotations.FindIndex(a => a.Id == annotationId); // Localise l'annotation.
            if (idx < 0) continue; // Passe au clip suivant.
            var act = clip.Annotations[idx]; // Lit l'état actuel.
            var maj = act with { StatutValidation = requete.Decision, ActionObservee = string.IsNullOrWhiteSpace(requete.ActionCorrigee) ? act.ActionObservee : requete.ActionCorrigee, InstantSecondes = requete.InstantCorrigeSecondes ?? act.InstantSecondes }; // Applique la décision.
            clip.Annotations[idx] = maj; // Remplace l'élément.
            return Task.FromResult(maj); // Retourne la décision enregistrée.
        }

        throw new InvalidOperationException("Annotation introuvable."); // Signale un identifiant absent.
    }

    public Task<AnnotationVideoResume> ProposerBrouillonAsync(Guid clipId, CancellationToken annulation = default) // Génère un brouillon simulé hors ligne.
    {
        var clip = _clips.First(c => c.Id == clipId); // Trouve le clip.
        var sec = Math.Min(7, 1 + (clip.Annotations.Count * 2) % 7); // Choisit une seconde.
        var b = new AnnotationVideoResume(Guid.NewGuid(), clipId, sec, $"[Proposition à vérifier] Séquence sur « {clip.Titre} » autour de 00:{sec:00}.", "SuggestionIa", "Brouillon", true, "simulation-hors-ligne-v1"); // Crée le brouillon.
        clip.Annotations.Add(b); // Ajoute à la liste.
        return Task.FromResult(b); // Retourne le brouillon.
    }

    public Task<byte[]?> LireOctetsMediaAsync(string urlRelative, CancellationToken annulation = default) // Sert un fichier image local hors ligne.
        => Task.FromResult<byte[]?>(!string.IsNullOrWhiteSpace(urlRelative) && File.Exists(urlRelative) ? File.ReadAllBytes(urlRelative) : null); // Lit le fichier local s'il existe.

    private ClipVideoResume ConstruireClipResume(ClipInterne c) // Assemble un résumé de clip hors ligne.
        => new(c.Id, c.JoueurId, c.MatchId, null, c.Titre, c.Description, c.Origine, c.EstSynthetique, c.NomFichierAttendu, !string.IsNullOrWhiteSpace(c.CheminLocal) && File.Exists(c.CheminLocal), c.CheminLocal, c.Annotations.OrderBy(a => a.InstantSecondes).ToList()); // Trie par seconde.

    private void InitialiserDonnees() // Reproduit fidèlement DonneesDemonstration.cs.
    {
        var nomsClubs = new[] { "Étoile de Mavelle FC", "Racing de Noria", "Union de Belrive" }; // Trois clubs fictifs.
        for (var i = 0; i < 3; i++) _equipes.Add(new EquipeResume(CreerIdentifiant($"equipe/{i}"), nomsClubs[i])); // Crée les trois équipes.

        for (var ie = 0; ie < 3; ie++) // Parcourt les équipes.
        {
            var noms = EffectifsParEquipe[ie].Split(';'); // Découpe les onze joueurs.
            for (var ij = 0; ij < noms.Length; ij++) // Crée chaque joueur.
            {
                var nc = noms[ij].Split(' ', 2); // Sépare prénom et nom.
                var idJ = CreerIdentifiant($"joueur/{ie}/{ij}"); // Identifiant stable identique à PostgreSQL.
                var cheminPortrait = Path.Combine(AppContext.BaseDirectory, "MediasDemonstration", "portraits", $"{idJ:N}.png"); // Retrouve le portrait fictif livré avec le client.
                _joueurs.Add(new JoueurResume(idJ, nc[0], nc[1], nomsClubs[ie], NomsPostes[ij], ij + 1, File.Exists(cheminPortrait) ? cheminPortrait : null, null, true)); // Associe le portrait au profil hors ligne.
                _metaJoueurs[idJ] = (ij % 3 == 0 ? "Left" : "Right", 169 + (ij * 3 + ie) % 23, _equipes[ie].Id); // Mémorise pied, taille et équipe.
            }
        }

        for (var j = 0; j < Calendrier.Length; j++) // Génère les six rencontres et leurs 132 participations.
        {
            var r = Calendrier[j]; // Lit l'affiche et le score.
            var idM = CreerIdentifiant($"match/{j}"); // Identifiant stable du match.
            _matchs.Add(new MatchInterne { Id = idM, DomicileId = _equipes[r.Domicile].Id, ExterieurId = _equipes[r.Exterieur].Id, DateUtc = new DateTime(2026, 10, 3, 15, 0, 0, DateTimeKind.Utc).AddDays(j * 7), Saison = "2026/2027", Competition = "Championnat de démonstration", ButsDomicile = r.ButsDomicile, ButsExterieur = r.ButsExterieur }); // Ajoute le match.
            foreach (var ie in new[] { r.Domicile, r.Exterieur }) // Parcourt les deux équipes engagées.
            {
                var butsEq = ie == r.Domicile ? r.ButsDomicile : r.ButsExterieur; // Score marqué.
                var butsSubis = ie == r.Domicile ? r.ButsExterieur : r.ButsDomicile; // Score encaissé.
                for (var ij = 0; ij < 11; ij++) // Parcourt les onze titulaires.
                {
                    var graine = ie * 7 + j * 3 + ij; // Graine identique à DonneesDemonstration.RemplirIndicateurs.
                    var min = ij == 3 && (j + ie) % 3 == 0 ? 75 : 90; // Minutes jouées.
                    var buts = ij == 10 && butsEq >= 1 || ij == 8 && butsEq == 2 ? 1 : 0; // Buts marqués.
                    int? passesD = ij == 6 && j % 2 == 0 ? null : ij == 6 && butsEq > 0 ? 1 : 0; // Passes décisives.
                    int? passesT = min * (ij is 5 or 6 or 7 ? 1 : 0) / 3 + 20 + graine % 9; // Passes tentées.
                    int? passesR = passesT - (3 + graine % 6); // Passes réussies.
                    int? duelsT = ie == 2 && j == 4 && ij == 10 ? null : 6 + graine % 7; // Duels tentés (avec cas manquant).
                    int? duelsG = duelsT is null ? null : Math.Min(duelsT.Value, 2 + (graine * 5 + ij) % 7); // Duels gagnés.
                    int? tirs = ij >= 7 ? buts + 1 + graine % 3 : null; // Tirs des joueurs offensifs.
                    int? tirsC = tirs is null ? null : Math.Min(tirs.Value, buts + graine % 2); // Tirs cadrés.
                    int? tirsSubis = ij == 0 ? butsSubis + 1 + graine % 3 : null; // Tirs cadrés subis par le gardien.
                    int? arrets = tirsSubis is null ? null : tirsSubis - butsSubis; // Arrêts du gardien.
                    _participations.Add(new ParticipationInterne { MatchId = idM, JoueurId = CreerIdentifiant($"joueur/{ie}/{ij}"), EquipeId = _equipes[ie].Id, PosteJoue = NomsPostes[ij], MinutesJouees = min, Buts = buts, PassesDecisives = passesD, Tirs = tirs, TirsCadres = tirsC, DuelsTentes = duelsT, DuelsGagnes = duelsG, PassesTentees = passesT, PassesReussies = passesR, ArretsEffectues = arrets, TirsCadresSubis = tirsSubis }); // Enregistre la participation.
                }
            }
        }

        AjouterClipInitial("clip/nolan", "joueur/0/8", "match/0", "Nolan Avelis déborde et centre en retrait", "Maillot vert forêt n° 9 (Étoile de Mavelle FC) : débordement couloir droit et centre en retrait.", "nolan-avelis-centre-en-retrait.mp4", 4, "[Simulation de démonstration] Débordement le long de la ligne puis centre rasant en retrait.", 6, "Passe en retrait réceptionnée dans la surface.", false); // Clip Nolan.
        AjouterClipInitial("clip/ilyas", "joueur/1/2", "match/0", "Ilyas Vernac coupe une passe en profondeur", "Maillot bleu marine n° 3 (Racing de Noria) : anticipation, interception debout et relance courte.", "ilyas-vernac-interception.mp4", 3, "[Simulation de démonstration] Interception propre sur la ligne de passe et relance courte.", 5, "Relance au sol vers le milieu défensif.", false); // Clip Ilyas.
        AjouterClipInitial("clip/milan", "joueur/2/0", "match/1", "Milan Orsel détourne un tir au sol", "Maillot jaune vif n° 1 (Union de Belrive) : plongeon bas côté droit et parade hors du poteau.", "milan-orsel-arret-au-sol.mp4", 5, "[Simulation de démonstration] Appui latéral rapide, plongeon bas et parade hors du cadre.", 2, "Replacement initial sur la ligne (numéro partiellement masqué).", true); // Clip Milan.
        AjouterClipInitial("clip/joel", "joueur/0/5", "match/0", "Joël Denari casse une ligne par la passe", "Milieu défensif vert n° 6 de l’Étoile de Mavelle contre le Racing de Noria.", "joel-denari-passe-verticale.mp4", 4, "[Simulation de démonstration] Passe verticale entre les deux adversaires.", 6, "Réception du partenaire derrière la ligne.", false); // Clip Joël.
        AjouterClipInitial("clip/rayan", "joueur/1/8", "match/1", "Rayan Solven récupère après son pressing", "Ailier droit bleu n° 9 du Racing de Noria contre l’Union de Belrive.", "rayan-solven-pressing.mp4", 4, "[Simulation de démonstration] Course de pressing et récupération du ballon.", 6, "Passe courte après la récupération.", false); // Clip Rayan.
        AjouterClipInitial("clip/jules", "joueur/2/2", "match/2", "Jules Ardel se place pour contrer un tir", "Défenseur central bordeaux n° 3 de l’Union de Belrive contre l’Étoile de Mavelle.", "jules-ardel-tir-contre.mp4", 5, "[Simulation de démonstration] Défenseur interposé entre le ballon et le but.", 6, "Ballon dévié vers le côté après le contre.", false); // Clip Jules.
    }

    private void AjouterClipInitial(string cle, string cleJoueur, string cleMatch, string titre, string desc, string fichier, int secSim, string actSim, int secIa, string actIa, bool incertain) // Prépare un clip de démonstration hors ligne.
    {
        var idClip = CreerIdentifiant(cle); // Identifiant stable du clip.
        var cheminClip = Path.Combine(AppContext.BaseDirectory, "MediasDemonstration", "clips", fichier); // Résout le clip livré dans le paquet Windows.
        var clip = new ClipInterne { Id = idClip, JoueurId = CreerIdentifiant(cleJoueur), MatchId = CreerIdentifiant(cleMatch), Titre = titre, Description = desc, NomFichierAttendu = fichier, CheminLocal = File.Exists(cheminClip) ? cheminClip : null }; // Rend le clip lisible sans connexion.
        clip.Annotations.Add(new AnnotationVideoResume(CreerIdentifiant($"{cle}/annotation-simulee"), idClip, secSim, actSim, "SimulationDemonstration", "Validee", false, null)); // Annotation simulée explicite.
        clip.Annotations.Add(new AnnotationVideoResume(CreerIdentifiant($"{cle}/suggestion-ia"), idClip, secIa, actIa, "SuggestionIa", "Brouillon", incertain, "simulation-locale-v1 (sans clé externe)")); // Brouillon à valider.
        _clips.Add(clip); // Mémorise le clip.
    }

    private static Guid CreerIdentifiant(string cle) // Calcule le même GUID déterministe que DonneesDemonstration.cs.
    {
        var empreinte = SHA256.HashData(Encoding.UTF8.GetBytes($"UltimateTalent.Demo.V1/{cle}")); // Même préfixe exact.
        return new Guid(empreinte.AsSpan(0, 16)); // Extrait les 16 premiers octets.
    }

    public Task<FicheJoueur> CreerJoueurAsync(RequeteSauvegardeJoueur requete, CancellationToken annulation = default) // Crée un joueur en mémoire hors ligne.
    {
        var id = Guid.NewGuid(); // Identifiant du nouveau joueur.
        var resume = new JoueurResume(id, requete.Prenom.Trim(), requete.Nom.Trim(), string.IsNullOrWhiteSpace(requete.Club) ? string.Empty : requete.Club.Trim(), requete.PostePrincipal, requete.Numero, null, string.IsNullOrWhiteSpace(requete.PosteSecondaire) ? null : requete.PosteSecondaire, requete.EstDemonstration); // Résumé public.
        _joueurs.Add(resume); // Ajoute le profil à la liste.
        _metaJoueurs[id] = (requete.PiedFort, requete.TailleCm ?? 0, Guid.Empty); // Mémorise pied, taille et aucune équipe liée.
        _sauvegardes[id] = requete; // Conserve la requête complète pour la fiche et les futures modifications.
        return Task.FromResult(LireFicheAsync(id).Result!); // Renvoie la fiche construite.
    }

    public Task<FicheJoueur> ModifierJoueurAsync(Guid joueurId, RequeteSauvegardeJoueur requete, CancellationToken annulation = default) // Modifie un profil en mémoire hors ligne.
    {
        var index = _joueurs.FindIndex(j => j.Id == joueurId); // Localise le joueur.
        if (index < 0) throw new InvalidOperationException("Profil joueur introuvable."); // Refuse un identifiant inconnu.
        var resume = new JoueurResume(joueurId, requete.Prenom.Trim(), requete.Nom.Trim(), string.IsNullOrWhiteSpace(requete.Club) ? string.Empty : requete.Club.Trim(), requete.PostePrincipal, requete.Numero, _joueurs[index].Portrait, string.IsNullOrWhiteSpace(requete.PosteSecondaire) ? null : requete.PosteSecondaire, requete.EstDemonstration); // Résumé mis à jour en conservant le portrait.
        _joueurs[index] = resume; // Remplace l'ancien résumé.
        _metaJoueurs[joueurId] = (requete.PiedFort, requete.TailleCm ?? 0, _metaJoueurs.TryGetValue(joueurId, out var ancienne) ? ancienne.EquipeId : Guid.Empty); // Conserve l'équipe éventuelle et met à jour pied/taille.
        _sauvegardes[joueurId] = requete; // Conserve la requête.
        return Task.FromResult(LireFicheAsync(joueurId).Result!); // Renvoie la fiche mise à jour.
    }

    public Task<JoueurResume> DeposerPortraitAsync(Guid joueurId, string cheminLocalImage, CancellationToken annulation = default) // Référence le portrait local hors ligne.
    {
        var index = _joueurs.FindIndex(j => j.Id == joueurId); // Localise le joueur.
        if (index < 0) throw new InvalidOperationException("Profil joueur introuvable."); // Refuse un identifiant inconnu.
        _joueurs[index] = _joueurs[index] with { Portrait = cheminLocalImage }; // Met à jour le portrait dans la liste.
        return Task.FromResult(_joueurs[index]); // Retourne le résumé mis à jour.
    }

    public Task<MediaResume> AjouterPhotoGalerieAsync(Guid joueurId, string cheminLocalImage, string titre, string? description, CancellationToken annulation = default) // Ajoute une photo de galerie hors ligne.
    {
        if (!_joueurs.Any(j => j.Id == joueurId)) throw new InvalidOperationException("Profil joueur introuvable."); // Vérifie que le joueur existe.
        var media = new MediaResume(Guid.NewGuid(), string.IsNullOrWhiteSpace(titre) ? "Photo" : titre.Trim(), string.IsNullOrWhiteSpace(description) ? string.Empty : description.Trim(), cheminLocalImage, "Photo", DateTime.UtcNow); // Crée le résumé de la photo.
        if (!_photosGalerie.TryGetValue(joueurId, out var liste)) { liste = new List<MediaResume>(); _photosGalerie[joueurId] = liste; } // Prépare la liste du joueur.
        liste.Add(media); // Ajoute la photo à la galerie.
        return Task.FromResult(media); // Retourne la photo ajoutée.
    }

    public Task<ClipVideoResume> CreerClipJoueurAsync(Guid joueurId, RequeteCreationClip requete, CancellationToken annulation = default) // Crée un clip en mémoire hors ligne.
    {
        if (!_joueurs.Any(j => j.Id == joueurId)) throw new InvalidOperationException("Profil joueur introuvable."); // Vérifie que le joueur existe.
        var clip = new ClipInterne { Id = Guid.NewGuid(), JoueurId = joueurId, MatchId = requete.MatchId, Titre = requete.Titre.Trim(), Description = string.IsNullOrWhiteSpace(requete.Description) ? string.Empty : requete.Description.Trim(), NomFichierAttendu = $"{Guid.NewGuid():N}.mp4", Origine = string.IsNullOrWhiteSpace(requete.Origine) ? "Dépôt local" : requete.Origine.Trim(), EstSynthetique = requete.EstSynthetique }; // Instancie le clip.
        _clips.Add(clip); // Mémorise le clip.
        return Task.FromResult(ConstruireClipResume(clip)); // Retourne le résumé du clip.
    }
}
