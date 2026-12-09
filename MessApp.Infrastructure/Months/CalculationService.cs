using MessApp.Application.Months;
using MessApp.Domain.Enums;
using MessApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MessApp.Infrastructure.Months;

public class CalculationService : ICalculationService
{
    private readonly AppDbContext _db;
    public CalculationService(AppDbContext db) => _db = db;

    public async Task<MonthSummaryDto?> GetSummaryAsync(int monthId)
    {
        var month = await _db.MessMonths.AsNoTracking().FirstOrDefaultAsync(x => x.Id == monthId);
        if (month is null) return null;

        var totalBazar = await _db.Bazars.Where(x => x.MessMonthId == monthId)
            .SumAsync(x => (decimal?)x.Amount) ?? 0m;
        if (month.IsClosed)
        {
            var saved = await _db.MemberMonthSummaries.AsNoTracking()
                .Where(x => x.MessMonthId == monthId)
                .OrderBy(x => x.Member.SortOrder)
                .Select(x => new MemberSummaryDto(x.MemberId, x.Member.Name, x.TotalMeals,
                    x.MealRate, x.MealCost, x.TotalDeposit, x.SharedCost, x.GiveTake, x.FinalBalance))
                .ToListAsync();
            var savedMealCost = saved.Sum(x => x.MealCost);
            return new MonthSummaryDto(monthId, month.Year, month.Month, true, totalBazar,
                saved.Sum(x => x.TotalMeals), saved.FirstOrDefault()?.MealRate ?? 0m,
                totalBazar - savedMealCost, saved);
        }

        var members = await _db.Members.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ToListAsync();
        var meals = await _db.Meals.AsNoTracking().Where(x => x.MessMonthId == monthId)
            .GroupBy(x => x.MemberId).Select(g => new { MemberId = g.Key, Total = g.Sum(x => x.Count) })
            .ToDictionaryAsync(x => x.MemberId, x => x.Total);
        var deposits = await _db.Deposits.AsNoTracking().Where(x => x.MessMonthId == monthId)
            .GroupBy(x => x.MemberId).Select(g => new { MemberId = g.Key, Total = g.Sum(x => x.Amount) })
            .ToDictionaryAsync(x => x.MemberId, x => x.Total);
        var totalMeals = meals.Values.Sum();
        var mealRate = totalMeals == 0 ? 0m : decimal.Round(totalBazar / totalMeals, 4, MidpointRounding.AwayFromZero);

        var sharedCosts = members.ToDictionary(x => x.Id, _ => 0m);
        var extraCosts = await _db.ExtraCosts.AsNoTracking().Where(x => x.MessMonthId == monthId).ToListAsync();
        var monthStart = new DateOnly(month.Year, month.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var activeMembers = members.Where(x => x.JoinDate <= monthEnd
            && (x.LeaveDate is null || x.LeaveDate.Value >= monthStart)).ToList();
        foreach (var cost in extraCosts)
        {
            if (cost.SplitType == SplitType.FixedPerMember)
            {
                foreach (var member in activeMembers) sharedCosts[member.Id] += cost.Amount;
            }
            else if (activeMembers.Count > 0)
            {
                var perMember = decimal.Round(cost.Amount / activeMembers.Count, 2, MidpointRounding.AwayFromZero);
                var allocated = 0m;
                for (var i = 0; i < activeMembers.Count; i++)
                {
                    var share = i == activeMembers.Count - 1 ? cost.Amount - allocated : perMember;
                    sharedCosts[activeMembers[i].Id] += share;
                    allocated += share;
                }
            }
        }

        var rows = members.Select(member =>
        {
            var memberMeals = meals.GetValueOrDefault(member.Id);
            var mealCost = decimal.Round(memberMeals * mealRate, 2, MidpointRounding.AwayFromZero);
            var deposit = deposits.GetValueOrDefault(member.Id);
            var sharedCost = decimal.Round(sharedCosts[member.Id], 2, MidpointRounding.AwayFromZero);
            var giveTake = deposit - mealCost;
            return new MemberSummaryDto(member.Id, member.Name, memberMeals, mealRate,
                mealCost, deposit, sharedCost, giveTake, giveTake - sharedCost);
        }).ToList();

        var restBalance = totalBazar - rows.Sum(x => x.MealCost);
        return new MonthSummaryDto(monthId, month.Year, month.Month, false, totalBazar, totalMeals, mealRate, restBalance, rows);
    }
}
