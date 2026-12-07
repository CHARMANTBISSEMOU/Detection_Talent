namespace UltimateTalent.Domain.Enums;

/// <summary>Les valeurs numériques correspondent aux identifiants de la table Roles.</summary>
public enum UserRole { Player = 1, Scout = 2, Coach = 3, Agent = 4, Club = 5, Admin = 6 }

public enum AccountStatus { PendingVerification = 1, Active = 2, Suspended = 3, Deleted = 4 }

public enum Foot { Unspecified = 0, Right = 1, Left = 2, Both = 3 }

public enum PlayerPosition
{
    Unspecified = 0,
    Goalkeeper = 1,
    CenterBack = 2,
    LeftBack = 3,
    RightBack = 4,
    DefensiveMidfielder = 5,
    CentralMidfielder = 6,
    AttackingMidfielder = 7,
    LeftWinger = 8,
    RightWinger = 9,
    Striker = 10
}

public enum CompetitionLevel { Unspecified = 0, Grassroots = 1, Regional = 2, National = 3, SemiProfessional = 4, Professional = 5 }

public enum MediaType { Photo = 1, Video = 2 }

public enum MediaStatus { Visible = 1, Flagged = 2, Removed = 3 }

public enum OpportunityType { Recruitment = 1, Trial = 2, Detection = 3, Internship = 4, AcademyIntegration = 5 }

public enum OpportunityStatus { Draft = 1, Open = 2, Closed = 3, Cancelled = 4 }

public enum ApplicationStatus { Sent = 1, Viewed = 2, Accepted = 3, Rejected = 4, Withdrawn = 5 }

public enum ProposalType { Recruitment = 1, Trial = 2, Representation = 3 }

public enum ProposalStatus { Pending = 1, Accepted = 2, Declined = 3, Withdrawn = 4 }

public enum NotificationType { NewMessage = 1, ContactRequest = 2, Proposal = 3, ApplicationUpdate = 4, NewFavorite = 5, AccountChange = 6 }

public enum ReportTargetType { Media = 1, Opportunity = 2, User = 3, Message = 4 }

public enum ReportStatus { Open = 1, UnderReview = 2, Resolved = 3, Dismissed = 4 }
