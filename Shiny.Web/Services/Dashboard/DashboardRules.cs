namespace Shiny.Web.Services.Dashboard;

/// <summary>Règles du tableau de bord sans accès à la base (testables en partie 10).</summary>
public static class DashboardRules
{
    public const int MaxDays = 366;

    public static readonly IReadOnlyList<string> AgeBands = ["Moins de 18 ans", "18-24 ans", "25-34 ans", "35-44 ans", "45 ans et plus", "Non renseigné"];

    /// <summary>Tranche d'âge (statistiques agrégées seulement : jamais la date de naissance d'une personne).</summary>
    public static string AgeBand(DateOnly? dateOfBirth, DateOnly today)
    {
        if (dateOfBirth is null || dateOfBirth > today)
        {
            return AgeBands[5];
        }

        var age = today.Year - dateOfBirth.Value.Year;
        if (dateOfBirth.Value.AddYears(age) > today)
        {
            age--;
        }

        return age switch
        {
            < 18 => AgeBands[0],
            < 25 => AgeBands[1],
            < 35 => AgeBands[2],
            < 45 => AgeBands[3],
            _ => AgeBands[4]
        };
    }

    /// <summary>
    /// Période demandée : un raccourci (7, 30, 90 jours, « year » = depuis le 1er janvier) ou des dates libres.
    /// Les dates sont corrigées (ordre, durée maximale d'un an) plutôt que refusées.
    /// </summary>
    public static (DateOnly From, DateOnly To) ResolvePeriod(string? preset, DateOnly? from, DateOnly? to, DateOnly today)
    {
        if (from is null && to is null)
        {
            return preset switch
            {
                "7" => (today.AddDays(-6), today),
                "90" => (today.AddDays(-89), today),
                "year" => (new DateOnly(today.Year, 1, 1), today),
                _ => (today.AddDays(-29), today)
            };
        }

        var end = to ?? today;
        var start = from ?? end.AddDays(-29);
        if (start > end)
        {
            (start, end) = (end, start);
        }

        if (end.DayNumber - start.DayNumber + 1 > MaxDays)
        {
            start = end.AddDays(-(MaxDays - 1));
        }

        return (start, end);
    }

    /// <summary>Au-delà de deux mois, le graphique regroupe par mois pour rester lisible.</summary>
    public static bool GroupByMonth(DateOnly from, DateOnly to) => to.DayNumber - from.DayNumber + 1 > 62;

    /// <summary>Instant UTC du début d'un jour de Tunisie.</summary>
    public static DateTime StartOfDayUtc(DateOnly day) => day.ToDateTime(TimeOnly.MinValue) - Promo.PromoRules.TunisiaOffset;

    public static DateOnly TunisiaDay(DateTime utc)
        => DateOnly.FromDateTime(DateTime.SpecifyKind(utc, DateTimeKind.Utc).Add(Promo.PromoRules.TunisiaOffset));
}
