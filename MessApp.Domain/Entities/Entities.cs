using MessApp.Domain.Enums;

namespace MessApp.Domain.Entities;

// A person living in the mess (may or may not have a login)
public class Member
{
    public int Id { get; set; }
    public string Name { get; set; } = default!;
    public string? Phone { get; set; }
    public DateOnly JoinDate { get; set; }
    public DateOnly? LeaveDate { get; set; }
    public bool IsActive { get; set; } = true;   // inactive = excluded from Equal split
    public int SortOrder { get; set; }           // keeps sheet order (SL NO)
}

// Login account, linked to a Member
public class User
{
    public int Id { get; set; }
    public string Phone { get; set; } = default!;   // used as username
    public string PasswordHash { get; set; } = default!;
    public UserRole Role { get; set; } = UserRole.Member;
    public int? MemberId { get; set; }
    public Member? Member { get; set; }
    public bool IsActive { get; set; } = true;
}

// One month, e.g. July-2026
public class MessMonth
{
    public int Id { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public bool IsClosed { get; set; }
    public DateTime? ClosedAt { get; set; }

    public List<Meal> Meals { get; set; } = new();
    public List<Bazar> Bazars { get; set; } = new();
    public List<Deposit> Deposits { get; set; } = new();
    public List<ExtraCost> ExtraCosts { get; set; } = new();
}

// Daily meal count per member (decimal: 0, 0.5, 1, 1.5 ...)
public class Meal
{
    public int Id { get; set; }
    public int MessMonthId { get; set; }
    public MessMonth MessMonth { get; set; } = default!;
    public int MemberId { get; set; }
    public Member Member { get; set; } = default!;
    public DateOnly Date { get; set; }
    public decimal Count { get; set; }
}

// Grocery expense. Record only: does NOT change balance directly.
// Multiple entries per day allowed (e.g. Mashrafe + Piyash).
public class Bazar
{
    public int Id { get; set; }
    public int MessMonthId { get; set; }
    public MessMonth MessMonth { get; set; } = default!;
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    public int BoughtByMemberId { get; set; }
    public Member BoughtBy { get; set; } = default!;
    public string? Note { get; set; }
    public string? ReceiptFileName { get; set; }
}

// A member's request to turn meals on, off, or change their count for a date.
public class MealRequest
{
    public int Id { get; set; }
    public int MessMonthId { get; set; }
    public MessMonth MessMonth { get; set; } = default!;
    public int MemberId { get; set; }
    public Member Member { get; set; } = default!;
    public DateOnly Date { get; set; }
    public decimal Count { get; set; }
    public MealRequestStatus Status { get; set; } = MealRequestStatus.Pending;
    public string? Note { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public int? ReviewedByUserId { get; set; }
    public User? ReviewedByUser { get; set; }
    public string? ReviewNote { get; set; }
}

// Push tokens registered by a member's mobile devices.
public class DevicePushToken
{
    public int Id { get; set; }
    public int MemberId { get; set; }
    public Member Member { get; set; } = default!;
    public string Token { get; set; } = default!;
    public string Platform { get; set; } = default!;
    public DateTime UpdatedAt { get; set; }
}

// Advance money given by a member
public class Deposit
{
    public int Id { get; set; }
    public int MessMonthId { get; set; }
    public MessMonth MessMonth { get; set; } = default!;
    public int MemberId { get; set; }
    public Member Member { get; set; } = default!;
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public string? Note { get; set; }
}

// Khala, rent, wifi, gas ... for the month
public class ExtraCost
{
    public int Id { get; set; }
    public int MessMonthId { get; set; }
    public MessMonth MessMonth { get; set; } = default!;
    public CostType Type { get; set; }
    public SplitType SplitType { get; set; }
    public decimal Amount { get; set; }   // FixedPerMember: per-head amount | Equal: total amount
    public string? Note { get; set; }
}

// Snapshot saved when a month is closed (locks the final result)
public class MemberMonthSummary
{
    public int Id { get; set; }
    public int MessMonthId { get; set; }
    public MessMonth MessMonth { get; set; } = default!;
    public int MemberId { get; set; }
    public Member Member { get; set; } = default!;
    public decimal TotalMeals { get; set; }
    public decimal MealRate { get; set; }
    public decimal MealCost { get; set; }
    public decimal TotalDeposit { get; set; }
    public decimal SharedCost { get; set; }
    public decimal GiveTake { get; set; }      // Deposit - MealCost
    public decimal FinalBalance { get; set; }  // GiveTake - SharedCost
}
