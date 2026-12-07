using System.Security.Cryptography; // Produit des identifiants reproductibles pour la démonstration.
using System.Text; // Convertit les clés de démonstration en octets UTF-8.
using Microsoft.EntityFrameworkCore; // Fournit les opérations asynchrones et la transaction.
using UltimateTalent.Domain.Entities; // Fournit les entités enregistrées dans PostgreSQL.
using UltimateTalent.Domain.Enums; // Fournit les rôles et postes sportifs.

namespace UltimateTalent.Infrastructure.Persistence; // Regroupe l'initialisation du stockage.

public static class DonneesDemonstration // Prépare le même championnat fictif à chaque installation.
{
    public static async Task PeuplerAsync(UltimateTalentDbContext baseDeDonnees) // Insère le jeu de données en une transaction.
    {
        await using var transaction = await baseDeDonnees.Database.BeginTransactionAsync(); // Regroupe toutes les insertions dans une opération atomique.
        await baseDeDonnees.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(264106)"); // Sérialise deux demandes simultanées de peuplement.
        var identifiantTemoin = CreerIdentifiant("equipe/0"); // Identifie la première équipe du jeu initial.
        if (await baseDeDonnees.Equipes.AnyAsync(equipe => equipe.Id == identifiantTemoin)) // Détecte un peuplement déjà validé.
        {
            return; // Préserve les données et les modifications depuis la première installation.
        }

        var effectifs = new[] // Définit les trois équipes et leurs onze titulaires dans l'ordre des postes.
        {
            (Nom: "Étoile de Mavelle FC", Joueurs: "Samy Dovrel;Arthur Menval;Isaac Varnet;Gaël Sorvel;Téo Marven;Joël Denari;Léon Vessan;Elias Rovain;Nolan Avelis;Milo Carven;Abel Morlan"), // Premier effectif.
            (Nom: "Racing de Noria", Joueurs: "Ruben Selnor;Axel Damrel;Ilyas Vernac;Noé Lormain;Kenzo Palven;Yanis Derval;Eden Torvel;Nils Arven;Rayan Solven;Malik Tervan;Sacha Norell"), // Deuxième effectif.
            (Nom: "Union de Belrive", Joueurs: "Milan Orsel;Oscar Ravelin;Jules Ardel;Nino Calven;Louis Bréval;Idris Valler;David Neral;Adam Vorel;Enzo Marval;Naël Corvel;Hugo Lervan"), // Troisième effectif.
        };
        var postes = new[] // Positionne chaque titulaire dans une formation identique.
        {
            PlayerPosition.Goalkeeper, PlayerPosition.RightBack, PlayerPosition.CenterBack, PlayerPosition.CenterBack, PlayerPosition.LeftBack, // Défense et gardien.
            PlayerPosition.DefensiveMidfielder, PlayerPosition.CentralMidfielder, PlayerPosition.AttackingMidfielder, // Trois rôles au milieu.
            PlayerPosition.RightWinger, PlayerPosition.LeftWinger, PlayerPosition.Striker, // Trois rôles en attaque.
        };
        for (var indiceEquipe = 0; indiceEquipe < effectifs.Length; indiceEquipe++) // Prépare un club, une équipe et ses profils.
        {
            var effectif = effectifs[indiceEquipe]; // Charge la fiche de l'équipe fictive.
            var compteClub = CreerCompte($"club-{indiceEquipe}", UserRole.Club); // Réserve une identité locale sans identifiant de connexion utilisable.
            var club = new ClubProfile { Id = CreerIdentifiant($"club/{indiceEquipe}"), UserId = compteClub.Id, Name = effectif.Nom }; // Rattache le profil au compte du club.
            var equipe = new Equipe { Id = CreerIdentifiant($"equipe/{indiceEquipe}"), ClubId = club.Id, Nom = effectif.Nom }; // Crée l'équipe qui disputera les matchs.
            baseDeDonnees.AddRange(compteClub, club, equipe); // Programme les trois insertions liées.

            var noms = effectif.Joueurs.Split(';'); // Extrait les onze noms du jeu de données.
            for (var indiceJoueur = 0; indiceJoueur < noms.Length; indiceJoueur++) // Produit un profil pour chaque titulaire.
            {
                var nomComplet = noms[indiceJoueur].Split(' ', 2); // Sépare le prénom du nom.
                var compteJoueur = CreerCompte($"joueur-{indiceEquipe}-{indiceJoueur}", UserRole.Player); // Crée le compte technique du profil fictif.
                var identifiantJoueur = CreerIdentifiant($"joueur/{indiceEquipe}/{indiceJoueur}"); // Partage la même clé entre le profil et son portrait.
                var joueur = new PlayerProfile // Renseigne la fiche sportive utilisée dans la démonstration.
                {
                    Id = identifiantJoueur, // Donne la même référence au joueur dans tous les matchs.
                    UserId = compteJoueur.Id, // Associe le profil à son compte technique.
                    FirstName = nomComplet[0], LastName = nomComplet[1], // Conserve les deux éléments du nom.
                    DateOfBirth = new DateOnly(2002 + indiceJoueur % 4, 1 + indiceJoueur, 10), // Donne une date fictive à un joueur adulte.
                    CurrentClub = equipe.Nom, // Préremplit le nom de l'équipe sur la fiche.
                    PrimaryPosition = postes[indiceJoueur], SecondaryPosition = PosteSecondairePour(postes[indiceJoueur]), ShirtNumber = indiceJoueur + 1, // Fournit les postes et le numéro dans l'effectif.
                    ProfilePhotoPath = $"portraits/{identifiantJoueur:N}.png", // Correspond au nom de fichier installé avec la démonstration.
                    PreferredFoot = indiceJoueur % 3 == 0 ? Foot.Left : Foot.Right, HeightCm = 169 + (indiceJoueur * 3 + indiceEquipe) % 23, // Varie le pied et la taille.
                    CompetitionLevel = CompetitionLevel.Regional, AgeCategory = "Seniors", IsPublic = true, // Place les profils dans un groupe comparable.
                    Bio = "Profil fictif pour la démonstration UltimateTalent.", // Indique l'origine du profil à l'utilisateur.
                };
                baseDeDonnees.AddRange(compteJoueur, joueur); // Programme l'enregistrement du compte et de sa fiche.
            }
        }

        var calendrier = new (int Domicile, int Exterieur, int ButsDomicile, int ButsExterieur)[] // Définit un aller-retour complet entre les trois équipes.
        {
            (0, 1, 2, 1), (1, 2, 0, 0), (2, 0, 1, 2), // Trois matchs aller.
            (1, 0, 2, 0), (2, 1, 1, 1), (0, 2, 1, 0), // Trois matchs retour.
        };
        for (var journee = 0; journee < calendrier.Length; journee++) // Insère une rencontre et ses participations.
        {
            var rencontre = calendrier[journee]; // Lit les deux adversaires et le résultat fictif.
            var match = new MatchFootball // Renseigne le contexte dans lequel les performances sont relevées.
            {
                Id = CreerIdentifiant($"match/{journee}"), // Stabilise la référence entre les lancements.
                EquipeDomicileId = CreerIdentifiant($"equipe/{rencontre.Domicile}"), // Relie l'équipe qui reçoit.
                EquipeExterieureId = CreerIdentifiant($"equipe/{rencontre.Exterieur}"), // Relie l'équipe visiteuse.
                DateUtc = new DateTime(2026, 10, 3, 15, 0, 0, DateTimeKind.Utc).AddDays(journee * 7), // Espace les rencontres d'une semaine.
                Competition = "Championnat de démonstration", Saison = "2026/2027", // Regroupe les six rencontres dans les mêmes filtres.
                ButsDomicile = rencontre.ButsDomicile, ButsExterieur = rencontre.ButsExterieur, // Conserve les scores de référence.
            };
            baseDeDonnees.Matchs.Add(match); // Programme l'insertion de la rencontre.
            foreach (var indiceEquipe in new[] { rencontre.Domicile, rencontre.Exterieur }) // Ajoute les joueurs des deux équipes en présence.
            {
                var butsEquipe = indiceEquipe == rencontre.Domicile ? rencontre.ButsDomicile : rencontre.ButsExterieur; // Sélectionne le bon côté du score.
                for (var indiceJoueur = 0; indiceJoueur < postes.Length; indiceJoueur++) // Enregistre la prestation de chaque titulaire.
                {
                    var minutesJouees = indiceJoueur == 3 && (journee + indiceEquipe) % 3 == 0 ? 75 : 90; // Simule quelques sorties anticipées.
                    var participation = new ParticipationMatch(match, CreerIdentifiant($"joueur/{indiceEquipe}/{indiceJoueur}"), CreerIdentifiant($"equipe/{indiceEquipe}"), postes[indiceJoueur], minutesJouees) // Vérifie l'appartenance de l'équipe au match.
                    {
                        Id = CreerIdentifiant($"participation/{journee}/{indiceEquipe}/{indiceJoueur}"), // Associe une clé stable à chaque performance.
                        Buts = indiceJoueur == 10 && butsEquipe >= 1 || indiceJoueur == 8 && butsEquipe == 2 ? 1 : 0, // Répartit les buts entre deux attaquants.
                        PassesDecisives = indiceJoueur == 6 && journee % 2 == 0 ? null : indiceJoueur == 6 && butsEquipe > 0 ? 1 : 0, // Simule un relevé parfois absent.
                    };
                    RemplirIndicateurs(participation, indiceEquipe, journee, indiceJoueur, butsEquipe == 0 ? 0 : 1, rencontre.Domicile == indiceEquipe ? rencontre.ButsExterieur : rencontre.ButsDomicile); // Ajoute les indicateurs détaillés déterministes.
                    baseDeDonnees.Participations.Add(participation); // Ajoute la performance au lot de la rencontre.
                }
            }
        }

        await baseDeDonnees.SaveChangesAsync(); // Envoie les clubs, joueurs et matchs à PostgreSQL.
        await transaction.CommitAsync(); // Rend visibles toutes les données en même temps.
        await CompleterProfilsEtClipsAsync(baseDeDonnees); // Ajoute les clés de portraits, les trois clips et leurs annotations de test.
    }

