namespace FitTrack.Domain;

public sealed class Profile
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public ICollection<Activity> Activities { get; set; } = new List<Activity>();
}

public sealed class Activity
{
    public int Id { get; set; }
    public int ProfileId { get; set; }
    public Profile Profile { get; set; } = null!;
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string Name { get; set; } = "";
    public int Minutes { get; set; }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 120)
            throw new ArgumentException("Aktivite adı 1–120 karakter olmalıdır.");
        if (Minutes < 1 || Minutes > 1440)
            throw new ArgumentException("Süre 1–1440 dakika arasında olmalıdır.");
    }
}
