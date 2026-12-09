namespace MessApp.Domain.Enums;

// Who can log in and what they can do
public enum UserRole
{
    Manager = 1,   // full access
    Member = 2     // view own data only
}

// How a shared cost is divided
// FixedPerMember = every member pays the full amount (e.g. Khala 500 each)
// Equal          = total amount is divided among active members (e.g. House rent)
public enum SplitType
{
    FixedPerMember = 1,
    Equal = 2
}

// Type of extra (shared) cost
public enum CostType
{
    Khala = 1,
    HouseRent = 2,
    Wifi = 3,
    Gas = 4,
    Electricity = 5,
    Maintenance = 6,
    Other = 7
}

public enum MealRequestStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}