    public static async Task CompleterProfilsEtClipsAsync(UltimateTalentDbContext baseDeDonnees) // Enrichit sans doublon les portraits et les trois clips de démonstration.
    {
        var profilsSansPortrait = await baseDeDonnees.PlayerProfiles.Where(joueur => joueur.Bio.StartsWith("Profil fictif") && joueur.ProfilePhotoPath == null).ToListAsync(); // Cible les profils fictifs sans clé de portrait.
        foreach (var profil in profilsSansPortrait) // Complète chaque profil fictif antérieur.
        {
            profil.SecondaryPosition = PosteSecondairePour(profil.PrimaryPosition); // Ajoute le poste secondaire cohérent.
            profil.ProfilePhotoPath = $"portraits/{profil.Id:N}.png"; // Attribue une clé stable vers le portrait illustré.
        }

        var clipsAttendus = new[] // Définit les six séquences tactiques liées aux matchs fictifs.
        {
            (Cle: "clip/nolan", Joueur: CreerIdentifiant("joueur/0/8"), Match: CreerIdentifiant("match/0"), Titre: "Nolan Avelis déborde et centre en retrait", Description: "Maillot vert forêt n° 9 (Étoile de Mavelle FC) face au Racing de Noria : prise de balle couloir droit, accélération et centre en retrait.", Fichier: "nolan-avelis-centre-en-retrait.mp4", SecondeSimulee: 4, ActionSimulee: "[Simulation de démonstration] Débordement le long de la ligne puis centre rasant en retrait vers la surface.", SecondeIa: 6, ActionIa: "Passe en retrait réceptionnée dans la surface par un partenaire démarqué.", IncertitudeIa: false), // Premier clip : ailier droit.
            (Cle: "clip/ilyas", Joueur: CreerIdentifiant("joueur/1/2"), Match: CreerIdentifiant("match/0"), Titre: "Ilyas Vernac coupe une passe en profondeur", Description: "Maillot bleu marine n° 3 (Racing de Noria) face à l'Étoile de Mavelle FC : lecture de trajectoire, interception debout et relance courte.", Fichier: "ilyas-vernac-interception.mp4", SecondeSimulee: 3, ActionSimulee: "[Simulation de démonstration] Pas d'anticipation sur la ligne de passe, interception propre du pied droit et relance au sol.", SecondeIa: 5, ActionIa: "Relance courte vers le milieu défensif après récupération.", IncertitudeIa: false), // Deuxième clip : défenseur central.
            (Cle: "clip/milan", Joueur: CreerIdentifiant("joueur/2/0"), Match: CreerIdentifiant("match/1"), Titre: "Milan Orsel détourne un tir au sol", Description: "Maillot jaune vif n° 1 (Union de Belrive) contre le Racing de Noria : ajustement d'appuis, plongeon bas côté droit et parade hors du cadre.", Fichier: "milan-orsel-arret-au-sol.mp4", SecondeSimulee: 5, ActionSimulee: "[Simulation de démonstration] Appui latéral rapide, plongeon bas côté droit et déviation de la main ferme hors du poteau.", SecondeIa: 2, ActionIa: "Replacement initial sur la ligne avant le déclenchement du tir (numéro partiellement masqué de profil).", IncertitudeIa: true), // Troisième clip : gardien.
            (Cle: "clip/joel", Joueur: CreerIdentifiant("joueur/0/5"), Match: CreerIdentifiant("match/0"), Titre: "Joël Denari casse une ligne par la passe", Description: "Milieu défensif vert n° 6 de l’Étoile de Mavelle contre le Racing de Noria.", Fichier: "joel-denari-passe-verticale.mp4", SecondeSimulee: 4, ActionSimulee: "[Simulation de démonstration] Passe verticale entre les deux adversaires.", SecondeIa: 6, ActionIa: "Réception du partenaire derrière la ligne.", IncertitudeIa: false), // Variante pour un milieu défensif.
            (Cle: "clip/rayan", Joueur: CreerIdentifiant("joueur/1/8"), Match: CreerIdentifiant("match/1"), Titre: "Rayan Solven récupère après son pressing", Description: "Ailier droit bleu n° 9 du Racing de Noria contre l’Union de Belrive.", Fichier: "rayan-solven-pressing.mp4", SecondeSimulee: 4, ActionSimulee: "[Simulation de démonstration] Course de pressing et récupération du ballon.", SecondeIa: 6, ActionIa: "Passe courte après la récupération.", IncertitudeIa: false), // Variante pour un ailier sans ballon.
            (Cle: "clip/jules", Joueur: CreerIdentifiant("joueur/2/2"), Match: CreerIdentifiant("match/2"), Titre: "Jules Ardel se place pour contrer un tir", Description: "Défenseur central bordeaux n° 3 de l’Union de Belrive contre l’Étoile de Mavelle.", Fichier: "jules-ardel-tir-contre.mp4", SecondeSimulee: 5, ActionSimulee: "[Simulation de démonstration] Défenseur interposé entre le ballon et le but.", SecondeIa: 6, ActionIa: "Ballon dévié vers le côté après le contre.", IncertitudeIa: false), // Variante de couverture pour un défenseur central.
        };

        foreach (var definition in clipsAttendus) // Insère chaque clip de démonstration uniquement s'il manque.
        {
            var identifiantClip = CreerIdentifiant(definition.Cle); // Calcule l'identifiant déterministe du clip.
            if (await baseDeDonnees.ClipsVideo.AnyAsync(clip => clip.Id == identifiantClip)) continue; // Préserve les clips et validations déjà présents.
            if (!await baseDeDonnees.PlayerProfiles.AnyAsync(joueur => joueur.Id == definition.Joueur)) continue; // Attend que le joueur fictif existe.
            var clip = new ClipVideo // Prépare la fiche du clip synthétique en attente ou accompagné de son MP4.
            {
                Id = identifiantClip, // Stabilise la référence entre les redémarrages.
                JoueurId = definition.Joueur, // Rattache le clip à Nolan, Ilyas ou Milan.
                MatchId = definition.Match, // Relie l'extrait à la rencontre correspondante.
                Titre = definition.Titre, // Donne le titre lisible dans l'onglet vidéo.
                Description = definition.Description, // Précise les repères visuels (maillot et numéro).
                Origine = "Démonstration — vidéo générée", // Libellé explicite exigé pour les médias synthétiques.
                EstSynthetique = true, // Signale le caractère fictif de l'extrait.
                NomFichierAttendu = definition.Fichier, // Indique le nom exact du MP4 attendu dans le stockage local.
                CreeLeUtc = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc), // Fixe une date stable de référence.
            };
            var annotationSimulee = new AnnotationVideo(identifiantClip, definition.SecondeSimulee, definition.ActionSimulee, "SimulationDemonstration", AnnotationVideo.StatutValidee) // Annotation simulée explicite pour tester le minutage.
            {
                Id = CreerIdentifiant($"{definition.Cle}/annotation-simulee"), // Identifiant stable de l'annotation de test.
                CreeeLeUtc = new DateTime(2026, 12, 6, 12, 5, 0, DateTimeKind.Utc), // Date fixe de création.
            };
            var suggestionBrouillon = new AnnotationVideo(identifiantClip, definition.SecondeIa, definition.ActionIa, "SuggestionIa", AnnotationVideo.StatutBrouillon, definition.IncertitudeIa, "simulation-locale-v1 (sans clé externe)") // Brouillon à valider ou rejeter humainement.
            {
                Id = CreerIdentifiant($"{definition.Cle}/suggestion-ia"), // Identifiant stable du brouillon.
                CreeeLeUtc = new DateTime(2026, 12, 6, 12, 6, 0, DateTimeKind.Utc), // Date fixe de création.
            };
            baseDeDonnees.ClipsVideo.Add(clip); // Programme l'insertion du clip.
            baseDeDonnees.AnnotationsVideo.AddRange(annotationSimulee, suggestionBrouillon); // Programme les deux annotations associées.
        }

