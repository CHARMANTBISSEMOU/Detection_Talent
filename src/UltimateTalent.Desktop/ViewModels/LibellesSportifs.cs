namespace UltimateTalent.Desktop.ViewModels; // Regroupe les aides d'affichage de l'interface Avalonia.

public sealed record OptionPoste(string Code, string Libelle) // Associe la valeur d'énumération API à son nom français à l'écran.
{
    public override string ToString() => Libelle; // Affiche le nom français dans les listes déroulantes.
}

public static class LibellesSportifs // Centralise la traduction française des postes et des statuts.
{
    public static IReadOnlyList<OptionPoste> PostesIndividuels { get; } = new[] // Les dix postes utilisés dans les trois effectifs.
    {
        new OptionPoste("Goalkeeper", "Gardien (Goalkeeper)"), // Poste n° 1.
        new OptionPoste("RightBack", "Latéral droit (RightBack)"), // Poste n° 2.
        new OptionPoste("CenterBack", "Défenseur central (CenterBack)"), // Postes n° 3 et 4.
        new OptionPoste("LeftBack", "Latéral gauche (LeftBack)"), // Poste n° 5.
        new OptionPoste("DefensiveMidfielder", "Milieu défensif (DefensiveMidfielder)"), // Poste n° 6.
        new OptionPoste("CentralMidfielder", "Milieu relayeur (CentralMidfielder)"), // Poste n° 7.
        new OptionPoste("AttackingMidfielder", "Milieu offensif (AttackingMidfielder)"), // Poste n° 8.
        new OptionPoste("RightWinger", "Ailier droit (RightWinger)"), // Poste n° 9 (ex. Nolan Avelis).
        new OptionPoste("LeftWinger", "Ailier gauche (LeftWinger)"), // Poste n° 10.
        new OptionPoste("Striker", "Avant-centre (Striker)"), // Poste n° 11.
    };

    public static IReadOnlyList<OptionPoste> PostesAvecTous { get; } = // Liste complète avec l'option neutre en tête.
        new[] { new OptionPoste("", "Tous les postes") }.Concat(PostesIndividuels).ToList(); // Sert aux filtres Joueurs et Classement.

    public static string TraduirePoste(string? codePoste) => codePoste switch // Traduit un code d'énumération en français court.
    {
        "Goalkeeper" => "Gardien", // Traduction de Goalkeeper.
        "RightBack" => "Latéral droit", // Traduction de RightBack.
        "CenterBack" => "Défenseur central", // Traduction de CenterBack.
        "LeftBack" => "Latéral gauche", // Traduction de LeftBack.
        "DefensiveMidfielder" => "Milieu défensif", // Traduction de DefensiveMidfielder.
        "CentralMidfielder" => "Milieu relayeur", // Traduction de CentralMidfielder.
        "AttackingMidfielder" => "Milieu offensif", // Traduction de AttackingMidfielder.
        "RightWinger" => "Ailier droit", // Traduction de RightWinger.
        "LeftWinger" => "Ailier gauche", // Traduction de LeftWinger.
        "Striker" => "Avant-centre", // Traduction de Striker.
        null or "" or "Unspecified" => "Non précisé", // Valeur absente.
        _ => codePoste, // Conserve tel quel tout code futur éventuel.
    };

    public static IReadOnlyList<OptionPoste> Pieds { get; } = new[] { new OptionPoste("Right", "Droit"), new OptionPoste("Left", "Gauche"), new OptionPoste("Both", "Les deux") }; // Options du pied fort.

    public static IReadOnlyList<OptionPoste> Niveaux { get; } = new[] { new OptionPoste("Regional", "Régional"), new OptionPoste("National", "National"), new OptionPoste("SemiProfessional", "Semi-professionnel"), new OptionPoste("Professional", "Professionnel"), new OptionPoste("Grassroots", "Grassroots") }; // Niveaux de compétition proposés à la saisie.

    public static IReadOnlyList<string> CategoriesAge { get; } = new[] { "Seniors", "U21", "U18" }; // Catégories d'âge proposées.
}
