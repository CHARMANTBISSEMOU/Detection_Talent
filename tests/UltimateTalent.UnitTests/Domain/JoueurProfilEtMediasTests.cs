using UltimateTalent.Domain.Entities; // Fournit PlayerProfile, Media et ClipVideo.
using UltimateTalent.Domain.Enums; // Fournit MediaType et PlayerPosition.

namespace UltimateTalent.UnitTests.Domain; // Regroupe les tests de création et de modification des profils.

public sealed class JoueurProfilEtMediasTests // Couvre la règle d'âge, la modification de profil et la création de médias et clips.
{
    [Fact]
    public void Profil_majeur_est_visible_mais_pas_un_mineur_sans_consentement() // Règle CanBeListedPublicly.
    {
        var aujourdHui = new DateOnly(2026, 12, 7); // Date de référence.
        var majeur = new PlayerProfile { IsPublic = true, DateOfBirth = new DateOnly(2008, 12, 7) }; // 18 ans exactement révolus.
        Assert.False(majeur.IsMinor(aujourdHui)); // Majeur à 18 ans.
        Assert.True(majeur.CanBeListedPublicly(aujourdHui)); // Visible publiquement.

        var mineur = new PlayerProfile { IsPublic = true, DateOfBirth = new DateOnly(2009, 1, 1) }; // 17 ans.
        Assert.True(mineur.IsMinor(aujourdHui)); // Mineur.
        Assert.False(mineur.CanBeListedPublicly(aujourdHui)); // Non listable sans consentement parental.
    }

    [Fact]
    public void Modification_profil_met_a_jour_l_identite_et_le_poste() // Champs modifiables du profil.
    {
        var profil = new PlayerProfile(); // Profil initialement vide.
        profil.FirstName = "Liam"; profil.LastName = "Verlet"; // Identité.
        profil.DateOfBirth = new DateOnly(2005, 5, 10); // Date de naissance.
        profil.PrimaryPosition = PlayerPosition.Striker; // Poste principal.
        profil.HeightCm = 181; profil.WeightKg = 74; // Mensurations.
        profil.IsPublic = true; // Visibilité publique.
        Assert.Equal("Liam", profil.FirstName); // Prénom conservé.
        Assert.Equal(PlayerPosition.Striker, profil.PrimaryPosition); // Poste conservé.
        Assert.True(profil.IsPublic); // Public après modification.
    }

    [Fact]
    public void Media_galerie_et_clip_peuvent_etre_crees_pour_n_importe_quel_joueur() // Création sans migration supplémentaire.
    {
        var joueurId = Guid.NewGuid(); // Identifiant d'un nouveau joueur (ex. le 34e).
        var media = new Media { Id = Guid.NewGuid(), PlayerProfileId = joueurId, Type = MediaType.Photo, Title = "Action", Context = "galerie", StoragePath = "galerie/photo.jpg" }; // Photo de galerie.
        Assert.Equal(MediaType.Photo, media.Type); // Type photo.
        Assert.Equal("galerie", media.Context); // Contexte galerie, distinct du portrait.

        var clip = new ClipVideo { Id = Guid.NewGuid(), JoueurId = joueurId, Titre = "Essai", Description = "Repères", NomFichierAttendu = "essai.mp4", EstSynthetique = false, Origine = "Dépôt local" }; // Nouveau clip sur ce joueur.
        Assert.Equal(joueurId, clip.JoueurId); // Rattaché au joueur créé.
        Assert.Equal("Dépôt local", clip.Origine); // Origine conservée.
    }
}