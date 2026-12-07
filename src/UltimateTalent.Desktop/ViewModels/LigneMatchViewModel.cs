using UltimateTalent.Shared.Contracts; // Fournit le résumé partagé d'une participation.

namespace UltimateTalent.Desktop.ViewModels; // Regroupe les modèles de vue de l'interface.

/// <summary>Présente une ligne d'historique de match, avec les valeurs absentes en tiret et jauge de minutes.</summary>
public sealed class LigneMatchViewModel : ViewModelBase
{
    private readonly ParticipationResume _source; // Participation partagée conservée en référence.

    public LigneMatchViewModel(ParticipationResume source) // Prépare l'affichage d'une participation.
    {
        _source = source; // Conserve la participation.
    }

    public Guid MatchId => _source.MatchId; // Identifiant du match pour associer un nouveau clip vidéo.
    public string Adversaire => $"{_source.Equipe} contre {_source.Adversaire}"; // Affiche clairement l'équipe jouée et l'adversaire.
    public string DateAffiche => _source.DateUtc.ToString("dd/MM/yyyy"); // Date de la rencontre.
    public string Competition => $"{_source.Competition} · {_source.Saison}"; // Compétition et saison.
    public string PosteJoue => LibellesSportifs.TraduirePoste(_source.PosteJoue); // Poste réellement occupé traduit en français.
    public double LargeurMinutes => Math.Clamp(_source.MinutesJouees * 2.0, 4.0, 180.0); // Largeur visuelle proportionnelle au temps de jeu.
    public string ProvenanceAffichee => string.IsNullOrWhiteSpace(_source.Provenance) ? "Source : démonstration" : $"Source : {_source.Provenance}"; // Indique l'origine de la saisie.
    public string DetailAffiche => $"Minutes : {_source.MinutesJouees} · Buts : {Formater(_source.Buts)} · Passes déc. : {Formater(_source.PassesDecisives)}"; // Faits principaux.
    public string DetailCompletAffiche => $"Tirs cadrés : {FormaterCouple(_source.TirsCadres, _source.Tirs)} · Duels gagnés : {FormaterCouple(_source.DuelsGagnes, _source.DuelsTentes)} · Passes réussies : {FormaterCouple(_source.PassesReussies, _source.PassesTentees)}" + (_source.TirsCadresSubis.HasValue || _source.ArretsEffectues.HasValue ? $" · Arrêts : {FormaterCouple(_source.ArretsEffectues, _source.TirsCadresSubis)}" : string.Empty); // Détail complet des tentatives.

    private static string Formater(int? valeur) => valeur?.ToString() ?? "—"; // Distingue zéro mesuré (« 0 ») et absence (« — »).
    private static string FormaterCouple(int? reussites, int? tentatives) => reussites is null && tentatives is null ? "—" : $"{Formater(reussites)}/{Formater(tentatives)}"; // Formate un ratio brut.
}