        await baseDeDonnees.SaveChangesAsync(); // Persiste les clés de portraits et les clips manquants.
    }

    private static PlayerPosition PosteSecondairePour(PlayerPosition postePrincipal) => postePrincipal switch // Associe un poste secondaire crédible à chaque titulaire.
    {
        PlayerPosition.RightWinger => PlayerPosition.LeftWinger, // Un ailier droit peut permuter à gauche.
        PlayerPosition.LeftWinger => PlayerPosition.AttackingMidfielder, // Un ailier gauche peut repiquer dans l'axe.
        PlayerPosition.Striker => PlayerPosition.RightWinger, // L'avant-centre peut dépanner sur un côté.
        PlayerPosition.CenterBack => PlayerPosition.DefensiveMidfielder, // Un défenseur central peut monter d'un cran.
        PlayerPosition.RightBack => PlayerPosition.CenterBack, // Le latéral droit peut fermer dans l'axe.
        PlayerPosition.LeftBack => PlayerPosition.LeftWinger, // Le latéral gauche peut jouer piston.
        PlayerPosition.DefensiveMidfielder => PlayerPosition.CentralMidfielder, // Le sentinelle peut évoluer relayeur.
        PlayerPosition.CentralMidfielder => PlayerPosition.AttackingMidfielder, // Le relayeur peut jouer plus haut.
        PlayerPosition.AttackingMidfielder => PlayerPosition.CentralMidfielder, // Le meneur peut redescendre relayeur.
        _ => PlayerPosition.Unspecified, // Le gardien conserve un seul poste spécialisé.
    };

    public static async Task CompleterIndicateursAsync(UltimateTalentDbContext baseDeDonnees) // Ajoute les indicateurs aux bases de démonstration créées avant leur existence.
    {
        var anciennes = await baseDeDonnees.Participations.Where(participation => participation.Provenance == null && participation.DuelsTentes == null).ToListAsync(); // Cible seulement les lignes jamais enrichies, donc idempotent.
        if (anciennes.Count == 0) return; // Rien à faire sur une base déjà complète ou vierge.
        var matchsParId = await baseDeDonnees.Matchs.ToDictionaryAsync(match => match.Id); // Charge les scores pour retrouver les buts concédés.
        var joueursDemo = await baseDeDonnees.PlayerProfiles.Where(joueur => joueur.Bio.StartsWith("Profil fictif")).Select(joueur => new { joueur.Id, joueur.ShirtNumber }).ToDictionaryAsync(joueur => joueur.Id, joueur => joueur.ShirtNumber); // Ne touche que les profils fictifs.
        for (var indiceEquipe = 0; indiceEquipe < 3; indiceEquipe++) // Parcourt les trois équipes de démonstration.
        {
            for (var journee = 0; journee < 6; journee++) // Parcourt les six matchs.
            {
                if (!matchsParId.TryGetValue(CreerIdentifiant($"match/{journee}"), out var match)) continue; // Ignore un match absent.
                var estDomicile = match.EquipeDomicileId == CreerIdentifiant($"equipe/{indiceEquipe}"); // Détermine le côté de l'équipe.
                if (!estDomicile && match.EquipeExterieureId != CreerIdentifiant($"equipe/{indiceEquipe}")) continue; // L'équipe ne joue pas ce match.
                var butsEquipe = (estDomicile ? match.ButsDomicile : match.ButsExterieur) ?? 0; // Buts marqués par l'équipe.
                var butsConcedes = (estDomicile ? match.ButsExterieur : match.ButsDomicile) ?? 0; // Buts encaissés par l'équipe.
                for (var indiceJoueur = 0; indiceJoueur < 11; indiceJoueur++) // Parcourt les titulaires.
                {
                    var identifiantParticipation = CreerIdentifiant($"participation/{journee}/{indiceEquipe}/{indiceJoueur}"); // Retrouve la ligne stable.
                    var participation = anciennes.FirstOrDefault(ligne => ligne.Id == identifiantParticipation); // Cherche la ligne à enrichir.
                    if (participation is not null) RemplirIndicateurs(participation, indiceEquipe, journee, indiceJoueur, butsEquipe == 0 ? 0 : 1, butsConcedes); // Applique la même règle qu'à la création.
                }
            }
        }

        await baseDeDonnees.SaveChangesAsync(); // Enregistre les compléments en une fois.
    }

    private static void RemplirIndicateurs(ParticipationMatch participation, int indiceEquipe, int journee, int indiceJoueur, int _, int butsConcedes) // Génère des indicateurs variés mais reproductibles.
    {
        var graine = indiceEquipe * 7 + journee * 3 + indiceJoueur; // Valeur déterministe qui varie selon l'équipe, le match et le poste.
        var minutes = participation.MinutesJouees; // Les volumes dépendent du temps de jeu.
        var buts = participation.Buts ?? 0; // Les tirs doivent rester cohérents avec les buts.
        participation.PassesTentees = minutes * (indiceJoueur is 5 or 6 or 7 ? 1 : 0) / 3 + 20 + graine % 9; // Les milieux touchent davantage le ballon.
        participation.PassesReussies = participation.PassesTentees - (3 + graine % 6); // Précision variable, toujours inférieure aux tentatives.
        participation.DuelsTentes = 6 + graine % 7; // Nombre de duels disputés.
        participation.DuelsGagnes = Math.Min(participation.DuelsTentes.Value, 2 + (graine * 5 + indiceJoueur) % 7); // Duels gagnés bornés par les tentatives.
        participation.Tirs = indiceJoueur >= 7 ? buts + 1 + graine % 3 : null; // Seuls les offensifs tirent ; null signifie non relevé pour les autres.
        participation.TirsCadres = participation.Tirs is null ? null : Math.Min(participation.Tirs.Value, buts + graine % 2); // Au moins un tir cadré par but.
        if (indiceJoueur == 0) // Spécificités du gardien.
        {
            participation.TirsCadresSubis = butsConcedes + 1 + graine % 3; // Les buts encaissés sont des tirs cadrés non arrêtés.
            participation.ArretsEffectues = participation.TirsCadresSubis - butsConcedes; // Arrêts = tirs cadrés subis - buts encaissés.
        }

        participation.Provenance = "démonstration"; // Marque l'origine fictive pour la traçabilité.
        if (indiceEquipe == 2 && journee == 4 && indiceJoueur == 10) { participation.DuelsTentes = null; participation.DuelsGagnes = null; } // Cas de donnée manquante volontaire.
    }

    private static User CreerCompte(string alias, UserRole role) // Produit un compte technique réservé aux données fictives.
    {
        var courriel = $"{alias}@ultimatetalent.example"; // Utilise un domaine d'exemple pour les profils.
        return new User { Id = CreerIdentifiant($"compte/{alias}"), Email = courriel, NormalizedEmail = User.NormalizeEmail(courriel), RoleId = (int)role }; // Laisse le compte en attente de vérification.
    }

    private static Guid CreerIdentifiant(string cle) // Convertit une clé de démonstration en identifiant stable.
    {
        var empreinte = SHA256.HashData(Encoding.UTF8.GetBytes($"UltimateTalent.Demo.V1/{cle}")); // Isole les clés de la démonstration.
        return new Guid(empreinte.AsSpan(0, 16)); // Utilise les seize octets nécessaires pour un GUID.
    }
}
