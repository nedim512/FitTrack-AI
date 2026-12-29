namespace FitTrack.Domain;

public sealed class Member
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
}

public sealed class Package
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Days { get; set; }
    public decimal Price { get; set; }
}

public sealed class Membership
{
    public int Id { get; set; }
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;
    public int PackageId { get; set; }
    public Package Package { get; set; } = null!;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal Fee { get; set; }
    public bool IsCancelled { get; set; }
    public DateOnly? FrozenOn { get; set; }
}

public sealed class Payment
{
    public int Id { get; set; }
    public int MembershipId { get; set; }
    public Membership Membership { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateTime PaidAt { get; set; } = DateTime.UtcNow;
}

public sealed class Visit
{
    public int Id { get; set; }
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;
    public int MembershipId { get; set; }
    public Membership Membership { get; set; } = null!;
    public DateTime EnteredAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExitedAt { get; set; }
}

public sealed record Dashboard(int TotalMembers, int ActiveMemberships, int ExpiringSoon,
    decimal Revenue, decimal Debt, int DailyVisits);
