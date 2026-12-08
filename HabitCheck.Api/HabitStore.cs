namespace HabitCheck.Api;

public interface IHabitStore
{
    Habit[] List(string owner);
    Habit? Find(string owner, int id);
    Habit Add(string owner, string name);
    bool TryAddCheckIn(Habit habit, DateOnly date);
    DateOnly[] ListCheckInDates(Habit habit);
}

public sealed class HabitStore : IHabitStore
{
    private readonly List<Habit> habits = [new(1, "Read for 20 minutes") { Owner = "Demo A" }];
    private readonly HashSet<(int HabitId, DateOnly Date)> checkIns = [(1, new DateOnly(2026, 1, 5))];
    private readonly object gate = new();

    public Habit[] List(string owner)
    {
        lock (gate)
            return habits.Where(habit => habit.Owner == owner).ToArray();
    }

    public Habit? Find(string owner, int id)
    {
        lock (gate)
            return habits.Find(habit => habit.Id == id && habit.Owner == owner);
    }

    public Habit Add(string owner, string name)
    {
        lock (gate)
        {
            var habit = new Habit(habits[^1].Id + 1, name) { Owner = owner };
            habits.Add(habit);
            return habit;
        }

    }

    public bool TryAddCheckIn(Habit habit, DateOnly date)
    {
        lock (gate)
            return checkIns.Add((habit.Id, date));
    }

    public DateOnly[] ListCheckInDates(Habit habit)
    {
        lock (gate)
            return checkIns.Where(entry => entry.HabitId == habit.Id)
                .Select(entry => entry.Date)
                .Order()
                .ToArray();
    }
}

public record Habit(int Id, string Name)
{
    internal string Owner { get; init; } = string.Empty;
}
